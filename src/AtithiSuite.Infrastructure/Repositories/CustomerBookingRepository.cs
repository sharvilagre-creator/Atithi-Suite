using System.Data;
using System.Text;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;

namespace AtithiSuite.Infrastructure.Repositories;

public sealed class CustomerBookingRepository : ICustomerBookingRepository
{
    private readonly IDbConnectionFactory _db;

    public CustomerBookingRepository(IDbConnectionFactory db) => _db = db;

    public async Task<CustomerIdentityScopeRecord> GetCustomerScopeAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var user = await connection.QueryFirstOrDefaultAsync<UserScopeSqlRow>(new CommandDefinition(
            """
            SELECT UserId, Email, Phone AS MobileNumber
            FROM dbo.Users
            WHERE UserId = @UserId;
            """,
            new { UserId = userId },
            cancellationToken: cancellationToken));

        if (user is null)
        {
            return new CustomerIdentityScopeRecord { UserId = userId };
        }

        var customers = (await connection.QueryAsync<Guid>(new CommandDefinition(
            """
            SELECT CustomerId
            FROM dbo.Customers
            WHERE ISNULL(IsDeleted, 0) = 0
              AND ISNULL(Status, 'Active') = 'Active'
              AND (
                    LinkedUserId = @UserId
                    OR (@Email IS NOT NULL AND Email = @Email)
                    OR (@MobileNumber IS NOT NULL AND MobileNumber = @MobileNumber)
                  );
            """,
            new { UserId = userId, user.Email, user.MobileNumber },
            cancellationToken: cancellationToken))).ToList();

        var guests = await GuestTableExistsAsync(connection, cancellationToken)
            ? (await connection.QueryAsync<Guid>(new CommandDefinition(
                """
                SELECT GuestId
                FROM dbo.Guests
                WHERE ISNULL(IsDeleted, 0) = 0
                  AND ISNULL(Status, 'Active') = 'Active'
                  AND (
                        (@Email IS NOT NULL AND Email = @Email)
                        OR (@MobileNumber IS NOT NULL AND MobileNumber = @MobileNumber)
                      );
                """,
                new { user.Email, user.MobileNumber },
                cancellationToken: cancellationToken))).ToList()
            : [];

        return new CustomerIdentityScopeRecord
        {
            UserId = userId,
            CustomerIds = customers,
            GuestIds = guests,
            Email = user.Email,
            MobileNumber = user.MobileNumber
        };
    }

    public async Task<CustomerPagedResultRecord<PublicHotelRecord>> SearchPublicHotelsAsync(PublicHotelSearchCriteria criteria, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var parameters = new DynamicParameters();
        var where = new StringBuilder("WHERE ISNULL(h.IsDeleted, 0) = 0 AND ISNULL(h.IsActive, 1) = 1 AND ISNULL(h.Status, 'Active') = 'Active'");

        if (!string.IsNullOrWhiteSpace(criteria.Destination))
        {
            where.Append("""
                AND (
                    h.HotelName LIKE @Destination
                    OR h.Description LIKE @Destination
                    OR a.City LIKE @Destination
                    OR a.State LIKE @Destination
                    OR a.Country LIKE @Destination
                )
                """);
            parameters.Add("Destination", $"%{criteria.Destination}%");
        }

        if (criteria.MinPrice.HasValue)
        {
            where.Append(" AND ISNULL(price.LowestPricePerNight, 0) >= @MinPrice");
            parameters.Add("MinPrice", criteria.MinPrice.Value);
        }

        if (criteria.MaxPrice.HasValue)
        {
            where.Append(" AND ISNULL(price.LowestPricePerNight, 0) <= @MaxPrice");
            parameters.Add("MaxPrice", criteria.MaxPrice.Value);
        }

        parameters.Add("Offset", (Math.Max(1, criteria.Page) - 1) * Math.Clamp(criteria.PageSize, 1, 100));
        parameters.Add("PageSize", Math.Clamp(criteria.PageSize, 1, 100));

        var orderBy = criteria.Sort?.ToLowerInvariant() switch
        {
            "price-low" => "ISNULL(price.LowestPricePerNight, 0), h.DisplayOrder, h.HotelName",
            "price-high" => "ISNULL(price.LowestPricePerNight, 0) DESC, h.DisplayOrder, h.HotelName",
            "rating" => "ISNULL(h.StarRating, 0) DESC, h.DisplayOrder, h.HotelName",
            _ => "h.DisplayOrder, h.HotelName"
        };

        var rows = (await connection.QueryAsync<PublicHotelSqlRow>(new CommandDefinition(
            $"""
            SELECT
                h.HotelId,
                h.HotelName AS HotelName,
                h.Description,
                a.AddressLine1,
                a.AddressLine2,
                a.City,
                a.State,
                a.Country,
                a.PostalCode,
                a.Latitude,
                a.Longitude,
                h.StarRating,
                h.DefaultCurrencyCode AS CurrencyCode,
                ISNULL(price.LowestPricePerNight, 0) AS LowestPricePerNight,
                CAST(ISNULL(billing.AllowPayAtHotel, 1) AS bit) AS PayAtHotelAvailable,
                CAST(ISNULL(billing.AllowOnlinePayment, 1) AS bit) AS OnlinePaymentAvailable,
                CONVERT(varchar(5), ISNULL(ops.DefaultCheckInTime, CONVERT(time, '14:00')), 108) AS CheckInTime,
                CONVERT(varchar(5), ISNULL(ops.DefaultCheckoutTime, CONVERT(time, '11:00')), 108) AS CheckOutTime
            FROM dbo.Hotels h
            OUTER APPLY
            (
                SELECT TOP (1) *
                FROM dbo.HotelAddresses ha
                WHERE ha.HotelId = h.HotelId
                  AND ISNULL(ha.IsDeleted, 0) = 0
                  AND ISNULL(ha.Status, 'Active') = 'Active'
                ORDER BY ha.IsPrimary DESC, ha.CreatedOnUtc
            ) a
            OUTER APPLY
            (
                SELECT MIN(COALESCE(rtc.BaseRate, rt.BaseRate, rt.BasePrice, 0)) AS LowestPricePerNight
                FROM dbo.RoomTypes rt
                LEFT JOIN dbo.RoomRateCalendars rtc ON rtc.RoomTypeId = rt.RoomTypeId
                    AND rtc.HotelId = rt.HotelId
                    AND ISNULL(rtc.StopSell, 0) = 0
                    AND ISNULL(rtc.Status, 'Active') = 'Active'
                WHERE rt.HotelId = h.HotelId
                  AND ISNULL(rt.IsDeleted, 0) = 0
                  AND ISNULL(rt.IsActive, 1) = 1
                  AND ISNULL(rt.Status, 'Active') = 'Active'
            ) price
            OUTER APPLY
            (
                SELECT TOP (1) AllowPayAtHotel, AllowOnlinePayment
                FROM dbo.HotelBillingSettings
                WHERE HotelId = h.HotelId AND ISNULL(Status, 'Active') = 'Active'
                ORDER BY CreatedOnUtc DESC
            ) billing
            OUTER APPLY
            (
                SELECT TOP (1) DefaultCheckInTime, DefaultCheckoutTime
                FROM dbo.HotelOperationalSettings
                WHERE HotelId = h.HotelId AND ISNULL(Status, 'Active') = 'Active'
                ORDER BY CreatedOnUtc DESC
            ) ops
            {where}
            ORDER BY {orderBy}
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
            """,
            parameters,
            cancellationToken: cancellationToken))).ToList();

        var total = await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            $"""
            SELECT COUNT(1)
            FROM dbo.Hotels h
            OUTER APPLY
            (
                SELECT TOP (1) *
                FROM dbo.HotelAddresses ha
                WHERE ha.HotelId = h.HotelId
                  AND ISNULL(ha.IsDeleted, 0) = 0
                  AND ISNULL(ha.Status, 'Active') = 'Active'
                ORDER BY ha.IsPrimary DESC, ha.CreatedOnUtc
            ) a
            OUTER APPLY
            (
                SELECT MIN(COALESCE(rtc.BaseRate, rt.BaseRate, rt.BasePrice, 0)) AS LowestPricePerNight
                FROM dbo.RoomTypes rt
                LEFT JOIN dbo.RoomRateCalendars rtc ON rtc.RoomTypeId = rt.RoomTypeId
                    AND rtc.HotelId = rt.HotelId
                    AND ISNULL(rtc.StopSell, 0) = 0
                    AND ISNULL(rtc.Status, 'Active') = 'Active'
                WHERE rt.HotelId = h.HotelId
                  AND ISNULL(rt.IsDeleted, 0) = 0
                  AND ISNULL(rt.IsActive, 1) = 1
                  AND ISNULL(rt.Status, 'Active') = 'Active'
            ) price
            {where};
            """,
            parameters,
            cancellationToken: cancellationToken));

        var hotels = new List<PublicHotelRecord>();
        foreach (var row in rows)
        {
            var hotel = MapHotel(row);
            hotel.ImageUrls = await GetHotelImagesAsync(connection, hotel.HotelId, cancellationToken);
            hotel.Amenities = await GetHotelAmenitiesAsync(connection, hotel.HotelId, cancellationToken);
            hotels.Add(hotel);
        }

        return new CustomerPagedResultRecord<PublicHotelRecord>
        {
            Items = hotels,
            TotalCount = total,
            Page = Math.Max(1, criteria.Page),
            PageSize = Math.Clamp(criteria.PageSize, 1, 100)
        };
    }

    public async Task<PublicHotelRecord?> GetPublicHotelAsync(Guid hotelId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var row = await connection.QueryFirstOrDefaultAsync<PublicHotelSqlRow>(new CommandDefinition(
            """
            SELECT
                h.HotelId,
                h.HotelName AS HotelName,
                h.Description,
                a.AddressLine1,
                a.AddressLine2,
                a.City,
                a.State,
                a.Country,
                a.PostalCode,
                a.Latitude,
                a.Longitude,
                h.StarRating,
                h.DefaultCurrencyCode AS CurrencyCode,
                ISNULL(price.LowestPricePerNight, 0) AS LowestPricePerNight,
                CAST(ISNULL(billing.AllowPayAtHotel, 1) AS bit) AS PayAtHotelAvailable,
                CAST(ISNULL(billing.AllowOnlinePayment, 1) AS bit) AS OnlinePaymentAvailable,
                CONVERT(varchar(5), ISNULL(ops.DefaultCheckInTime, CONVERT(time, '14:00')), 108) AS CheckInTime,
                CONVERT(varchar(5), ISNULL(ops.DefaultCheckoutTime, CONVERT(time, '11:00')), 108) AS CheckOutTime
            FROM dbo.Hotels h
            OUTER APPLY
            (
                SELECT TOP (1) *
                FROM dbo.HotelAddresses ha
                WHERE ha.HotelId = h.HotelId
                  AND ISNULL(ha.IsDeleted, 0) = 0
                  AND ISNULL(ha.Status, 'Active') = 'Active'
                ORDER BY ha.IsPrimary DESC, ha.CreatedOnUtc
            ) a
            OUTER APPLY
            (
                SELECT MIN(COALESCE(rtc.BaseRate, rt.BaseRate, rt.BasePrice, 0)) AS LowestPricePerNight
                FROM dbo.RoomTypes rt
                LEFT JOIN dbo.RoomRateCalendars rtc ON rtc.RoomTypeId = rt.RoomTypeId
                    AND rtc.HotelId = rt.HotelId
                    AND ISNULL(rtc.StopSell, 0) = 0
                    AND ISNULL(rtc.Status, 'Active') = 'Active'
                WHERE rt.HotelId = h.HotelId
                  AND ISNULL(rt.IsDeleted, 0) = 0
                  AND ISNULL(rt.IsActive, 1) = 1
                  AND ISNULL(rt.Status, 'Active') = 'Active'
            ) price
            OUTER APPLY
            (
                SELECT TOP (1) AllowPayAtHotel, AllowOnlinePayment
                FROM dbo.HotelBillingSettings
                WHERE HotelId = h.HotelId AND ISNULL(Status, 'Active') = 'Active'
                ORDER BY CreatedOnUtc DESC
            ) billing
            OUTER APPLY
            (
                SELECT TOP (1) DefaultCheckInTime, DefaultCheckoutTime
                FROM dbo.HotelOperationalSettings
                WHERE HotelId = h.HotelId AND ISNULL(Status, 'Active') = 'Active'
                ORDER BY CreatedOnUtc DESC
            ) ops
            WHERE h.HotelId = @HotelId
              AND ISNULL(h.IsDeleted, 0) = 0
              AND ISNULL(h.IsActive, 1) = 1
              AND ISNULL(h.Status, 'Active') = 'Active';
            """,
            new { HotelId = hotelId },
            cancellationToken: cancellationToken));

        if (row is null) return null;
        var hotel = MapHotel(row);
        hotel.ImageUrls = await GetHotelImagesAsync(connection, hotel.HotelId, cancellationToken);
        hotel.Amenities = await GetHotelAmenitiesAsync(connection, hotel.HotelId, cancellationToken);
        hotel.RoomTypes = await GetRoomTypesAsync(connection, hotel.HotelId, null, cancellationToken);
        hotel.Policies = BuildHotelPolicies(hotel);
        return hotel;
    }

    public async Task<PublicRoomTypeRecord?> GetPublicRoomTypeAsync(Guid hotelId, Guid roomTypeId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return (await GetRoomTypesAsync(connection, hotelId, roomTypeId, cancellationToken)).FirstOrDefault();
    }

    public async Task<int?> GetPublicBookingSourceIdAsync(CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.ExecuteScalarAsync<int?>(new CommandDefinition(
            """
            SELECT TOP (1) Id
            FROM dbo.BookingSources
            WHERE ISNULL(IsDeleted, 0) = 0
              AND ISNULL(Status, 'Active') = 'Active'
              AND (
                    BookingSourceCode IN ('WEBSITE', 'ONLINE', 'DIRECT_ONLINE', 'CUSTOMER_WEB')
                    OR SourceType IN ('Online', 'Direct')
                  )
            ORDER BY CASE WHEN BookingSourceCode IN ('WEBSITE', 'CUSTOMER_WEB') THEN 0 ELSE 1 END, DisplayOrder, Id;
            """,
            cancellationToken: cancellationToken));
    }

    public async Task<int?> GetDefaultCustomerTypeIdAsync(CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.ExecuteScalarAsync<int?>(new CommandDefinition(
            """
            SELECT TOP (1) Id
            FROM dbo.CustomerTypes
            WHERE ISNULL(IsDeleted, 0) = 0 AND ISNULL(Status, 'Active') = 'Active'
            ORDER BY CASE WHEN CustomerTypeCode IN ('INDIVIDUAL', 'GUEST', 'RETAIL') THEN 0 ELSE 1 END, DisplayOrder, Id;
            """,
            cancellationToken: cancellationToken));
    }

    public async Task<int?> GetDefaultGuestTypeIdAsync(CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.ExecuteScalarAsync<int?>(new CommandDefinition(
            """
            SELECT TOP (1) Id
            FROM dbo.GuestTypes
            WHERE ISNULL(IsDeleted, 0) = 0 AND ISNULL(Status, 'Active') = 'Active'
            ORDER BY CASE WHEN GuestTypeCode IN ('ADULT', 'PRIMARY', 'GUEST') THEN 0 ELSE 1 END, DisplayOrder, Id;
            """,
            cancellationToken: cancellationToken));
    }

    public async Task<bool> IsPayAtHotelAllowedAsync(Guid hotelId, Guid ratePlanId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.ExecuteScalarAsync<bool>(new CommandDefinition(
            """
            SELECT CAST(CASE
                WHEN ISNULL(rp.PayAtHotelAllowed, 1) = 1 AND ISNULL(billing.AllowPayAtHotel, 1) = 1 THEN 1
                ELSE 0
            END AS bit)
            FROM dbo.RatePlans rp
            OUTER APPLY
            (
                SELECT TOP (1) AllowPayAtHotel
                FROM dbo.HotelBillingSettings
                WHERE HotelId = rp.HotelId AND ISNULL(Status, 'Active') = 'Active'
                ORDER BY CreatedOnUtc DESC
            ) billing
            WHERE rp.HotelId = @HotelId
              AND rp.Id = @RatePlanId
              AND ISNULL(rp.IsDeleted, 0) = 0
              AND ISNULL(rp.Status, 'Active') = 'Active';
            """,
            new { HotelId = hotelId, RatePlanId = ratePlanId },
            cancellationToken: cancellationToken));
    }

    public async Task<CustomerOwnedBookingRecord?> GetOwnedBookingAsync(Guid bookingId, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var parameters = ScopeParameters(scope);
        parameters.Add("BookingId", bookingId);
        var row = await connection.QueryFirstOrDefaultAsync<OwnedBookingSqlRow>(new CommandDefinition(
            OwnedBookingSelect() + $" WHERE b.BookingId = @BookingId AND {OwnershipPredicate(scope)};",
            parameters,
            cancellationToken: cancellationToken));
        return row is null ? null : MapOwnedBooking(row);
    }

    public async Task<CustomerOwnedBookingRecord?> GetOwnedBookingByNumberAsync(string bookingNumber, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var parameters = ScopeParameters(scope);
        parameters.Add("BookingNumber", bookingNumber);
        var row = await connection.QueryFirstOrDefaultAsync<OwnedBookingSqlRow>(new CommandDefinition(
            OwnedBookingSelect() + $" WHERE b.BookingNumber = @BookingNumber AND {OwnershipPredicate(scope)};",
            parameters,
            cancellationToken: cancellationToken));
        return row is null ? null : MapOwnedBooking(row);
    }

    public async Task<CustomerPagedResultRecord<CustomerOwnedBookingRecord>> ListOwnedBookingsAsync(CustomerBookingListCriteria criteria, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var parameters = ScopeParameters(scope);
        var where = new StringBuilder($"WHERE {OwnershipPredicate(scope)}");

        if (!string.IsNullOrWhiteSpace(criteria.Status))
        {
            where.Append(" AND b.BookingStatus = @Status");
            parameters.Add("Status", criteria.Status);
        }

        if (criteria.FromDate.HasValue)
        {
            where.Append(" AND b.CheckInDate >= @FromDate");
            parameters.Add("FromDate", criteria.FromDate.Value);
        }

        if (criteria.ToDate.HasValue)
        {
            where.Append(" AND b.CheckInDate <= @ToDate");
            parameters.Add("ToDate", criteria.ToDate.Value);
        }

        parameters.Add("Offset", (Math.Max(1, criteria.Page) - 1) * Math.Clamp(criteria.PageSize, 1, 100));
        parameters.Add("PageSize", Math.Clamp(criteria.PageSize, 1, 100));

        var rows = (await connection.QueryAsync<OwnedBookingSqlRow>(new CommandDefinition(
            OwnedBookingSelect() + $" {where} ORDER BY b.CheckInDate DESC, b.CreatedOnUtc DESC OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;",
            parameters,
            cancellationToken: cancellationToken))).Select(MapOwnedBooking).ToList();

        var total = await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            $"SELECT COUNT(1) {OwnedBookingFrom()} {where};",
            parameters,
            cancellationToken: cancellationToken));

        return new CustomerPagedResultRecord<CustomerOwnedBookingRecord>
        {
            Items = rows,
            TotalCount = total,
            Page = Math.Max(1, criteria.Page),
            PageSize = Math.Clamp(criteria.PageSize, 1, 100)
        };
    }

    public async Task<IReadOnlyList<CustomerOwnedBookingRoomRecord>> GetOwnedBookingRoomsAsync(Guid bookingId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<CustomerOwnedBookingRoomRecord>(new CommandDefinition(
            """
            SELECT
                brl.RoomTypeId,
                COALESCE(NULLIF(rt.RoomTypeName, ''), rt.Name, '') AS RoomTypeName,
                brl.RatePlanId,
                rp.RatePlanName,
                COALESCE(NULLIF(brl.NumberOfRooms, 0), NULLIF(brl.Rooms, 0), 1) AS Rooms,
                brl.Adults,
                brl.Children,
                ISNULL(brl.LineTotalAmount, 0) AS LineTotalAmount
            FROM dbo.BookingRoomLines brl
            LEFT JOIN dbo.RoomTypes rt ON rt.RoomTypeId = brl.RoomTypeId
            LEFT JOIN dbo.RatePlans rp ON rp.Id = brl.RatePlanId
            WHERE brl.BookingId = @BookingId
              AND ISNULL(brl.LineStatus, 'Active') <> 'Cancelled'
            ORDER BY brl.LineNumber;
            """,
            new { BookingId = bookingId },
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<IReadOnlyList<CustomerOwnedPaymentRecord>> GetOwnedBookingPaymentsAsync(Guid bookingId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<CustomerOwnedPaymentRecord>(new CommandDefinition(
            """
            SELECT
                COALESCE(bp.Id, bp.BookingPaymentId) AS PaymentId,
                bp.BookingId,
                ISNULL(b.BookingNumber, '') AS BookingNumber,
                bp.ReceiptNumber,
                ISNULL(bp.PaymentType, 'BookingPayment') AS PaymentType,
                ISNULL(bp.PaymentMode, '') AS PaymentMode,
                COALESCE(bp.PaymentAmount, bp.Amount, 0) AS PaymentAmount,
                ISNULL(bp.CurrencyCode, b.CurrencyCode) AS CurrencyCode,
                ISNULL(bp.PaymentStatus, '') AS PaymentStatus,
                bp.PaidOnUtc,
                bp.TransactionReference
            FROM dbo.BookingPayments bp
            INNER JOIN dbo.Bookings b ON b.BookingId = bp.BookingId
            WHERE bp.BookingId = @BookingId
            ORDER BY COALESCE(bp.PaidOnUtc, bp.CreatedOnUtc) DESC, bp.CreatedOnUtc DESC;
            """,
            new { BookingId = bookingId },
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<CustomerOwnedPaymentRecord?> GetOwnedPaymentAsync(Guid paymentId, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var parameters = ScopeParameters(scope);
        parameters.Add("PaymentId", paymentId);
        return await connection.QueryFirstOrDefaultAsync<CustomerOwnedPaymentRecord>(new CommandDefinition(
            $"""
            SELECT
                COALESCE(bp.Id, bp.BookingPaymentId) AS PaymentId,
                bp.BookingId,
                ISNULL(b.BookingNumber, '') AS BookingNumber,
                bp.ReceiptNumber,
                ISNULL(bp.PaymentType, 'BookingPayment') AS PaymentType,
                ISNULL(bp.PaymentMode, '') AS PaymentMode,
                COALESCE(bp.PaymentAmount, bp.Amount, 0) AS PaymentAmount,
                ISNULL(bp.CurrencyCode, b.CurrencyCode) AS CurrencyCode,
                ISNULL(bp.PaymentStatus, '') AS PaymentStatus,
                bp.PaidOnUtc,
                bp.TransactionReference
            FROM dbo.BookingPayments bp
            INNER JOIN dbo.Bookings b ON b.BookingId = bp.BookingId
            LEFT JOIN dbo.Customers c ON c.CustomerId = b.CustomerId
            LEFT JOIN dbo.Guests pg ON pg.GuestId = b.PrimaryGuestId
            WHERE COALESCE(bp.Id, bp.BookingPaymentId) = @PaymentId
              AND {OwnershipPredicate(scope)};
            """,
            parameters,
            cancellationToken: cancellationToken));
    }

    public async Task<CustomerPaymentSessionRecord> CreatePaymentSessionAsync(CustomerPaymentSessionCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var session = new CustomerPaymentSessionRecord
        {
            PaymentSessionId = $"cust_{Guid.NewGuid():N}",
            BookingId = command.BookingId,
            AmountDue = command.AmountDue,
            CurrencyCode = command.CurrencyCode,
            ProviderName = command.ProviderName,
            Status = "Pending",
            ExpiresOnUtc = DateTime.UtcNow.AddMinutes(20)
        };

        await connection.ExecuteAsync(new CommandDefinition(
            """
            IF OBJECT_ID(N'dbo.CustomerPaymentSessions', N'U') IS NOT NULL
            BEGIN
                INSERT INTO dbo.CustomerPaymentSessions
                    (PaymentSessionId, BookingId, AmountDue, CurrencyCode, ProviderName, Status, ReturnUrl, CancelUrl, ExpiresOnUtc, CreatedBy, CreatedOnUtc)
                VALUES
                    (@PaymentSessionId, @BookingId, @AmountDue, @CurrencyCode, @ProviderName, @Status, @ReturnUrl, @CancelUrl, @ExpiresOnUtc, @CreatedBy, SYSUTCDATETIME());
            END
            """,
            new
            {
                session.PaymentSessionId,
                session.BookingId,
                session.AmountDue,
                session.CurrencyCode,
                session.ProviderName,
                session.Status,
                command.ReturnUrl,
                command.CancelUrl,
                session.ExpiresOnUtc,
                CreatedBy = command.ActorUserId
            },
            cancellationToken: cancellationToken));

        return session;
    }

    public async Task<CustomerProfileRecord?> GetProfileAsync(CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QueryFirstOrDefaultAsync<CustomerProfileRecord>(new CommandDefinition(
            """
            SELECT TOP (1)
                c.CustomerId,
                @UserId AS UserId,
                COALESCE(c.FirstName, u.FirstName) AS FirstName,
                COALESCE(c.LastName, u.LastName) AS LastName,
                COALESCE(c.Email, u.Email) AS Email,
                COALESCE(c.MobileNumber, u.Phone) AS MobileNumber,
                COALESCE(h.DefaultCurrencyCode, 'INR') AS PreferredCurrency
            FROM dbo.Users u
            LEFT JOIN dbo.Customers c ON c.LinkedUserId = u.UserId AND ISNULL(c.IsDeleted, 0) = 0
            OUTER APPLY
            (
                SELECT TOP (1) h.DefaultCurrencyCode
                FROM dbo.Hotels h
                WHERE ISNULL(h.IsDeleted, 0) = 0 AND ISNULL(h.IsActive, 1) = 1
                ORDER BY h.IsDefaultHotel DESC, h.DisplayOrder
            ) h
            WHERE u.UserId = @UserId
            ORDER BY c.ModifiedOnUtc DESC, c.CreatedOnUtc DESC;
            """,
            new { scope.UserId },
            cancellationToken: cancellationToken));
    }

    public async Task<CustomerProfileRecord> UpsertProfileAsync(CustomerProfileUpdateCommand command, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE dbo.Users
            SET FirstName = @FirstName,
                LastName = @LastName,
                Email = COALESCE(@Email, Email),
                Phone = @MobileNumber
            WHERE UserId = @UserId;

            UPDATE dbo.Customers
            SET FirstName = @FirstName,
                LastName = @LastName,
                Email = @Email,
                MobileNumber = @MobileNumber,
                ModifiedBy = @UserId,
                ModifiedOnUtc = SYSUTCDATETIME()
            WHERE LinkedUserId = @UserId
              AND ISNULL(IsDeleted, 0) = 0;
            """,
            command,
            cancellationToken: cancellationToken));

        return await GetProfileAsync(scope, cancellationToken)
            ?? new CustomerProfileRecord
            {
                UserId = command.UserId,
                FirstName = command.FirstName,
                LastName = command.LastName,
                Email = command.Email,
                MobileNumber = command.MobileNumber,
                PreferredCurrency = command.PreferredCurrency,
                City = command.City,
                State = command.State,
                Country = command.Country,
                PostalCode = command.PostalCode
            };
    }

    private static async Task<IReadOnlyList<PublicRoomTypeRecord>> GetRoomTypesAsync(IDbConnection connection, Guid hotelId, Guid? roomTypeId, CancellationToken cancellationToken)
    {
        var rows = (await connection.QueryAsync<PublicRoomTypeSqlRow>(new CommandDefinition(
            $"""
            SELECT
                rt.RoomTypeId,
                rt.HotelId,
                COALESCE(NULLIF(rt.RoomTypeName, ''), rt.Name, '') AS RoomTypeName,
                rt.Description,
                rt.BaseOccupancy,
                rt.MaxOccupancy,
                rt.MaxAdults,
                rt.MaxChildren,
                COALESCE(rt.BaseRate, rt.BasePrice, price.LowestRate, 0) AS BaseRate,
                ISNULL(inv.AvailableRooms, availableRooms.RoomCount) AS AvailableRooms
            FROM dbo.RoomTypes rt
            OUTER APPLY
            (
                SELECT MIN(BaseRate) AS LowestRate
                FROM dbo.RoomRateCalendars rtc
                WHERE rtc.HotelId = rt.HotelId
                  AND rtc.RoomTypeId = rt.RoomTypeId
                  AND ISNULL(rtc.StopSell, 0) = 0
                  AND ISNULL(rtc.Status, 'Active') = 'Active'
            ) price
            OUTER APPLY
            (
                SELECT TOP (1) AvailableRooms
                FROM dbo.RoomInventories ri
                WHERE ri.HotelId = rt.HotelId
                  AND ri.RoomTypeId = rt.RoomTypeId
                  AND ri.InventoryDate >= CONVERT(date, SYSUTCDATETIME())
                  AND ISNULL(ri.StopSell, 0) = 0
                  AND ISNULL(ri.Status, 'Active') = 'Active'
                ORDER BY ri.InventoryDate
            ) inv
            OUTER APPLY
            (
                SELECT COUNT(1) AS RoomCount
                FROM dbo.Rooms r
                WHERE r.RoomTypeId = rt.RoomTypeId
                  AND ISNULL(r.IsDeleted, 0) = 0
                  AND ISNULL(r.IsActive, 1) = 1
                  AND ISNULL(r.IsAvailableForBooking, 1) = 1
                  AND ISNULL(r.OperationalStatus, 'Active') = 'Active'
            ) availableRooms
            WHERE rt.HotelId = @HotelId
              {(roomTypeId.HasValue ? "AND rt.RoomTypeId = @RoomTypeId" : string.Empty)}
              AND ISNULL(rt.IsDeleted, 0) = 0
              AND ISNULL(rt.IsActive, 1) = 1
              AND ISNULL(rt.Status, 'Active') = 'Active'
            ORDER BY rt.DisplayOrder, rt.RoomTypeName, rt.Name;
            """,
            new { HotelId = hotelId, RoomTypeId = roomTypeId },
            cancellationToken: cancellationToken))).ToList();

        var rooms = new List<PublicRoomTypeRecord>();
        foreach (var row in rows)
        {
            var room = new PublicRoomTypeRecord
            {
                RoomTypeId = row.RoomTypeId,
                HotelId = row.HotelId,
                RoomTypeName = row.RoomTypeName,
                Description = row.Description,
                BaseOccupancy = row.BaseOccupancy,
                MaxOccupancy = row.MaxOccupancy,
                MaxAdults = row.MaxAdults,
                MaxChildren = row.MaxChildren,
                BaseRate = row.BaseRate,
                AvailableRooms = row.AvailableRooms,
                ImageUrls = await GetRoomTypeImagesAsync(connection, row.RoomTypeId, cancellationToken),
                Amenities = await GetRoomTypeAmenitiesAsync(connection, row.RoomTypeId, cancellationToken),
                RatePlans = await GetRatePlansAsync(connection, hotelId, row.RoomTypeId, cancellationToken)
            };
            rooms.Add(room);
        }

        return rooms;
    }

    private static async Task<IReadOnlyList<PublicRatePlanRecord>> GetRatePlansAsync(IDbConnection connection, Guid hotelId, Guid roomTypeId, CancellationToken cancellationToken)
    {
        var rows = await connection.QueryAsync<PublicRatePlanRecord>(new CommandDefinition(
            """
            SELECT DISTINCT
                rp.Id AS RatePlanId,
                rp.RatePlanName,
                rp.Description,
                rp.IsRefundable,
                rp.PayAtHotelAllowed,
                rp.OnlinePaymentRequired,
                rp.MinimumStayNights,
                rp.MaximumStayNights,
                rp.CancellationPolicyId,
                cp.PolicyName AS CancellationPolicyName,
                cp.Description AS CancellationPolicySummary,
                CAST(ISNULL(cp.RefundAllowed, rp.IsRefundable) AS bit) AS CancellationRefundAllowed
            FROM dbo.RatePlans rp
            LEFT JOIN dbo.CancellationPolicies cp ON cp.Id = rp.CancellationPolicyId
            WHERE rp.HotelId = @HotelId
              AND ISNULL(rp.IsDeleted, 0) = 0
              AND ISNULL(rp.Status, 'Active') = 'Active'
              AND (
                    EXISTS (
                        SELECT 1 FROM dbo.RoomRateCalendars rtc
                        WHERE rtc.HotelId = rp.HotelId
                          AND rtc.RatePlanId = rp.Id
                          AND rtc.RoomTypeId = @RoomTypeId
                          AND ISNULL(rtc.StopSell, 0) = 0
                          AND ISNULL(rtc.Status, 'Active') = 'Active'
                    )
                    OR NOT EXISTS (
                        SELECT 1 FROM dbo.RoomRateCalendars rtc
                        WHERE rtc.HotelId = rp.HotelId
                          AND rtc.RatePlanId = rp.Id
                    )
                  )
            ORDER BY rp.RatePlanName;
            """,
            new { HotelId = hotelId, RoomTypeId = roomTypeId },
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    private static async Task<IReadOnlyList<string>> GetHotelImagesAsync(IDbConnection connection, Guid hotelId, CancellationToken cancellationToken)
    {
        var rows = await connection.QueryAsync<string>(new CommandDefinition(
            """
            SELECT FileUrl
            FROM dbo.HotelMediaAssets
            WHERE HotelId = @HotelId
              AND ISNULL(IsDeleted, 0) = 0
              AND ISNULL(Status, 'Active') = 'Active'
              AND FileUrl IS NOT NULL
            ORDER BY IsPrimary DESC, DisplayOrder, CreatedOnUtc;
            """,
            new { HotelId = hotelId },
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    private static async Task<IReadOnlyList<string>> GetHotelAmenitiesAsync(IDbConnection connection, Guid hotelId, CancellationToken cancellationToken)
    {
        var rows = await connection.QueryAsync<string>(new CommandDefinition(
            """
            SELECT a.AmenityName
            FROM dbo.HotelAmenities ha
            INNER JOIN dbo.Amenities a ON a.Id = ha.AmenityId
            WHERE ha.HotelId = @HotelId
              AND ISNULL(ha.IsDeleted, 0) = 0
              AND ISNULL(ha.IsAvailable, 1) = 1
              AND ISNULL(ha.Status, 'Active') = 'Active'
              AND ISNULL(a.IsDeleted, 0) = 0
              AND ISNULL(a.Status, 'Active') = 'Active'
            ORDER BY ha.DisplayOrder, a.AmenityName;
            """,
            new { HotelId = hotelId },
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    private static async Task<IReadOnlyList<string>> GetRoomTypeImagesAsync(IDbConnection connection, Guid roomTypeId, CancellationToken cancellationToken)
    {
        var rows = await connection.QueryAsync<string>(new CommandDefinition(
            """
            SELECT DISTINCT rma.FileUrl
            FROM dbo.RoomMediaAssets rma
            INNER JOIN dbo.Rooms r ON r.RoomId = rma.RoomId
            WHERE r.RoomTypeId = @RoomTypeId
              AND ISNULL(rma.IsDeleted, 0) = 0
              AND ISNULL(rma.Status, 'Active') = 'Active'
              AND rma.FileUrl IS NOT NULL
            ORDER BY rma.FileUrl;
            """,
            new { RoomTypeId = roomTypeId },
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    private static async Task<IReadOnlyList<string>> GetRoomTypeAmenitiesAsync(IDbConnection connection, Guid roomTypeId, CancellationToken cancellationToken)
    {
        var rows = await connection.QueryAsync<string>(new CommandDefinition(
            """
            SELECT a.AmenityName
            FROM dbo.RoomTypeAmenities rta
            INNER JOIN dbo.Amenities a ON a.Id = rta.AmenityId
            WHERE rta.RoomTypeId = @RoomTypeId
              AND ISNULL(rta.IsDeleted, 0) = 0
              AND ISNULL(rta.IsAvailable, 1) = 1
              AND ISNULL(rta.Status, 'Active') = 'Active'
              AND ISNULL(a.IsDeleted, 0) = 0
              AND ISNULL(a.Status, 'Active') = 'Active'
            ORDER BY rta.DisplayOrder, a.AmenityName;
            """,
            new { RoomTypeId = roomTypeId },
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    private static PublicHotelRecord MapHotel(PublicHotelSqlRow row) => new()
    {
        HotelId = row.HotelId,
        HotelName = row.HotelName,
        Description = row.Description,
        City = row.City,
        State = row.State,
        Country = row.Country,
        AddressLine1 = row.AddressLine1,
        AddressLine2 = row.AddressLine2,
        PostalCode = row.PostalCode,
        Latitude = row.Latitude,
        Longitude = row.Longitude,
        StarRating = row.StarRating,
        CurrencyCode = row.CurrencyCode,
        LowestPricePerNight = row.LowestPricePerNight,
        PayAtHotelAvailable = row.PayAtHotelAvailable,
        OnlinePaymentAvailable = row.OnlinePaymentAvailable,
        CheckInTime = string.IsNullOrWhiteSpace(row.CheckInTime) ? "14:00" : row.CheckInTime,
        CheckOutTime = string.IsNullOrWhiteSpace(row.CheckOutTime) ? "11:00" : row.CheckOutTime
    };

    private static CustomerOwnedBookingRecord MapOwnedBooking(OwnedBookingSqlRow row) => new()
    {
        BookingId = row.BookingId,
        BookingNumber = row.BookingNumber,
        HotelId = row.HotelId,
        HotelName = row.HotelName,
        CustomerId = row.CustomerId,
        PrimaryGuestId = row.PrimaryGuestId,
        RoomTypeId = row.RoomTypeId,
        RoomTypeName = row.RoomTypeName,
        CheckInDate = DateOnly.FromDateTime(row.CheckInDate),
        CheckoutDate = DateOnly.FromDateTime(row.CheckoutDate),
        Nights = Math.Max(1, (row.CheckoutDate.Date - row.CheckInDate.Date).Days),
        Rooms = row.Rooms,
        Guests = row.Guests,
        BookingStatus = row.BookingStatus,
        PaymentStatus = row.PaymentStatus,
        CurrencyCode = row.CurrencyCode,
        GrandTotalAmount = row.GrandTotalAmount,
        PaidAmount = row.PaidAmount,
        BalanceAmount = row.BalanceAmount,
        RefundDueAmount = row.RefundDueAmount,
        GuestName = row.GuestName,
        GuestEmail = row.GuestEmail,
        GuestMobileNumber = row.GuestMobileNumber,
        SpecialRequests = row.SpecialRequests,
        HeroImageUrl = row.HeroImageUrl,
        RowVersion = row.RowVersion ?? []
    };

    private static DynamicParameters ScopeParameters(CustomerIdentityScopeRecord scope)
    {
        var parameters = new DynamicParameters();
        parameters.Add("UserId", scope.UserId);
        parameters.Add("CustomerIds", scope.CustomerIds);
        parameters.Add("GuestIds", scope.GuestIds);
        parameters.Add("Email", scope.Email);
        parameters.Add("MobileNumber", scope.MobileNumber);
        return parameters;
    }

    private static string OwnershipPredicate(CustomerIdentityScopeRecord scope)
    {
        var predicates = new List<string> { "ISNULL(b.IsDeleted, 0) = 0" };
        var ownerPredicates = new List<string>
        {
            "c.LinkedUserId = @UserId"
        };

        if (scope.CustomerIds.Count > 0) ownerPredicates.Add("b.CustomerId IN @CustomerIds");
        if (scope.GuestIds.Count > 0) ownerPredicates.Add("b.PrimaryGuestId IN @GuestIds");
        if (!string.IsNullOrWhiteSpace(scope.Email)) ownerPredicates.Add("(c.Email = @Email OR pg.Email = @Email)");
        if (!string.IsNullOrWhiteSpace(scope.MobileNumber)) ownerPredicates.Add("(c.MobileNumber = @MobileNumber OR pg.MobileNumber = @MobileNumber OR pg.Phone = @MobileNumber)");

        predicates.Add($"({string.Join(" OR ", ownerPredicates)})");
        return string.Join(" AND ", predicates);
    }

    private static string OwnedBookingSelect() =>
        $"""
        SELECT
            b.BookingId,
            ISNULL(b.BookingNumber, '') AS BookingNumber,
            b.HotelId,
            h.HotelName AS HotelName,
            b.CustomerId,
            b.PrimaryGuestId,
            firstLine.RoomTypeId,
            COALESCE(NULLIF(rt.RoomTypeName, ''), rt.Name, '') AS RoomTypeName,
            b.CheckInDate,
            b.CheckoutDate,
            ISNULL(b.TotalRooms, firstLine.Rooms) AS Rooms,
            ISNULL(b.Adults, 0) + ISNULL(b.Children, 0) + ISNULL(b.Infants, 0) AS Guests,
            ISNULL(b.BookingStatus, '') AS BookingStatus,
            ISNULL(b.PaymentStatus, 'Unpaid') AS PaymentStatus,
            ISNULL(b.CurrencyCode, h.DefaultCurrencyCode) AS CurrencyCode,
            COALESCE(b.GrandTotalAmount, b.TotalAmount, 0) AS GrandTotalAmount,
            COALESCE(b.PaidAmount, b.AmountPaid, 0) AS PaidAmount,
            ISNULL(b.BalanceAmount, 0) AS BalanceAmount,
            ISNULL(b.RefundDueAmount, 0) AS RefundDueAmount,
            LTRIM(RTRIM(COALESCE(NULLIF(CONCAT(pg.FirstName, ' ', pg.LastName), ' '), NULLIF(CONCAT(c.FirstName, ' ', c.LastName), ' '), c.CompanyName, ''))) AS GuestName,
            COALESCE(pg.Email, c.Email) AS GuestEmail,
            COALESCE(pg.MobileNumber, pg.Phone, c.MobileNumber) AS GuestMobileNumber,
            b.SpecialRequest AS SpecialRequests,
            media.FileUrl AS HeroImageUrl,
            b.RowVersion
        {OwnedBookingFrom()}
        """;

    private static string OwnedBookingFrom() =>
        """
        FROM dbo.Bookings b
        INNER JOIN dbo.Hotels h ON h.HotelId = b.HotelId
        LEFT JOIN dbo.Customers c ON c.CustomerId = b.CustomerId
        LEFT JOIN dbo.Guests pg ON pg.GuestId = b.PrimaryGuestId
        OUTER APPLY
        (
            SELECT TOP (1)
                brl.RoomTypeId,
                COALESCE(NULLIF(brl.NumberOfRooms, 0), NULLIF(brl.Rooms, 0), 1) AS Rooms
            FROM dbo.BookingRoomLines brl
            WHERE brl.BookingId = b.BookingId
              AND ISNULL(brl.LineStatus, 'Active') <> 'Cancelled'
            ORDER BY brl.LineNumber
        ) firstLine
        LEFT JOIN dbo.RoomTypes rt ON rt.RoomTypeId = firstLine.RoomTypeId
        OUTER APPLY
        (
            SELECT TOP (1) FileUrl
            FROM dbo.HotelMediaAssets hma
            WHERE hma.HotelId = b.HotelId
              AND ISNULL(hma.IsDeleted, 0) = 0
              AND ISNULL(hma.Status, 'Active') = 'Active'
              AND hma.FileUrl IS NOT NULL
            ORDER BY hma.IsPrimary DESC, hma.DisplayOrder, hma.CreatedOnUtc
        ) media
        """;

    private static IReadOnlyList<string> BuildHotelPolicies(PublicHotelRecord hotel)
    {
        var policies = new List<string>
        {
            $"Check-in from {hotel.CheckInTime}",
            $"Check-out by {hotel.CheckOutTime}"
        };

        if (hotel.PayAtHotelAvailable) policies.Add("Pay at hotel available on eligible rates.");
        if (hotel.OnlinePaymentAvailable) policies.Add("Online payment accepted on eligible rates.");
        return policies;
    }

    private static async Task<bool> GuestTableExistsAsync(IDbConnection connection, CancellationToken cancellationToken) =>
        await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            "SELECT CASE WHEN OBJECT_ID(N'dbo.Guests', N'U') IS NULL THEN 0 ELSE 1 END;",
            cancellationToken: cancellationToken)) == 1;

    private sealed class UserScopeSqlRow
    {
        public Guid UserId { get; set; }
        public string? Email { get; set; }
        public string? MobileNumber { get; set; }
    }

    private sealed class PublicHotelSqlRow
    {
        public Guid HotelId { get; set; }
        public string HotelName { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? AddressLine1 { get; set; }
        public string? AddressLine2 { get; set; }
        public string? City { get; set; }
        public string? State { get; set; }
        public string? Country { get; set; }
        public string? PostalCode { get; set; }
        public decimal? Latitude { get; set; }
        public decimal? Longitude { get; set; }
        public byte? StarRating { get; set; }
        public string CurrencyCode { get; set; } = "INR";
        public decimal LowestPricePerNight { get; set; }
        public bool PayAtHotelAvailable { get; set; }
        public bool OnlinePaymentAvailable { get; set; }
        public string CheckInTime { get; set; } = "14:00";
        public string CheckOutTime { get; set; } = "11:00";
    }

    private sealed class PublicRoomTypeSqlRow
    {
        public Guid RoomTypeId { get; set; }
        public Guid HotelId { get; set; }
        public string RoomTypeName { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int BaseOccupancy { get; set; }
        public int MaxOccupancy { get; set; }
        public int MaxAdults { get; set; }
        public int MaxChildren { get; set; }
        public decimal BaseRate { get; set; }
        public int AvailableRooms { get; set; }
    }

    private sealed class OwnedBookingSqlRow
    {
        public Guid BookingId { get; set; }
        public string BookingNumber { get; set; } = string.Empty;
        public Guid HotelId { get; set; }
        public string HotelName { get; set; } = string.Empty;
        public Guid? CustomerId { get; set; }
        public Guid? PrimaryGuestId { get; set; }
        public Guid? RoomTypeId { get; set; }
        public string RoomTypeName { get; set; } = string.Empty;
        public DateTime CheckInDate { get; set; }
        public DateTime CheckoutDate { get; set; }
        public int Rooms { get; set; }
        public int Guests { get; set; }
        public string BookingStatus { get; set; } = string.Empty;
        public string PaymentStatus { get; set; } = string.Empty;
        public string CurrencyCode { get; set; } = "INR";
        public decimal GrandTotalAmount { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal BalanceAmount { get; set; }
        public decimal RefundDueAmount { get; set; }
        public string? GuestName { get; set; }
        public string? GuestEmail { get; set; }
        public string? GuestMobileNumber { get; set; }
        public string? SpecialRequests { get; set; }
        public string? HeroImageUrl { get; set; }
        public byte[]? RowVersion { get; set; }
    }
}
