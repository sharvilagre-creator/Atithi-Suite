using System.Data;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;

namespace AtithiSuite.Infrastructure.Repositories;

public sealed class BookingLifecycleRepository : IBookingLifecycleRepository
{
    private static readonly HashSet<string> CancellableStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Draft", "Hold", "PendingPayment", "Confirmed"
    };

    private readonly IDbConnectionFactory _db;

    public BookingLifecycleRepository(IDbConnectionFactory db) => _db = db;

    public async Task<BookingLifecycleQuoteRecord?> GetQuoteBaseAsync(Guid bookingId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var row = await connection.QuerySingleOrDefaultAsync<BookingLifecycleQuoteSqlRow>(new CommandDefinition(
            """
            SELECT
                b.BookingId,
                b.HotelId,
                ISNULL(b.BookingNumber, '') AS BookingNumber,
                LTRIM(RTRIM(COALESCE(NULLIF(CONCAT(pg.FirstName, ' ', pg.LastName), ' '), NULLIF(CONCAT(c.FirstName, ' ', c.LastName), ' '), c.CompanyName, ''))) AS GuestName,
                COALESCE(pg.MobileNumber, c.MobileNumber, c.Phone) AS MobileNumber,
                b.CheckInDate,
                b.CheckoutDate,
                b.ExpectedArrivalTime,
                ISNULL(b.BookingStatus, '') AS BookingStatus,
                ISNULL(b.PaymentStatus, 'Unpaid') AS PaymentStatus,
                COALESCE(b.GrandTotalAmount, b.TotalAmount, 0) AS GrandTotalAmount,
                COALESCE(b.PaidAmount, b.AmountPaid, 0) AS PaidAmount,
                ISNULL(b.BalanceAmount, 0) AS BalanceAmount,
                ISNULL(b.TotalRooms, roomSummary.TotalRooms) AS TotalRooms,
                b.CancellationPolicyId,
                b.NoShowPolicyId,
                rp.CancellationPolicyId AS RatePlanCancellationPolicyId,
                rp.NoShowPolicyId AS RatePlanNoShowPolicyId,
                hbp.DefaultCancellationPolicyId,
                hbp.DefaultNoShowPolicyId,
                COALESCE(b.CancellationPolicyId, rp.CancellationPolicyId, hbp.DefaultCancellationPolicyId, b.NoShowPolicyId, rp.NoShowPolicyId, hbp.DefaultNoShowPolicyId) AS PolicyId,
                COALESCE(cp.PolicyName, nsp.PolicyName) AS PolicyName,
                COALESCE(cp.Status, nsp.Status) AS PolicyStatus,
                cp.PolicyName AS CancellationPolicyName,
                cp.Status AS CancellationPolicyStatus,
                nsp.PolicyName AS NoShowPolicyName,
                nsp.Status AS NoShowPolicyStatus,
                ISNULL(cp.CancellationChargeType, 'None') AS CancellationChargeType,
                ISNULL(cp.CancellationChargeValue, 0) AS CancellationChargeValue,
                ISNULL(nsp.NoShowChargeType, 'None') AS NoShowChargeType,
                ISNULL(nsp.NoShowChargeValue, 0) AS NoShowChargeValue,
                ISNULL(cp.FreeCancellationBeforeHours, 0) AS FreeCancellationBeforeHours,
                CAST(COALESCE(cp.RefundAllowed, nsp.RefundAllowed, 1) AS bit) AS RefundAllowed,
                b.RowVersion
            FROM dbo.Bookings b
            LEFT JOIN dbo.Customers c ON c.CustomerId = b.CustomerId
            LEFT JOIN dbo.Guests pg ON pg.GuestId = b.PrimaryGuestId
            OUTER APPLY
            (
                SELECT TOP (1) brl.RatePlanId
                FROM dbo.BookingRoomLines brl
                WHERE brl.BookingId = b.BookingId
                  AND ISNULL(brl.LineStatus, 'Active') <> 'Cancelled'
                ORDER BY brl.LineNumber
            ) firstLine
            OUTER APPLY
            (
                SELECT SUM(COALESCE(NULLIF(brl.NumberOfRooms, 0), NULLIF(brl.Rooms, 0), 1)) AS TotalRooms
                FROM dbo.BookingRoomLines brl
                WHERE brl.BookingId = b.BookingId
                  AND ISNULL(brl.LineStatus, 'Active') <> 'Cancelled'
            ) roomSummary
            LEFT JOIN dbo.RatePlans rp ON rp.Id = firstLine.RatePlanId
            OUTER APPLY
            (
                SELECT TOP (1) hbs.DefaultCancellationPolicyId, hbs.DefaultNoShowPolicyId
                FROM dbo.HotelBookingPolicySettings hbs
                WHERE hbs.HotelId = b.HotelId
                  AND ISNULL(hbs.Status, 'Active') = 'Active'
                ORDER BY hbs.CreatedOnUtc DESC
            ) hbp
            LEFT JOIN dbo.CancellationPolicies cp ON cp.Id = COALESCE(b.CancellationPolicyId, rp.CancellationPolicyId, hbp.DefaultCancellationPolicyId)
            LEFT JOIN dbo.CancellationPolicies nsp ON nsp.Id = COALESCE(b.NoShowPolicyId, rp.NoShowPolicyId, hbp.DefaultNoShowPolicyId)
            WHERE b.BookingId = @BookingId
              AND ISNULL(b.IsDeleted, 0) = 0;
            """,
            new { BookingId = bookingId },
            cancellationToken: cancellationToken));

        return row is null ? null : MapQuote(row);
    }

    public async Task<IReadOnlyList<NoShowCandidateRecord>> GetNoShowCandidatesAsync(Guid hotelId, DateOnly selectedDate, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<NoShowCandidateSqlRow>(new CommandDefinition(
            """
            SELECT
                b.BookingId,
                ISNULL(b.BookingNumber, '') AS BookingNumber,
                LTRIM(RTRIM(COALESCE(NULLIF(CONCAT(pg.FirstName, ' ', pg.LastName), ' '), NULLIF(CONCAT(c.FirstName, ' ', c.LastName), ' '), c.CompanyName, ''))) AS GuestName,
                COALESCE(pg.MobileNumber, c.MobileNumber, c.Phone) AS MobileNumber,
                b.CheckInDate,
                b.CheckoutDate,
                b.ExpectedArrivalTime,
                ISNULL(b.PaymentStatus, 'Unpaid') AS PaymentStatus,
                ISNULL(b.BookingStatus, 'Confirmed') AS BookingStatus,
                COALESCE(b.PaidAmount, b.AmountPaid, 0) AS PaidAmount,
                ISNULL(b.BalanceAmount, 0) AS BalanceAmount,
                b.RowVersion
            FROM dbo.Bookings b
            LEFT JOIN dbo.Customers c ON c.CustomerId = b.CustomerId
            LEFT JOIN dbo.Guests pg ON pg.GuestId = b.PrimaryGuestId
            WHERE b.HotelId = @HotelId
              AND ISNULL(b.IsDeleted, 0) = 0
              AND b.BookingStatus = 'Confirmed'
              AND b.CheckInDate <= @SelectedDate
              AND b.CancelledOnUtc IS NULL
              AND b.NoShowOnUtc IS NULL
              AND b.CheckedInOnUtc IS NULL
            ORDER BY b.CheckInDate, ISNULL(b.ExpectedArrivalTime, '23:59:59'), b.BookingNumber;
            """,
            new { HotelId = hotelId, SelectedDate = selectedDate.ToDateTime(TimeOnly.MinValue) },
            cancellationToken: cancellationToken));

        return rows.Select(row => new NoShowCandidateRecord
        {
            BookingId = row.BookingId,
            BookingNumber = row.BookingNumber,
            GuestName = row.GuestName,
            MobileNumber = row.MobileNumber,
            CheckInDate = DateOnly.FromDateTime(row.CheckInDate),
            CheckoutDate = DateOnly.FromDateTime(row.CheckoutDate),
            ExpectedArrivalTime = row.ExpectedArrivalTime.HasValue ? TimeOnly.FromTimeSpan(row.ExpectedArrivalTime.Value) : null,
            PaymentStatus = row.PaymentStatus,
            BookingStatus = row.BookingStatus,
            PaidAmount = row.PaidAmount,
            BalanceAmount = row.BalanceAmount,
            RowVersion = row.RowVersion
        }).ToList();
    }

    public async Task<BookingCancellationResult?> CancelAsync(BookingCancellationCommand command, CancellationToken cancellationToken = default)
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
                return new BookingCancellationResult { Conflict = true, Message = "Booking was updated by another user." };
            }

            if (!CancellableStatuses.Contains(booking.BookingStatus))
            {
                transaction.Rollback();
                return new BookingCancellationResult { Conflict = true, Message = $"Booking status '{booking.BookingStatus}' does not allow cancellation." };
            }

            var now = DateTime.UtcNow;
            var inventoryReleased = booking.BookingStatus.Equals("Confirmed", StringComparison.OrdinalIgnoreCase)
                && await ReleaseInventoryAsync(connection, transaction, command.BookingId, cancellationToken);
            var paymentStatus = command.RefundDueAmount > 0 ? "RefundDue" : booking.PaymentStatus;
            var statusHistoryId = Guid.NewGuid();
            var snapshotId = Guid.NewGuid();

            var rowVersion = await connection.ExecuteScalarAsync<byte[]>(new CommandDefinition(
                """
                UPDATE dbo.Bookings
                SET BookingStatus = 'Cancelled',
                    CancelledOnUtc = @Now,
                    CancellationReason = @CancellationReason,
                    RefundDueAmount = @RefundDueAmount,
                    BalanceAmount = @BalanceToCollect,
                    PaymentStatus = @PaymentStatus,
                    ModifiedBy = @ActorId,
                    ModifiedOnUtc = @Now
                OUTPUT INSERTED.RowVersion
                WHERE BookingId = @BookingId;
                """,
                new
                {
                    command.BookingId,
                    command.ActorId,
                    Now = now,
                    command.CancellationReason,
                    command.RefundDueAmount,
                    command.BalanceToCollect,
                    PaymentStatus = paymentStatus
                },
                transaction,
                cancellationToken: cancellationToken)) ?? [];

            await connection.ExecuteAsync(new CommandDefinition(
                """
                UPDATE dbo.BookingRoomLines
                SET LineStatus = 'Cancelled',
                    ModifiedBy = @ActorId,
                    ModifiedOnUtc = @Now
                WHERE BookingId = @BookingId
                  AND ISNULL(LineStatus, 'Active') <> 'Cancelled';
                """,
                new { command.BookingId, command.ActorId, Now = now },
                transaction,
                cancellationToken: cancellationToken));

            await InsertCancellationSnapshotAsync(connection, transaction, snapshotId, booking, command, inventoryReleased, now, cancellationToken);
            await InsertStatusHistoryAsync(connection, transaction, statusHistoryId, booking.BookingId, booking.BookingStatus, "Cancelled", command.ActorId, command.CancellationReason, command.CancellationRemarks, "CancelBooking", now, cancellationToken);

            transaction.Commit();
            return new BookingCancellationResult
            {
                BookingId = booking.BookingId,
                BookingNumber = booking.BookingNumber,
                BookingStatus = "Cancelled",
                PaymentStatus = paymentStatus,
                GrandTotalAmount = booking.GrandTotalAmount,
                PaidAmount = booking.PaidAmount,
                CancellationCharge = command.CancellationCharge,
                RefundDueAmount = command.RefundDueAmount,
                BalanceToCollect = command.BalanceToCollect,
                InventoryReleased = inventoryReleased,
                CancelledOnUtc = now,
                StatusHistoryId = statusHistoryId,
                SnapshotId = snapshotId,
                RowVersion = rowVersion
            };
        }
        catch
        {
            RollbackQuietly(transaction);
            throw;
        }
    }

    public async Task<BookingNoShowResult?> MarkNoShowAsync(BookingNoShowCommand command, CancellationToken cancellationToken = default)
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
                return new BookingNoShowResult { Conflict = true, Message = "Booking was updated by another user." };
            }

            if (!booking.BookingStatus.Equals("Confirmed", StringComparison.OrdinalIgnoreCase))
            {
                transaction.Rollback();
                return new BookingNoShowResult { Conflict = true, Message = "Only confirmed bookings can be marked no-show." };
            }

            if (DateOnly.FromDateTime(booking.CheckInDate) > DateOnly.FromDateTime(DateTime.UtcNow))
            {
                transaction.Rollback();
                return new BookingNoShowResult { Conflict = true, Message = "Future bookings cannot be marked no-show." };
            }

            var now = DateTime.UtcNow;
            var inventoryReleased = await ReleaseInventoryAsync(connection, transaction, command.BookingId, cancellationToken);
            var paymentStatus = command.RefundDueAmount > 0 ? "RefundDue" : booking.PaymentStatus;
            var statusHistoryId = Guid.NewGuid();
            var snapshotId = Guid.NewGuid();

            var rowVersion = await connection.ExecuteScalarAsync<byte[]>(new CommandDefinition(
                """
                UPDATE dbo.Bookings
                SET BookingStatus = 'NoShow',
                    NoShowOnUtc = @Now,
                    NoShowReason = @NoShowReason,
                    RefundDueAmount = @RefundDueAmount,
                    BalanceAmount = @BalanceToCollect,
                    PaymentStatus = @PaymentStatus,
                    ModifiedBy = @ActorId,
                    ModifiedOnUtc = @Now
                OUTPUT INSERTED.RowVersion
                WHERE BookingId = @BookingId;
                """,
                new
                {
                    command.BookingId,
                    command.ActorId,
                    Now = now,
                    command.NoShowReason,
                    command.RefundDueAmount,
                    command.BalanceToCollect,
                    PaymentStatus = paymentStatus
                },
                transaction,
                cancellationToken: cancellationToken)) ?? [];

            await connection.ExecuteAsync(new CommandDefinition(
                """
                UPDATE dbo.BookingRoomLines
                SET LineStatus = 'NoShow',
                    ModifiedBy = @ActorId,
                    ModifiedOnUtc = @Now
                WHERE BookingId = @BookingId
                  AND ISNULL(LineStatus, 'Active') <> 'Cancelled';
                """,
                new { command.BookingId, command.ActorId, Now = now },
                transaction,
                cancellationToken: cancellationToken));

            await InsertNoShowSnapshotAsync(connection, transaction, snapshotId, booking, command, inventoryReleased, now, cancellationToken);
            await InsertStatusHistoryAsync(connection, transaction, statusHistoryId, booking.BookingId, booking.BookingStatus, "NoShow", command.ActorId, command.NoShowReason, command.NoShowRemarks, "MarkNoShow", now, cancellationToken);

            transaction.Commit();
            return new BookingNoShowResult
            {
                BookingId = booking.BookingId,
                BookingNumber = booking.BookingNumber,
                BookingStatus = "NoShow",
                PaymentStatus = paymentStatus,
                GrandTotalAmount = booking.GrandTotalAmount,
                PaidAmount = booking.PaidAmount,
                NoShowCharge = command.NoShowCharge,
                RefundDueAmount = command.RefundDueAmount,
                BalanceToCollect = command.BalanceToCollect,
                InventoryReleased = inventoryReleased,
                MarkedOnUtc = now,
                StatusHistoryId = statusHistoryId,
                SnapshotId = snapshotId,
                RowVersion = rowVersion
            };
        }
        catch
        {
            RollbackQuietly(transaction);
            throw;
        }
    }

    private static async Task<BookingForUpdateSqlRow?> GetBookingForUpdateAsync(IDbConnection connection, IDbTransaction transaction, Guid bookingId, CancellationToken cancellationToken) =>
        await connection.QuerySingleOrDefaultAsync<BookingForUpdateSqlRow>(new CommandDefinition(
            """
            SELECT
                BookingId,
                ISNULL(BookingNumber, '') AS BookingNumber,
                HotelId,
                ISNULL(BookingStatus, '') AS BookingStatus,
                ISNULL(PaymentStatus, 'Unpaid') AS PaymentStatus,
                CheckInDate,
                CheckoutDate,
                COALESCE(GrandTotalAmount, TotalAmount, 0) AS GrandTotalAmount,
                COALESCE(PaidAmount, AmountPaid, 0) AS PaidAmount,
                RowVersion
            FROM dbo.Bookings WITH (UPDLOCK, HOLDLOCK)
            WHERE BookingId = @BookingId
              AND ISNULL(IsDeleted, 0) = 0;
            """,
            new { BookingId = bookingId },
            transaction,
            cancellationToken: cancellationToken));

    private static async Task<bool> ReleaseInventoryAsync(IDbConnection connection, IDbTransaction transaction, Guid bookingId, CancellationToken cancellationToken)
    {
        var affected = await connection.ExecuteAsync(new CommandDefinition(
            """
            ;WITH ReleaseLines AS
            (
                SELECT
                    b.HotelId,
                    brl.RoomTypeId,
                    b.CheckInDate,
                    b.CheckoutDate,
                    SUM(COALESCE(NULLIF(brl.NumberOfRooms, 0), NULLIF(brl.Rooms, 0), 1)) AS NumberOfRooms
                FROM dbo.Bookings b
                INNER JOIN dbo.BookingRoomLines brl ON brl.BookingId = b.BookingId
                WHERE b.BookingId = @BookingId
                  AND ISNULL(brl.LineStatus, 'Active') <> 'Cancelled'
                GROUP BY b.HotelId, brl.RoomTypeId, b.CheckInDate, b.CheckoutDate
            )
            UPDATE ri
            SET BookedRooms = CASE
                    WHEN BookedRooms >= rl.NumberOfRooms THEN BookedRooms - rl.NumberOfRooms
                    ELSE 0
                END
            FROM dbo.RoomInventories ri WITH (UPDLOCK, HOLDLOCK)
            INNER JOIN ReleaseLines rl
                ON rl.HotelId = ri.HotelId
               AND rl.RoomTypeId = ri.RoomTypeId
               AND ri.InventoryDate >= rl.CheckInDate
               AND ri.InventoryDate < rl.CheckoutDate;
            """,
            new { BookingId = bookingId },
            transaction,
            cancellationToken: cancellationToken));

        return affected > 0;
    }

    private static async Task InsertCancellationSnapshotAsync(IDbConnection connection, IDbTransaction transaction, Guid snapshotId, BookingForUpdateSqlRow booking, BookingCancellationCommand command, bool inventoryReleased, DateTime now, CancellationToken cancellationToken)
    {
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.BookingCancellations
                (Id, BookingId, HotelId, CancellationPolicyId, CancelledBy, CancelledOnUtc, CancellationReason,
                 CancellationRemarks, GrandTotalAmount, PaidAmount, CancellationCharge, RefundDueAmount,
                 BalanceToCollect, InventoryReleased, Status, CreatedBy, CreatedOnUtc)
            VALUES
                (@SnapshotId, @BookingId, @HotelId, @CancellationPolicyId, @ActorId, @Now, @CancellationReason,
                 @CancellationRemarks, @GrandTotalAmount, @PaidAmount, @CancellationCharge, @RefundDueAmount,
                 @BalanceToCollect, @InventoryReleased, 'Active', @ActorId, @Now);
            """,
            new
            {
                SnapshotId = snapshotId,
                booking.BookingId,
                booking.HotelId,
                command.CancellationPolicyId,
                command.ActorId,
                Now = now,
                command.CancellationReason,
                command.CancellationRemarks,
                booking.GrandTotalAmount,
                booking.PaidAmount,
                command.CancellationCharge,
                command.RefundDueAmount,
                command.BalanceToCollect,
                InventoryReleased = inventoryReleased
            },
            transaction,
            cancellationToken: cancellationToken));
    }

    private static async Task InsertNoShowSnapshotAsync(IDbConnection connection, IDbTransaction transaction, Guid snapshotId, BookingForUpdateSqlRow booking, BookingNoShowCommand command, bool inventoryReleased, DateTime now, CancellationToken cancellationToken)
    {
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.BookingNoShows
                (Id, BookingId, HotelId, NoShowPolicyId, MarkedBy, MarkedOnUtc, NoShowReason,
                 NoShowRemarks, GrandTotalAmount, PaidAmount, NoShowCharge, RefundDueAmount,
                 BalanceToCollect, InventoryReleased, Status, CreatedBy, CreatedOnUtc)
            VALUES
                (@SnapshotId, @BookingId, @HotelId, @NoShowPolicyId, @ActorId, @Now, @NoShowReason,
                 @NoShowRemarks, @GrandTotalAmount, @PaidAmount, @NoShowCharge, @RefundDueAmount,
                 @BalanceToCollect, @InventoryReleased, 'Active', @ActorId, @Now);
            """,
            new
            {
                SnapshotId = snapshotId,
                booking.BookingId,
                booking.HotelId,
                command.NoShowPolicyId,
                command.ActorId,
                Now = now,
                command.NoShowReason,
                command.NoShowRemarks,
                booking.GrandTotalAmount,
                booking.PaidAmount,
                command.NoShowCharge,
                command.RefundDueAmount,
                command.BalanceToCollect,
                InventoryReleased = inventoryReleased
            },
            transaction,
            cancellationToken: cancellationToken));
    }

    private static async Task InsertStatusHistoryAsync(IDbConnection connection, IDbTransaction transaction, Guid historyId, Guid bookingId, string oldStatus, string newStatus, Guid actorId, string reason, string? remarks, string sourceAction, DateTime now, CancellationToken cancellationToken)
    {
        var availableColumns = await TableColumnsAsync(connection, "BookingStatusHistories", cancellationToken, transaction);
        if (availableColumns.Count == 0) return;

        var columns = new List<string>();
        var values = new List<string>();
        AddInsert(availableColumns, columns, values, "BookingStatusHistoryId", "@HistoryId");
        AddInsert(availableColumns, columns, values, "Id", "@HistoryId");
        AddInsert(availableColumns, columns, values, "BookingId", "@BookingId");
        AddInsert(availableColumns, columns, values, "FromStatus", "@FromStatus");
        AddInsert(availableColumns, columns, values, "ToStatus", "@ToStatus");
        AddInsert(availableColumns, columns, values, "Reason", "@Reason");
        AddInsert(availableColumns, columns, values, "Remarks", "@Remarks");
        AddInsert(availableColumns, columns, values, "ChangedBy", "@ActorId");
        AddInsert(availableColumns, columns, values, "ChangedOnUtc", "@Now");
        AddInsert(availableColumns, columns, values, "SourceAction", "@SourceAction");

        if (!columns.Contains("BookingId", StringComparer.OrdinalIgnoreCase) ||
            !columns.Contains("ToStatus", StringComparer.OrdinalIgnoreCase))
        {
            return;
        }

        var sql = $"INSERT INTO dbo.BookingStatusHistories ({string.Join(", ", columns)}) VALUES ({string.Join(", ", values)});";
        await connection.ExecuteAsync(new CommandDefinition(
            sql,
            new
            {
                HistoryId = historyId,
                BookingId = bookingId,
                FromStatus = oldStatus,
                ToStatus = newStatus,
                Reason = reason,
                Remarks = remarks,
                ActorId = actorId,
                Now = now,
                SourceAction = sourceAction
            },
            transaction,
            cancellationToken: cancellationToken));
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

    private static void AddInsert(HashSet<string> availableColumns, List<string> insertColumns, List<string> values, string column, string value)
    {
        if (!availableColumns.Contains(column)) return;
        insertColumns.Add(column);
        values.Add(value);
    }

    private static BookingLifecycleQuoteRecord MapQuote(BookingLifecycleQuoteSqlRow row) => new()
    {
        BookingId = row.BookingId,
        HotelId = row.HotelId,
        BookingNumber = row.BookingNumber,
        GuestName = row.GuestName,
        MobileNumber = row.MobileNumber,
        CheckInDate = DateOnly.FromDateTime(row.CheckInDate),
        CheckoutDate = DateOnly.FromDateTime(row.CheckoutDate),
        ExpectedArrivalTime = row.ExpectedArrivalTime.HasValue ? TimeOnly.FromTimeSpan(row.ExpectedArrivalTime.Value) : null,
        BookingStatus = row.BookingStatus,
        PaymentStatus = row.PaymentStatus,
        GrandTotalAmount = row.GrandTotalAmount,
        PaidAmount = row.PaidAmount,
        BalanceAmount = row.BalanceAmount,
        TotalRooms = row.TotalRooms,
        CancellationPolicyId = row.CancellationPolicyId,
        NoShowPolicyId = row.NoShowPolicyId,
        RatePlanCancellationPolicyId = row.RatePlanCancellationPolicyId,
        RatePlanNoShowPolicyId = row.RatePlanNoShowPolicyId,
        DefaultCancellationPolicyId = row.DefaultCancellationPolicyId,
        DefaultNoShowPolicyId = row.DefaultNoShowPolicyId,
        PolicyId = row.PolicyId,
        PolicyName = row.PolicyName,
        PolicyStatus = row.PolicyStatus,
        CancellationPolicyName = row.CancellationPolicyName,
        CancellationPolicyStatus = row.CancellationPolicyStatus,
        NoShowPolicyName = row.NoShowPolicyName,
        NoShowPolicyStatus = row.NoShowPolicyStatus,
        CancellationChargeType = row.CancellationChargeType,
        CancellationChargeValue = row.CancellationChargeValue,
        NoShowChargeType = row.NoShowChargeType,
        NoShowChargeValue = row.NoShowChargeValue,
        FreeCancellationBeforeHours = row.FreeCancellationBeforeHours,
        RefundAllowed = row.RefundAllowed,
        RowVersion = row.RowVersion
    };

    private static void RollbackQuietly(IDbTransaction transaction)
    {
        try
        {
            transaction.Rollback();
        }
        catch
        {
            // Preserve original exception.
        }
    }

    private sealed class BookingLifecycleQuoteSqlRow
    {
        public Guid BookingId { get; set; }
        public Guid HotelId { get; set; }
        public string BookingNumber { get; set; } = string.Empty;
        public string GuestName { get; set; } = string.Empty;
        public string? MobileNumber { get; set; }
        public DateTime CheckInDate { get; set; }
        public DateTime CheckoutDate { get; set; }
        public TimeSpan? ExpectedArrivalTime { get; set; }
        public string BookingStatus { get; set; } = string.Empty;
        public string PaymentStatus { get; set; } = string.Empty;
        public decimal GrandTotalAmount { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal BalanceAmount { get; set; }
        public int TotalRooms { get; set; }
        public int? CancellationPolicyId { get; set; }
        public int? NoShowPolicyId { get; set; }
        public int? RatePlanCancellationPolicyId { get; set; }
        public int? RatePlanNoShowPolicyId { get; set; }
        public int? DefaultCancellationPolicyId { get; set; }
        public int? DefaultNoShowPolicyId { get; set; }
        public int? PolicyId { get; set; }
        public string? PolicyName { get; set; }
        public string? PolicyStatus { get; set; }
        public string? CancellationPolicyName { get; set; }
        public string? CancellationPolicyStatus { get; set; }
        public string? NoShowPolicyName { get; set; }
        public string? NoShowPolicyStatus { get; set; }
        public string? CancellationChargeType { get; set; }
        public decimal CancellationChargeValue { get; set; }
        public string? NoShowChargeType { get; set; }
        public decimal NoShowChargeValue { get; set; }
        public int FreeCancellationBeforeHours { get; set; }
        public bool RefundAllowed { get; set; }
        public byte[] RowVersion { get; set; } = [];
    }

    private sealed class NoShowCandidateSqlRow
    {
        public Guid BookingId { get; set; }
        public string BookingNumber { get; set; } = string.Empty;
        public string GuestName { get; set; } = string.Empty;
        public string? MobileNumber { get; set; }
        public DateTime CheckInDate { get; set; }
        public DateTime CheckoutDate { get; set; }
        public TimeSpan? ExpectedArrivalTime { get; set; }
        public string PaymentStatus { get; set; } = string.Empty;
        public string BookingStatus { get; set; } = "Confirmed";
        public decimal PaidAmount { get; set; }
        public decimal BalanceAmount { get; set; }
        public byte[] RowVersion { get; set; } = [];
    }

    private sealed class BookingForUpdateSqlRow
    {
        public Guid BookingId { get; set; }
        public string BookingNumber { get; set; } = string.Empty;
        public Guid HotelId { get; set; }
        public string BookingStatus { get; set; } = string.Empty;
        public string PaymentStatus { get; set; } = string.Empty;
        public DateTime CheckInDate { get; set; }
        public DateTime CheckoutDate { get; set; }
        public decimal GrandTotalAmount { get; set; }
        public decimal PaidAmount { get; set; }
        public byte[] RowVersion { get; set; } = [];
    }
}
