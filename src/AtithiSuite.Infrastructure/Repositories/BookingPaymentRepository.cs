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
        var schema = await CreateSchemaAsync(connection, cancellationToken);
        var where = new StringBuilder("WHERE b.BookingId = @BookingId");
        if (schema.BookingColumns.Contains("IsDeleted")) where.Append(" AND ISNULL(b.IsDeleted, 0) = 0");

        var row = await connection.QuerySingleOrDefaultAsync<PaymentSummarySqlRow>(new CommandDefinition(
            BuildSummarySelect(schema, includeLock: false) + where + ";",
            new { BookingId = bookingId },
            cancellationToken: cancellationToken));
        return row is null ? null : Map(row);
    }

    public async Task<IReadOnlyList<BookingPaymentHistoryRecord>> GetBookingPaymentsAsync(Guid bookingId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var schema = await CreateSchemaAsync(connection, cancellationToken);
        var rows = await connection.QueryAsync<BookingPaymentHistoryRecord>(new CommandDefinition(
            BuildPaymentHistorySelect(schema, includeBookingFields: true) + " WHERE bp.BookingId = @BookingId ORDER BY COALESCE(bp.PaidOnUtc, bp.CreatedOnUtc) DESC, bp.CreatedOnUtc DESC;",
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
            var schema = await CreateSchemaAsync(connection, cancellationToken, transaction);
            var booking = await GetBookingForUpdateAsync(connection, transaction, command.BookingId, schema, cancellationToken);
            if (booking is null)
            {
                transaction.Rollback();
                return null;
            }

            var duplicatePayment = await FindDuplicatePaymentAsync(
                connection,
                transaction,
                schema,
                booking.BookingId,
                "In",
                command.IdempotencyKey,
                command.TransactionReference,
                command.GatewayTransactionId,
                cancellationToken);
            if (duplicatePayment is not null)
            {
                transaction.Commit();
                return new CollectPaymentResult
                {
                    Replayed = true,
                    PaymentId = duplicatePayment.PaymentId,
                    ReceiptNumber = duplicatePayment.ReceiptNumber ?? string.Empty,
                    BookingNumber = booking.BookingNumber,
                    LanguageCode = command.LanguageCode,
                    PaidAmount = booking.PaidAmount,
                    BalanceAmount = booking.BalanceAmount,
                    RefundDueAmount = booking.RefundDueAmount,
                    PaymentStatus = booking.PaymentStatus,
                    RowVersion = booking.RowVersion
                };
            }

            if (booking.RowVersion.Length > 0 && command.RowVersion.Length > 0 && !booking.RowVersion.SequenceEqual(command.RowVersion))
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
                LanguageCode = command.LanguageCode,
                PaymentMode = command.PaymentMode,
                ReceiptNumber = receiptNumber,
                TransactionReference = command.TransactionReference,
                GatewayTransactionId = command.GatewayTransactionId,
                IdempotencyKey = command.IdempotencyKey,
                PaidOnUtc = command.PaidOnUtc,
                Remarks = command.Remarks,
                ActorId = command.ActorId,
                Now = now
            }, cancellationToken);

            var paidAmount = await SumSuccessfulIncomingAsync(connection, transaction, booking.BookingId, schema, cancellationToken);
            var balanceAmount = Money(Math.Max(0m, booking.GrandTotalAmount - paidAmount));
            var paymentStatus = BookingPaymentService.DeriveBookingPaymentStatus(paidAmount, booking.GrandTotalAmount, booking.RefundDueAmount);

            var rowVersion = await UpdateBookingFinancialsAsync(connection, transaction, booking.BookingId, command.ActorId, paidAmount, balanceAmount, booking.RefundDueAmount, paymentStatus, now, schema, cancellationToken);
            await RecalculateOpenFolioAsync(connection, transaction, booking.BookingId, command.ActorId, cancellationToken);
            if (!booking.PaymentStatus.Equals(paymentStatus, StringComparison.OrdinalIgnoreCase))
            {
                await InsertStatusHistoryAsync(connection, transaction, booking.BookingId, booking.PaymentStatus, paymentStatus, command.ActorId, "PaymentCollected", command.Remarks, now, schema, cancellationToken);
            }

            transaction.Commit();
            return new CollectPaymentResult
            {
                PaymentId = paymentId,
                ReceiptNumber = receiptNumber,
                BookingNumber = booking.BookingNumber,
                LanguageCode = command.LanguageCode,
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
        var schema = await CreateSchemaAsync(connection, cancellationToken);
        var idFilter = PaymentIdWhereExpression(schema);
        return await connection.QuerySingleOrDefaultAsync<PaymentReceiptRecord>(new CommandDefinition(
            BuildPaymentHistorySelect(schema, includeBookingFields: true) + $" WHERE {idFilter};",
            new { PaymentId = paymentId },
            cancellationToken: cancellationToken));
    }

    public async Task<BookingPaymentDueResult> GetBookingsDueAsync(BookingPaymentDueCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var schema = await CreateSchemaAsync(connection, cancellationToken);
        var balanceExpression = BalanceExpression(schema);
        var where = new StringBuilder($"""
            WHERE b.HotelId = @HotelId
              AND {balanceExpression} > 0
              AND (
                    b.BookingStatus IN ('Confirmed','PendingPayment','Hold','CheckedIn')
                    OR (b.BookingStatus IN ('Cancelled','NoShow') AND {balanceExpression} > 0)
                  )
            """);
        if (schema.BookingColumns.Contains("IsDeleted")) where.Append(" AND ISNULL(b.IsDeleted, 0) = 0");
        var parameters = PagingParameters(command);
        AddBookingFilters(where, parameters, command, schema);

        var itemsSql = BuildDueBookingsSelect(schema) + where + " ORDER BY b.CheckInDate, b.BookingNumber;";
        var countSql = "SELECT COUNT(1) " + BuildBookingFrom(schema) + where + ";";

        var items = (await connection.QueryAsync<BookingPaymentDueSqlRow>(new CommandDefinition(itemsSql, parameters, cancellationToken: cancellationToken))).Skip(PageOffset(command)).Take(PageSize(command)).Select(Map).ToList();
        var total = await connection.ExecuteScalarAsync<int>(new CommandDefinition(countSql, parameters, cancellationToken: cancellationToken));
        return new BookingPaymentDueResult { Items = items, TotalCount = total };
    }

    public async Task<RefundDueResult> GetRefundsDueAsync(RefundDueCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var schema = await CreateSchemaAsync(connection, cancellationToken);
        if (!schema.BookingColumns.Contains("RefundDueAmount"))
        {
            return new RefundDueResult { Items = Array.Empty<RefundDueRecord>(), TotalCount = 0 };
        }

        var where = new StringBuilder("""
            WHERE b.HotelId = @HotelId
              AND ISNULL(b.RefundDueAmount, 0) > 0
            """);
        var parameters = PagingParameters(command);
        if (schema.BookingColumns.Contains("IsDeleted"))
        {
            where.Append(" AND ISNULL(b.IsDeleted, 0) = 0");
        }

        if (!string.IsNullOrWhiteSpace(command.BookingStatus)) { where.Append(" AND b.BookingStatus = @BookingStatus"); parameters.Add("BookingStatus", command.BookingStatus); }
        if (!string.IsNullOrWhiteSpace(command.Search))
        {
            where.Append(" AND (");
            where.Append(string.Join(" OR ", SearchExpressions(schema)));
            where.Append(')');
            parameters.Add("SearchLike", $"%{command.Search}%");
        }

        var itemsSql = BuildRefundDueSelect(schema) + where + $" ORDER BY {BookingModifiedExpression(schema)} DESC, b.BookingNumber;";
        var countSql = "SELECT COUNT(1) " + BuildBookingFrom(schema) + where + ";";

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
            var schema = await CreateSchemaAsync(connection, cancellationToken, transaction);
            var booking = await GetBookingForUpdateAsync(connection, transaction, command.BookingId, schema, cancellationToken);
            if (booking is null)
            {
                transaction.Rollback();
                return null;
            }

            var duplicateRefund = await FindDuplicatePaymentAsync(
                connection,
                transaction,
                schema,
                booking.BookingId,
                "Out",
                command.IdempotencyKey,
                command.TransactionReference,
                command.GatewayTransactionId,
                cancellationToken);
            if (duplicateRefund is not null)
            {
                transaction.Commit();
                return new ProcessRefundResult
                {
                    Replayed = true,
                    PaymentId = duplicateRefund.PaymentId,
                    RefundReceiptNumber = duplicateRefund.ReceiptNumber ?? string.Empty,
                    BookingNumber = booking.BookingNumber,
                    RefundDueAmount = booking.RefundDueAmount,
                    PaymentStatus = booking.PaymentStatus,
                    RowVersion = booking.RowVersion
                };
            }

            if (booking.RowVersion.Length > 0 && command.RowVersion.Length > 0 && !booking.RowVersion.SequenceEqual(command.RowVersion))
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
                IdempotencyKey = command.IdempotencyKey,
                PaidOnUtc = now,
                Remarks = command.Remarks,
                ActorId = command.ActorId,
                Now = now
            }, cancellationToken);

            var refundDue = Money(Math.Max(0m, booking.RefundDueAmount - command.RefundAmount));
            var paidAmount = await SumSuccessfulIncomingAsync(connection, transaction, booking.BookingId, schema, cancellationToken);
            var balanceAmount = Money(Math.Max(0m, booking.GrandTotalAmount - paidAmount));
            var paymentStatus = refundDue <= 0 ? "Refunded" : "RefundDue";
            var rowVersion = await UpdateBookingFinancialsAsync(connection, transaction, booking.BookingId, command.ActorId, paidAmount, balanceAmount, refundDue, paymentStatus, now, schema, cancellationToken);
            await RecalculateOpenFolioAsync(connection, transaction, booking.BookingId, command.ActorId, cancellationToken);

            if (!booking.PaymentStatus.Equals(paymentStatus, StringComparison.OrdinalIgnoreCase))
            {
                await InsertStatusHistoryAsync(connection, transaction, booking.BookingId, booking.PaymentStatus, paymentStatus, command.ActorId, "RefundProcessed", command.Remarks, now, schema, cancellationToken);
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
        var schema = await CreateSchemaAsync(connection, cancellationToken);
        if (!schema.PaymentColumns.Contains("PaymentType") || !schema.PaymentColumns.Contains("PaymentDirection"))
        {
            return Array.Empty<BookingRefundHistoryRecord>();
        }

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
        var schema = await CreateSchemaAsync(connection, cancellationToken);
        var where = new StringBuilder(schema.PaymentColumns.Contains("HotelId") ? " WHERE bp.HotelId = @HotelId" : " WHERE b.HotelId = @HotelId");
        var parameters = PagingParameters(command);
        if (command.DateFrom.HasValue) { where.Append(" AND CONVERT(date, COALESCE(bp.PaidOnUtc, bp.CreatedOnUtc)) >= @DateFrom"); parameters.Add("DateFrom", command.DateFrom.Value); }
        if (command.DateTo.HasValue) { where.Append(" AND CONVERT(date, COALESCE(bp.PaidOnUtc, bp.CreatedOnUtc)) <= @DateTo"); parameters.Add("DateTo", command.DateTo.Value); }
        if (!string.IsNullOrWhiteSpace(command.PaymentType) && schema.PaymentColumns.Contains("PaymentType")) { where.Append(" AND bp.PaymentType = @PaymentType"); parameters.Add("PaymentType", command.PaymentType); }
        if (command.PaymentMethodId.HasValue) { where.Append(" AND bp.PaymentMethodId = @PaymentMethodId"); parameters.Add("PaymentMethodId", command.PaymentMethodId); }
        if (!string.IsNullOrWhiteSpace(command.PaymentStatus)) { where.Append(" AND bp.PaymentStatus = @PaymentStatus"); parameters.Add("PaymentStatus", command.PaymentStatus); }
        if (!string.IsNullOrWhiteSpace(command.PaymentDirection) && schema.PaymentColumns.Contains("PaymentDirection")) { where.Append(" AND bp.PaymentDirection = @PaymentDirection"); parameters.Add("PaymentDirection", command.PaymentDirection); }
        if (!string.IsNullOrWhiteSpace(command.BookingNumber)) { where.Append(" AND b.BookingNumber LIKE @BookingNumber"); parameters.Add("BookingNumber", $"%{command.BookingNumber}%"); }
        if (!string.IsNullOrWhiteSpace(command.GuestName)) { where.Append(" AND ").Append(GuestNameExpression(schema)).Append(" LIKE @GuestName"); parameters.Add("GuestName", $"%{command.GuestName}%"); }
        if (!string.IsNullOrWhiteSpace(command.MobileNumber)) { where.Append(" AND ").Append(MobileExpression(schema)).Append(" LIKE @MobileNumber"); parameters.Add("MobileNumber", $"%{command.MobileNumber}%"); }
        if (!string.IsNullOrWhiteSpace(command.ReceiptNumber) && schema.PaymentColumns.Contains("ReceiptNumber")) { where.Append(" AND bp.ReceiptNumber LIKE @ReceiptNumber"); parameters.Add("ReceiptNumber", $"%{command.ReceiptNumber}%"); }
        if (!string.IsNullOrWhiteSpace(command.TransactionReference)) { where.Append(" AND bp.TransactionReference LIKE @TransactionReference"); parameters.Add("TransactionReference", $"%{command.TransactionReference}%"); }

        var itemsSql = $"""
            {BuildPaymentHistorySelect(schema, includeBookingFields: false)}
            {where}
            ORDER BY COALESCE(bp.PaidOnUtc, bp.CreatedOnUtc) DESC, {PaymentIdExpression(schema)} DESC;
            """;
        var countSql = $"""
            SELECT COUNT(1)
            {BuildPaymentHistoryFrom(schema)}
            {where};
            """;

        var items = (await connection.QueryAsync<HotelPaymentHistoryRecord>(new CommandDefinition(itemsSql, parameters, cancellationToken: cancellationToken))).Skip(PageOffset(command)).Take(PageSize(command)).ToList();
        var total = await connection.ExecuteScalarAsync<int>(new CommandDefinition(countSql, parameters, cancellationToken: cancellationToken));
        return new HotelPaymentHistoryResult { Items = items, TotalCount = total };
    }

    private static async Task<BookingForUpdateSqlRow?> GetBookingForUpdateAsync(IDbConnection connection, IDbTransaction transaction, Guid bookingId, PaymentSchema schema, CancellationToken cancellationToken) =>
        await connection.QuerySingleOrDefaultAsync<BookingForUpdateSqlRow>(new CommandDefinition(
            BuildSummarySelect(schema, includeLock: true) +
            "WHERE b.BookingId = @BookingId" +
            (schema.BookingColumns.Contains("IsDeleted") ? " AND ISNULL(b.IsDeleted, 0) = 0" : string.Empty) +
            ";",
            new { BookingId = bookingId },
            transaction,
            cancellationToken: cancellationToken));

    private static async Task<string> GenerateReceiptNumberAsync(IDbConnection connection, IDbTransaction transaction, Guid hotelId, string sequenceType, CancellationToken cancellationToken)
    {
        if (!await TableExistsAsync(connection, "HotelNumberSequences", cancellationToken, transaction))
        {
            var prefix = sequenceType.Equals("Refund", StringComparison.OrdinalIgnoreCase) ? "RF" : "RCT";
            return $"{prefix}-{DateTime.UtcNow:yyyy}-{DateTime.UtcNow:MMddHHmmssfff}";
        }

        var row = await connection.QuerySingleOrDefaultAsync<SequenceSqlRow>(new CommandDefinition(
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
            var prefix = sequenceType.Equals("Refund", StringComparison.OrdinalIgnoreCase) ? "RF" : "RCT";
            return $"{prefix}-{DateTime.UtcNow:yyyy}-{DateTime.UtcNow:MMddHHmmssfff}";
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

    private static async Task RecalculateOpenFolioAsync(IDbConnection connection, IDbTransaction transaction, Guid bookingId, Guid actorId, CancellationToken cancellationToken)
    {
        if (!await TableExistsAsync(connection, "GuestFolios", cancellationToken, transaction) ||
            !await TableExistsAsync(connection, "FolioCharges", cancellationToken, transaction))
        {
            return;
        }

        await connection.ExecuteAsync(new CommandDefinition(
            """
            DECLARE @FolioId UNIQUEIDENTIFIER = (
                SELECT TOP 1 FolioId
                FROM dbo.GuestFolios WITH (UPDLOCK, HOLDLOCK)
                WHERE BookingId = @BookingId AND FolioType = 'Main' AND FolioStatus = 'Open'
            );

            IF @FolioId IS NOT NULL
            BEGIN
                DECLARE @RoomCharge DECIMAL(18,2) = ISNULL((SELECT SUM(ISNULL(TotalAmount, 0)) FROM dbo.BookingDailyRates WHERE BookingId = @BookingId), 0);
                DECLARE @RoomTax DECIMAL(18,2) = ISNULL((SELECT SUM(ISNULL(TaxAmount, 0)) FROM dbo.BookingDailyRates WHERE BookingId = @BookingId), 0);
                DECLARE @RoomDiscount DECIMAL(18,2) = ISNULL((SELECT SUM(ISNULL(DiscountAmount, 0)) FROM dbo.BookingDailyRates WHERE BookingId = @BookingId), 0);
                DECLARE @ExtraCharge DECIMAL(18,2) = ISNULL((SELECT SUM(NetAmount) FROM dbo.FolioCharges WHERE FolioId = @FolioId AND ChargeStatus = 'Posted'), 0);
                DECLARE @ExtraTax DECIMAL(18,2) = ISNULL((SELECT SUM(TaxAmount) FROM dbo.FolioCharges WHERE FolioId = @FolioId AND ChargeStatus = 'Posted'), 0);
                DECLARE @ExtraDiscount DECIMAL(18,2) = ISNULL((SELECT SUM(DiscountAmount) FROM dbo.FolioCharges WHERE FolioId = @FolioId AND ChargeStatus = 'Posted'), 0);
                DECLARE @Payments DECIMAL(18,2) = ISNULL((
                    SELECT SUM(CASE WHEN ISNULL(PaymentDirection, 'In') = 'Out' THEN -COALESCE(PaymentAmount, Amount, 0) ELSE COALESCE(PaymentAmount, Amount, 0) END)
                    FROM dbo.BookingPayments
                    WHERE BookingId = @BookingId AND PaymentStatus = 'Success'
                ), 0);
                DECLARE @TotalCharge DECIMAL(18,2) = @RoomCharge + @ExtraCharge;
                DECLARE @Balance DECIMAL(18,2) = CASE WHEN @TotalCharge - @Payments < 0 THEN 0 ELSE @TotalCharge - @Payments END;

                UPDATE dbo.GuestFolios
                SET TotalRoomChargeAmount = @RoomCharge,
                    TotalExtraChargeAmount = @ExtraCharge,
                    TotalTaxAmount = @RoomTax + @ExtraTax,
                    TotalDiscountAmount = @RoomDiscount + @ExtraDiscount,
                    TotalChargeAmount = @TotalCharge,
                    TotalPaymentAmount = @Payments,
                    BalanceAmount = @Balance,
                    ModifiedBy = @ActorId,
                    ModifiedOnUtc = SYSUTCDATETIME()
                WHERE FolioId = @FolioId;
            END
            """,
            new { BookingId = bookingId, ActorId = actorId },
            transaction,
            cancellationToken: cancellationToken));
    }

    private static async Task<bool> BookingColumnExistsAsync(IDbConnection connection, string columnName, CancellationToken cancellationToken)
    {
        var exists = await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            "SELECT CASE WHEN COL_LENGTH('dbo.Bookings', @ColumnName) IS NULL THEN 0 ELSE 1 END;",
            new { ColumnName = columnName },
            cancellationToken: cancellationToken));
        return exists == 1;
    }

    private static async Task<bool> TableExistsAsync(IDbConnection connection, string tableName, CancellationToken cancellationToken, IDbTransaction? transaction = null)
    {
        var exists = await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            "SELECT CASE WHEN OBJECT_ID(@FullName, 'U') IS NULL THEN 0 ELSE 1 END;",
            new { FullName = $"dbo.{tableName}" },
            transaction,
            cancellationToken: cancellationToken));
        return exists == 1;
    }

    private static async Task<HashSet<string>> TableColumnsAsync(IDbConnection connection, string tableName, CancellationToken cancellationToken, IDbTransaction? transaction = null)
    {
        var rows = await connection.QueryAsync<string>(new CommandDefinition(
            """
            SELECT COLUMN_NAME
            FROM INFORMATION_SCHEMA.COLUMNS
            WHERE TABLE_SCHEMA = 'dbo'
              AND TABLE_NAME = @TableName;
            """,
            new { TableName = tableName },
            transaction,
            cancellationToken: cancellationToken));
        return new HashSet<string>(rows, StringComparer.OrdinalIgnoreCase);
    }

    private static async Task<PaymentSchema> CreateSchemaAsync(IDbConnection connection, CancellationToken cancellationToken, IDbTransaction? transaction = null) => new(
        await TableColumnsAsync(connection, "Bookings", cancellationToken, transaction),
        await TableColumnsAsync(connection, "BookingPayments", cancellationToken, transaction),
        await TableColumnsAsync(connection, "Customers", cancellationToken, transaction),
        await TableColumnsAsync(connection, "Guests", cancellationToken, transaction),
        await TableColumnsAsync(connection, "Hotels", cancellationToken, transaction),
        await TableColumnsAsync(connection, "PaymentMethods", cancellationToken, transaction),
        await TableColumnsAsync(connection, "BookingStatusHistories", cancellationToken, transaction),
        await TableColumnsAsync(connection, "GuestFolios", cancellationToken, transaction),
        await TableColumnsAsync(connection, "FolioCharges", cancellationToken, transaction),
        await TableColumnsAsync(connection, "BookingDailyRates", cancellationToken, transaction));

    private static async Task InsertPaymentAsync(IDbConnection connection, IDbTransaction transaction, InsertPaymentArgs args, CancellationToken cancellationToken)
    {
        var columns = await TableColumnsAsync(connection, "BookingPayments", cancellationToken, transaction);
        var insertColumns = new List<string>();
        var values = new List<string>();

        AddInsert(columns, insertColumns, values, "Id", "@PaymentId");
        AddInsert(columns, insertColumns, values, "BookingPaymentId", "@PaymentId");
        AddInsert(columns, insertColumns, values, "BookingId", "@BookingId");
        AddInsert(columns, insertColumns, values, "HotelId", "@HotelId");
        AddInsert(columns, insertColumns, values, "PaymentMethodId", "@PaymentMethodId");
        AddInsert(columns, insertColumns, values, "PaymentType", "@PaymentType");
        AddInsert(columns, insertColumns, values, "PaymentDirection", "@PaymentDirection");
        AddInsert(columns, insertColumns, values, "PaymentAmount", "@PaymentAmount");
        AddInsert(columns, insertColumns, values, "Amount", "@PaymentAmount");
        AddInsert(columns, insertColumns, values, "CurrencyCode", "@CurrencyCode");
        AddInsert(columns, insertColumns, values, "LanguageCode", "@LanguageCode");
        AddInsert(columns, insertColumns, values, "PaymentStatus", "'Success'");
        AddInsert(columns, insertColumns, values, "PaymentMode", "@PaymentMode");
        AddInsert(columns, insertColumns, values, "ReceiptNumber", "@ReceiptNumber");
        AddInsert(columns, insertColumns, values, "TransactionReference", "@TransactionReference");
        AddInsert(columns, insertColumns, values, "GatewayTransactionId", "@GatewayTransactionId");
        AddInsert(columns, insertColumns, values, "IdempotencyKey", "@IdempotencyKey");
        AddInsert(columns, insertColumns, values, "PaidOnUtc", "@PaidOnUtc");
        AddInsert(columns, insertColumns, values, "Remarks", "@Remarks");
        AddInsert(columns, insertColumns, values, "CreatedBy", "@ActorId");
        AddInsert(columns, insertColumns, values, "CreatedOnUtc", "@Now");

        var sql = $"INSERT INTO dbo.BookingPayments ({string.Join(", ", insertColumns)}) VALUES ({string.Join(", ", values)});";
        await connection.ExecuteAsync(new CommandDefinition(sql, args, transaction, cancellationToken: cancellationToken));
    }

    private static async Task<DuplicatePaymentSqlRow?> FindDuplicatePaymentAsync(
        IDbConnection connection,
        IDbTransaction transaction,
        PaymentSchema schema,
        Guid bookingId,
        string paymentDirection,
        string? idempotencyKey,
        string? transactionReference,
        string? gatewayTransactionId,
        CancellationToken cancellationToken)
    {
        var predicates = new List<string>();
        var parameters = new DynamicParameters();
        parameters.Add("BookingId", bookingId);
        parameters.Add("PaymentDirection", paymentDirection);

        if (schema.PaymentColumns.Contains("IdempotencyKey") && !string.IsNullOrWhiteSpace(idempotencyKey))
        {
            predicates.Add("bp.IdempotencyKey = @IdempotencyKey");
            parameters.Add("IdempotencyKey", idempotencyKey);
        }

        if (schema.PaymentColumns.Contains("GatewayTransactionId") && !string.IsNullOrWhiteSpace(gatewayTransactionId))
        {
            predicates.Add("bp.GatewayTransactionId = @GatewayTransactionId");
            parameters.Add("GatewayTransactionId", gatewayTransactionId);
        }

        if (schema.PaymentColumns.Contains("TransactionReference") && !string.IsNullOrWhiteSpace(transactionReference))
        {
            predicates.Add("bp.TransactionReference = @TransactionReference");
            parameters.Add("TransactionReference", transactionReference);
        }

        if (predicates.Count == 0)
        {
            return null;
        }

        var directionFilter = schema.PaymentColumns.Contains("PaymentDirection")
            ? "AND bp.PaymentDirection = @PaymentDirection"
            : string.Empty;
        var statusFilter = schema.PaymentColumns.Contains("PaymentStatus")
            ? "AND ISNULL(bp.PaymentStatus, '') NOT IN ('Failed','Cancelled')"
            : string.Empty;
        var receiptNumber = PaymentColumn(schema, "ReceiptNumber", "NULL");

        return await connection.QuerySingleOrDefaultAsync<DuplicatePaymentSqlRow>(new CommandDefinition(
            $"""
            SELECT TOP (1)
                {PaymentIdExpression(schema)} AS PaymentId,
                {receiptNumber} AS ReceiptNumber
            FROM dbo.BookingPayments bp WITH (UPDLOCK, HOLDLOCK)
            WHERE bp.BookingId = @BookingId
              {directionFilter}
              {statusFilter}
              AND ({string.Join(" OR ", predicates)})
            ORDER BY COALESCE(bp.PaidOnUtc, bp.CreatedOnUtc) DESC
            """,
            parameters,
            transaction,
            cancellationToken: cancellationToken));
    }

    private static void AddInsert(HashSet<string> availableColumns, List<string> insertColumns, List<string> values, string column, string value)
    {
        if (!availableColumns.Contains(column)) return;
        insertColumns.Add(column);
        values.Add(value);
    }

    private static async Task<decimal> SumSuccessfulIncomingAsync(IDbConnection connection, IDbTransaction transaction, Guid bookingId, PaymentSchema schema, CancellationToken cancellationToken)
    {
        var amountColumn = schema.PaymentColumns.Contains("PaymentAmount") ? "PaymentAmount" : "Amount";
        var directionFilter = schema.PaymentColumns.Contains("PaymentDirection") ? " AND (PaymentDirection = 'In' OR PaymentDirection IS NULL)" : string.Empty;
        return await connection.ExecuteScalarAsync<decimal>(new CommandDefinition(
            $"""
            SELECT COALESCE(SUM(CASE WHEN {amountColumn} > 0 THEN {amountColumn} ELSE 0 END), 0)
            FROM dbo.BookingPayments
            WHERE BookingId = @BookingId
              {directionFilter}
              AND ISNULL(PaymentStatus, '') NOT IN ('Failed','Cancelled','Refunded');
            """,
            new { BookingId = bookingId },
            transaction,
            cancellationToken: cancellationToken));
    }

    private static async Task<byte[]> UpdateBookingFinancialsAsync(
        IDbConnection connection,
        IDbTransaction transaction,
        Guid bookingId,
        Guid actorId,
        decimal paidAmount,
        decimal balanceAmount,
        decimal refundDueAmount,
        string paymentStatus,
        DateTime now,
        PaymentSchema schema,
        CancellationToken cancellationToken)
    {
        var set = new List<string>();
        if (schema.BookingColumns.Contains("PaidAmount")) set.Add("PaidAmount = @PaidAmount");
        if (schema.BookingColumns.Contains("AmountPaid")) set.Add("AmountPaid = @PaidAmount");
        if (schema.BookingColumns.Contains("BalanceAmount")) set.Add("BalanceAmount = @BalanceAmount");
        if (schema.BookingColumns.Contains("RefundDueAmount")) set.Add("RefundDueAmount = @RefundDueAmount");
        if (schema.BookingColumns.Contains("PaymentStatus")) set.Add("PaymentStatus = @PaymentStatus");
        if (schema.BookingColumns.Contains("ModifiedBy")) set.Add("ModifiedBy = @ActorId");
        if (schema.BookingColumns.Contains("ModifiedOnUtc")) set.Add("ModifiedOnUtc = @Now");

        if (set.Count == 0) return [];

        var output = schema.BookingColumns.Contains("RowVersion") ? " OUTPUT INSERTED.RowVersion" : string.Empty;
        var sql = $"UPDATE dbo.Bookings SET {string.Join(", ", set)}{output} WHERE BookingId = @BookingId;";
        var parameters = new { BookingId = bookingId, ActorId = actorId, PaidAmount = paidAmount, BalanceAmount = balanceAmount, RefundDueAmount = refundDueAmount, PaymentStatus = paymentStatus, Now = now };

        if (schema.BookingColumns.Contains("RowVersion"))
        {
            return await connection.ExecuteScalarAsync<byte[]>(new CommandDefinition(sql, parameters, transaction, cancellationToken: cancellationToken)) ?? [];
        }

        await connection.ExecuteAsync(new CommandDefinition(sql, parameters, transaction, cancellationToken: cancellationToken));
        return [];
    }

    private static async Task InsertStatusHistoryAsync(IDbConnection connection, IDbTransaction transaction, Guid bookingId, string oldStatus, string newStatus, Guid actorId, string reason, string? remarks, DateTime now, PaymentSchema schema, CancellationToken cancellationToken)
    {
        if (schema.StatusHistoryColumns.Count == 0) return;
        var columns = new List<string>();
        var values = new List<string>();

        AddInsert(schema.StatusHistoryColumns, columns, values, "Id", "NEWID()");
        AddInsert(schema.StatusHistoryColumns, columns, values, "BookingStatusHistoryId", "NEWID()");
        AddInsert(schema.StatusHistoryColumns, columns, values, "BookingId", "@BookingId");
        AddInsert(schema.StatusHistoryColumns, columns, values, "FromStatus", "@FromStatus");
        AddInsert(schema.StatusHistoryColumns, columns, values, "ToStatus", "@ToStatus");
        AddInsert(schema.StatusHistoryColumns, columns, values, "Reason", "@Reason");
        AddInsert(schema.StatusHistoryColumns, columns, values, "Remarks", "@Remarks");
        AddInsert(schema.StatusHistoryColumns, columns, values, "ChangedBy", "@ActorId");
        AddInsert(schema.StatusHistoryColumns, columns, values, "ChangedOnUtc", "@Now");
        AddInsert(schema.StatusHistoryColumns, columns, values, "SourceAction", "'PaymentCollection'");

        if (!columns.Contains("BookingId", StringComparer.OrdinalIgnoreCase) ||
            !columns.Contains("ToStatus", StringComparer.OrdinalIgnoreCase))
        {
            return;
        }

        var sql = $"INSERT INTO dbo.BookingStatusHistories ({string.Join(", ", columns)}) VALUES ({string.Join(", ", values)});";
        await connection.ExecuteAsync(new CommandDefinition(
            sql,
            new { BookingId = bookingId, FromStatus = oldStatus, ToStatus = newStatus, Reason = reason, Remarks = remarks, ActorId = actorId, Now = now },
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

    private static void AddBookingFilters(StringBuilder where, DynamicParameters parameters, BookingPaymentDueCommand command, PaymentSchema schema)
    {
        if (!string.IsNullOrWhiteSpace(command.BookingStatus)) { where.Append(" AND b.BookingStatus = @BookingStatus"); parameters.Add("BookingStatus", command.BookingStatus); }
        if (!string.IsNullOrWhiteSpace(command.PaymentStatus)) { where.Append(" AND ").Append(PaymentStatusExpression(schema)).Append(" = @PaymentStatus"); parameters.Add("PaymentStatus", command.PaymentStatus); }
        if (command.CheckInFrom.HasValue) { where.Append(" AND b.CheckInDate >= @CheckInFrom"); parameters.Add("CheckInFrom", command.CheckInFrom.Value); }
        if (command.CheckInTo.HasValue) { where.Append(" AND b.CheckInDate <= @CheckInTo"); parameters.Add("CheckInTo", command.CheckInTo.Value); }
        if (!string.IsNullOrWhiteSpace(command.Search))
        {
            where.Append(" AND (");
            where.Append(string.Join(" OR ", SearchExpressions(schema)));
            where.Append(')');
            parameters.Add("SearchLike", $"%{command.Search}%");
        }
    }

    private static string BuildPaymentHistorySelect(PaymentSchema schema, bool includeBookingFields)
    {
        var bookingFields = includeBookingFields
            ? $"""
                b.BookingId,
                ISNULL(b.BookingNumber, '') AS BookingNumber,
                {GuestNameExpression(schema)} AS GuestName,
                {HotelNameExpression(schema)} AS HotelName,
            """
            : $"""
                ISNULL(b.BookingNumber, '') AS BookingNumber,
                {GuestNameExpression(schema)} AS GuestName,
            """;

        return $"""
            SELECT
                {PaymentIdExpression(schema)} AS PaymentId,
                {PaymentColumn(schema, "ReceiptNumber", "NULL")} AS ReceiptNumber,
                {bookingFields}
                {PaymentColumn(schema, "PaymentType", "'BookingPayment'")} AS PaymentType,
                {PaymentColumn(schema, "PaymentDirection", "CASE WHEN " + PaymentAmountExpression(schema) + " < 0 THEN 'Out' ELSE 'In' END")} AS PaymentDirection,
                bp.PaymentMethodId,
                {PaymentMethodNameExpression(schema)} AS PaymentMethodName,
                {PaymentColumn(schema, "PaymentMode", PaymentMethodNameExpression(schema))} AS PaymentMode,
                {PaymentAmountExpression(schema)} AS PaymentAmount,
                {PaymentColumn(schema, "CurrencyCode", CurrencyExpression(schema))} AS CurrencyCode,
                {PaymentColumn(schema, "LanguageCode", "'en-IN'")} AS LanguageCode,
                ISNULL(bp.PaymentStatus, '') AS PaymentStatus,
                bp.PaidOnUtc,
                bp.TransactionReference,
                {PaymentColumn(schema, "GatewayTransactionId", "NULL")} AS GatewayTransactionId,
                {PaymentColumn(schema, "Remarks", "NULL")} AS Remarks,
                COALESCE(bp.PaidOnUtc, bp.CreatedOnUtc) AS SortOnUtc,
                NULL AS CreatedByName
            {BuildPaymentHistoryFrom(schema)}
            """;
    }

    private static string BuildPaymentHistoryFrom(PaymentSchema schema)
    {
        var builder = new StringBuilder("FROM dbo.BookingPayments bp INNER JOIN dbo.Bookings b ON b.BookingId = bp.BookingId ");
        var methodJoinColumn = schema.PaymentMethodColumns.Contains("Id") ? "Id" : "PaymentMethodId";
        if (schema.PaymentMethodColumns.Count > 0) builder.Append($"LEFT JOIN dbo.PaymentMethods pm ON pm.{methodJoinColumn} = bp.PaymentMethodId ");
        if (schema.CustomerColumns.Count > 0) builder.Append("LEFT JOIN dbo.Customers c ON c.CustomerId = b.CustomerId ");
        if (schema.BookingColumns.Contains("PrimaryGuestId") && schema.GuestColumns.Count > 0) builder.Append("LEFT JOIN dbo.Guests pg ON pg.GuestId = b.PrimaryGuestId ");
        if (schema.HotelColumns.Count > 0)
        {
            var hotelIdExpression = schema.PaymentColumns.Contains("HotelId") ? "bp.HotelId" : "b.HotelId";
            builder.Append($"LEFT JOIN dbo.Hotels h ON h.HotelId = {hotelIdExpression} ");
        }
        return builder.ToString();
    }

    private static string PaymentIdExpression(PaymentSchema schema)
    {
        if (schema.PaymentColumns.Contains("Id") && schema.PaymentColumns.Contains("BookingPaymentId")) return "COALESCE(bp.Id, bp.BookingPaymentId)";
        if (schema.PaymentColumns.Contains("Id")) return "bp.Id";
        return "bp.BookingPaymentId";
    }

    private static string PaymentIdWhereExpression(PaymentSchema schema)
    {
        if (schema.PaymentColumns.Contains("Id") && schema.PaymentColumns.Contains("BookingPaymentId")) return "(bp.Id = @PaymentId OR bp.BookingPaymentId = @PaymentId)";
        if (schema.PaymentColumns.Contains("Id")) return "bp.Id = @PaymentId";
        return "bp.BookingPaymentId = @PaymentId";
    }

    private static string PaymentAmountExpression(PaymentSchema schema) =>
        schema.PaymentColumns.Contains("PaymentAmount") ? "bp.PaymentAmount" : "bp.Amount";

    private static string PaymentColumn(PaymentSchema schema, string column, string fallback) =>
        schema.PaymentColumns.Contains(column) ? $"bp.{column}" : fallback;

    private static string PaymentMethodNameExpression(PaymentSchema schema)
    {
        if (schema.PaymentMethodColumns.Contains("PaymentMethodName")) return "pm.PaymentMethodName";
        if (schema.PaymentMethodColumns.Contains("Name")) return "pm.Name";
        return "NULL";
    }

    private static string BuildSummarySelect(PaymentSchema schema, bool includeLock)
    {
        var lockHint = includeLock ? " WITH (UPDLOCK, HOLDLOCK)" : string.Empty;
        return $"""
            SELECT
                b.BookingId,
                ISNULL(b.BookingNumber, '') AS BookingNumber,
                b.HotelId,
                {HotelNameExpression(schema)} AS HotelName,
                {GuestNameExpression(schema)} AS GuestName,
                {MobileExpression(schema)} AS MobileNumber,
                b.CheckInDate,
                {CheckoutExpression(schema)} AS CheckoutDate,
                ISNULL(b.BookingStatus, '') AS BookingStatus,
                {PaymentStatusExpression(schema)} AS PaymentStatus,
                {CurrencyExpression(schema)} AS CurrencyCode,
                {GrandTotalExpression(schema)} AS GrandTotalAmount,
                {PaidExpression(schema)} AS PaidAmount,
                {BalanceExpression(schema)} AS BalanceAmount,
                {RefundDueExpression(schema)} AS RefundDueAmount,
                {RowVersionExpression(schema)} AS RowVersion
            {BuildBookingFrom(schema, lockHint)}
            """;
    }

    private static string BuildDueBookingsSelect(PaymentSchema schema) => $"""
        SELECT
            b.BookingId,
            ISNULL(b.BookingNumber, '') AS BookingNumber,
            {GuestNameExpression(schema)} AS GuestName,
            {EmailExpression(schema)} AS EmailAddress,
            {MobileExpression(schema)} AS MobileNumber,
            b.CheckInDate,
            {CheckoutExpression(schema)} AS CheckoutDate,
            {GrandTotalExpression(schema)} AS GrandTotalAmount,
            {PaidExpression(schema)} AS PaidAmount,
            {BalanceExpression(schema)} AS BalanceAmount,
            ISNULL(b.BookingStatus, '') AS BookingStatus,
            {PaymentStatusExpression(schema)} AS PaymentStatus,
            {RowVersionExpression(schema)} AS RowVersion
        {BuildBookingFrom(schema)}
        """;

    private static string BuildRefundDueSelect(PaymentSchema schema) => $"""
        SELECT
            b.BookingId,
            ISNULL(b.BookingNumber, '') AS BookingNumber,
            {GuestNameExpression(schema)} AS GuestName,
            {MobileExpression(schema)} AS MobileNumber,
            ISNULL(b.BookingStatus, '') AS BookingStatus,
            {PaidExpression(schema)} AS PaidAmount,
            CASE
                WHEN {PaidExpression(schema)} > ISNULL(b.RefundDueAmount, 0)
                    THEN {PaidExpression(schema)} - ISNULL(b.RefundDueAmount, 0)
                ELSE 0
            END AS ChargeAmount,
            ISNULL(b.RefundDueAmount, 0) AS RefundDueAmount,
            {PaymentStatusExpression(schema, fallback: "'RefundDue'")} AS PaymentStatus,
            {RowVersionExpression(schema)} AS RowVersion
        {BuildBookingFrom(schema)}
        """;

    private static string BuildBookingFrom(PaymentSchema schema, string bookingHint = "")
    {
        var builder = new StringBuilder($"FROM dbo.Bookings b{bookingHint} ");
        if (schema.CustomerColumns.Count > 0) builder.Append("LEFT JOIN dbo.Customers c ON c.CustomerId = b.CustomerId ");
        if (schema.BookingColumns.Contains("PrimaryGuestId") && schema.GuestColumns.Count > 0) builder.Append("LEFT JOIN dbo.Guests pg ON pg.GuestId = b.PrimaryGuestId ");
        if (schema.HotelColumns.Count > 0) builder.Append("LEFT JOIN dbo.Hotels h ON h.HotelId = b.HotelId ");
        if (SupportsFolioTotals(schema))
        {
            builder.AppendLine("""
OUTER APPLY (
    SELECT TOP (1)
        gf.TotalChargeAmount,
        gf.TotalPaymentAmount,
        gf.BalanceAmount
    FROM dbo.GuestFolios gf
    WHERE gf.BookingId = b.BookingId AND gf.FolioType = 'Main'
    ORDER BY CASE WHEN gf.FolioStatus = 'Open' THEN 0 ELSE 1 END, gf.OpenedOnUtc DESC
) folio
""");
        }

        if (SupportsDailyRateTotals(schema))
        {
            builder.AppendLine("""
OUTER APPLY (
    SELECT SUM(ISNULL(bdr.TotalAmount, 0)) AS RoomChargesAmount
    FROM dbo.BookingDailyRates bdr
    WHERE bdr.BookingId = b.BookingId
) dailyRateTotals
""");
        }

        if (SupportsFolioChargeTotals(schema))
        {
            builder.AppendLine("""
OUTER APPLY (
    SELECT SUM(ISNULL(fc.NetAmount, 0)) AS ExtraChargesAmount
    FROM dbo.FolioCharges fc
    INNER JOIN dbo.GuestFolios fcx ON fcx.FolioId = fc.FolioId
    WHERE fcx.BookingId = b.BookingId
      AND fcx.FolioType = 'Main'
      AND fc.ChargeStatus = 'Posted'
) folioChargeTotals
""");
        }

        if (SupportsPaymentTotals(schema))
        {
            var amountColumn = PaymentColumnName(schema);
            var paymentAmount = schema.PaymentColumns.Contains("PaymentDirection")
                ? $"CASE WHEN ISNULL(bp.PaymentDirection, 'In') = 'Out' THEN -COALESCE({amountColumn}, 0) ELSE COALESCE({amountColumn}, 0) END"
                : $"COALESCE({amountColumn}, 0)";
            builder.AppendLine($"""
OUTER APPLY (
    SELECT
        COUNT(1) AS PaymentCount,
        SUM({paymentAmount}) AS PaidAmount
    FROM dbo.BookingPayments bp
    WHERE bp.BookingId = b.BookingId AND bp.PaymentStatus = 'Success'
) paymentTotals
""");
        }

        return builder.ToString();
    }

    private static string GrandTotalExpression(PaymentSchema schema)
    {
        var bookingTotal = BookingGrandTotalExpression(schema);
        var parts = new List<string>();
        if (SupportsFolioTotals(schema)) parts.Add("NULLIF(folio.TotalChargeAmount, 0)");
        if (SupportsDailyRateTotals(schema) || SupportsFolioChargeTotals(schema))
        {
            var roomCharges = SupportsDailyRateTotals(schema) ? "ISNULL(dailyRateTotals.RoomChargesAmount, 0)" : "0";
            var extraCharges = SupportsFolioChargeTotals(schema) ? "ISNULL(folioChargeTotals.ExtraChargesAmount, 0)" : "0";
            parts.Add($"NULLIF({roomCharges} + {extraCharges}, 0)");
        }

        parts.Add($"NULLIF({bookingTotal}, 0)");
        parts.Add("0");
        return $"COALESCE({string.Join(", ", parts)})";
    }

    private static string PaidExpression(PaymentSchema schema)
    {
        var bookingPaid = BookingPaidExpression(schema);
        var storedPaid = SupportsFolioTotals(schema)
            ? $"COALESCE(NULLIF(folio.TotalPaymentAmount, 0), {bookingPaid})"
            : bookingPaid;
        return SupportsPaymentTotals(schema)
            ? $"CASE WHEN paymentTotals.PaymentCount > 0 THEN ISNULL(paymentTotals.PaidAmount, 0) ELSE {storedPaid} END"
            : storedPaid;
    }

    private static string BalanceExpression(PaymentSchema schema) =>
        $"CASE WHEN {GrandTotalExpression(schema)} > {PaidExpression(schema)} THEN {GrandTotalExpression(schema)} - {PaidExpression(schema)} ELSE 0 END";

    private static string BookingGrandTotalExpression(PaymentSchema schema)
    {
        if (schema.BookingColumns.Contains("GrandTotalAmount") && schema.BookingColumns.Contains("TotalAmount")) return "COALESCE(b.GrandTotalAmount, b.TotalAmount, 0)";
        if (schema.BookingColumns.Contains("GrandTotalAmount")) return "ISNULL(b.GrandTotalAmount, 0)";
        if (schema.BookingColumns.Contains("TotalAmount")) return "ISNULL(b.TotalAmount, 0)";
        return "CAST(0 AS decimal(18,2))";
    }

    private static string BookingPaidExpression(PaymentSchema schema)
    {
        if (schema.BookingColumns.Contains("PaidAmount") && schema.BookingColumns.Contains("AmountPaid")) return "COALESCE(b.PaidAmount, b.AmountPaid, 0)";
        if (schema.BookingColumns.Contains("PaidAmount")) return "ISNULL(b.PaidAmount, 0)";
        if (schema.BookingColumns.Contains("AmountPaid")) return "ISNULL(b.AmountPaid, 0)";
        return "CAST(0 AS decimal(18,2))";
    }

    private static string PaymentColumnName(PaymentSchema schema) =>
        schema.PaymentColumns.Contains("PaymentAmount") ? "bp.PaymentAmount" : "bp.Amount";

    private static bool SupportsFolioTotals(PaymentSchema schema) =>
        schema.GuestFolioColumns.Contains("BookingId") &&
        schema.GuestFolioColumns.Contains("FolioType") &&
        schema.GuestFolioColumns.Contains("FolioStatus") &&
        schema.GuestFolioColumns.Contains("OpenedOnUtc") &&
        schema.GuestFolioColumns.Contains("TotalChargeAmount") &&
        schema.GuestFolioColumns.Contains("TotalPaymentAmount") &&
        schema.GuestFolioColumns.Contains("BalanceAmount");

    private static bool SupportsFolioChargeTotals(PaymentSchema schema) =>
        schema.GuestFolioColumns.Contains("FolioId") &&
        schema.GuestFolioColumns.Contains("BookingId") &&
        schema.GuestFolioColumns.Contains("FolioType") &&
        schema.FolioChargeColumns.Contains("FolioId") &&
        schema.FolioChargeColumns.Contains("NetAmount") &&
        schema.FolioChargeColumns.Contains("ChargeStatus");

    private static bool SupportsDailyRateTotals(PaymentSchema schema) =>
        schema.BookingDailyRateColumns.Contains("BookingId") &&
        schema.BookingDailyRateColumns.Contains("TotalAmount");

    private static bool SupportsPaymentTotals(PaymentSchema schema) =>
        schema.PaymentColumns.Contains("BookingId") &&
        schema.PaymentColumns.Contains("PaymentStatus") &&
        (schema.PaymentColumns.Contains("PaymentAmount") || schema.PaymentColumns.Contains("Amount"));

    private static string RefundDueExpression(PaymentSchema schema) =>
        schema.BookingColumns.Contains("RefundDueAmount") ? "ISNULL(b.RefundDueAmount, 0)" : "CAST(0 AS decimal(18,2))";

    private static string PaymentStatusExpression(PaymentSchema schema, string fallback = "'Unpaid'")
    {
        if (schema.BookingColumns.Contains("PaymentStatus")) return $"ISNULL(b.PaymentStatus, {fallback})";
        return $"""
            CASE
                WHEN {RefundDueExpression(schema)} > 0 THEN 'RefundDue'
                WHEN {PaidExpression(schema)} <= 0 THEN 'Unpaid'
                WHEN {PaidExpression(schema)} < {GrandTotalExpression(schema)} THEN 'PartiallyPaid'
                ELSE 'Paid'
            END
            """;
    }

    private static string CurrencyExpression(PaymentSchema schema) =>
        schema.BookingColumns.Contains("CurrencyCode") ? "ISNULL(b.CurrencyCode, 'INR')" : "'INR'";

    private static string CheckoutExpression(PaymentSchema schema)
    {
        if (schema.BookingColumns.Contains("CheckoutDate")) return "b.CheckoutDate";
        if (schema.BookingColumns.Contains("CheckOutDate")) return "b.CheckOutDate";
        return "b.CheckInDate";
    }

    private static string RowVersionExpression(PaymentSchema schema) =>
        schema.BookingColumns.Contains("RowVersion") ? "b.RowVersion" : "CAST(0x AS varbinary(8))";

    private static string BookingModifiedExpression(PaymentSchema schema)
    {
        var candidates = new List<string>();
        if (schema.BookingColumns.Contains("ModifiedOnUtc")) candidates.Add("b.ModifiedOnUtc");
        if (schema.BookingColumns.Contains("CreatedOnUtc")) candidates.Add("b.CreatedOnUtc");
        if (schema.BookingColumns.Contains("CreatedAt")) candidates.Add("b.CreatedAt");
        return candidates.Count == 0 ? "b.CheckInDate" : $"COALESCE({string.Join(", ", candidates)})";
    }

    private static string HotelNameExpression(PaymentSchema schema)
    {
        if (schema.HotelColumns.Contains("HotelName")) return "ISNULL(h.HotelName, '')";
        if (schema.HotelColumns.Contains("Name")) return "ISNULL(h.Name, '')";
        return "''";
    }

    private static string GuestNameExpression(PaymentSchema schema)
    {
        var customer = schema.CustomerColumns.Count > 0
            ? "NULLIF(LTRIM(RTRIM(CONCAT(ISNULL(c.FirstName, ''), ' ', ISNULL(c.LastName, '')))), '')"
            : "NULL";
        var company = schema.CustomerColumns.Contains("CompanyName") ? "c.CompanyName" : "NULL";
        var guest = schema.BookingColumns.Contains("PrimaryGuestId") && schema.GuestColumns.Count > 0
            ? "NULLIF(LTRIM(RTRIM(CONCAT(ISNULL(pg.FirstName, ''), ' ', ISNULL(pg.LastName, '')))), '')"
            : "NULL";
        return $"ISNULL(COALESCE({guest}, {customer}, {company}), '')";
    }

    private static string MobileExpression(PaymentSchema schema)
    {
        var candidates = new List<string>();
        if (schema.BookingColumns.Contains("PrimaryGuestId") && schema.GuestColumns.Contains("MobileNumber")) candidates.Add("pg.MobileNumber");
        if (schema.CustomerColumns.Contains("MobileNumber")) candidates.Add("c.MobileNumber");
        if (schema.CustomerColumns.Contains("Phone")) candidates.Add("c.Phone");
        return candidates.Count == 0 ? "NULL" : $"COALESCE({string.Join(", ", candidates)})";
    }

    private static string EmailExpression(PaymentSchema schema)
    {
        var candidates = new List<string>();
        if (schema.BookingColumns.Contains("PrimaryGuestId") && schema.GuestColumns.Contains("Email")) candidates.Add("pg.Email");
        if (schema.CustomerColumns.Contains("Email")) candidates.Add("c.Email");
        return candidates.Count == 0 ? "NULL" : $"COALESCE({string.Join(", ", candidates)})";
    }

    private static IEnumerable<string> SearchExpressions(PaymentSchema schema)
    {
        yield return "b.BookingNumber LIKE @SearchLike";
        if (schema.BookingColumns.Contains("PrimaryGuestId") && schema.GuestColumns.Contains("MobileNumber")) yield return "pg.MobileNumber LIKE @SearchLike";
        if (schema.CustomerColumns.Contains("MobileNumber")) yield return "c.MobileNumber LIKE @SearchLike";
        if (schema.CustomerColumns.Contains("Phone")) yield return "c.Phone LIKE @SearchLike";
        if (schema.BookingColumns.Contains("PrimaryGuestId") && schema.GuestColumns.Count > 0) yield return "CONCAT(pg.FirstName, ' ', pg.LastName) LIKE @SearchLike";
        if (schema.CustomerColumns.Count > 0) yield return "CONCAT(c.FirstName, ' ', c.LastName) LIKE @SearchLike";
        if (schema.CustomerColumns.Contains("CompanyName")) yield return "c.CompanyName LIKE @SearchLike";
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
        EmailAddress = row.EmailAddress,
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
        LEFT JOIN dbo.Hotels h ON h.HotelId = bp.HotelId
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
        FROM dbo.BookingPayments bp
        INNER JOIN dbo.Bookings b ON b.BookingId = bp.BookingId
        LEFT JOIN dbo.Hotels h ON h.HotelId = bp.HotelId
        LEFT JOIN dbo.PaymentMethods pm ON pm.Id = bp.PaymentMethodId
        LEFT JOIN dbo.Customers c ON c.CustomerId = b.CustomerId
        LEFT JOIN dbo.Guests pg ON pg.GuestId = b.PrimaryGuestId
        """;

    private class PaymentSummarySqlRow
    {
        public Guid BookingId { get; set; }
        public string BookingNumber { get; set; } = string.Empty;
        public Guid HotelId { get; set; }
        public string HotelName { get; set; } = string.Empty;
        public string GuestName { get; set; } = string.Empty;
        public string? EmailAddress { get; set; }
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
        public string LanguageCode { get; set; } = "en-IN";
        public string PaymentMode { get; set; } = string.Empty;
        public string ReceiptNumber { get; set; } = string.Empty;
        public string? TransactionReference { get; set; }
        public string? GatewayTransactionId { get; set; }
        public string? IdempotencyKey { get; set; }
        public DateTime PaidOnUtc { get; set; }
        public string? Remarks { get; set; }
        public Guid ActorId { get; set; }
        public DateTime Now { get; set; }
    }

    private sealed class DuplicatePaymentSqlRow
    {
        public Guid PaymentId { get; set; }
        public string? ReceiptNumber { get; set; }
    }

    private sealed record PaymentSchema(
        HashSet<string> BookingColumns,
        HashSet<string> PaymentColumns,
        HashSet<string> CustomerColumns,
        HashSet<string> GuestColumns,
        HashSet<string> HotelColumns,
        HashSet<string> PaymentMethodColumns,
        HashSet<string> StatusHistoryColumns,
        HashSet<string> GuestFolioColumns,
        HashSet<string> FolioChargeColumns,
        HashSet<string> BookingDailyRateColumns);
}
