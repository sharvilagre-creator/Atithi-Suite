using System.Data;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;
using Microsoft.Data.SqlClient;
using Polly;

namespace AtithiSuite.Infrastructure.Repositories;

public sealed class CheckoutRepository : ICheckoutRepository
{
    private static readonly string[] ActiveAssignmentStatuses = ["Active", "Assigned", "CheckedIn"];

    private readonly IDbConnectionFactory _db;
    private readonly IAsyncPolicy _retry;

    public CheckoutRepository(IDbConnectionFactory db, IAsyncPolicy retry)
    {
        _db = db;
        _retry = retry;
    }

    public async Task<DepartureListResult> GetDeparturesAsync(DepartureListCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var where = new List<string>
        {
            "b.HotelId = @HotelId",
            "ISNULL(b.IsDeleted, 0) = 0"
        };
        var parameters = new DynamicParameters();
        parameters.Add("HotelId", command.HotelId);
        parameters.Add("DepartureDate", command.DepartureDate);

        var bookingStatus = string.IsNullOrWhiteSpace(command.BookingStatus) ? "CheckedIn" : command.BookingStatus;
        where.Add("b.BookingStatus = @BookingStatus");
        parameters.Add("BookingStatus", bookingStatus);

        if (bookingStatus.Equals("CheckedIn", StringComparison.OrdinalIgnoreCase) && command.IncludeOverdueDepartures)
        {
            where.Add("b.CheckoutDate <= @DepartureDate");
        }
        else
        {
            where.Add("b.CheckoutDate = @DepartureDate");
        }

        if (!string.IsNullOrWhiteSpace(command.PaymentStatus))
        {
            where.Add("b.PaymentStatus = @PaymentStatus");
            parameters.Add("PaymentStatus", command.PaymentStatus);
        }

        if (!string.IsNullOrWhiteSpace(command.FolioStatus))
        {
            where.Add("ISNULL(gf.FolioStatus, 'Missing') = @FolioStatus");
            parameters.Add("FolioStatus", command.FolioStatus);
        }

        if (command.BalanceStatus?.Equals("Pending", StringComparison.OrdinalIgnoreCase) == true ||
            command.BalanceStatus?.Equals("Due", StringComparison.OrdinalIgnoreCase) == true)
        {
            where.Add("ISNULL(gf.BalanceAmount, b.BalanceAmount) > 0");
        }
        else if (command.BalanceStatus?.Equals("Settled", StringComparison.OrdinalIgnoreCase) == true ||
                 command.BalanceStatus?.Equals("Ready", StringComparison.OrdinalIgnoreCase) == true)
        {
            where.Add("ISNULL(gf.BalanceAmount, b.BalanceAmount) = 0");
        }

        if (command.RoomTypeId.HasValue)
        {
            where.Add("EXISTS (SELECT 1 FROM dbo.BookingRoomLines brl WHERE brl.BookingId = b.BookingId AND brl.RoomTypeId = @RoomTypeId)");
            parameters.Add("RoomTypeId", command.RoomTypeId.Value);
        }

        if (command.FloorId.HasValue)
        {
            where.Add("rooms.FloorId = @FloorId");
            parameters.Add("FloorId", command.FloorId.Value);
        }

        if (!string.IsNullOrWhiteSpace(command.Search))
        {
            where.Add("""
                (
                    b.BookingNumber LIKE @Search
                    OR LTRIM(RTRIM(CONCAT(ISNULL(g.FirstName, ''), ' ', ISNULL(g.LastName, '')))) LIKE @Search
                    OR COALESCE(g.MobileNumber, g.Phone) LIKE @Search
                    OR rooms.RoomNumbers LIKE @Search
                    OR rooms.BedTypeNames LIKE @Search
                )
                """);
            parameters.Add("Search", $"%{command.Search.Trim()}%");
        }

        parameters.Add("Offset", (Math.Max(1, command.PageNumber) - 1) * Math.Clamp(command.PageSize, 1, 200));
        parameters.Add("PageSize", Math.Clamp(command.PageSize, 1, 200));

        var sql = $"""
            WITH DepartureRows AS
            (
                SELECT
                    b.BookingId,
                    ISNULL(b.BookingNumber, '') AS BookingNumber,
                    LTRIM(RTRIM(CONCAT(ISNULL(g.FirstName, ''), ' ', ISNULL(g.LastName, '')))) AS GuestName,
                    COALESCE(g.MobileNumber, g.Phone) AS MobileNumber,
                    g.Email AS GuestEmail,
                    c.Email AS CustomerEmail,
                    COALESCE(NULLIF(c.Email, ''), NULLIF(g.Email, '')) AS BillingEmail,
                    ISNULL(rooms.RoomNumbers, '') AS RoomNumber,
                    ISNULL(rooms.RoomTypeNames, '') AS RoomTypeName,
                    ISNULL(rooms.BedTypeNames, '') AS BedTypeName,
                    b.CheckInDate,
                    b.CheckoutDate,
                    DATEDIFF(DAY, b.CheckInDate, b.CheckoutDate) AS Nights,
                    ISNULL(gf.TotalChargeAmount, COALESCE(b.GrandTotalAmount, b.TotalAmount, 0)) AS FolioTotal,
                    ISNULL(gf.TotalPaymentAmount, COALESCE(b.PaidAmount, b.AmountPaid, 0)) AS PaidAmount,
                    ISNULL(gf.BalanceAmount, b.BalanceAmount) AS BalanceAmount,
                    ISNULL(b.PaymentStatus, 'Unpaid') AS PaymentStatus,
                    ISNULL(gf.FolioStatus, 'Missing') AS FolioStatus,
                    b.BookingStatus,
                    ISNULL(gf.CurrencyCode, b.CurrencyCode) AS CurrencyCode,
                    CONVERT(varchar(5), ops.DefaultCheckoutTime, 108) AS DefaultCheckoutTimeLocal,
                    b.RowVersion AS BookingRowVersion,
                    gf.RowVersion AS FolioRowVersion,
                    COUNT(1) OVER() AS TotalCount
                FROM dbo.Bookings b
                LEFT JOIN dbo.Guests g ON g.GuestId = b.PrimaryGuestId
                LEFT JOIN dbo.Customers c ON c.CustomerId = b.CustomerId
                OUTER APPLY ({RoomsApplySql()}) rooms
                OUTER APPLY
                (
                    SELECT TOP (1) DefaultCheckoutTime
                    FROM dbo.HotelOperationalSettings
                    WHERE HotelId = b.HotelId
                      AND ISNULL(Status, 'Active') = 'Active'
                    ORDER BY CreatedOnUtc DESC
                ) ops
                OUTER APPLY
                (
                    SELECT TOP 1 *
                    FROM dbo.GuestFolios folio
                    WHERE folio.BookingId = b.BookingId AND folio.FolioType = 'Main'
                    ORDER BY CASE WHEN folio.FolioStatus = 'Open' THEN 0 ELSE 1 END, folio.OpenedOnUtc DESC
                ) gf
                WHERE {string.Join(" AND ", where)}
            )
            SELECT *
            FROM DepartureRows
            ORDER BY CheckoutDate, BookingNumber
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
            """;

        var rows = (await connection.QueryAsync<DepartureSqlRow>(new CommandDefinition(sql, parameters, cancellationToken: cancellationToken))).ToList();
        return new DepartureListResult
        {
            HotelId = command.HotelId,
            DepartureDate = command.DepartureDate,
            Items = rows.Select(Map).ToList(),
            TotalCount = rows.FirstOrDefault()?.TotalCount ?? 0
        };
    }

    public async Task<CheckoutReadinessResult?> GetReadinessAsync(Guid bookingId, Guid actorId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        await EnsureRequiredSetOptionsAsync(connection, cancellationToken);
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);
        try
        {
            var folioId = await EnsureOpenFolioAsync(connection, transaction, bookingId, actorId, cancellationToken);
            if (folioId.HasValue)
            {
                await RecalculateFolioAsync(connection, transaction, folioId.Value, actorId, cancellationToken);
            }

            var row = await LoadReadinessRowAsync(connection, transaction, bookingId, cancellationToken);
            transaction.Commit();
            return row is null ? null : BuildReadiness(row);
        }
        catch
        {
            RollbackQuietly(transaction);
            throw;
        }
    }

    public async Task<InvoicePreviewResult?> PreviewInvoiceAsync(Guid bookingId, InvoiceBillingCommand command, Guid actorId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        await EnsureRequiredSetOptionsAsync(connection, cancellationToken);
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);
        try
        {
            await EnsureOpenFolioAsync(connection, transaction, bookingId, actorId, cancellationToken);
            var row = await LoadReadinessRowAsync(connection, transaction, bookingId, cancellationToken);
            if (row is null)
            {
                transaction.Rollback();
                return null;
            }

            if (!row.FolioId.HasValue)
            {
                throw new CheckoutRepositoryException("Open guest folio was not found.", isConflict: true);
            }

            await RecalculateFolioAsync(connection, transaction, row.FolioId.Value, actorId, cancellationToken);
            row = await LoadReadinessRowAsync(connection, transaction, bookingId, cancellationToken);
            var lines = (await LoadInvoiceLinesAsync(connection, transaction, bookingId, row!.FolioId!.Value, cancellationToken)).ToList();
            var preview = BuildPreview(row, command, lines, "Preview", invoiceId: null, invoiceNumber: null);
            transaction.Commit();
            return preview;
        }
        catch
        {
            RollbackQuietly(transaction);
            throw;
        }
    }

    public async Task<CheckoutResult?> ConfirmCheckoutAsync(CheckoutCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        await EnsureRequiredSetOptionsAsync(connection, cancellationToken);
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);

        try
        {
            var booking = await connection.QuerySingleOrDefaultAsync<BookingForCheckoutSqlRow>(new CommandDefinition(
                """
                SELECT
                    b.BookingId,
                    ISNULL(b.BookingNumber, '') AS BookingNumber,
                    b.HotelId,
                    b.PrimaryGuestId,
                    b.BookingStatus,
                    ISNULL(b.PaymentStatus, 'Unpaid') AS PaymentStatus,
                    b.CheckInDate,
                    b.CheckoutDate,
                    b.CurrencyCode,
                    ISNULL(b.BalanceAmount, 0) AS BalanceAmount,
                    b.RowVersion
                FROM dbo.Bookings b WITH (UPDLOCK, HOLDLOCK)
                WHERE b.BookingId = @BookingId AND ISNULL(b.IsDeleted, 0) = 0;
                """,
                new { command.BookingId },
                transaction,
                cancellationToken: cancellationToken));

            if (booking is null)
            {
                transaction.Rollback();
                return null;
            }

            if (command.BookingRowVersion.Length > 0 && !booking.RowVersion.SequenceEqual(command.BookingRowVersion))
            {
                transaction.Rollback();
                return Conflict("Booking was updated by another user.");
            }

            if (!booking.BookingStatus.Equals("CheckedIn", StringComparison.OrdinalIgnoreCase))
            {
                transaction.Rollback();
                return Conflict("Only checked-in bookings can be checked out.");
            }

            await EnsureOpenFolioAsync(connection, transaction, command.BookingId, command.ActorId, cancellationToken);
            var folio = await connection.QuerySingleOrDefaultAsync<FolioForCheckoutSqlRow>(new CommandDefinition(
                """
                SELECT TOP 1
                    FolioId,
                    FolioNumber,
                    FolioStatus,
                    CurrencyCode,
                    TotalChargeAmount,
                    TotalPaymentAmount,
                    BalanceAmount,
                    RowVersion
                FROM dbo.GuestFolios WITH (UPDLOCK, HOLDLOCK)
                WHERE BookingId = @BookingId AND FolioType = 'Main'
                ORDER BY CASE WHEN FolioStatus = 'Open' THEN 0 ELSE 1 END, OpenedOnUtc DESC;
                """,
                new { command.BookingId },
                transaction,
                cancellationToken: cancellationToken));

            if (folio is null)
            {
                transaction.Rollback();
                return Conflict("Guest folio was not found.");
            }

            if (command.FolioRowVersion.Length > 0 && !folio.RowVersion.SequenceEqual(command.FolioRowVersion))
            {
                transaction.Rollback();
                return Conflict("Guest folio was updated by another user.");
            }

            if (!folio.FolioStatus.Equals("Open", StringComparison.OrdinalIgnoreCase))
            {
                transaction.Rollback();
                return Conflict("Guest folio is not open.");
            }

            var existingInvoiceId = await connection.ExecuteScalarAsync<Guid?>(new CommandDefinition(
                """
                SELECT TOP 1 InvoiceId
                FROM dbo.Invoices WITH (UPDLOCK, HOLDLOCK)
                WHERE BookingId = @BookingId
                  AND FolioId = @FolioId
                  AND InvoiceStatus NOT IN ('Cancelled', 'Voided')
                ORDER BY InvoiceDateUtc DESC;
                """,
                new { command.BookingId, folio.FolioId },
                transaction,
                cancellationToken: cancellationToken));

            if (existingInvoiceId.HasValue)
            {
                transaction.Rollback();
                return Conflict("Invoice has already been generated for this checkout.");
            }

            var totals = await RecalculateFolioAsync(connection, transaction, folio.FolioId, command.ActorId, cancellationToken);
            if (totals.BalanceAmount > 0 && (!command.BalanceAllowed || !command.HasBalanceOverridePermission))
            {
                transaction.Rollback();
                return Conflict("Balance must be settled before checkout.");
            }

            if (command.BalanceAllowed && !command.HasBalanceOverridePermission)
            {
                transaction.Rollback();
                return Conflict("Checkout with balance requires manager permission.");
            }

            var lines = (await LoadInvoiceLinesAsync(connection, transaction, command.BookingId, folio.FolioId, cancellationToken)).ToList();
            if (lines.Count == 0)
            {
                transaction.Rollback();
                return Conflict("Invoice cannot be generated without invoice lines.");
            }

            var refreshed = await LoadReadinessRowAsync(connection, transaction, command.BookingId, cancellationToken);
            var invoiceId = Guid.NewGuid();
            var invoiceNumber = await GenerateInvoiceNumberAsync(connection, transaction, booking.HotelId, cancellationToken);
            var invoiceStatus = totals.BalanceAmount <= 0 ? "Paid" : totals.TotalPaymentAmount > 0 ? "PartiallyPaid" : "Issued";
            var preview = BuildPreview(refreshed!, command, lines, invoiceStatus, invoiceId, invoiceNumber);
            var checkedOutOnUtc = DateTime.UtcNow;
            var checkOutRecordId = Guid.NewGuid();

            await InsertInvoiceAsync(connection, transaction, invoiceId, booking, folio.FolioId, preview, command.ActorId, cancellationToken);
            await InsertInvoiceLinesAsync(connection, transaction, invoiceId, booking.HotelId, command.BookingId, lines, cancellationToken);
            await InsertTaxBreakdownsAsync(connection, transaction, invoiceId, preview.TaxBreakdowns, cancellationToken);
            await InsertCheckoutRecordAsync(connection, transaction, checkOutRecordId, command, booking, folio.FolioId, invoiceId, totals, checkedOutOnUtc, cancellationToken);
            await CloseFolioAsync(connection, transaction, folio.FolioId, command.ActorId, checkedOutOnUtc, cancellationToken);
            await MarkBookingCheckedOutAsync(connection, transaction, booking, totals, command.ActorId, checkedOutOnUtc, cancellationToken);
            await MarkRoomsCheckedOutAsync(connection, transaction, booking.HotelId, booking.BookingId, checkOutRecordId, command.ActorId, checkedOutOnUtc, cancellationToken);
            await InsertBookingStatusHistoryAsync(connection, transaction, booking.BookingId, booking.BookingStatus, "CheckedOut", command.ActorId, "Guest checked out", "Checkout", cancellationToken);

            transaction.Commit();
            return new CheckoutResult
            {
                BookingId = booking.BookingId,
                BookingNumber = booking.BookingNumber,
                BookingStatus = "CheckedOut",
                InvoiceId = invoiceId,
                InvoiceNumber = invoiceNumber,
                InvoiceStatus = invoiceStatus,
                FolioStatus = "Closed",
                RoomStatus = "Vacant",
                HousekeepingStatus = "Dirty",
                CheckedOutOnUtc = checkedOutOnUtc
            };
        }
        catch (SqlException ex)
        {
            RollbackQuietly(transaction);
            throw new CheckoutRepositoryException("Checkout could not be completed.", innerException: ex);
        }
        catch
        {
            RollbackQuietly(transaction);
            throw;
        }
    }

    public async Task<InvoiceDetailResult?> GetInvoiceAsync(Guid invoiceId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        using var multi = await connection.QueryMultipleAsync(new CommandDefinition(
            $"""
            SELECT
                i.InvoiceId AS InvoiceIdValue,
                i.InvoiceId,
                i.InvoiceNumber,
                i.InvoiceType,
                i.InvoiceDateUtc,
                i.BillingTo,
                i.BillingName,
                i.BillingEmail,
                i.BillingPhone,
                i.BillingAddress,
                i.TaxRegistrationNumber,
                i.PlaceOfSupply,
                i.CurrencyCode,
                ISNULL(i.LanguageCode, 'en-IN') AS LanguageCode,
                i.SubTotalAmount,
                i.DiscountAmount,
                i.TaxableAmount,
                i.TaxAmount,
                i.RoundOffAmount,
                i.GrandTotalAmount,
                i.PaidAmount,
                i.BalanceAmount,
                i.InvoiceStatus,
                i.Notes,
                i.FooterText,
                i.HotelId,
                ISNULL(h.HotelName, '') AS HotelName,
                hotelAddress.HotelAddress,
                hotelTax.TaxRegistrationNumber AS HotelTaxNumber,
                i.BookingId,
                ISNULL(b.BookingNumber, '') AS BookingNumber,
                LTRIM(RTRIM(CONCAT(ISNULL(g.FirstName, ''), ' ', ISNULL(g.LastName, '')))) AS GuestName,
                COALESCE(g.MobileNumber, g.Phone) AS MobileNumber,
                rooms.RoomNumbers,
                b.CheckInDate,
                b.CheckoutDate
            FROM dbo.Invoices i
            INNER JOIN dbo.Bookings b ON b.BookingId = i.BookingId
            INNER JOIN dbo.Hotels h ON h.HotelId = i.HotelId
            LEFT JOIN dbo.Guests g ON g.GuestId = b.PrimaryGuestId
            OUTER APPLY ({RoomsApplySql()}) rooms
            OUTER APPLY
            (
                SELECT TOP 1 CONCAT_WS(', ', NULLIF(AddressLine1, ''), NULLIF(AddressLine2, ''), NULLIF(City, ''), NULLIF(State, ''), NULLIF(Country, ''), NULLIF(PostalCode, '')) AS HotelAddress
                FROM dbo.HotelAddresses
                WHERE HotelId = i.HotelId AND ISNULL(IsDeleted, 0) = 0
                ORDER BY IsPrimary DESC, CreatedOnUtc DESC
            ) hotelAddress
            OUTER APPLY
            (
                SELECT TOP 1 TaxRegistrationNumber
                FROM dbo.HotelTaxRegistrations
                WHERE HotelId = i.HotelId AND ISNULL(IsDeleted, 0) = 0 AND Status = 'Active'
                ORDER BY IsDefault DESC, CreatedOnUtc DESC
            ) hotelTax
            WHERE i.InvoiceId = @InvoiceId;

            SELECT
                Id,
                LineType,
                ServiceDate,
                Description,
                Quantity,
                UnitAmount,
                GrossAmount,
                DiscountAmount,
                TaxProfileId,
                TaxPercentage,
                TaxAmount,
                NetAmount,
                DisplayOrder
            FROM dbo.InvoiceLines
            WHERE InvoiceId = @InvoiceId
            ORDER BY DisplayOrder, ServiceDate, CreatedOnUtc;

            SELECT TaxProfileId, TaxName, TaxPercentage, TaxableAmount, TaxAmount
            FROM dbo.InvoiceTaxBreakdowns
            WHERE InvoiceId = @InvoiceId
            ORDER BY TaxPercentage, TaxName;

            SELECT
                bp.Id AS PaymentId,
                bp.ReceiptNumber,
                bp.PaymentType,
                ISNULL(bp.PaymentDirection, 'In') AS PaymentDirection,
                ISNULL(pm.PaymentMethodName, bp.PaymentMode) AS PaymentMethodName,
                COALESCE(bp.PaymentAmount, bp.Amount, 0) AS PaymentAmount,
                bp.PaymentStatus,
                bp.PaidOnUtc,
                bp.TransactionReference
            FROM dbo.BookingPayments bp
            LEFT JOIN dbo.PaymentMethods pm ON pm.Id = bp.PaymentMethodId
            INNER JOIN dbo.Invoices i ON i.BookingId = bp.BookingId
            WHERE i.InvoiceId = @InvoiceId
              AND bp.PaymentStatus = 'Success'
            ORDER BY bp.PaidOnUtc, bp.CreatedOnUtc;
            """,
            new { InvoiceId = invoiceId },
            cancellationToken: cancellationToken));

        var header = await multi.ReadSingleOrDefaultAsync<InvoiceDetailSqlRow>();
        if (header is null) return null;

        var lines = (await multi.ReadAsync<InvoiceLineResult>()).ToList();
        var taxes = (await multi.ReadAsync<InvoiceTaxBreakdownResult>()).ToList();
        var payments = (await multi.ReadAsync<InvoicePaymentResult>()).ToList();
        return MapInvoiceDetail(header, lines, taxes, payments);
    }

    public async Task<InvoiceListResult> GetInvoicesAsync(InvoiceListCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var where = new List<string> { "i.HotelId = @HotelId" };
        var parameters = new DynamicParameters();
        parameters.Add("HotelId", command.HotelId);

        if (command.FromDate.HasValue)
        {
            where.Add("CAST(i.InvoiceDateUtc AS date) >= @FromDate");
            parameters.Add("FromDate", command.FromDate.Value);
        }

        if (command.ToDate.HasValue)
        {
            where.Add("CAST(i.InvoiceDateUtc AS date) <= @ToDate");
            parameters.Add("ToDate", command.ToDate.Value);
        }

        if (!string.IsNullOrWhiteSpace(command.InvoiceStatus))
        {
            where.Add("i.InvoiceStatus = @InvoiceStatus");
            parameters.Add("InvoiceStatus", command.InvoiceStatus);
        }

        if (!string.IsNullOrWhiteSpace(command.BillingTo))
        {
            where.Add("i.BillingTo = @BillingTo");
            parameters.Add("BillingTo", command.BillingTo);
        }

        if (!string.IsNullOrWhiteSpace(command.Search))
        {
            where.Add("""
                (
                    i.InvoiceNumber LIKE @Search
                    OR b.BookingNumber LIKE @Search
                    OR i.BillingName LIKE @Search
                    OR LTRIM(RTRIM(CONCAT(ISNULL(g.FirstName, ''), ' ', ISNULL(g.LastName, '')))) LIKE @Search
                    OR COALESCE(g.MobileNumber, g.Phone) LIKE @Search
                    OR i.TaxRegistrationNumber LIKE @Search
                )
                """);
            parameters.Add("Search", $"%{command.Search.Trim()}%");
        }

        parameters.Add("Offset", (Math.Max(1, command.PageNumber) - 1) * Math.Clamp(command.PageSize, 1, 200));
        parameters.Add("PageSize", Math.Clamp(command.PageSize, 1, 200));
        var whereSql = string.Join(" AND ", where);

        var itemsSql = $"""
            SELECT
                i.InvoiceId,
                i.InvoiceNumber,
                i.BookingId,
                ISNULL(b.BookingNumber, '') AS BookingNumber,
                LTRIM(RTRIM(CONCAT(ISNULL(g.FirstName, ''), ' ', ISNULL(g.LastName, '')))) AS GuestName,
                i.BillingName,
                i.InvoiceDateUtc,
                i.BillingTo,
                i.CurrencyCode,
                ISNULL(i.LanguageCode, 'en-IN') AS LanguageCode,
                i.GrandTotalAmount,
                i.PaidAmount,
                i.BalanceAmount,
                i.InvoiceStatus
            FROM dbo.Invoices i
            INNER JOIN dbo.Bookings b ON b.BookingId = i.BookingId
            LEFT JOIN dbo.Guests g ON g.GuestId = b.PrimaryGuestId
            WHERE {whereSql}
            ORDER BY i.InvoiceDateUtc DESC, i.InvoiceNumber DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
            """;

        var countSql = $"""
            SELECT COUNT(1)
            FROM dbo.Invoices i
            INNER JOIN dbo.Bookings b ON b.BookingId = i.BookingId
            LEFT JOIN dbo.Guests g ON g.GuestId = b.PrimaryGuestId
            WHERE {whereSql};
            """;

        var items = (await connection.QueryAsync<InvoiceListItemResult>(new CommandDefinition(itemsSql, parameters, cancellationToken: cancellationToken))).ToList();
        var total = await connection.ExecuteScalarAsync<int>(new CommandDefinition(countSql, parameters, cancellationToken: cancellationToken));
        return new InvoiceListResult { HotelId = command.HotelId, Items = items, TotalCount = total };
    }

    private static async Task<ReadinessSqlRow?> LoadReadinessRowAsync(IDbConnection connection, IDbTransaction transaction, Guid bookingId, CancellationToken cancellationToken) =>
        await connection.QuerySingleOrDefaultAsync<ReadinessSqlRow>(new CommandDefinition(
            $"""
            SELECT
                b.BookingId,
                ISNULL(b.BookingNumber, '') AS BookingNumber,
                b.BookingStatus,
                ISNULL(b.PaymentStatus, 'Unpaid') AS PaymentStatus,
                b.CheckInDate,
                b.CheckoutDate,
                b.CheckedInOnUtc AS ActualCheckInOnUtc,
                b.CurrencyCode,
                b.RowVersion AS BookingRowVersion,
                gf.FolioId,
                ISNULL(gf.FolioNumber, '') AS FolioNumber,
                ISNULL(gf.FolioStatus, 'Missing') AS FolioStatus,
                gf.RowVersion AS FolioRowVersion,
                ISNULL(gf.TotalRoomChargeAmount, 0) AS RoomCharges,
                ISNULL(gf.TotalExtraChargeAmount, 0) AS ExtraCharges,
                ISNULL(gf.TotalTaxAmount, 0) AS TaxAmount,
                ISNULL(gf.TotalDiscountAmount, 0) AS DiscountAmount,
                ISNULL(gf.TotalChargeAmount, 0) AS TotalCharges,
                ISNULL(gf.TotalPaymentAmount, COALESCE(b.PaidAmount, b.AmountPaid, 0)) AS PaidAmount,
                ISNULL(gf.BalanceAmount, b.BalanceAmount) AS BalanceAmount,
                ISNULL(gf.CurrencyCode, b.CurrencyCode) AS FolioCurrencyCode,
                ISNULL(rooms.RoomNumbers, '') AS RoomNumbers,
                ISNULL(rooms.RoomTypeNames, '') AS RoomTypeNames,
                ISNULL(assignments.AssignedRooms, 0) AS AssignedRooms,
                ISNULL(roomTotals.RequiredRooms, ISNULL(b.TotalRooms, 0)) AS RequiredRooms,
                ISNULL(assignments.OccupiedRooms, 0) AS OccupiedRooms,
                CASE WHEN EXISTS
                (
                    SELECT 1 FROM dbo.Invoices i
                    WHERE i.BookingId = b.BookingId
                      AND i.InvoiceStatus NOT IN ('Cancelled', 'Voided')
                ) THEN CAST(1 AS bit) ELSE CAST(0 AS bit) END AS HasInvoice
            FROM dbo.Bookings b
            OUTER APPLY
            (
                SELECT TOP 1 *
                FROM dbo.GuestFolios folio
                WHERE folio.BookingId = b.BookingId AND folio.FolioType = 'Main'
                ORDER BY CASE WHEN folio.FolioStatus = 'Open' THEN 0 ELSE 1 END, folio.OpenedOnUtc DESC
            ) gf
            OUTER APPLY ({RoomsApplySql()}) rooms
            OUTER APPLY
            (
                SELECT SUM(COALESCE(NULLIF(brl.NumberOfRooms, 0), NULLIF(brl.Rooms, 0), 1)) AS RequiredRooms
                FROM dbo.BookingRoomLines brl
                WHERE brl.BookingId = b.BookingId
                  AND ISNULL(brl.LineStatus, 'Active') <> 'Cancelled'
            ) roomTotals
            OUTER APPLY
            (
                SELECT
                    COUNT(DISTINCT bra.RoomId) AS AssignedRooms,
                    SUM(CASE WHEN r.OccupancyStatus = 'Occupied' THEN 1 ELSE 0 END) AS OccupiedRooms
                FROM dbo.BookingRoomAssignments bra
                INNER JOIN dbo.Rooms r ON r.RoomId = bra.RoomId
                WHERE bra.BookingId = b.BookingId
                  AND bra.AssignmentStatus IN ('Active','Assigned','CheckedIn')
            ) assignments
            WHERE b.BookingId = @BookingId AND ISNULL(b.IsDeleted, 0) = 0;
            """,
            new { BookingId = bookingId },
            transaction,
            cancellationToken: cancellationToken));

    private static async Task<Guid?> EnsureOpenFolioAsync(IDbConnection connection, IDbTransaction transaction, Guid bookingId, Guid actorId, CancellationToken cancellationToken)
    {
        var existing = await connection.ExecuteScalarAsync<Guid?>(new CommandDefinition(
            "SELECT TOP 1 FolioId FROM dbo.GuestFolios WITH (UPDLOCK, HOLDLOCK) WHERE BookingId = @BookingId AND FolioType = 'Main' AND FolioStatus = 'Open';",
            new { BookingId = bookingId },
            transaction,
            cancellationToken: cancellationToken));
        if (existing.HasValue)
        {
            return existing;
        }

        var booking = await connection.QuerySingleOrDefaultAsync<BookingForFolioSqlRow>(new CommandDefinition(
            """
            SELECT
                b.BookingId,
                b.HotelId,
                b.PrimaryGuestId,
                b.BookingNumber,
                b.BookingStatus,
                b.CurrencyCode,
                NULLIF(LTRIM(RTRIM(CONCAT(ISNULL(g.FirstName, ''), ' ', ISNULL(g.LastName, '')))), '') AS GuestName
            FROM dbo.Bookings b WITH (UPDLOCK, HOLDLOCK)
            LEFT JOIN dbo.Guests g ON g.GuestId = b.PrimaryGuestId
            WHERE b.BookingId = @BookingId AND ISNULL(b.IsDeleted, 0) = 0;
            """,
            new { BookingId = bookingId },
            transaction,
            cancellationToken: cancellationToken));
        if (booking is null || !booking.BookingStatus.Equals("CheckedIn", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var folioId = Guid.NewGuid();
        var folioNumber = await GenerateFolioNumberAsync(connection, transaction, booking.HotelId, cancellationToken);
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.GuestFolios
                (FolioId, HotelId, BookingId, PrimaryGuestId, FolioNumber, FolioType, BillingName,
                 CurrencyCode, FolioStatus, CreatedBy, CreatedOnUtc)
            VALUES
                (@FolioId, @HotelId, @BookingId, @PrimaryGuestId, @FolioNumber, 'Main', @BillingName,
                 @CurrencyCode, 'Open', @ActorId, SYSUTCDATETIME());
            """,
            new
            {
                FolioId = folioId,
                booking.HotelId,
                booking.BookingId,
                booking.PrimaryGuestId,
                FolioNumber = folioNumber,
                BillingName = booking.GuestName,
                booking.CurrencyCode,
                ActorId = actorId == Guid.Empty ? (Guid?)null : actorId
            },
            transaction,
            cancellationToken: cancellationToken));
        return folioId;
    }

    private static CheckoutReadinessResult BuildReadiness(ReadinessSqlRow row)
    {
        var issues = new List<CheckoutIssueResult>();
        var warnings = new List<CheckoutIssueResult>();
        var checklist = new List<CheckoutChecklistItemResult>();

        AddChecklist(checklist, "BOOKING_CHECKED_IN", "Booking is checked in", row.BookingStatus.Equals("CheckedIn", StringComparison.OrdinalIgnoreCase));
        if (!row.BookingStatus.Equals("CheckedIn", StringComparison.OrdinalIgnoreCase))
        {
            issues.Add(Issue("BOOKING_NOT_CHECKED_IN", "Only checked-in bookings can be checked out."));
        }

        var hasAssignedRooms = row.AssignedRooms > 0 && row.AssignedRooms >= row.RequiredRooms;
        AddChecklist(checklist, "ROOM_ASSIGNED", "Room is assigned", hasAssignedRooms);
        if (!hasAssignedRooms)
        {
            issues.Add(Issue("ROOM_NOT_ASSIGNED", "All booked rooms must be assigned before checkout."));
        }

        var folioOpen = row.FolioId.HasValue && row.FolioStatus.Equals("Open", StringComparison.OrdinalIgnoreCase);
        AddChecklist(checklist, "FOLIO_OPEN", "Folio is open", folioOpen);
        if (!row.FolioId.HasValue)
        {
            issues.Add(Issue("FOLIO_MISSING", "Guest folio was not found."));
        }
        else if (!folioOpen)
        {
            issues.Add(Issue("FOLIO_NOT_OPEN", "Guest folio must be open before checkout."));
        }

        AddChecklist(checklist, "ROOM_CHARGES_CALCULATED", "Room charges calculated", row.RoomCharges > 0 || row.TotalCharges > 0);
        if (row.TotalCharges <= 0)
        {
            issues.Add(Issue("INVOICE_LINES_EMPTY", "Folio has no charge lines to invoice."));
        }

        AddChecklist(checklist, "EXTRA_CHARGES_REVIEWED", "Extra charges reviewed", true);
        AddChecklist(checklist, "PAYMENTS_REVIEWED", "Payments reviewed", true);
        AddChecklist(checklist, "BALANCE_SETTLED", "Balance amount settled", row.BalanceAmount <= 0, row.BalanceAmount > 0 ? $"Balance amount of {row.BalanceAmount:0.00} is pending." : null);
        if (row.BalanceAmount > 0)
        {
            issues.Add(Issue("BALANCE_PENDING", $"Balance amount of {row.BalanceAmount:0.00} is pending.", canOverride: true, requiredPermission: "checkout.with-balance"));
        }

        AddChecklist(checklist, "INVOICE_DETAILS", "Invoice details completed", true);
        AddChecklist(checklist, "ROOM_KEYS_RETURNED", "Room key returned", true, warning: true);
        AddChecklist(checklist, "HOUSEKEEPING_NOTIFIED", "Housekeeping notified", true);

        if (row.HasInvoice)
        {
            issues.Add(Issue("INVOICE_ALREADY_EXISTS", "Invoice has already been generated for this booking."));
        }

        if (row.PaymentStatus.Equals("RefundDue", StringComparison.OrdinalIgnoreCase))
        {
            warnings.Add(Issue("REFUND_DUE", "Refund is due on this booking.", severity: "Warning"));
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        if (today < row.CheckoutDate)
        {
            warnings.Add(Issue("EARLY_CHECKOUT", "Guest is checking out before the planned checkout date.", severity: "Warning", canOverride: true, requiredPermission: "checkout.early"));
        }
        else if (today > row.CheckoutDate)
        {
            warnings.Add(Issue("OVERDUE_CHECKOUT", "Guest checkout is overdue. Review late checkout charges before confirmation.", severity: "Warning"));
        }

        return new CheckoutReadinessResult
        {
            BookingId = row.BookingId,
            BookingNumber = row.BookingNumber,
            CanCheckout = issues.Count == 0,
            BookingRowVersion = row.BookingRowVersion,
            FolioRowVersion = row.FolioRowVersion ?? [],
            Issues = issues,
            Warnings = warnings,
            Checklist = checklist,
            Summary = new CheckoutSummaryResult
            {
                FolioId = row.FolioId ?? Guid.Empty,
                FolioNumber = row.FolioNumber,
                FolioStatus = row.FolioStatus,
                CurrencyCode = row.FolioCurrencyCode ?? row.CurrencyCode,
                RoomCharges = row.RoomCharges,
                ExtraCharges = row.ExtraCharges,
                TaxAmount = row.TaxAmount,
                DiscountAmount = row.DiscountAmount,
                TotalCharges = row.TotalCharges,
                PaidAmount = row.PaidAmount,
                BalanceAmount = row.BalanceAmount,
                BookingStatus = row.BookingStatus,
                PaymentStatus = row.PaymentStatus,
                RoomNumbers = row.RoomNumbers,
                RoomTypeNames = row.RoomTypeNames,
                CheckInDate = row.CheckInDate,
                CheckoutDate = row.CheckoutDate,
                ActualCheckInOnUtc = row.ActualCheckInOnUtc
            }
        };
    }

    private static async Task<FolioTotalsSqlRow> RecalculateFolioAsync(IDbConnection connection, IDbTransaction transaction, Guid folioId, Guid actorId, CancellationToken cancellationToken) =>
        await connection.QueryFirstAsync<FolioTotalsSqlRow>(new CommandDefinition(
            """
            DECLARE @BookingId UNIQUEIDENTIFIER = (SELECT BookingId FROM dbo.GuestFolios WHERE FolioId = @FolioId);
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
            IF @Payments < 0 SET @Payments = 0;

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
            OUTPUT inserted.TotalChargeAmount, inserted.TotalPaymentAmount, inserted.BalanceAmount, inserted.RowVersion
            WHERE FolioId = @FolioId;
            """,
            new { FolioId = folioId, ActorId = actorId },
            transaction,
            cancellationToken: cancellationToken));

    private static async Task<IReadOnlyList<InvoiceLineResult>> LoadInvoiceLinesAsync(IDbConnection connection, IDbTransaction transaction, Guid bookingId, Guid folioId, CancellationToken cancellationToken)
    {
        var rows = (await connection.QueryAsync<InvoiceLineResult>(new CommandDefinition(
            """
            SELECT
                bdr.BookingDailyRateId AS BookingDailyRateId,
                CAST(NULL AS uniqueidentifier) AS FolioChargeId,
                'RoomCharge' AS LineType,
                bdr.StayDate AS ServiceDate,
                CONCAT(ISNULL(rt.RoomTypeName, ISNULL(brl.RoomTypeNameSnapshot, 'Room')), ' - ', CONVERT(varchar(11), bdr.StayDate, 106)) AS Description,
                CAST(1 AS decimal(10,2)) AS Quantity,
                room_amounts.GrossAmount AS UnitAmount,
                room_amounts.GrossAmount AS GrossAmount,
                ISNULL(bdr.DiscountAmount, 0) AS DiscountAmount,
                bdr.TaxProfileId,
                ISNULL(tp.TaxProfileName, CASE WHEN ISNULL(bdr.TaxPercentage, 0) = 0 THEN 'No Tax' ELSE CONCAT('Tax ', FORMAT(bdr.TaxPercentage, '0.####'), '%') END) AS TaxName,
                ISNULL(bdr.TaxPercentage, 0) AS TaxPercentage,
                ISNULL(bdr.TaxAmount, 0) AS TaxAmount,
                ISNULL(bdr.TotalAmount, 0) AS NetAmount,
                ROW_NUMBER() OVER (ORDER BY bdr.StayDate, bdr.BookingDailyRateId) AS DisplayOrder
            FROM dbo.BookingDailyRates bdr
            LEFT JOIN dbo.BookingRoomLines brl ON brl.BookingId = bdr.BookingId AND COALESCE(brl.Id, brl.BookingRoomLineId) = bdr.BookingRoomLineId
            LEFT JOIN dbo.RoomTypes rt ON rt.RoomTypeId = brl.RoomTypeId
            LEFT JOIN dbo.TaxProfiles tp ON tp.Id = bdr.TaxProfileId
            CROSS APPLY
            (
                SELECT CAST(
                    CASE
                        WHEN ISNULL(bdr.TotalAmount, 0) - ISNULL(bdr.TaxAmount, 0) + ISNULL(bdr.DiscountAmount, 0) < 0 THEN 0
                        ELSE ISNULL(bdr.TotalAmount, 0) - ISNULL(bdr.TaxAmount, 0) + ISNULL(bdr.DiscountAmount, 0)
                    END AS decimal(18,2)) AS GrossAmount
            ) room_amounts
            WHERE bdr.BookingId = @BookingId

            UNION ALL

            SELECT
                CAST(NULL AS uniqueidentifier) AS BookingDailyRateId,
                fc.Id AS FolioChargeId,
                'ExtraCharge' AS LineType,
                fc.ServiceDate,
                fc.Description,
                fc.Quantity,
                fc.UnitAmount,
                fc.GrossAmount,
                fc.DiscountAmount,
                fc.TaxProfileId,
                ISNULL(tp.TaxProfileName, CASE WHEN ISNULL(fc.TaxPercentage, 0) = 0 THEN 'No Tax' ELSE CONCAT('Tax ', FORMAT(fc.TaxPercentage, '0.####'), '%') END) AS TaxName,
                fc.TaxPercentage,
                fc.TaxAmount,
                fc.NetAmount,
                1000 + ROW_NUMBER() OVER (ORDER BY ISNULL(fc.ServiceDate, CAST(fc.ChargeDateUtc AS date)), fc.ChargeDateUtc, fc.Id) AS DisplayOrder
            FROM dbo.FolioCharges fc
            LEFT JOIN dbo.TaxProfiles tp ON tp.Id = fc.TaxProfileId
            WHERE fc.FolioId = @FolioId
              AND fc.ChargeStatus = 'Posted'
            ORDER BY DisplayOrder, ServiceDate;
            """,
            new { BookingId = bookingId, FolioId = folioId },
            transaction,
            cancellationToken: cancellationToken))).ToList();

        return rows;
    }

    private static InvoicePreviewResult BuildPreview(ReadinessSqlRow row, InvoiceBillingCommand command, IReadOnlyList<InvoiceLineResult> lines, string invoiceStatus, Guid? invoiceId, string? invoiceNumber)
    {
        var subtotal = Money(lines.Sum(line => line.GrossAmount));
        var discount = Money(lines.Sum(line => line.DiscountAmount));
        var tax = Money(lines.Sum(line => line.TaxAmount));
        var grandTotal = Money(lines.Sum(line => line.NetAmount));
        var taxable = Money(Math.Max(0, subtotal - discount));
        var paid = Money(row.PaidAmount);
        var balance = Money(Math.Max(0, grandTotal - paid));
        var breakdowns = lines
            .GroupBy(line => new { line.TaxProfileId, line.TaxName, line.TaxPercentage })
            .Select(group => new InvoiceTaxBreakdownResult
            {
                TaxProfileId = group.Key.TaxProfileId,
                TaxName = string.IsNullOrWhiteSpace(group.Key.TaxName) ? "No Tax" : group.Key.TaxName,
                TaxPercentage = group.Key.TaxPercentage,
                TaxableAmount = Money(group.Sum(line => Math.Max(0, line.GrossAmount - line.DiscountAmount))),
                TaxAmount = Money(group.Sum(line => line.TaxAmount))
            })
            .Where(item => item.TaxableAmount > 0 || item.TaxAmount > 0)
            .OrderBy(item => item.TaxPercentage)
            .ThenBy(item => item.TaxName)
            .ToList();

        return new InvoicePreviewResult
        {
            BookingRowVersion = row.BookingRowVersion,
            FolioRowVersion = row.FolioRowVersion ?? [],
            InvoiceId = invoiceId,
            InvoiceNumber = invoiceNumber,
            InvoiceType = command.InvoiceType,
            BillingTo = command.BillingTo,
            BillingName = command.BillingName,
            BillingEmail = command.BillingEmail,
            BillingPhone = command.BillingPhone,
            BillingAddress = command.BillingAddress,
            TaxRegistrationNumber = command.TaxRegistrationNumber,
            PlaceOfSupply = command.PlaceOfSupply,
            InvoiceDateUtc = command.InvoiceDateUtc ?? DateTime.UtcNow,
            CurrencyCode = row.FolioCurrencyCode ?? row.CurrencyCode,
            LanguageCode = string.IsNullOrWhiteSpace(command.LanguageCode) ? "en-IN" : command.LanguageCode,
            SubTotalAmount = subtotal,
            DiscountAmount = discount,
            TaxableAmount = taxable,
            TaxAmount = tax,
            RoundOffAmount = 0,
            GrandTotalAmount = grandTotal,
            PaidAmount = paid,
            BalanceAmount = balance,
            InvoiceStatus = invoiceStatus,
            Notes = command.Notes,
            FooterText = command.FooterText,
            Lines = lines,
            TaxBreakdowns = breakdowns
        };
    }

    private static async Task<string> GenerateInvoiceNumberAsync(IDbConnection connection, IDbTransaction transaction, Guid hotelId, CancellationToken cancellationToken)
    {
        if (!await TableExistsAsync(connection, "HotelNumberSequences", cancellationToken, transaction))
        {
            return $"INV-{DateTime.UtcNow:yyyy}-{DateTime.UtcNow:MMddHHmmssfff}";
        }

        var row = await connection.QuerySingleOrDefaultAsync<SequenceSqlRow>(new CommandDefinition(
            """
            SELECT TOP 1
                Id,
                ISNULL(Prefix, 'INV') AS Prefix,
                ISNULL(CurrentNumber, 0) + 1 AS NextNumber,
                ISNULL(NumberLength, 6) AS NumberLength
            FROM dbo.HotelNumberSequences WITH (UPDLOCK, HOLDLOCK)
            WHERE HotelId = @HotelId
              AND SequenceType = 'Invoice'
              AND Status = 'Active'
            ORDER BY CreatedOnUtc DESC;
            """,
            new { HotelId = hotelId },
            transaction,
            cancellationToken: cancellationToken));

        if (row is null)
        {
            return $"INV-{DateTime.UtcNow:yyyy}-{DateTime.UtcNow:MMddHHmmssfff}";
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

    private static async Task<string> GenerateFolioNumberAsync(IDbConnection connection, IDbTransaction transaction, Guid hotelId, CancellationToken cancellationToken)
    {
        if (!await TableExistsAsync(connection, "HotelNumberSequences", cancellationToken, transaction))
        {
            return $"FOL-{DateTime.UtcNow:yyyy}-{DateTime.UtcNow:MMddHHmmssfff}";
        }

        var row = await connection.QuerySingleOrDefaultAsync<SequenceSqlRow>(new CommandDefinition(
            """
            SELECT TOP 1
                Id,
                ISNULL(Prefix, 'FOL') AS Prefix,
                ISNULL(CurrentNumber, 0) + 1 AS NextNumber,
                ISNULL(NumberLength, 6) AS NumberLength
            FROM dbo.HotelNumberSequences WITH (UPDLOCK, HOLDLOCK)
            WHERE HotelId = @HotelId
              AND SequenceType = 'Folio'
              AND Status = 'Active'
            ORDER BY CreatedOnUtc DESC;
            """,
            new { HotelId = hotelId },
            transaction,
            cancellationToken: cancellationToken));

        if (row is null)
        {
            return $"FOL-{DateTime.UtcNow:yyyy}-{DateTime.UtcNow:MMddHHmmssfff}";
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

    private static async Task InsertInvoiceAsync(IDbConnection connection, IDbTransaction transaction, Guid invoiceId, BookingForCheckoutSqlRow booking, Guid folioId, InvoicePreviewResult preview, Guid actorId, CancellationToken cancellationToken) =>
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.Invoices
                (InvoiceId, HotelId, BookingId, FolioId, InvoiceNumber, InvoiceType, InvoiceDateUtc, BillingTo, BillingName,
                 BillingEmail, BillingPhone, BillingAddress, TaxRegistrationNumber, PlaceOfSupply, CurrencyCode,
                 LanguageCode,
                 SubTotalAmount, DiscountAmount, TaxableAmount, TaxAmount, RoundOffAmount, GrandTotalAmount,
                 PaidAmount, BalanceAmount, InvoiceStatus, Notes, FooterText, CreatedBy, CreatedOnUtc)
            VALUES
                (@InvoiceId, @HotelId, @BookingId, @FolioId, @InvoiceNumber, @InvoiceType, @InvoiceDateUtc, @BillingTo, @BillingName,
                 @BillingEmail, @BillingPhone, @BillingAddress, @TaxRegistrationNumber, @PlaceOfSupply, @CurrencyCode,
                 @LanguageCode,
                 @SubTotalAmount, @DiscountAmount, @TaxableAmount, @TaxAmount, @RoundOffAmount, @GrandTotalAmount,
                 @PaidAmount, @BalanceAmount, @InvoiceStatus, @Notes, @FooterText, @ActorId, SYSUTCDATETIME());
            """,
            new
            {
                InvoiceId = invoiceId,
                booking.HotelId,
                booking.BookingId,
                FolioId = folioId,
                preview.InvoiceNumber,
                preview.InvoiceType,
                preview.InvoiceDateUtc,
                preview.BillingTo,
                preview.BillingName,
                preview.BillingEmail,
                preview.BillingPhone,
                preview.BillingAddress,
                preview.TaxRegistrationNumber,
                preview.PlaceOfSupply,
                preview.CurrencyCode,
                preview.LanguageCode,
                preview.SubTotalAmount,
                preview.DiscountAmount,
                preview.TaxableAmount,
                preview.TaxAmount,
                preview.RoundOffAmount,
                preview.GrandTotalAmount,
                preview.PaidAmount,
                preview.BalanceAmount,
                preview.InvoiceStatus,
                preview.Notes,
                preview.FooterText,
                ActorId = actorId
            },
            transaction,
            cancellationToken: cancellationToken));

    private static async Task InsertInvoiceLinesAsync(IDbConnection connection, IDbTransaction transaction, Guid invoiceId, Guid hotelId, Guid bookingId, IReadOnlyList<InvoiceLineResult> lines, CancellationToken cancellationToken)
    {
        foreach (var line in lines)
        {
            await connection.ExecuteAsync(new CommandDefinition(
                """
                INSERT INTO dbo.InvoiceLines
                    (Id, InvoiceId, HotelId, BookingId, BookingDailyRateId, FolioChargeId, LineType, ServiceDate, Description,
                     Quantity, UnitAmount, GrossAmount, DiscountAmount, TaxProfileId, TaxPercentage, TaxAmount, NetAmount, DisplayOrder)
                VALUES
                    (@Id, @InvoiceId, @HotelId, @BookingId, @BookingDailyRateId, @FolioChargeId, @LineType, @ServiceDate, @Description,
                     @Quantity, @UnitAmount, @GrossAmount, @DiscountAmount, @TaxProfileId, @TaxPercentage, @TaxAmount, @NetAmount, @DisplayOrder);
                """,
                new
                {
                    Id = Guid.NewGuid(),
                    InvoiceId = invoiceId,
                    HotelId = hotelId,
                    BookingId = bookingId,
                    line.BookingDailyRateId,
                    line.FolioChargeId,
                    line.LineType,
                    line.ServiceDate,
                    line.Description,
                    line.Quantity,
                    line.UnitAmount,
                    line.GrossAmount,
                    line.DiscountAmount,
                    line.TaxProfileId,
                    line.TaxPercentage,
                    line.TaxAmount,
                    line.NetAmount,
                    line.DisplayOrder
                },
                transaction,
                cancellationToken: cancellationToken));
        }
    }

    private static async Task InsertTaxBreakdownsAsync(IDbConnection connection, IDbTransaction transaction, Guid invoiceId, IReadOnlyList<InvoiceTaxBreakdownResult> taxes, CancellationToken cancellationToken)
    {
        foreach (var tax in taxes)
        {
            await connection.ExecuteAsync(new CommandDefinition(
                """
                INSERT INTO dbo.InvoiceTaxBreakdowns
                    (Id, InvoiceId, TaxProfileId, TaxName, TaxPercentage, TaxableAmount, TaxAmount)
                VALUES
                    (NEWID(), @InvoiceId, @TaxProfileId, @TaxName, @TaxPercentage, @TaxableAmount, @TaxAmount);
                """,
                new
                {
                    InvoiceId = invoiceId,
                    tax.TaxProfileId,
                    tax.TaxName,
                    tax.TaxPercentage,
                    tax.TaxableAmount,
                    tax.TaxAmount
                },
                transaction,
                cancellationToken: cancellationToken));
        }
    }

    private static async Task InsertCheckoutRecordAsync(IDbConnection connection, IDbTransaction transaction, Guid checkOutRecordId, CheckoutCommand command, BookingForCheckoutSqlRow booking, Guid folioId, Guid invoiceId, FolioTotalsSqlRow totals, DateTime checkedOutOnUtc, CancellationToken cancellationToken) =>
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.CheckOutRecords
                (Id, BookingId, HotelId, FolioId, InvoiceId, PrimaryGuestId, ActualCheckoutOnUtc, CheckedOutBy,
                 BalanceSettled, BalanceAllowed, BalanceAllowedBy, BalanceAllowedReason, RoomKeysReturned,
                 MiniBarChecked, HousekeepingNotified, Remarks, Status, CreatedBy, CreatedOnUtc)
            VALUES
                (@CheckOutRecordId, @BookingId, @HotelId, @FolioId, @InvoiceId, @PrimaryGuestId, @ActualCheckoutOnUtc, @ActorId,
                 @BalanceSettled, @BalanceAllowed, @BalanceAllowedBy, @BalanceAllowedReason, @RoomKeysReturned,
                 @MiniBarChecked, @HousekeepingNotified, @Remarks, 'Active', @ActorId, SYSUTCDATETIME());
            """,
            new
            {
                CheckOutRecordId = checkOutRecordId,
                booking.BookingId,
                booking.HotelId,
                FolioId = folioId,
                InvoiceId = invoiceId,
                booking.PrimaryGuestId,
                ActualCheckoutOnUtc = checkedOutOnUtc,
                ActorId = command.ActorId,
                BalanceSettled = totals.BalanceAmount <= 0,
                command.BalanceAllowed,
                BalanceAllowedBy = command.BalanceAllowed ? command.ActorId : (Guid?)null,
                command.BalanceAllowedReason,
                command.RoomKeysReturned,
                command.MiniBarChecked,
                command.HousekeepingNotified,
                command.Remarks
            },
            transaction,
            cancellationToken: cancellationToken));

    private static async Task CloseFolioAsync(IDbConnection connection, IDbTransaction transaction, Guid folioId, Guid actorId, DateTime closedOnUtc, CancellationToken cancellationToken) =>
        await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE dbo.GuestFolios
            SET FolioStatus = 'Closed',
                ClosedOnUtc = @ClosedOnUtc,
                ModifiedBy = @ActorId,
                ModifiedOnUtc = SYSUTCDATETIME()
            WHERE FolioId = @FolioId;
            """,
            new { FolioId = folioId, ActorId = actorId, ClosedOnUtc = closedOnUtc },
            transaction,
            cancellationToken: cancellationToken));

    private static async Task MarkBookingCheckedOutAsync(IDbConnection connection, IDbTransaction transaction, BookingForCheckoutSqlRow booking, FolioTotalsSqlRow totals, Guid actorId, DateTime checkedOutOnUtc, CancellationToken cancellationToken)
    {
        var paymentStatus = totals.BalanceAmount <= 0 ? "Paid" : totals.TotalPaymentAmount > 0 ? "PartiallyPaid" : "Unpaid";
        await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE dbo.Bookings
            SET BookingStatus = 'CheckedOut',
                CheckedOutOnUtc = @CheckedOutOnUtc,
                PaidAmount = @PaidAmount,
                BalanceAmount = @BalanceAmount,
                PaymentStatus = @PaymentStatus,
                ModifiedBy = @ActorId,
                ModifiedOnUtc = SYSUTCDATETIME()
            WHERE BookingId = @BookingId;
            """,
            new
            {
                booking.BookingId,
                CheckedOutOnUtc = checkedOutOnUtc,
                PaidAmount = totals.TotalPaymentAmount,
                totals.BalanceAmount,
                PaymentStatus = paymentStatus,
                ActorId = actorId
            },
            transaction,
            cancellationToken: cancellationToken));
    }

    private static async Task MarkRoomsCheckedOutAsync(IDbConnection connection, IDbTransaction transaction, Guid hotelId, Guid bookingId, Guid checkOutRecordId, Guid actorId, DateTime checkedOutOnUtc, CancellationToken cancellationToken)
    {
        await connection.ExecuteAsync(new CommandDefinition(
            """
            ;WITH CheckoutRooms AS
            (
                SELECT DISTINCT r.RoomId,
                       r.OccupancyStatus,
                       r.HousekeepingStatus,
                       r.MaintenanceStatus,
                       r.OperationalStatus,
                       r.IsAvailableForBooking
                FROM dbo.BookingRoomAssignments bra
                INNER JOIN dbo.Rooms r ON r.RoomId = bra.RoomId
                WHERE bra.BookingId = @BookingId
                  AND bra.AssignmentStatus IN ('Active','Assigned','CheckedIn')
            )
            INSERT INTO dbo.RoomStatusHistory
                (Id, RoomId, PreviousOccupancyStatus, NewOccupancyStatus, PreviousHousekeepingStatus, NewHousekeepingStatus,
                 PreviousMaintenanceStatus, NewMaintenanceStatus, PreviousOperationalStatus, NewOperationalStatus,
                 PreviousIsAvailableForBooking, NewIsAvailableForBooking, EffectiveFrom, Reason, OverrideAllowed, CreatedBy, CreatedOnUtc, CorrelationId)
            SELECT
                NEWID(), RoomId, OccupancyStatus, 'Vacant', HousekeepingStatus, 'Dirty',
                MaintenanceStatus, MaintenanceStatus, OperationalStatus, OperationalStatus,
                IsAvailableForBooking, IsAvailableForBooking, CAST(@CheckedOutOnUtc AS date), 'Guest checked out',
                0, @ActorId, @CheckedOutOnUtc, CONVERT(nvarchar(36), @BookingId)
            FROM CheckoutRooms;

            UPDATE bra
            SET AssignmentStatus = 'CheckedOut',
                ReleasedOnUtc = @CheckedOutOnUtc,
                ReleasedBy = @ActorId,
                ReleaseReason = 'Guest checked out',
                ModifiedBy = @ActorId,
                ModifiedOnUtc = SYSUTCDATETIME()
            FROM dbo.BookingRoomAssignments bra
            WHERE bra.BookingId = @BookingId
              AND bra.AssignmentStatus IN ('Active','Assigned','CheckedIn');

            UPDATE r
            SET OccupancyStatus = 'Vacant',
                HousekeepingStatus = 'Dirty',
                ModifiedBy = @ActorId,
                ModifiedOnUtc = SYSUTCDATETIME()
            FROM dbo.Rooms r
            WHERE EXISTS
            (
                SELECT 1
                FROM dbo.BookingRoomAssignments bra
                WHERE bra.BookingId = @BookingId
                  AND bra.RoomId = r.RoomId
                  AND bra.AssignmentStatus = 'CheckedOut'
            );

            INSERT INTO dbo.HousekeepingTasks
                (Id, HotelId, RoomId, BookingId, CheckOutRecordId, TaskNumber, TaskType, Priority, TaskStatus,
                 ScheduledDate, Remarks, CreatedBy, CreatedOnUtc)
            SELECT
                NEWID(),
                @HotelId,
                r.RoomId,
                @BookingId,
                @CheckOutRecordId,
                CONCAT('HK-', CONVERT(char(8), @CheckedOutOnUtc, 112), '-', RIGHT(REPLACE(CONVERT(varchar(36), @CheckOutRecordId), '-', ''), 8), '-', RIGHT(REPLACE(CONVERT(varchar(36), r.RoomId), '-', ''), 8)),
                'CheckoutCleaning',
                'Normal',
                'Pending',
                CAST(@CheckedOutOnUtc AS date),
                'Created automatically after checkout.',
                @ActorId,
                @CheckedOutOnUtc
            FROM dbo.Rooms r
            WHERE EXISTS
            (
                SELECT 1
                FROM dbo.BookingRoomAssignments bra
                WHERE bra.BookingId = @BookingId
                  AND bra.RoomId = r.RoomId
                  AND bra.AssignmentStatus = 'CheckedOut'
            )
              AND NOT EXISTS
            (
                SELECT 1
                FROM dbo.HousekeepingTasks existing
                WHERE existing.BookingId = @BookingId
                  AND existing.RoomId = r.RoomId
                  AND existing.TaskType = 'CheckoutCleaning'
                  AND existing.TaskStatus <> 'Cancelled'
            );
            """,
            new { HotelId = hotelId, BookingId = bookingId, CheckOutRecordId = checkOutRecordId, ActorId = actorId, CheckedOutOnUtc = checkedOutOnUtc },
            transaction,
            cancellationToken: cancellationToken));
    }

    private static async Task InsertBookingStatusHistoryAsync(IDbConnection connection, IDbTransaction transaction, Guid bookingId, string oldStatus, string newStatus, Guid actorUserId, string reason, string sourceAction, CancellationToken cancellationToken)
    {
        var availableColumns = await TableColumnsAsync(connection, "BookingStatusHistories", cancellationToken, transaction);
        if (availableColumns.Count == 0) return;

        var columns = new List<string>();
        var values = new List<string>();
        AddInsert(availableColumns, columns, values, "BookingStatusHistoryId", "NEWID()");
        AddInsert(availableColumns, columns, values, "Id", "NEWID()");
        AddInsert(availableColumns, columns, values, "BookingId", "@BookingId");
        AddInsert(availableColumns, columns, values, "FromStatus", "@FromStatus");
        AddInsert(availableColumns, columns, values, "ToStatus", "@ToStatus");
        AddInsert(availableColumns, columns, values, "Reason", "@Reason");
        AddInsert(availableColumns, columns, values, "Remarks", "@Reason");
        AddInsert(availableColumns, columns, values, "ChangedBy", "@ActorUserId");
        AddInsert(availableColumns, columns, values, "ChangedOnUtc", "SYSUTCDATETIME()");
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
                BookingId = bookingId,
                FromStatus = oldStatus,
                ToStatus = newStatus,
                ActorUserId = actorUserId,
                Reason = reason,
                SourceAction = sourceAction
            },
            transaction,
            cancellationToken: cancellationToken));
    }

    private static InvoiceDetailResult MapInvoiceDetail(InvoiceDetailSqlRow row, IReadOnlyList<InvoiceLineResult> lines, IReadOnlyList<InvoiceTaxBreakdownResult> taxes, IReadOnlyList<InvoicePaymentResult> payments) => new()
    {
        InvoiceId = row.InvoiceId,
        InvoiceIdValue = row.InvoiceIdValue,
        InvoiceNumber = row.InvoiceNumber,
        InvoiceType = row.InvoiceType,
        BillingTo = row.BillingTo,
        BillingName = row.BillingName,
        BillingEmail = row.BillingEmail,
        BillingPhone = row.BillingPhone,
        BillingAddress = row.BillingAddress,
        TaxRegistrationNumber = row.TaxRegistrationNumber,
        PlaceOfSupply = row.PlaceOfSupply,
        InvoiceDateUtc = row.InvoiceDateUtc,
        CurrencyCode = row.CurrencyCode,
        LanguageCode = row.LanguageCode,
        SubTotalAmount = row.SubTotalAmount,
        DiscountAmount = row.DiscountAmount,
        TaxableAmount = row.TaxableAmount,
        TaxAmount = row.TaxAmount,
        RoundOffAmount = row.RoundOffAmount,
        GrandTotalAmount = row.GrandTotalAmount,
        PaidAmount = row.PaidAmount,
        BalanceAmount = row.BalanceAmount,
        InvoiceStatus = row.InvoiceStatus,
        Notes = row.Notes,
        FooterText = row.FooterText,
        Lines = lines,
        TaxBreakdowns = taxes,
        HotelId = row.HotelId,
        HotelName = row.HotelName,
        HotelAddress = row.HotelAddress,
        HotelTaxNumber = row.HotelTaxNumber,
        BookingId = row.BookingId,
        BookingNumber = row.BookingNumber,
        GuestName = row.GuestName,
        MobileNumber = row.MobileNumber,
        RoomNumbers = row.RoomNumbers,
        CheckInDate = row.CheckInDate,
        CheckoutDate = row.CheckoutDate,
        Payments = payments
    };

    private static DepartureListItemResult Map(DepartureSqlRow row) => new()
    {
        BookingId = row.BookingId,
        BookingNumber = row.BookingNumber,
        GuestName = string.IsNullOrWhiteSpace(row.GuestName) ? "Guest" : row.GuestName,
        MobileNumber = row.MobileNumber,
        GuestEmail = row.GuestEmail,
        CustomerEmail = row.CustomerEmail,
        BillingEmail = row.BillingEmail,
        RoomNumber = row.RoomNumber,
        RoomTypeName = row.RoomTypeName,
        BedTypeName = row.BedTypeName,
        CheckInDate = row.CheckInDate,
        CheckoutDate = row.CheckoutDate,
        Nights = row.Nights,
        FolioTotal = row.FolioTotal,
        PaidAmount = row.PaidAmount,
        BalanceAmount = row.BalanceAmount,
        PaymentStatus = row.PaymentStatus,
        FolioStatus = row.FolioStatus,
        BookingStatus = row.BookingStatus,
        CurrencyCode = row.CurrencyCode,
        DefaultCheckoutTimeLocal = row.DefaultCheckoutTimeLocal,
        BookingRowVersion = row.BookingRowVersion,
        FolioRowVersion = row.FolioRowVersion ?? []
    };

    private static CheckoutResult Conflict(string message) => new() { Conflict = true, Message = message };

    private static void AddChecklist(ICollection<CheckoutChecklistItemResult> checklist, string code, string label, bool passed, string? message = null, bool warning = false) =>
        checklist.Add(new CheckoutChecklistItemResult
        {
            Code = code,
            Label = label,
            Status = passed ? "Passed" : warning ? "Warning" : "Failed",
            Message = message
        });

    private static CheckoutIssueResult Issue(string code, string message, string severity = "Error", bool canOverride = false, string? requiredPermission = null) => new()
    {
        Code = code,
        Message = message,
        Severity = severity,
        CanOverride = canOverride,
        RequiredPermission = requiredPermission
    };

    private static string RoomsApplySql() =>
        """
        SELECT
            STRING_AGG(r.RoomNumber, ', ') AS RoomNumbers,
            STRING_AGG(rt.RoomTypeName, ', ') AS RoomTypeNames,
            STRING_AGG(bt.BedTypeName, ', ') AS BedTypeNames,
            MIN(r.FloorId) AS FloorId
        FROM
        (
            SELECT bra.RoomId
            FROM dbo.BookingRoomAssignments bra
            WHERE bra.BookingId = b.BookingId
              AND bra.AssignmentStatus IN ('Active','Assigned','CheckedIn','CheckedOut')
            UNION
            SELECT brl.RoomId
            FROM dbo.BookingRoomLines brl
            WHERE brl.BookingId = b.BookingId
              AND brl.RoomId IS NOT NULL
              AND ISNULL(brl.LineStatus, 'Active') <> 'Cancelled'
        ) assignedRooms
        INNER JOIN dbo.Rooms r ON r.RoomId = assignedRooms.RoomId
        LEFT JOIN dbo.RoomTypes rt ON rt.RoomTypeId = r.RoomTypeId
        LEFT JOIN dbo.BedTypes bt ON bt.Id = r.BedTypeId
        """;

    private static decimal Money(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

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
        var columns = await connection.QueryAsync<string>(new CommandDefinition(
            """
            SELECT c.name
            FROM sys.columns c
            WHERE c.object_id = OBJECT_ID(@FullName, 'U');
            """,
            new { FullName = $"dbo.{tableName}" },
            transaction,
            cancellationToken: cancellationToken));
        return columns.ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    private static void AddInsert(HashSet<string> availableColumns, List<string> insertColumns, List<string> values, string column, string value)
    {
        if (!availableColumns.Contains(column)) return;
        insertColumns.Add(column);
        values.Add(value);
    }

    private static Task EnsureRequiredSetOptionsAsync(IDbConnection connection, CancellationToken cancellationToken) =>
        connection.ExecuteAsync(new CommandDefinition(
            """
            SET QUOTED_IDENTIFIER ON;
            SET ANSI_NULLS ON;
            SET ANSI_PADDING ON;
            SET ANSI_WARNINGS ON;
            SET ARITHABORT ON;
            SET CONCAT_NULL_YIELDS_NULL ON;
            SET NUMERIC_ROUNDABORT OFF;
            """,
            cancellationToken: cancellationToken));

    private static void RollbackQuietly(IDbTransaction transaction)
    {
        try
        {
            transaction.Rollback();
        }
        catch
        {
            // Preserve the original exception.
        }
    }

    private sealed class DepartureSqlRow
    {
        public Guid BookingId { get; set; }
        public string BookingNumber { get; set; } = string.Empty;
        public string GuestName { get; set; } = string.Empty;
        public string? MobileNumber { get; set; }
        public string? GuestEmail { get; set; }
        public string? CustomerEmail { get; set; }
        public string? BillingEmail { get; set; }
        public string RoomNumber { get; set; } = string.Empty;
        public string RoomTypeName { get; set; } = string.Empty;
        public string BedTypeName { get; set; } = string.Empty;
        public DateOnly CheckInDate { get; set; }
        public DateOnly CheckoutDate { get; set; }
        public int Nights { get; set; }
        public decimal FolioTotal { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal BalanceAmount { get; set; }
        public string PaymentStatus { get; set; } = string.Empty;
        public string FolioStatus { get; set; } = string.Empty;
        public string BookingStatus { get; set; } = string.Empty;
        public string CurrencyCode { get; set; } = "INR";
        public string? DefaultCheckoutTimeLocal { get; set; }
        public byte[] BookingRowVersion { get; set; } = [];
        public byte[]? FolioRowVersion { get; set; }
        public int TotalCount { get; set; }
    }

    private sealed class ReadinessSqlRow
    {
        public Guid BookingId { get; set; }
        public string BookingNumber { get; set; } = string.Empty;
        public string BookingStatus { get; set; } = string.Empty;
        public string PaymentStatus { get; set; } = string.Empty;
        public DateOnly CheckInDate { get; set; }
        public DateOnly CheckoutDate { get; set; }
        public DateTime? ActualCheckInOnUtc { get; set; }
        public string CurrencyCode { get; set; } = "INR";
        public byte[] BookingRowVersion { get; set; } = [];
        public Guid? FolioId { get; set; }
        public string FolioNumber { get; set; } = string.Empty;
        public string FolioStatus { get; set; } = "Missing";
        public byte[]? FolioRowVersion { get; set; }
        public decimal RoomCharges { get; set; }
        public decimal ExtraCharges { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal TotalCharges { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal BalanceAmount { get; set; }
        public string? FolioCurrencyCode { get; set; }
        public string RoomNumbers { get; set; } = string.Empty;
        public string RoomTypeNames { get; set; } = string.Empty;
        public int AssignedRooms { get; set; }
        public int RequiredRooms { get; set; }
        public int OccupiedRooms { get; set; }
        public bool HasInvoice { get; set; }
    }

    private sealed class BookingForCheckoutSqlRow
    {
        public Guid BookingId { get; set; }
        public string BookingNumber { get; set; } = string.Empty;
        public Guid HotelId { get; set; }
        public Guid? PrimaryGuestId { get; set; }
        public string BookingStatus { get; set; } = string.Empty;
        public string PaymentStatus { get; set; } = string.Empty;
        public DateOnly CheckInDate { get; set; }
        public DateOnly CheckoutDate { get; set; }
        public string CurrencyCode { get; set; } = "INR";
        public decimal BalanceAmount { get; set; }
        public byte[] RowVersion { get; set; } = [];
    }

    private sealed class BookingForFolioSqlRow
    {
        public Guid BookingId { get; set; }
        public Guid HotelId { get; set; }
        public Guid? PrimaryGuestId { get; set; }
        public string BookingNumber { get; set; } = string.Empty;
        public string BookingStatus { get; set; } = string.Empty;
        public string CurrencyCode { get; set; } = "INR";
        public string? GuestName { get; set; }
    }

    private sealed class FolioForCheckoutSqlRow
    {
        public Guid FolioId { get; set; }
        public string FolioNumber { get; set; } = string.Empty;
        public string FolioStatus { get; set; } = string.Empty;
        public string CurrencyCode { get; set; } = "INR";
        public decimal TotalChargeAmount { get; set; }
        public decimal TotalPaymentAmount { get; set; }
        public decimal BalanceAmount { get; set; }
        public byte[] RowVersion { get; set; } = [];
    }

    private sealed class FolioTotalsSqlRow
    {
        public decimal TotalChargeAmount { get; set; }
        public decimal TotalPaymentAmount { get; set; }
        public decimal BalanceAmount { get; set; }
        public byte[] RowVersion { get; set; } = [];
    }

    private sealed class SequenceSqlRow
    {
        public Guid Id { get; set; }
        public string Prefix { get; set; } = "INV";
        public long NextNumber { get; set; }
        public int NumberLength { get; set; } = 6;
    }

    private sealed class InvoiceDetailSqlRow
    {
        public Guid InvoiceIdValue { get; set; }
        public Guid InvoiceId { get; set; }
        public string InvoiceNumber { get; set; } = string.Empty;
        public string InvoiceType { get; set; } = string.Empty;
        public DateTime InvoiceDateUtc { get; set; }
        public string BillingTo { get; set; } = string.Empty;
        public string BillingName { get; set; } = string.Empty;
        public string? BillingEmail { get; set; }
        public string? BillingPhone { get; set; }
        public string? BillingAddress { get; set; }
        public string? TaxRegistrationNumber { get; set; }
        public string? PlaceOfSupply { get; set; }
        public string CurrencyCode { get; set; } = "INR";
        public string LanguageCode { get; set; } = "en-IN";
        public decimal SubTotalAmount { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal TaxableAmount { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal RoundOffAmount { get; set; }
        public decimal GrandTotalAmount { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal BalanceAmount { get; set; }
        public string InvoiceStatus { get; set; } = string.Empty;
        public string? Notes { get; set; }
        public string? FooterText { get; set; }
        public Guid HotelId { get; set; }
        public string HotelName { get; set; } = string.Empty;
        public string? HotelAddress { get; set; }
        public string? HotelTaxNumber { get; set; }
        public Guid BookingId { get; set; }
        public string BookingNumber { get; set; } = string.Empty;
        public string GuestName { get; set; } = string.Empty;
        public string? MobileNumber { get; set; }
        public string? RoomNumbers { get; set; }
        public DateOnly CheckInDate { get; set; }
        public DateOnly CheckoutDate { get; set; }
    }
}
