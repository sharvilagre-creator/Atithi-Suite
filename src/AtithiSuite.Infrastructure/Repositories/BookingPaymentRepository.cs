using System.Data;
using System.Text;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;

namespace AtithiSuite.Infrastructure.Repositories;

public sealed class BookingPaymentRepository : IBookingPaymentRepository
{
    private readonly IDbConnectionFactory _db;

    public BookingPaymentRepository(IDbConnectionFactory db) => _db = db;

    public async Task<BookingPaymentSummaryRecord?> GetPaymentSummaryAsync(Guid bookingId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var row = await connection.QueryFirstOrDefaultAsync<PaymentSummarySqlRow>(new CommandDefinition(SummarySql + " WHERE b.BookingId = @BookingId AND ISNULL(b.IsDeleted, 0) = 0;", new { BookingId = bookingId }, cancellationToken: cancellationToken));
        return row is null ? null : Map(row);
    }

    public async Task<IReadOnlyList<BookingPaymentHistoryRecord>> GetBookingPaymentsAsync(Guid bookingId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<BookingPaymentHistoryRecord>(new CommandDefinition(
            PaymentHistorySelect + " WHERE bp.BookingId = @BookingId ORDER BY COALESCE(bp.PaidOnUtc, bp.CreatedOnUtc) DESC, bp.CreatedOnUtc DESC;",
            new { BookingId = bookingId },
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<CollectPaymentResult?> CollectPaymentAsync(CollectPaymentCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);

        try
        {
            var booking = await GetBookingForUpdateAsync(connection, transaction, command.BookingId, cancellationToken);
            if (booking is null)
            {
                transaction.Rollback();
                return null;
            }

            if (!booking.RowVersion.SequenceEqual(command.RowVersion))
            {
                transaction.Rollback();
                return new CollectPaymentResult { Conflict = true, Message = "Booking was updated by another user." };
            }

            var receiptNumber = await GenerateReceiptNumberAsync(connection, transaction, booking.HotelId, "Receipt", cancellationToken);
            var paymentId = Guid.NewGuid();
            var now = DateTime.UtcNow;

            await InsertPaymentAsync(connection, transaction, new InsertPaymentArgs
            {
                PaymentId = paymentId,
                BookingId = booking.BookingId,
                HotelId = booking.HotelId,
                PaymentMethodId = command.PaymentMethodId,
                PaymentType = command.PaymentType,
                PaymentDirection = "In",
                PaymentAmount = command.PaymentAmount,
                CurrencyCode = command.CurrencyCode,
                PaymentMode = command.PaymentMode,
                ReceiptNumber = receiptNumber,
                TransactionReference = command.TransactionReference,
                GatewayTransactionId = command.GatewayTransactionId,
                PaidOnUtc = command.PaidOnUtc,
                Remarks = command.Remarks,
                ActorId = command.ActorId,
                Now = now
            }, cancellationToken);

            var paidAmount = await SumSuccessfulIncomingAsync(connection, transaction, booking.BookingId, cancellationToken);
            var balanceAmount = Money(Math.Max(0m, booking.GrandTotalAmount - paidAmount));
            var paymentStatus = BookingPaymentService.DeriveBookingPaymentStatus(paidAmount, booking.GrandTotalAmount, booking.RefundDueAmount);

            var rowVersion = await UpdateBookingFinancialsAsync(connection, transaction, booking.BookingId, command.ActorId, paidAmount, balanceAmount, booking.RefundDueAmount, paymentStatus, now, cancellationToken);
            if (!booking.PaymentStatus.Equals(paymentStatus, StringComparison.OrdinalIgnoreCase))
            {
                await InsertStatusHistoryAsync(connection, transaction, booking.BookingId, booking.PaymentStatus, paymentStatus, command.ActorId, "PaymentCollected", command.Remarks, now, cancellationToken);
            }

            transaction.Commit();
            return new CollectPaymentResult
            {
                PaymentId = paymentId,
                ReceiptNumber = receiptNumber,
                BookingNumber = booking.BookingNumber,
                PaidAmount = paidAmount,
                BalanceAmount = balanceAmount,
                RefundDueAmount = booking.RefundDueAmount,
                PaymentStatus = paymentStatus,
                RowVersion = rowVersion
            };
        }
        catch
        {
            RollbackQuietly(transaction);
            throw;
        }
    }

    public async Task<PaymentReceiptRecord?> GetReceiptAsync(Guid paymentId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QueryFirstOrDefaultAsync<PaymentReceiptRecord>(new CommandDefinition(
            PaymentHistorySelect + """
             WHERE bp.Id = @PaymentId OR bp.BookingPaymentId = @PaymentId;
            """,
            new { PaymentId = paymentId },
            cancellationToken: cancellationToken));
    }

    public async Task<BookingPaymentDueResult> GetBookingsDueAsync(BookingPaymentDueCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var where = new StringBuilder("""
            WHERE b.HotelId = @HotelId
              AND ISNULL(b.IsDeleted, 0) = 0
              AND ISNULL(b.BalanceAmount, 0) > 0
              AND (
                    b.BookingStatus IN ('Confirmed','PendingPayment','Hold','CheckedIn')
                    OR (b.BookingStatus IN ('Cancelled','NoShow') AND ISNULL(b.BalanceAmount, 0) > 0)
                  )
            """);
        var parameters = PagingParameters(command);
        AddBookingFilters(where, parameters, command);

        var itemsSql = DueBookingsSelect + where + " ORDER BY b.CheckInDate, b.BookingNumber;";
        var countSql = "SELECT COUNT(1) FROM dbo.Bookings b LEFT JOIN dbo.Customers c ON c.CustomerId = b.CustomerId LEFT JOIN dbo.Guests pg ON pg.GuestId = b.PrimaryGuestId " + where + ";";

        var items = (await connection.QueryAsync<BookingPaymentDueSqlRow>(new CommandDefinition(itemsSql, parameters, cancellationToken: cancellationToken))).Skip(PageOffset(command)).Take(PageSize(command)).Select(Map).ToList();
        var total = await connection.ExecuteScalarAsync<int>(new CommandDefinition(countSql, parameters, cancellationToken: cancellationToken));
        return new BookingPaymentDueResult { Items = items, TotalCount = total };
    }

    public async Task<RefundDueResult> GetRefundsDueAsync(RefundDueCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        if (!await BookingColumnExistsAsync(connection, "RefundDueAmount", cancellationToken))
        {
            return new RefundDueResult { Items = Array.Empty<RefundDueRecord>(), TotalCount = 0 };
        }

        var where = new StringBuilder("""
            WHERE b.HotelId = @HotelId
              AND ISNULL(b.RefundDueAmount, 0) > 0
            """);
        var parameters = PagingParameters(command);
        if (await BookingColumnExistsAsync(connection, "IsDeleted", cancellationToken))
        {
            where.Append(" AND ISNULL(b.IsDeleted, 0) = 0");
        }

        if (!string.IsNullOrWhiteSpace(command.BookingStatus)) { where.Append(" AND b.BookingStatus = @BookingStatus"); parameters.Add("BookingStatus", command.BookingStatus); }
        if (!string.IsNullOrWhiteSpace(command.Search))
        {
            where.Append(" AND (b.BookingNumber LIKE @SearchLike OR pg.MobileNumber LIKE @SearchLike OR c.MobileNumber LIKE @SearchLike OR CONCAT(pg.FirstName, ' ', pg.LastName) LIKE @SearchLike OR CONCAT(c.FirstName, ' ', c.LastName) LIKE @SearchLike)");
            parameters.Add("SearchLike", $"%{command.Search}%");
        }

        var itemsSql = RefundDueSelect + where + " ORDER BY COALESCE(b.ModifiedOnUtc, b.CreatedAt) DESC, b.BookingNumber;";
        var countSql = "SELECT COUNT(1) FROM dbo.Bookings b LEFT JOIN dbo.Customers c ON c.CustomerId = b.CustomerId LEFT JOIN dbo.Guests pg ON pg.GuestId = b.PrimaryGuestId " + where + ";";

        var items = (await connection.QueryAsync<RefundDueSqlRow>(new CommandDefinition(itemsSql, parameters, cancellationToken: cancellationToken))).Skip(PageOffset(command)).Take(PageSize(command)).Select(Map).ToList();
        var total = await connection.ExecuteScalarAsync<int>(new CommandDefinition(countSql, parameters, cancellationToken: cancellationToken));
        return new RefundDueResult { Items = items, TotalCount = total };
    }

    public async Task<ProcessRefundResult?> ProcessRefundAsync(ProcessRefundCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);

        try
        {
            var booking = await GetBookingForUpdateAsync(connection, transaction, command.BookingId, cancellationToken);
            if (booking is null)
            {
                transaction.Rollback();
                return null;
            }

            if (!booking.RowVersion.SequenceEqual(command.RowVersion))
            {
                transaction.Rollback();
                return new ProcessRefundResult { Conflict = true, Message = "Booking was updated by another user." };
            }

            if (command.RefundAmount > booking.RefundDueAmount)
            {
                transaction.Rollback();
                return new ProcessRefundResult { Conflict = true, Message = "Refund amount cannot exceed refund due amount." };
            }

            var receiptNumber = await GenerateReceiptNumberAsync(connection, transaction, booking.HotelId, "Refund", cancellationToken);
            var paymentId = Guid.NewGuid();
            var now = DateTime.UtcNow;

            await InsertPaymentAsync(connection, transaction, new InsertPaymentArgs
            {
                PaymentId = paymentId,
                BookingId = booking.BookingId,
                HotelId = booking.HotelId,
                PaymentMethodId = command.RefundMethodId,
                PaymentType = "Refund",
                PaymentDirection = "Out",
                PaymentAmount = command.RefundAmount,
                CurrencyCode = command.CurrencyCode,
                PaymentMode = command.PaymentMode,
                ReceiptNumber = receiptNumber,
                TransactionReference = command.TransactionReference,
                GatewayTransactionId = command.GatewayTransactionId,
                PaidOnUtc = now,
                Remarks = command.Remarks,
                ActorId = command.ActorId,
                Now = now
            }, cancellationToken);

            var refundDue = Money(Math.Max(0m, booking.RefundDueAmount - command.RefundAmount));
            var paidAmount = await SumSuccessfulIncomingAsync(connection, transaction, booking.BookingId, cancellationToken);
            var balanceAmount = Money(Math.Max(0m, booking.GrandTotalAmount - paidAmount));
            var paymentStatus = refundDue <= 0 ? "Refunded" : "RefundDue";
            var rowVersion = await UpdateBookingFinancialsAsync(connection, transaction, booking.BookingId, command.ActorId, paidAmount, balanceAmount, refundDue, paymentStatus, now, cancellationToken);

            if (!booking.PaymentStatus.Equals(paymentStatus, StringComparison.OrdinalIgnoreCase))
            {
                await InsertStatusHistoryAsync(connection, transaction, booking.BookingId, booking.PaymentStatus, paymentStatus, command.ActorId, "RefundProcessed", command.Remarks, now, cancellationToken);
            }

            transaction.Commit();
            return new ProcessRefundResult
            {
                PaymentId = paymentId,
                RefundReceiptNumber = receiptNumber,
                BookingNumber = booking.BookingNumber,
                RefundDueAmount = refundDue,
                PaymentStatus = paymentStatus,
                RowVersion = rowVersion
            };
        }
        catch
        {
            RollbackQuietly(transaction);
            throw;
        }
    }

    public async Task<IReadOnlyList<BookingRefundHistoryRecord>> GetBookingRefundsAsync(Guid bookingId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<BookingRefundHistoryRecord>(new CommandDefinition(
            """
            SELECT
                COALESCE(bp.Id, bp.BookingPaymentId) AS PaymentId,
                bp.ReceiptNumber AS RefundReceiptNumber,
                bp.PaymentMode,
                bp.PaymentAmount AS RefundAmount,
                bp.CurrencyCode,
                bp.PaymentStatus,
                bp.PaidOnUtc,
                bp.TransactionReference,
                bp.Remarks
            FROM dbo.BookingPayments bp
            WHERE bp.BookingId = @BookingId
              AND bp.PaymentType = 'Refund'
              AND bp.PaymentDirection = 'Out'
            ORDER BY COALESCE(bp.PaidOnUtc, bp.CreatedOnUtc) DESC;
            """,
            new { BookingId = bookingId },
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<HotelPaymentHistoryResult> GetPaymentHistoryAsync(PaymentHistoryCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var where = new StringBuilder(" WHERE bp.HotelId = @HotelId");
        var parameters = PagingParameters(command);
        if (command.DateFrom.HasValue) { where.Append(" AND CONVERT(date, COALESCE(bp.PaidOnUtc, bp.CreatedOnUtc)) >= @DateFrom"); parameters.Add("DateFrom", command.DateFrom.Value); }
        if (command.DateTo.HasValue) { where.Append(" AND CONVERT(date, COALESCE(bp.PaidOnUtc, bp.CreatedOnUtc)) <= @DateTo"); parameters.Add("DateTo", command.DateTo.Value); }
        if (!string.IsNullOrWhiteSpace(command.PaymentType)) { where.Append(" AND bp.PaymentType = @PaymentType"); parameters.Add("PaymentType", command.PaymentType); }
        if (command.PaymentMethodId.HasValue) { where.Append(" AND bp.PaymentMethodId = @PaymentMethodId"); parameters.Add("PaymentMethodId", command.PaymentMethodId); }
        if (!string.IsNullOrWhiteSpace(command.PaymentStatus)) { where.Append(" AND bp.PaymentStatus = @PaymentStatus"); parameters.Add("PaymentStatus", command.PaymentStatus); }
        if (!string.IsNullOrWhiteSpace(command.PaymentDirection)) { where.Append(" AND bp.PaymentDirection = @PaymentDirection"); parameters.Add("PaymentDirection", command.PaymentDirection); }
        if (!string.IsNullOrWhiteSpace(command.BookingNumber)) { where.Append(" AND b.BookingNumber LIKE @BookingNumber"); parameters.Add("BookingNumber", $"%{command.BookingNumber}%"); }
        if (!string.IsNullOrWhiteSpace(command.GuestName)) { where.Append(" AND (CONCAT(pg.FirstName, ' ', pg.LastName) LIKE @GuestName OR CONCAT(c.FirstName, ' ', c.LastName) LIKE @GuestName OR c.CompanyName LIKE @GuestName)"); parameters.Add("GuestName", $"%{command.GuestName}%"); }
        if (!string.IsNullOrWhiteSpace(command.MobileNumber)) { where.Append(" AND (pg.MobileNumber LIKE @MobileNumber OR c.MobileNumber LIKE @MobileNumber)"); parameters.Add("MobileNumber", $"%{command.MobileNumber}%"); }
        if (!string.IsNullOrWhiteSpace(command.ReceiptNumber)) { where.Append(" AND bp.ReceiptNumber LIKE @ReceiptNumber"); parameters.Add("ReceiptNumber", $"%{command.ReceiptNumber}%"); }
        if (!string.IsNullOrWhiteSpace(command.TransactionReference)) { where.Append(" AND bp.TransactionReference LIKE @TransactionReference"); parameters.Add("TransactionReference", $"%{command.TransactionReference}%"); }

        var itemsSql = HotelPaymentHistorySelect + where + " ORDER BY COALESCE(bp.PaidOnUtc, bp.CreatedOnUtc) DESC, COALESCE(bp.Id, bp.BookingPaymentId) DESC;";
        var countSql = "SELECT COUNT(1) " + HotelPaymentHistoryFrom + where + ";";

        var items = (await connection.QueryAsync<HotelPaymentHistoryRecord>(new CommandDefinition(itemsSql, parameters, cancellationToken: cancellationToken))).Skip(PageOffset(command)).Take(PageSize(command)).ToList();
        var total = await connection.ExecuteScalarAsync<int>(new CommandDefinition(countSql, parameters, cancellationToken: cancellationToken));
        return new HotelPaymentHistoryResult { Items = items, TotalCount = total };
    }

    private static async Task<BookingForUpdateSqlRow?> GetBookingForUpdateAsync(IDbConnection connection, IDbTransaction transaction, Guid bookingId, CancellationToken cancellationToken) =>
        await connection.QueryFirstOrDefaultAsync<BookingForUpdateSqlRow>(new CommandDefinition(
            """
            SELECT
                BookingId,
                ISNULL(BookingNumber, '') AS BookingNumber,
                HotelId,
                ISNULL(BookingStatus, '') AS BookingStatus,
                ISNULL(PaymentStatus, 'Unpaid') AS PaymentStatus,
                ISNULL(CurrencyCode, 'INR') AS CurrencyCode,
                COALESCE(GrandTotalAmount, TotalAmount, 0) AS GrandTotalAmount,
                COALESCE(PaidAmount, AmountPaid, 0) AS PaidAmount,
                ISNULL(BalanceAmount, 0) AS BalanceAmount,
                ISNULL(RefundDueAmount, 0) AS RefundDueAmount,
                RowVersion
            FROM dbo.Bookings WITH (UPDLOCK, HOLDLOCK)
            WHERE BookingId = @BookingId
              AND ISNULL(IsDeleted, 0) = 0;
            """,
            new { BookingId = bookingId },
            transaction,
            cancellationToken: cancellationToken));

    private static async Task<string> GenerateReceiptNumberAsync(IDbConnection connection, IDbTransaction transaction, Guid hotelId, string sequenceType, CancellationToken cancellationToken)
    {
        var row = await connection.QueryFirstOrDefaultAsync<SequenceSqlRow>(new CommandDefinition(
            """
            SELECT TOP 1
                Id,
                ISNULL(Prefix, CASE WHEN @SequenceType = 'Refund' THEN 'RF' ELSE 'RCT' END) AS Prefix,
                ISNULL(CurrentNumber, 0) + 1 AS NextNumber,
                ISNULL(NumberLength, 6) AS NumberLength
            FROM dbo.HotelNumberSequences WITH (UPDLOCK, HOLDLOCK)
            WHERE HotelId = @HotelId
              AND SequenceType = @SequenceType
              AND Status = 'Active'
            ORDER BY CreatedOnUtc DESC;
            """,
            new { HotelId = hotelId, SequenceType = sequenceType },
            transaction,
            cancellationToken: cancellationToken));

        if (row is null)
        {
            throw new InvalidOperationException($"{sequenceType} number sequence is not configured for this hotel.");
        }

        await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE dbo.HotelNumberSequences
            SET CurrentNumber = @NextNumber,
                ModifiedOnUtc = SYSUTCDATETIME()
            WHERE Id = @Id;
            """,
            new { row.Id, row.NextNumber },
            transaction,
            cancellationToken: cancellationToken));

        return $"{row.Prefix}-{DateTime.UtcNow:yyyy}-{row.NextNumber.ToString().PadLeft(row.NumberLength, '0')}";
    }

    private static async Task<bool> BookingColumnExistsAsync(IDbConnection connection, string columnName, CancellationToken cancellationToken)
    {
        var exists = await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            "SELECT CASE WHEN COL_LENGTH('dbo.Bookings', @ColumnName) IS NULL THEN 0 ELSE 1 END;",
            new { ColumnName = columnName },
            cancellationToken: cancellationToken));
        return exists == 1;
    }

    private static async Task InsertPaymentAsync(IDbConnection connection, IDbTransaction transaction, InsertPaymentArgs args, CancellationToken cancellationToken)
    {
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.BookingPayments
                (Id, BookingPaymentId, BookingId, HotelId, PaymentMethodId, PaymentType, PaymentDirection,
                 PaymentAmount, Amount, CurrencyCode, PaymentStatus, PaymentMode, ReceiptNumber,
                 TransactionReference, GatewayTransactionId, PaidOnUtc, Remarks, CreatedBy, CreatedOnUtc)
            VALUES
                (@PaymentId, @PaymentId, @BookingId, @HotelId, @PaymentMethodId, @PaymentType, @PaymentDirection,
                 @PaymentAmount, @PaymentAmount, @CurrencyCode, 'Success', @PaymentMode, @ReceiptNumber,
                 @TransactionReference, @GatewayTransactionId, @PaidOnUtc, @Remarks, @ActorId, @Now);
            """,
            args,
            transaction,
            cancellationToken: cancellationToken));
    }

    private static async Task<decimal> SumSuccessfulIncomingAsync(IDbConnection connection, IDbTransaction transaction, Guid bookingId, CancellationToken cancellationToken) =>
        await connection.ExecuteScalarAsync<decimal>(new CommandDefinition(
            """
            SELECT COALESCE(SUM(PaymentAmount), 0)
            FROM dbo.BookingPayments
            WHERE BookingId = @BookingId
              AND PaymentDirection = 'In'
              AND PaymentStatus = 'Success';
            """,
            new { BookingId = bookingId },
            transaction,
            cancellationToken: cancellationToken));

    private static async Task<byte[]> UpdateBookingFinancialsAsync(IDbConnection connection, IDbTransaction transaction, Guid bookingId, Guid actorId, decimal paidAmount, decimal balanceAmount, decimal refundDueAmount, string paymentStatus, DateTime now, CancellationToken cancellationToken) =>
        await connection.ExecuteScalarAsync<byte[]>(new CommandDefinition(
            """
            UPDATE dbo.Bookings
            SET PaidAmount = @PaidAmount,
                AmountPaid = @PaidAmount,
                BalanceAmount = @BalanceAmount,
                RefundDueAmount = @RefundDueAmount,
                PaymentStatus = @PaymentStatus,
                ModifiedBy = @ActorId,
                ModifiedOnUtc = @Now
            OUTPUT INSERTED.RowVersion
            WHERE BookingId = @BookingId;
            """,
            new { BookingId = bookingId, ActorId = actorId, PaidAmount = paidAmount, BalanceAmount = balanceAmount, RefundDueAmount = refundDueAmount, PaymentStatus = paymentStatus, Now = now },
            transaction,
            cancellationToken: cancellationToken)) ?? [];

    private static async Task InsertStatusHistoryAsync(IDbConnection connection, IDbTransaction transaction, Guid bookingId, string oldStatus, string newStatus, Guid actorId, string reason, string? remarks, DateTime now, CancellationToken cancellationToken)
    {
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.BookingStatusHistories
                (Id, BookingId, OldStatus, NewStatus, Reason, Remarks, ChangedBy, ChangedOnUtc, SourceAction)
            VALUES
                (NEWID(), @BookingId, @OldStatus, @NewStatus, @Reason, @Remarks, @ActorId, @Now, 'PaymentCollection');
            """,
            new { BookingId = bookingId, OldStatus = oldStatus, NewStatus = newStatus, Reason = reason, Remarks = remarks, ActorId = actorId, Now = now },
            transaction,
            cancellationToken: cancellationToken));
    }

    private static DynamicParameters PagingParameters(BookingPaymentDueCommand command)
    {
        var page = command.Page <= 0 ? 1 : command.Page;
        var pageSize = command.PageSize <= 0 ? 25 : Math.Min(command.PageSize, 100);
        var parameters = new DynamicParameters();
        parameters.Add("HotelId", command.HotelId);
        parameters.Add("Offset", (page - 1) * pageSize);
        parameters.Add("PageSize", pageSize);
        return parameters;
    }

    private static int PageSize(BookingPaymentDueCommand command) => command.PageSize <= 0 ? 25 : Math.Min(command.PageSize, 100);

    private static int PageOffset(BookingPaymentDueCommand command)
    {
        var page = command.Page <= 0 ? 1 : command.Page;
        return (page - 1) * PageSize(command);
    }

    private static void AddBookingFilters(StringBuilder where, DynamicParameters parameters, BookingPaymentDueCommand command)
    {
        if (!string.IsNullOrWhiteSpace(command.BookingStatus)) { where.Append(" AND b.BookingStatus = @BookingStatus"); parameters.Add("BookingStatus", command.BookingStatus); }
        if (!string.IsNullOrWhiteSpace(command.PaymentStatus)) { where.Append(" AND b.PaymentStatus = @PaymentStatus"); parameters.Add("PaymentStatus", command.PaymentStatus); }
        if (command.CheckInFrom.HasValue) { where.Append(" AND b.CheckInDate >= @CheckInFrom"); parameters.Add("CheckInFrom", command.CheckInFrom.Value); }
        if (command.CheckInTo.HasValue) { where.Append(" AND b.CheckInDate <= @CheckInTo"); parameters.Add("CheckInTo", command.CheckInTo.Value); }
        if (!string.IsNullOrWhiteSpace(command.Search))
        {
            where.Append(" AND (b.BookingNumber LIKE @SearchLike OR pg.MobileNumber LIKE @SearchLike OR c.MobileNumber LIKE @SearchLike OR CONCAT(pg.FirstName, ' ', pg.LastName) LIKE @SearchLike OR CONCAT(c.FirstName, ' ', c.LastName) LIKE @SearchLike)");
            parameters.Add("SearchLike", $"%{command.Search}%");
        }
    }

    private static BookingPaymentSummaryRecord Map(PaymentSummarySqlRow row) => new()
    {
        BookingId = row.BookingId,
        BookingNumber = row.BookingNumber,
        HotelId = row.HotelId,
        HotelName = row.HotelName,
        GuestName = row.GuestName,
        MobileNumber = row.MobileNumber,
        CheckInDate = DateOnly.FromDateTime(row.CheckInDate),
        CheckoutDate = DateOnly.FromDateTime(row.CheckoutDate),
        BookingStatus = row.BookingStatus,
        PaymentStatus = row.PaymentStatus,
        CurrencyCode = row.CurrencyCode,
        GrandTotalAmount = row.GrandTotalAmount,
        PaidAmount = row.PaidAmount,
        BalanceAmount = row.BalanceAmount,
        RefundDueAmount = row.RefundDueAmount,
        RowVersion = row.RowVersion
    };

    private static BookingPaymentDueRecord Map(BookingPaymentDueSqlRow row) => new()
    {
        BookingId = row.BookingId,
        BookingNumber = row.BookingNumber,
        GuestName = row.GuestName,
        MobileNumber = row.MobileNumber,
        CheckInDate = DateOnly.FromDateTime(row.CheckInDate),
        CheckoutDate = DateOnly.FromDateTime(row.CheckoutDate),
        GrandTotalAmount = row.GrandTotalAmount,
        PaidAmount = row.PaidAmount,
        BalanceAmount = row.BalanceAmount,
        BookingStatus = row.BookingStatus,
        PaymentStatus = row.PaymentStatus,
        RowVersion = row.RowVersion
    };

    private static RefundDueRecord Map(RefundDueSqlRow row) => new()
    {
        BookingId = row.BookingId,
        BookingNumber = row.BookingNumber,
        GuestName = row.GuestName,
        MobileNumber = row.MobileNumber,
        BookingStatus = row.BookingStatus,
        PaidAmount = row.PaidAmount,
        ChargeAmount = row.ChargeAmount,
        RefundDueAmount = row.RefundDueAmount,
        PaymentStatus = row.PaymentStatus,
        RowVersion = row.RowVersion
    };

    private static decimal Money(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

    private static void RollbackQuietly(IDbTransaction transaction)
    {
        try { transaction.Rollback(); }
        catch { }
    }

    private const string SummarySql = """
        SELECT
            b.BookingId,
            ISNULL(b.BookingNumber, '') AS BookingNumber,
            b.HotelId,
            ISNULL(h.HotelName, '') AS HotelName,
            LTRIM(RTRIM(COALESCE(NULLIF(CONCAT(pg.FirstName, ' ', pg.LastName), ' '), NULLIF(CONCAT(c.FirstName, ' ', c.LastName), ' '), c.CompanyName, ''))) AS GuestName,
            COALESCE(pg.MobileNumber, c.MobileNumber, c.Phone) AS MobileNumber,
            b.CheckInDate,
            b.CheckoutDate,
            ISNULL(b.BookingStatus, '') AS BookingStatus,
            ISNULL(b.PaymentStatus, 'Unpaid') AS PaymentStatus,
            ISNULL(b.CurrencyCode, 'INR') AS CurrencyCode,
            COALESCE(b.GrandTotalAmount, b.TotalAmount, 0) AS GrandTotalAmount,
            COALESCE(b.PaidAmount, b.AmountPaid, 0) AS PaidAmount,
            ISNULL(b.BalanceAmount, 0) AS BalanceAmount,
            ISNULL(b.RefundDueAmount, 0) AS RefundDueAmount,
            b.RowVersion
        FROM dbo.Bookings b
        LEFT JOIN dbo.Hotels h ON h.HotelId = b.HotelId
        LEFT JOIN dbo.Customers c ON c.CustomerId = b.CustomerId
        LEFT JOIN dbo.Guests pg ON pg.GuestId = b.PrimaryGuestId
        """;

    private const string PaymentHistorySelect = """
        SELECT
            COALESCE(bp.Id, bp.BookingPaymentId) AS PaymentId,
            bp.ReceiptNumber,
            bp.PaymentType,
            bp.PaymentDirection,
            bp.PaymentMethodId,
            pm.PaymentMethodName,
            bp.PaymentMode,
            bp.PaymentAmount,
            bp.CurrencyCode,
            bp.PaymentStatus,
            bp.PaidOnUtc,
            bp.TransactionReference,
            bp.GatewayTransactionId,
            bp.Remarks,
            NULL AS CreatedByName,
            b.BookingId,
            b.BookingNumber,
            LTRIM(RTRIM(COALESCE(NULLIF(CONCAT(pg.FirstName, ' ', pg.LastName), ' '), NULLIF(CONCAT(c.FirstName, ' ', c.LastName), ' '), c.CompanyName, ''))) AS GuestName,
            ISNULL(h.HotelName, '') AS HotelName
        FROM dbo.BookingPayments bp
        INNER JOIN dbo.Bookings b ON b.BookingId = bp.BookingId
        LEFT JOIN dbo.Hotels h ON h.HotelId = bp.HotelId
        LEFT JOIN dbo.PaymentMethods pm ON pm.Id = bp.PaymentMethodId
        LEFT JOIN dbo.Customers c ON c.CustomerId = b.CustomerId
        LEFT JOIN dbo.Guests pg ON pg.GuestId = b.PrimaryGuestId
        """;

    private const string DueBookingsSelect = """
        SELECT
            b.BookingId,
            ISNULL(b.BookingNumber, '') AS BookingNumber,
            LTRIM(RTRIM(COALESCE(NULLIF(CONCAT(pg.FirstName, ' ', pg.LastName), ' '), NULLIF(CONCAT(c.FirstName, ' ', c.LastName), ' '), c.CompanyName, ''))) AS GuestName,
            COALESCE(pg.MobileNumber, c.MobileNumber, c.Phone) AS MobileNumber,
            b.CheckInDate,
            b.CheckoutDate,
            COALESCE(b.GrandTotalAmount, b.TotalAmount, 0) AS GrandTotalAmount,
            COALESCE(b.PaidAmount, b.AmountPaid, 0) AS PaidAmount,
            ISNULL(b.BalanceAmount, 0) AS BalanceAmount,
            ISNULL(b.BookingStatus, '') AS BookingStatus,
            ISNULL(b.PaymentStatus, 'Unpaid') AS PaymentStatus,
            b.RowVersion
        FROM dbo.Bookings b
        LEFT JOIN dbo.Customers c ON c.CustomerId = b.CustomerId
        LEFT JOIN dbo.Guests pg ON pg.GuestId = b.PrimaryGuestId
        """;

    private const string RefundDueSelect = """
        SELECT
            b.BookingId,
            ISNULL(b.BookingNumber, '') AS BookingNumber,
            LTRIM(RTRIM(COALESCE(NULLIF(CONCAT(pg.FirstName, ' ', pg.LastName), ' '), NULLIF(CONCAT(c.FirstName, ' ', c.LastName), ' '), c.CompanyName, ''))) AS GuestName,
            COALESCE(pg.MobileNumber, c.MobileNumber, c.Phone) AS MobileNumber,
            ISNULL(b.BookingStatus, '') AS BookingStatus,
            COALESCE(b.PaidAmount, b.AmountPaid, 0) AS PaidAmount,
            CASE
                WHEN COALESCE(b.PaidAmount, b.AmountPaid, 0) > ISNULL(b.RefundDueAmount, 0)
                    THEN COALESCE(b.PaidAmount, b.AmountPaid, 0) - ISNULL(b.RefundDueAmount, 0)
                ELSE 0
            END AS ChargeAmount,
            ISNULL(b.RefundDueAmount, 0) AS RefundDueAmount,
            ISNULL(b.PaymentStatus, 'RefundDue') AS PaymentStatus,
            b.RowVersion
        FROM dbo.Bookings b
        LEFT JOIN dbo.Customers c ON c.CustomerId = b.CustomerId
        LEFT JOIN dbo.Guests pg ON pg.GuestId = b.PrimaryGuestId
        """;

    private const string HotelPaymentHistoryFrom = """
        FROM dbo.BookingPayments bp
        INNER JOIN dbo.Bookings b ON b.BookingId = bp.BookingId
        LEFT JOIN dbo.PaymentMethods pm ON pm.Id = bp.PaymentMethodId
        LEFT JOIN dbo.Customers c ON c.CustomerId = b.CustomerId
        LEFT JOIN dbo.Guests pg ON pg.GuestId = b.PrimaryGuestId
        """;

    private const string HotelPaymentHistorySelect = """
        SELECT
            COALESCE(bp.Id, bp.BookingPaymentId) AS PaymentId,
            bp.ReceiptNumber,
            b.BookingNumber,
            LTRIM(RTRIM(COALESCE(NULLIF(CONCAT(pg.FirstName, ' ', pg.LastName), ' '), NULLIF(CONCAT(c.FirstName, ' ', c.LastName), ' '), c.CompanyName, ''))) AS GuestName,
            bp.PaymentType,
            bp.PaymentDirection,
            pm.PaymentMethodName,
            bp.PaymentAmount,
            bp.CurrencyCode,
            bp.PaymentStatus,
            bp.PaidOnUtc,
            bp.TransactionReference,
            COALESCE(bp.PaidOnUtc, bp.CreatedOnUtc) AS SortOnUtc,
            NULL AS CreatedByName
        """ + HotelPaymentHistoryFrom;

    private class PaymentSummarySqlRow
    {
        public Guid BookingId { get; set; }
        public string BookingNumber { get; set; } = string.Empty;
        public Guid HotelId { get; set; }
        public string HotelName { get; set; } = string.Empty;
        public string GuestName { get; set; } = string.Empty;
        public string? MobileNumber { get; set; }
        public DateTime CheckInDate { get; set; }
        public DateTime CheckoutDate { get; set; }
        public string BookingStatus { get; set; } = string.Empty;
        public string PaymentStatus { get; set; } = "Unpaid";
        public string CurrencyCode { get; set; } = "INR";
        public decimal GrandTotalAmount { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal BalanceAmount { get; set; }
        public decimal RefundDueAmount { get; set; }
        public byte[] RowVersion { get; set; } = [];
    }

    private sealed class BookingForUpdateSqlRow : PaymentSummarySqlRow
    {
    }

    private sealed class BookingPaymentDueSqlRow : PaymentSummarySqlRow
    {
    }

    private sealed class RefundDueSqlRow
    {
        public Guid BookingId { get; set; }
        public string BookingNumber { get; set; } = string.Empty;
        public string GuestName { get; set; } = string.Empty;
        public string? MobileNumber { get; set; }
        public string BookingStatus { get; set; } = string.Empty;
        public decimal PaidAmount { get; set; }
        public decimal ChargeAmount { get; set; }
        public decimal RefundDueAmount { get; set; }
        public string PaymentStatus { get; set; } = "RefundDue";
        public byte[] RowVersion { get; set; } = [];
    }

    private sealed class SequenceSqlRow
    {
        public Guid Id { get; set; }
        public string Prefix { get; set; } = string.Empty;
        public int NextNumber { get; set; }
        public int NumberLength { get; set; }
    }

    private sealed class InsertPaymentArgs
    {
        public Guid PaymentId { get; set; }
        public Guid BookingId { get; set; }
        public Guid HotelId { get; set; }
        public int PaymentMethodId { get; set; }
        public string PaymentType { get; set; } = string.Empty;
        public string PaymentDirection { get; set; } = string.Empty;
        public decimal PaymentAmount { get; set; }
        public string CurrencyCode { get; set; } = "INR";
        public string PaymentMode { get; set; } = string.Empty;
        public string ReceiptNumber { get; set; } = string.Empty;
        public string? TransactionReference { get; set; }
        public string? GatewayTransactionId { get; set; }
        public DateTime PaidOnUtc { get; set; }
        public string? Remarks { get; set; }
        public Guid ActorId { get; set; }
        public DateTime Now { get; set; }
    }
}
