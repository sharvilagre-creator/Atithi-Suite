using System.Data;
using System.Text;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;

namespace AtithiSuite.Infrastructure.Repositories;

public sealed class GuestFolioRepository : IGuestFolioRepository
{
    private readonly IDbConnectionFactory _db;

    public GuestFolioRepository(IDbConnectionFactory db) => _db = db;

    public async Task<ChargeTypeListResult> GetChargeTypesAsync(ChargeTypeListCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        if (!await TableExistsAsync(connection, "ChargeTypes", cancellationToken)) return new ChargeTypeListResult();

        var where = new StringBuilder("WHERE 1 = 1");
        var parameters = new DynamicParameters();
        if (!string.IsNullOrWhiteSpace(command.Category)) { where.Append(" AND ChargeCategory = @Category"); parameters.Add("Category", command.Category); }
        if (!string.IsNullOrWhiteSpace(command.Status)) { where.Append(" AND Status = @Status"); parameters.Add("Status", command.Status); }
        if (!string.IsNullOrWhiteSpace(command.Search))
        {
            where.Append(" AND (ChargeTypeCode LIKE @Search OR ChargeTypeName LIKE @Search)");
            parameters.Add("Search", $"%{command.Search}%");
        }
        var page = Math.Max(1, command.Page);
        var pageSize = Math.Clamp(command.PageSize <= 0 ? 25 : command.PageSize, 1, 100);
        parameters.Add("Offset", (page - 1) * pageSize);
        parameters.Add("PageSize", pageSize);

        var totalCount = await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            $"""
            SELECT COUNT(1)
            FROM dbo.ChargeTypes
            {where};
            """,
            parameters,
            cancellationToken: cancellationToken));

        var rows = await connection.QueryAsync<ChargeTypeRecord>(new CommandDefinition(
            $"""
            SELECT Id, ChargeTypeCode, ChargeTypeName, ChargeCategory, DefaultTaxProfileId, DefaultRate,
                   IsTaxable, AllowManualRate, RequiresQuantity, IsRefundable, DisplayOrder, Status, Description
            FROM dbo.ChargeTypes
            {where}
            ORDER BY DisplayOrder, ChargeTypeName
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
            """,
            parameters,
            cancellationToken: cancellationToken));
        return new ChargeTypeListResult { Items = rows.ToList(), TotalCount = totalCount };
    }

    public async Task<ChargeTypeRecord?> CreateChargeTypeAsync(UpsertChargeTypeCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<ChargeTypeRecord>(new CommandDefinition(
            """
            INSERT INTO dbo.ChargeTypes
                (ChargeTypeCode, ChargeTypeName, ChargeCategory, DefaultTaxProfileId, DefaultRate,
                 IsTaxable, AllowManualRate, RequiresQuantity, IsRefundable, DisplayOrder, Status,
                 Description, CreatedBy, CreatedOnUtc)
            OUTPUT inserted.Id, inserted.ChargeTypeCode, inserted.ChargeTypeName, inserted.ChargeCategory,
                   inserted.DefaultTaxProfileId, inserted.DefaultRate, inserted.IsTaxable, inserted.AllowManualRate,
                   inserted.RequiresQuantity, inserted.IsRefundable, inserted.DisplayOrder, inserted.Status, inserted.Description
            VALUES
                (@ChargeTypeCode, @ChargeTypeName, @ChargeCategory, @DefaultTaxProfileId, @DefaultRate,
                 @IsTaxable, @AllowManualRate, @RequiresQuantity, @IsRefundable, @DisplayOrder, @Status,
                 @Description, @ActorId, SYSUTCDATETIME());
            """,
            command,
            cancellationToken: cancellationToken));
    }

    public async Task<ChargeTypeRecord?> UpdateChargeTypeAsync(int chargeTypeId, UpsertChargeTypeCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var parameters = new DynamicParameters(command);
        parameters.Add("ChargeTypeId", chargeTypeId);
        return await connection.QuerySingleOrDefaultAsync<ChargeTypeRecord>(new CommandDefinition(
            """
            UPDATE dbo.ChargeTypes
            SET ChargeTypeCode = @ChargeTypeCode,
                ChargeTypeName = @ChargeTypeName,
                ChargeCategory = @ChargeCategory,
                DefaultTaxProfileId = @DefaultTaxProfileId,
                DefaultRate = @DefaultRate,
                IsTaxable = @IsTaxable,
                AllowManualRate = @AllowManualRate,
                RequiresQuantity = @RequiresQuantity,
                IsRefundable = @IsRefundable,
                DisplayOrder = @DisplayOrder,
                Status = @Status,
                Description = @Description,
                ModifiedBy = @ActorId,
                ModifiedOnUtc = SYSUTCDATETIME()
            OUTPUT inserted.Id, inserted.ChargeTypeCode, inserted.ChargeTypeName, inserted.ChargeCategory,
                   inserted.DefaultTaxProfileId, inserted.DefaultRate, inserted.IsTaxable, inserted.AllowManualRate,
                   inserted.RequiresQuantity, inserted.IsRefundable, inserted.DisplayOrder, inserted.Status, inserted.Description
            WHERE Id = @ChargeTypeId;
            """,
            parameters,
            cancellationToken: cancellationToken));
    }

    public async Task<bool> DeactivateChargeTypeAsync(int chargeTypeId, Guid actorId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var affected = await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE dbo.ChargeTypes
            SET Status = 'Inactive',
                ModifiedBy = @ActorId,
                ModifiedOnUtc = SYSUTCDATETIME()
            WHERE Id = @ChargeTypeId;
            """,
            new { ChargeTypeId = chargeTypeId, ActorId = actorId },
            cancellationToken: cancellationToken));
        return affected > 0;
    }

    public async Task<GuestFolioListResult> GetFoliosAsync(GuestFolioListCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        await EnsureRequiredSetOptionsAsync(connection, cancellationToken);
        await EnsureOpenFoliosForCheckedInHotelAsync(connection, command.HotelId, Guid.Empty, cancellationToken);
        var where = new StringBuilder("WHERE b.HotelId = @HotelId AND ISNULL(b.IsDeleted, 0) = 0");
        var parameters = new DynamicParameters(command);
        AddListFilters(where, parameters, command);

        var sql = $"""
            WITH FolioRows AS
            (
                SELECT
                    gf.FolioId,
                    b.BookingId,
                    gf.FolioNumber,
                    b.BookingNumber,
                    LTRIM(RTRIM(CONCAT(ISNULL(g.FirstName, ''), ' ', ISNULL(g.LastName, '')))) AS GuestName,
                    COALESCE(g.MobileNumber, g.Phone) AS MobileNumber,
                    rooms.RoomNumber,
                    b.CheckInDate,
                    b.CheckoutDate,
                    b.BookingStatus,
                    gf.FolioStatus,
                    gf.CurrencyCode,
                    gf.TotalRoomChargeAmount AS RoomCharges,
                    gf.TotalExtraChargeAmount AS ExtraCharges,
                    gf.TotalPaymentAmount AS Payments,
                    gf.BalanceAmount AS Balance,
                    COUNT(1) OVER() AS TotalCount
                FROM dbo.GuestFolios gf
                INNER JOIN dbo.Bookings b ON b.BookingId = gf.BookingId
                LEFT JOIN dbo.Guests g ON g.GuestId = b.PrimaryGuestId
                OUTER APPLY ({RoomsApplySql()}) rooms
                {where}
            )
            SELECT *
            FROM FolioRows
            ORDER BY CheckInDate DESC, BookingNumber
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
            """;

        parameters.Add("Offset", (Math.Max(1, command.Page) - 1) * Math.Max(1, command.PageSize));
        parameters.Add("PageSize", Math.Clamp(command.PageSize, 1, 100));
        var rows = (await connection.QueryAsync<GuestFolioListSqlRow>(new CommandDefinition(sql, parameters, cancellationToken: cancellationToken))).ToList();
        return new GuestFolioListResult { Items = rows.Select(Map).ToList(), TotalCount = rows.FirstOrDefault()?.TotalCount ?? 0 };
    }

    public async Task<GuestFolioDetailRecord?> GetFolioByBookingAsync(Guid bookingId, Guid actorId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        await EnsureRequiredSetOptionsAsync(connection, cancellationToken);
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);
        try
        {
            var folioId = await EnsureOpenFolioAsync(connection, transaction, bookingId, actorId, cancellationToken);
            if (folioId is null)
            {
                transaction.Rollback();
                return null;
            }

            await RecalculateFolioAsync(connection, transaction, folioId.Value, actorId, cancellationToken);
            var detail = await LoadDetailAsync(connection, transaction, bookingId, cancellationToken);
            transaction.Commit();
            return detail;
        }
        catch
        {
            RollbackQuietly(transaction);
            throw;
        }
    }

    public async Task<PostFolioChargeResult?> PostChargeAsync(PostFolioChargeCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        await EnsureRequiredSetOptionsAsync(connection, cancellationToken);
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);
        try
        {
            var folio = await connection.QuerySingleOrDefaultAsync<FolioForUpdateSqlRow>(new CommandDefinition(
                """
                SELECT gf.FolioId, gf.BookingId, gf.HotelId, gf.FolioStatus, gf.CurrencyCode, gf.RowVersion,
                       b.BookingStatus
                FROM dbo.GuestFolios gf WITH (UPDLOCK, HOLDLOCK)
                INNER JOIN dbo.Bookings b WITH (UPDLOCK, HOLDLOCK) ON b.BookingId = gf.BookingId
                WHERE gf.FolioId = @FolioId;
                """,
                new { command.FolioId },
                transaction,
                cancellationToken: cancellationToken));

            if (folio is null)
            {
                transaction.Rollback();
                return null;
            }

            if (command.FolioRowVersion.Length > 0 && !folio.RowVersion.SequenceEqual(command.FolioRowVersion))
            {
                transaction.Rollback();
                return new PostFolioChargeResult { Conflict = true, Message = "Folio was updated by another user." };
            }

            if (!folio.FolioStatus.Equals("Open", StringComparison.OrdinalIgnoreCase) || !folio.BookingStatus.Equals("CheckedIn", StringComparison.OrdinalIgnoreCase))
            {
                transaction.Rollback();
                return new PostFolioChargeResult { Conflict = true, Message = "Charges can be posted only to open checked-in folios." };
            }

            var chargeType = await connection.QuerySingleOrDefaultAsync<ChargeTypeRecord>(new CommandDefinition(
                "SELECT TOP 1 * FROM dbo.ChargeTypes WHERE Id = @ChargeTypeId AND Status = 'Active';",
                new { command.ChargeTypeId },
                transaction,
                cancellationToken: cancellationToken));
            if (chargeType is null)
            {
                transaction.Rollback();
                return new PostFolioChargeResult { Conflict = true, Message = "Charge type is inactive or unavailable." };
            }

            var taxProfileId = command.TaxProfileId ?? chargeType.DefaultTaxProfileId;
            var taxPercentage = taxProfileId.HasValue
                ? await connection.ExecuteScalarAsync<decimal?>(new CommandDefinition("SELECT TaxPercentage FROM dbo.TaxProfiles WHERE Id = @TaxProfileId AND Status = 'Active';", new { TaxProfileId = taxProfileId }, transaction, cancellationToken: cancellationToken)) ?? 0m
                : 0m;

            var gross = Money(command.Quantity * command.UnitAmount);
            var taxable = Money(Math.Max(0m, gross - command.DiscountAmount));
            var tax = Money(taxable * taxPercentage / 100m);
            var net = Money(taxable + tax);
            var chargeId = Guid.NewGuid();

            await connection.ExecuteAsync(new CommandDefinition(
                """
                INSERT INTO dbo.FolioCharges
                    (Id, FolioId, BookingId, HotelId, RoomId, GuestId, ChargeTypeId, TaxProfileId, ServiceDate,
                     Description, Quantity, UnitAmount, GrossAmount, DiscountAmount, TaxPercentage, TaxAmount,
                     NetAmount, ChargeSource, SourceReferenceNumber, ChargeStatus, PostedBy, PostedOnUtc,
                     Remarks, CreatedBy, CreatedOnUtc)
                VALUES
                    (@ChargeId, @FolioId, @BookingId, @HotelId, @RoomId, @GuestId, @ChargeTypeId, @TaxProfileId, @ServiceDate,
                     @Description, @Quantity, @UnitAmount, @GrossAmount, @DiscountAmount, @TaxPercentage, @TaxAmount,
                     @NetAmount, @ChargeSource, @SourceReferenceNumber, 'Posted', @ActorId, SYSUTCDATETIME(),
                     @Remarks, @ActorId, SYSUTCDATETIME());
                """,
                new
                {
                    ChargeId = chargeId,
                    command.FolioId,
                    folio.BookingId,
                    folio.HotelId,
                    command.RoomId,
                    command.GuestId,
                    command.ChargeTypeId,
                    TaxProfileId = taxProfileId,
                    command.ServiceDate,
                    command.Description,
                    command.Quantity,
                    command.UnitAmount,
                    GrossAmount = gross,
                    command.DiscountAmount,
                    TaxPercentage = taxPercentage,
                    TaxAmount = tax,
                    NetAmount = net,
                    command.ChargeSource,
                    command.SourceReferenceNumber,
                    command.ActorId,
                    command.Remarks
                },
                transaction,
                cancellationToken: cancellationToken));

            var totals = await RecalculateFolioAsync(connection, transaction, command.FolioId, command.ActorId, cancellationToken);
            transaction.Commit();
            return new PostFolioChargeResult
            {
                ChargeId = chargeId,
                GrossAmount = gross,
                TaxAmount = tax,
                NetAmount = net,
                FolioBalance = totals.BalanceAmount,
                FolioRowVersion = totals.RowVersion
            };
        }
        catch
        {
            RollbackQuietly(transaction);
            throw;
        }
    }

    public async Task<VoidFolioChargeResult?> VoidChargeAsync(VoidFolioChargeCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        await EnsureRequiredSetOptionsAsync(connection, cancellationToken);
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);
        try
        {
            var charge = await connection.QuerySingleOrDefaultAsync<ChargeForVoidSqlRow>(new CommandDefinition(
                """
                SELECT fc.Id AS ChargeId, fc.FolioId, fc.ChargeStatus, fc.RowVersion,
                       gf.FolioStatus
                FROM dbo.FolioCharges fc WITH (UPDLOCK, HOLDLOCK)
                INNER JOIN dbo.GuestFolios gf WITH (UPDLOCK, HOLDLOCK) ON gf.FolioId = fc.FolioId
                WHERE fc.Id = @ChargeId;
                """,
                new { command.ChargeId },
                transaction,
                cancellationToken: cancellationToken));
            if (charge is null)
            {
                transaction.Rollback();
                return null;
            }

            if (command.ChargeRowVersion.Length > 0 && !charge.RowVersion.SequenceEqual(command.ChargeRowVersion))
            {
                transaction.Rollback();
                return new VoidFolioChargeResult { Conflict = true, Message = "Charge was updated by another user." };
            }

            if (!charge.FolioStatus.Equals("Open", StringComparison.OrdinalIgnoreCase) || !charge.ChargeStatus.Equals("Posted", StringComparison.OrdinalIgnoreCase))
            {
                transaction.Rollback();
                return new VoidFolioChargeResult { Conflict = true, Message = "Only posted charges on open folios can be voided." };
            }

            await connection.ExecuteAsync(new CommandDefinition(
                """
                UPDATE dbo.FolioCharges
                SET ChargeStatus = 'Voided',
                    VoidReason = @VoidReason,
                    VoidedBy = @ActorId,
                    VoidedOnUtc = SYSUTCDATETIME(),
                    ModifiedBy = @ActorId,
                    ModifiedOnUtc = SYSUTCDATETIME()
                WHERE Id = @ChargeId;
                """,
                command,
                transaction,
                cancellationToken: cancellationToken));

            var totals = await RecalculateFolioAsync(connection, transaction, charge.FolioId, command.ActorId, cancellationToken);
            transaction.Commit();
            return new VoidFolioChargeResult { ChargeId = command.ChargeId, FolioBalance = totals.BalanceAmount, FolioRowVersion = totals.RowVersion };
        }
        catch
        {
            RollbackQuietly(transaction);
            throw;
        }
    }

    private static async Task<Guid?> EnsureOpenFolioAsync(IDbConnection connection, IDbTransaction transaction, Guid bookingId, Guid actorId, CancellationToken cancellationToken)
    {
        var existing = await connection.ExecuteScalarAsync<Guid?>(new CommandDefinition(
            "SELECT TOP 1 FolioId FROM dbo.GuestFolios WITH (UPDLOCK, HOLDLOCK) WHERE BookingId = @BookingId AND FolioType = 'Main' AND FolioStatus = 'Open';",
            new { BookingId = bookingId },
            transaction,
            cancellationToken: cancellationToken));
        if (existing.HasValue) return existing;

        var booking = await connection.QuerySingleOrDefaultAsync<BookingForFolioSqlRow>(new CommandDefinition(
            """
            SELECT b.BookingId, b.HotelId, b.PrimaryGuestId, b.BookingNumber, b.BookingStatus,
                   b.CurrencyCode,
                   LTRIM(RTRIM(CONCAT(ISNULL(g.FirstName, ''), ' ', ISNULL(g.LastName, '')))) AS GuestName
            FROM dbo.Bookings b WITH (UPDLOCK, HOLDLOCK)
            LEFT JOIN dbo.Guests g ON g.GuestId = b.PrimaryGuestId
            WHERE b.BookingId = @BookingId AND ISNULL(b.IsDeleted, 0) = 0;
            """,
            new { BookingId = bookingId },
            transaction,
            cancellationToken: cancellationToken));
        if (booking is null || !booking.BookingStatus.Equals("CheckedIn", StringComparison.OrdinalIgnoreCase)) return null;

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
            new { FolioId = folioId, booking.HotelId, booking.BookingId, booking.PrimaryGuestId, FolioNumber = folioNumber, BillingName = booking.GuestName, booking.CurrencyCode, ActorId = actorId },
            transaction,
            cancellationToken: cancellationToken));
        return folioId;
    }

    private static async Task EnsureOpenFoliosForCheckedInHotelAsync(IDbConnection connection, Guid hotelId, Guid actorId, CancellationToken cancellationToken)
    {
        if (!await TableExistsAsync(connection, "GuestFolios", cancellationToken) || !await TableExistsAsync(connection, "Bookings", cancellationToken))
        {
            return;
        }

        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.GuestFolios
                (FolioId, HotelId, BookingId, PrimaryGuestId, FolioNumber, FolioType, BillingName,
                 CurrencyCode, FolioStatus, CreatedBy, CreatedOnUtc)
            SELECT
                NEWID(),
                b.HotelId,
                b.BookingId,
                b.PrimaryGuestId,
                LEFT(CONCAT('FOL-', b.BookingNumber), 50),
                'Main',
                NULLIF(LTRIM(RTRIM(CONCAT(ISNULL(g.FirstName, ''), ' ', ISNULL(g.LastName, '')))), ''),
                b.CurrencyCode,
                'Open',
                CASE WHEN @ActorId = '00000000-0000-0000-0000-000000000000' THEN NULL ELSE @ActorId END,
                SYSUTCDATETIME()
            FROM dbo.Bookings b
            LEFT JOIN dbo.Guests g ON g.GuestId = b.PrimaryGuestId
            WHERE b.HotelId = @HotelId
              AND b.BookingStatus = 'CheckedIn'
              AND ISNULL(b.IsDeleted, 0) = 0
              AND NOT EXISTS
              (
                  SELECT 1
                  FROM dbo.GuestFolios gf
                  WHERE gf.BookingId = b.BookingId
                    AND gf.FolioType = 'Main'
                    AND gf.FolioStatus = 'Open'
              );
            """,
            new { HotelId = hotelId, ActorId = actorId },
            cancellationToken: cancellationToken));
    }

    private static async Task<GuestFolioDetailRecord?> LoadDetailAsync(IDbConnection connection, IDbTransaction transaction, Guid bookingId, CancellationToken cancellationToken)
    {
        var header = await connection.QuerySingleOrDefaultAsync<GuestFolioHeaderSqlRow>(new CommandDefinition(
            $"""
            SELECT TOP 1
                b.BookingId,
                b.BookingNumber,
                gf.FolioId,
                gf.FolioNumber,
                gf.FolioStatus,
                b.HotelId,
                h.HotelName,
                LTRIM(RTRIM(CONCAT(ISNULL(g.FirstName, ''), ' ', ISNULL(g.LastName, '')))) AS GuestName,
                g.AddressLine AS GuestAddress,
                COALESCE(g.MobileNumber, g.Phone) AS MobileNumber,
                rooms.RoomNumber,
                rooms.RoomTypeName,
                b.CheckInDate,
                b.CheckoutDate,
                b.BookingStatus,
                b.PaymentStatus,
                gf.CurrencyCode,
                gf.RowVersion,
                gf.TotalRoomChargeAmount AS RoomCharges,
                gf.TotalExtraChargeAmount AS ExtraCharges,
                gf.TotalTaxAmount AS TaxAmount,
                gf.TotalDiscountAmount AS DiscountAmount,
                gf.TotalChargeAmount AS TotalCharges,
                gf.TotalPaymentAmount AS Payments,
                gf.BalanceAmount AS Balance
            FROM dbo.GuestFolios gf
            INNER JOIN dbo.Bookings b ON b.BookingId = gf.BookingId
            LEFT JOIN dbo.Hotels h ON h.HotelId = b.HotelId
            LEFT JOIN dbo.Guests g ON g.GuestId = b.PrimaryGuestId
            OUTER APPLY ({RoomsApplySql()}) rooms
            WHERE b.BookingId = @BookingId AND gf.FolioType = 'Main'
            ORDER BY CASE WHEN gf.FolioStatus = 'Open' THEN 0 ELSE 1 END, gf.OpenedOnUtc DESC;
            """,
            new { BookingId = bookingId },
            transaction,
            cancellationToken: cancellationToken));
        if (header is null) return null;

        var detail = new GuestFolioDetailRecord
        {
            BookingId = header.BookingId,
            BookingNumber = header.BookingNumber,
            FolioId = header.FolioId,
            FolioNumber = header.FolioNumber,
            FolioStatus = header.FolioStatus,
            HotelId = header.HotelId,
            HotelName = header.HotelName,
            GuestName = header.GuestName,
            GuestAddress = header.GuestAddress,
            MobileNumber = header.MobileNumber,
            RoomNumber = header.RoomNumber,
            RoomTypeName = header.RoomTypeName,
            CheckInDate = header.CheckInDate,
            CheckoutDate = header.CheckoutDate,
            BookingStatus = header.BookingStatus,
            PaymentStatus = header.PaymentStatus,
            CurrencyCode = header.CurrencyCode,
            RowVersion = header.RowVersion
        };

        detail.Summary = new FolioSummaryRecord
        {
            RoomCharges = header.RoomCharges,
            ExtraCharges = header.ExtraCharges,
            TaxAmount = header.TaxAmount,
            DiscountAmount = header.DiscountAmount,
            TotalCharges = header.TotalCharges,
            Payments = header.Payments,
            Balance = header.Balance
        };

        detail.RoomCharges = (await connection.QueryAsync<FolioRoomChargeRecord>(new CommandDefinition(
            """
            SELECT
                StayDate,
                CONCAT('Room charge - ', CONVERT(nvarchar(10), StayDate, 120)) AS Description,
                ISNULL(RoomRate, 0) AS RoomRate,
                ISNULL(DiscountAmount, 0) AS DiscountAmount,
                ISNULL(TaxAmount, 0) AS TaxAmount,
                ISNULL(TotalAmount, 0) AS TotalAmount
            FROM dbo.BookingDailyRates
            WHERE BookingId = @BookingId
            ORDER BY StayDate;
            """,
            new { BookingId = bookingId },
            transaction,
            cancellationToken: cancellationToken))).ToList();

        detail.Charges = (await connection.QueryAsync<FolioChargeRecord>(new CommandDefinition(
            """
            SELECT
                fc.Id AS ChargeId,
                fc.ChargeDateUtc,
                fc.ServiceDate,
                fc.ChargeTypeId,
                ct.ChargeTypeName,
                fc.Description,
                fc.Quantity,
                fc.UnitAmount,
                fc.GrossAmount,
                fc.DiscountAmount,
                fc.TaxPercentage,
                fc.TaxAmount,
                fc.NetAmount,
                fc.ChargeSource,
                fc.ChargeStatus,
                fc.SourceReferenceNumber,
                NULL AS PostedByName,
                fc.RowVersion
            FROM dbo.FolioCharges fc
            INNER JOIN dbo.ChargeTypes ct ON ct.Id = fc.ChargeTypeId
            WHERE fc.BookingId = @BookingId
            ORDER BY fc.ChargeDateUtc DESC;
            """,
            new { BookingId = bookingId },
            transaction,
            cancellationToken: cancellationToken))).ToList();

        detail.Payments = (await connection.QueryAsync<FolioPaymentRecord>(new CommandDefinition(
            """
            SELECT
                COALESCE(bp.Id, bp.BookingPaymentId) AS PaymentId,
                bp.ReceiptNumber,
                ISNULL(bp.PaymentType, 'BookingPayment') AS PaymentType,
                COALESCE(pm.PaymentMethodName, bp.PaymentMode, CONVERT(nvarchar(20), bp.PaymentMethodId), '') AS PaymentMethod,
                ISNULL(bp.PaymentDirection, 'In') AS PaymentDirection,
                COALESCE(bp.PaymentAmount, bp.Amount, 0) AS Amount,
                bp.PaymentStatus,
                bp.PaidOnUtc,
                COALESCE(bp.TransactionReference, bp.GatewayTransactionId) AS Reference
            FROM dbo.BookingPayments bp
            LEFT JOIN dbo.PaymentMethods pm ON pm.Id = bp.PaymentMethodId
            WHERE bp.BookingId = @BookingId
            ORDER BY COALESCE(bp.PaidOnUtc, bp.CreatedOnUtc) DESC;
            """,
            new { BookingId = bookingId },
            transaction,
            cancellationToken: cancellationToken))).ToList();

        return detail;
    }

    private static async Task<FolioTotalsSqlRow> RecalculateFolioAsync(IDbConnection connection, IDbTransaction transaction, Guid folioId, Guid actorId, CancellationToken cancellationToken)
    {
        return await connection.QueryFirstAsync<FolioTotalsSqlRow>(new CommandDefinition(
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
            OUTPUT inserted.BalanceAmount, inserted.RowVersion
            WHERE FolioId = @FolioId;
            """,
            new { FolioId = folioId, ActorId = actorId },
            transaction,
            cancellationToken: cancellationToken));
    }

    private static async Task<string> GenerateFolioNumberAsync(IDbConnection connection, IDbTransaction transaction, Guid hotelId, CancellationToken cancellationToken)
    {
        if (!await TableExistsAsync(connection, "HotelNumberSequences", cancellationToken, transaction))
        {
            return $"FOL-{DateTime.UtcNow:yyyy}-{DateTime.UtcNow:MMddHHmmssfff}";
        }

        var row = await connection.QuerySingleOrDefaultAsync<SequenceSqlRow>(new CommandDefinition(
            """
            SELECT TOP 1 Id, ISNULL(Prefix, 'FOL') AS Prefix, ISNULL(CurrentNumber, 0) + 1 AS NextNumber, ISNULL(NumberLength, 6) AS NumberLength
            FROM dbo.HotelNumberSequences WITH (UPDLOCK, HOLDLOCK)
            WHERE HotelId = @HotelId AND SequenceType = 'Folio' AND Status = 'Active'
            ORDER BY CreatedOnUtc DESC;
            """,
            new { HotelId = hotelId },
            transaction,
            cancellationToken: cancellationToken));
        if (row is null) return $"FOL-{DateTime.UtcNow:yyyy}-{DateTime.UtcNow:MMddHHmmssfff}";

        await connection.ExecuteAsync(new CommandDefinition("UPDATE dbo.HotelNumberSequences SET CurrentNumber = @NextNumber, ModifiedOnUtc = SYSUTCDATETIME() WHERE Id = @Id;", row, transaction, cancellationToken: cancellationToken));
        return $"{row.Prefix}-{DateTime.UtcNow:yyyy}-{row.NextNumber.ToString().PadLeft(row.NumberLength, '0')}";
    }

    private static void AddListFilters(StringBuilder where, DynamicParameters parameters, GuestFolioListCommand command)
    {
        if (!string.IsNullOrWhiteSpace(command.FolioStatus)) { where.Append(" AND gf.FolioStatus = @FolioStatus"); parameters.Add("FolioStatus", command.FolioStatus); }
        if (!string.IsNullOrWhiteSpace(command.BookingStatus)) { where.Append(" AND b.BookingStatus = @BookingStatus"); parameters.Add("BookingStatus", command.BookingStatus); }
        if (command.CheckInFrom.HasValue) { where.Append(" AND b.CheckInDate >= @CheckInFrom"); parameters.Add("CheckInFrom", command.CheckInFrom); }
        if (command.CheckInTo.HasValue) { where.Append(" AND b.CheckInDate <= @CheckInTo"); parameters.Add("CheckInTo", command.CheckInTo); }
        if (command.CheckoutFrom.HasValue) { where.Append(" AND b.CheckoutDate >= @CheckoutFrom"); parameters.Add("CheckoutFrom", command.CheckoutFrom); }
        if (command.CheckoutTo.HasValue) { where.Append(" AND b.CheckoutDate <= @CheckoutTo"); parameters.Add("CheckoutTo", command.CheckoutTo); }
        if (!string.IsNullOrWhiteSpace(command.GuestName)) { where.Append(" AND LTRIM(RTRIM(CONCAT(ISNULL(g.FirstName, ''), ' ', ISNULL(g.LastName, '')))) LIKE @GuestName"); parameters.Add("GuestName", $"%{command.GuestName}%"); }
        if (!string.IsNullOrWhiteSpace(command.MobileNumber)) { where.Append(" AND COALESCE(g.MobileNumber, g.Phone) LIKE @MobileNumber"); parameters.Add("MobileNumber", $"%{command.MobileNumber}%"); }
        if (!string.IsNullOrWhiteSpace(command.RoomNumber)) { where.Append(" AND rooms.RoomNumber LIKE @RoomNumber"); parameters.Add("RoomNumber", $"%{command.RoomNumber}%"); }
        if (!string.IsNullOrWhiteSpace(command.BookingNumber)) { where.Append(" AND b.BookingNumber LIKE @BookingNumber"); parameters.Add("BookingNumber", $"%{command.BookingNumber}%"); }
        if (command.BalanceStatus?.Equals("Due", StringComparison.OrdinalIgnoreCase) == true) where.Append(" AND gf.BalanceAmount > 0");
        if (command.BalanceStatus?.Equals("Settled", StringComparison.OrdinalIgnoreCase) == true) where.Append(" AND gf.BalanceAmount = 0");
    }

    private static string RoomsApplySql() =>
        """
        SELECT
            STRING_AGG(CONVERT(nvarchar(50), r.RoomNumber), ', ') AS RoomNumber,
            STRING_AGG(CONVERT(nvarchar(100), rt.RoomTypeName), ', ') AS RoomTypeName
        FROM dbo.BookingRoomLines brl
        LEFT JOIN dbo.Rooms r ON r.RoomId = brl.RoomId
        LEFT JOIN dbo.RoomTypes rt ON rt.RoomTypeId = brl.RoomTypeId
        WHERE brl.BookingId = b.BookingId
        """;

    private static async Task<bool> TableExistsAsync(IDbConnection connection, string tableName, CancellationToken cancellationToken, IDbTransaction? transaction = null) =>
        await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            "SELECT CASE WHEN OBJECT_ID(@TableName, 'U') IS NULL THEN 0 ELSE 1 END;",
            new { TableName = $"dbo.{tableName}" },
            transaction,
            cancellationToken: cancellationToken)) == 1;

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

    private static GuestFolioListItemRecord Map(GuestFolioListSqlRow row) => new()
    {
        FolioId = row.FolioId,
        BookingId = row.BookingId,
        FolioNumber = row.FolioNumber,
        BookingNumber = row.BookingNumber,
        GuestName = row.GuestName,
        MobileNumber = row.MobileNumber,
        RoomNumber = row.RoomNumber,
        CheckInDate = row.CheckInDate,
        CheckoutDate = row.CheckoutDate,
        BookingStatus = row.BookingStatus,
        FolioStatus = row.FolioStatus,
        CurrencyCode = row.CurrencyCode,
        RoomCharges = row.RoomCharges,
        ExtraCharges = row.ExtraCharges,
        Payments = row.Payments,
        Balance = row.Balance
    };

    private static decimal Money(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);
    private static void RollbackQuietly(IDbTransaction transaction) { try { transaction.Rollback(); } catch { } }

    private sealed class GuestFolioListSqlRow : GuestFolioListItemRecord
    {
        public int TotalCount { get; set; }
    }

    private sealed class FolioForUpdateSqlRow
    {
        public Guid FolioId { get; set; }
        public Guid BookingId { get; set; }
        public Guid HotelId { get; set; }
        public string FolioStatus { get; set; } = string.Empty;
        public string CurrencyCode { get; set; } = string.Empty;
        public string BookingStatus { get; set; } = string.Empty;
        public byte[] RowVersion { get; set; } = [];
    }

    private sealed class ChargeForVoidSqlRow
    {
        public Guid ChargeId { get; set; }
        public Guid FolioId { get; set; }
        public string ChargeStatus { get; set; } = string.Empty;
        public string FolioStatus { get; set; } = string.Empty;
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

    private sealed class GuestFolioHeaderSqlRow
    {
        public Guid BookingId { get; set; }
        public string BookingNumber { get; set; } = string.Empty;
        public Guid FolioId { get; set; }
        public string FolioNumber { get; set; } = string.Empty;
        public string FolioStatus { get; set; } = "Open";
        public Guid HotelId { get; set; }
        public string HotelName { get; set; } = string.Empty;
        public string GuestName { get; set; } = string.Empty;
        public string? GuestAddress { get; set; }
        public string? MobileNumber { get; set; }
        public string? RoomNumber { get; set; }
        public string? RoomTypeName { get; set; }
        public DateOnly CheckInDate { get; set; }
        public DateOnly CheckoutDate { get; set; }
        public string BookingStatus { get; set; } = string.Empty;
        public string PaymentStatus { get; set; } = string.Empty;
        public string CurrencyCode { get; set; } = "INR";
        public byte[] RowVersion { get; set; } = [];
        public decimal RoomCharges { get; set; }
        public decimal ExtraCharges { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal TotalCharges { get; set; }
        public decimal Payments { get; set; }
        public decimal Balance { get; set; }
    }

    private sealed class FolioTotalsSqlRow
    {
        public decimal BalanceAmount { get; set; }
        public byte[] RowVersion { get; set; } = [];
    }

    private sealed class SequenceSqlRow
    {
        public Guid Id { get; set; }
        public string Prefix { get; set; } = string.Empty;
        public int NextNumber { get; set; }
        public int NumberLength { get; set; }
    }
}
