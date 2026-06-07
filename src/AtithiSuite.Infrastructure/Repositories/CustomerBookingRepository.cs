using System.Data;
using System.Text;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;

namespace AtithiSuite.Infrastructure.Repositories;

public sealed class CustomerBookingRepository : ICustomerBookingRepository, ICustomerPaymentHoldExpiryRepository
{
    private readonly IDbConnectionFactory _db;

    public CustomerBookingRepository(IDbConnectionFactory db) => _db = db;

    public async Task<CustomerIdentityScopeRecord> GetCustomerScopeAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var user = await connection.QuerySingleOrDefaultAsync<UserScopeSqlRow>(new CommandDefinition(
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

        var customerAccountId = await connection.ExecuteScalarAsync<Guid?>(new CommandDefinition(
            """
            IF OBJECT_ID(N'dbo.CustomerAccounts', N'U') IS NOT NULL
            BEGIN
                SELECT TOP (1) CustomerAccountId
                FROM dbo.CustomerAccounts
                WHERE ISNULL(Status, 'Active') = 'Active'
                  AND (
                        CustomerId IN @CustomerIds
                        OR GuestId IN @GuestIds
                        OR (@Email IS NOT NULL AND Email = @Email)
                        OR (@MobileNumber IS NOT NULL AND MobileNumber = @MobileNumber)
                      )
                ORDER BY LastLoginOnUtc DESC, CreatedOnUtc DESC;
            END
            """,
            new { CustomerIds = customers, GuestIds = guests, user.Email, user.MobileNumber },
            cancellationToken: cancellationToken));

        return new CustomerIdentityScopeRecord
        {
            UserId = userId,
            CustomerAccountId = customerAccountId,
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

        var languageCode = string.IsNullOrWhiteSpace(criteria.LanguageCode) ? "en-IN" : criteria.LanguageCode;
        parameters.Add("LanguageCode", languageCode);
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
                LOWER(REPLACE(LTRIM(RTRIM(h.HotelName)), N' ', N'-')) AS Slug,
                COALESCE(NULLIF(hct.DisplayName, N''), h.HotelName) AS HotelName,
                COALESCE(NULLIF(hct.ShortDescription, N''), h.Description) AS Description,
                @LanguageCode AS LanguageCode,
                CAST(CASE
                    WHEN @LanguageCode <> N'en-IN'
                     AND (
                            hct.Id IS NULL
                            OR NULLIF(hct.DisplayName, N'') IS NULL
                            OR NULLIF(hct.ShortDescription, N'') IS NULL
                            OR NULLIF(hct.SeoTitle, N'') IS NULL
                            OR NULLIF(hct.SeoDescription, N'') IS NULL
                        )
                    THEN 1 ELSE 0 END AS bit) AS TranslationFallbackUsed,
                COALESCE(NULLIF(hct.SeoTitle, N''), h.HotelName) AS SeoTitle,
                COALESCE(NULLIF(hct.SeoDescription, N''), NULLIF(hct.ShortDescription, N''), h.Description) AS SeoDescription,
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
            LEFT JOIN dbo.HotelContentTranslations hct ON hct.HotelId = h.HotelId AND hct.LanguageCode = @LanguageCode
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
            hotel.Amenities = await GetHotelAmenitiesAsync(connection, hotel.HotelId, languageCode, cancellationToken);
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

    public Task<PublicHotelRecord?> GetPublicHotelAsync(Guid hotelId, CancellationToken cancellationToken = default) =>
        GetPublicHotelAsync(hotelId, "en-IN", cancellationToken);

    public async Task<PublicHotelRecord?> GetPublicHotelAsync(Guid hotelId, string languageCode, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var row = await connection.QuerySingleOrDefaultAsync<PublicHotelSqlRow>(new CommandDefinition(
            """
            SELECT
                h.HotelId,
                LOWER(REPLACE(LTRIM(RTRIM(h.HotelName)), N' ', N'-')) AS Slug,
                COALESCE(NULLIF(hct.DisplayName, N''), h.HotelName) AS HotelName,
                COALESCE(NULLIF(hct.ShortDescription, N''), h.Description) AS Description,
                @LanguageCode AS LanguageCode,
                CAST(CASE
                    WHEN @LanguageCode <> N'en-IN'
                     AND (
                            hct.Id IS NULL
                            OR NULLIF(hct.DisplayName, N'') IS NULL
                            OR NULLIF(hct.ShortDescription, N'') IS NULL
                            OR NULLIF(hct.SeoTitle, N'') IS NULL
                            OR NULLIF(hct.SeoDescription, N'') IS NULL
                        )
                    THEN 1 ELSE 0 END AS bit) AS TranslationFallbackUsed,
                COALESCE(NULLIF(hct.SeoTitle, N''), h.HotelName) AS SeoTitle,
                COALESCE(NULLIF(hct.SeoDescription, N''), NULLIF(hct.ShortDescription, N''), h.Description) AS SeoDescription,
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
            LEFT JOIN dbo.HotelContentTranslations hct ON hct.HotelId = h.HotelId AND hct.LanguageCode = @LanguageCode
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
            new { HotelId = hotelId, LanguageCode = languageCode },
            cancellationToken: cancellationToken));

        if (row is null) return null;
        var hotel = MapHotel(row);
        hotel.ImageUrls = await GetHotelImagesAsync(connection, hotel.HotelId, cancellationToken);
        hotel.Amenities = await GetHotelAmenitiesAsync(connection, hotel.HotelId, languageCode, cancellationToken);
        hotel.RoomTypes = await GetRoomTypesAsync(connection, hotel.HotelId, null, languageCode, cancellationToken);
        hotel.Policies = BuildHotelPolicies(hotel);
        return hotel;
    }

    public Task<IReadOnlyList<PublicRoomTypeRecord>> GetPublicHotelRoomsAsync(Guid hotelId, CancellationToken cancellationToken = default) =>
        GetPublicHotelRoomsAsync(hotelId, "en-IN", cancellationToken);

    public async Task<IReadOnlyList<PublicRoomTypeRecord>> GetPublicHotelRoomsAsync(Guid hotelId, string languageCode, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await GetRoomTypesAsync(connection, hotelId, null, languageCode, cancellationToken);
    }

    public Task<PublicRoomTypeRecord?> GetPublicRoomTypeAsync(Guid hotelId, Guid roomTypeId, CancellationToken cancellationToken = default) =>
        GetPublicRoomTypeAsync(hotelId, roomTypeId, "en-IN", cancellationToken);

    public async Task<PublicRoomTypeRecord?> GetPublicRoomTypeAsync(Guid hotelId, Guid roomTypeId, string languageCode, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return (await GetRoomTypesAsync(connection, hotelId, roomTypeId, languageCode, cancellationToken)).FirstOrDefault();
    }

    public Task<IReadOnlyList<string>> GetPublicHotelAmenitiesAsync(Guid hotelId, CancellationToken cancellationToken = default) =>
        GetPublicHotelAmenitiesAsync(hotelId, "en-IN", cancellationToken);

    public async Task<IReadOnlyList<string>> GetPublicHotelAmenitiesAsync(Guid hotelId, string languageCode, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await GetHotelAmenitiesAsync(connection, hotelId, languageCode, cancellationToken);
    }

    public Task<IReadOnlyList<string>> GetPublicHotelPoliciesAsync(Guid hotelId, CancellationToken cancellationToken = default) =>
        GetPublicHotelPoliciesAsync(hotelId, "en-IN", cancellationToken);

    public async Task<IReadOnlyList<string>> GetPublicHotelPoliciesAsync(Guid hotelId, string languageCode, CancellationToken cancellationToken = default)
    {
        var hotel = await GetPublicHotelAsync(hotelId, languageCode, cancellationToken);
        return hotel?.Policies ?? Array.Empty<string>();
    }

    public async Task<IReadOnlyList<string>> GetPublicHotelGalleryAsync(Guid hotelId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await GetHotelImagesAsync(connection, hotelId, cancellationToken);
    }

    public async Task<IReadOnlyList<PublicReviewRecord>> GetApprovedPublicReviewsAsync(Guid hotelId, int pageSize = 10, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<PublicReviewRecord>(new CommandDefinition(
            """
            IF OBJECT_ID(N'dbo.CustomerReviews', N'U') IS NOT NULL
            BEGIN
                SELECT TOP (@PageSize)
                    cr.ReviewId,
                    cr.BookingId,
                    cr.HotelId,
                    COALESCE(NULLIF(LTRIM(RTRIM(CONCAT(c.FirstName, ' ', c.LastName))), ''), 'Guest') AS ReviewerName,
                    cr.Rating,
                    cr.Title,
                    cr.Comment,
                    cr.Status,
                    cr.SubmittedOnUtc
                FROM dbo.CustomerReviews cr
                LEFT JOIN dbo.Bookings b ON b.BookingId = cr.BookingId
                LEFT JOIN dbo.Customers c ON c.CustomerId = b.CustomerId
                WHERE cr.HotelId = @HotelId
                  AND cr.Status IN ('Approved', 'Published')
                ORDER BY cr.SubmittedOnUtc DESC;
            END
            """,
            new { HotelId = hotelId, PageSize = Math.Clamp(pageSize, 1, 50) },
            cancellationToken: cancellationToken));
        return rows.ToList();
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

    public async Task<CustomerApiIdempotencyKeyRecord?> TryCreateApiIdempotencyKeyAsync(CustomerApiIdempotencyKeyCreateCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<CustomerApiIdempotencyKeyRecord>(new CommandDefinition(
            """
            IF OBJECT_ID(N'dbo.ApiIdempotencyKeys', N'U') IS NULL
            BEGIN
                SELECT TOP (0)
                    CAST(NULL AS uniqueidentifier) AS Id,
                    CAST(NULL AS nvarchar(120)) AS IdempotencyKey,
                    CAST(NULL AS nvarchar(250)) AS Endpoint,
                    CAST(NULL AS uniqueidentifier) AS CustomerAccountId,
                    CAST(NULL AS nvarchar(128)) AS RequestHash,
                    CAST(NULL AS int) AS ResponseStatusCode,
                    CAST(NULL AS nvarchar(max)) AS ResponseBody,
                    CAST(NULL AS datetime2) AS ExpiresOnUtc,
                    CAST(NULL AS datetime2) AS CreatedOnUtc;
                RETURN;
            END;

            DELETE FROM dbo.ApiIdempotencyKeys
            WHERE ExpiresOnUtc <= SYSUTCDATETIME();

            IF NOT EXISTS (
                SELECT 1
                FROM dbo.ApiIdempotencyKeys WITH (UPDLOCK, HOLDLOCK)
                WHERE Endpoint = @Endpoint
                  AND IdempotencyKey = @IdempotencyKey
            )
            BEGIN
                INSERT INTO dbo.ApiIdempotencyKeys
                    (IdempotencyKey, Endpoint, CustomerAccountId, RequestHash, ExpiresOnUtc)
                VALUES
                    (@IdempotencyKey, @Endpoint, @CustomerAccountId, @RequestHash, @ExpiresOnUtc);
            END;

            SELECT TOP (1)
                Id,
                IdempotencyKey,
                Endpoint,
                CustomerAccountId,
                RequestHash,
                ResponseStatusCode,
                ResponseBody,
                ExpiresOnUtc,
                CreatedOnUtc
            FROM dbo.ApiIdempotencyKeys
            WHERE Endpoint = @Endpoint
              AND IdempotencyKey = @IdempotencyKey;
            """,
            command,
            cancellationToken: cancellationToken));
    }

    public async Task<CustomerApiIdempotencyKeyRecord?> GetApiIdempotencyKeyAsync(string endpoint, string idempotencyKey, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<CustomerApiIdempotencyKeyRecord>(new CommandDefinition(
            """
            IF OBJECT_ID(N'dbo.ApiIdempotencyKeys', N'U') IS NULL
            BEGIN
                SELECT TOP (0)
                    CAST(NULL AS uniqueidentifier) AS Id,
                    CAST(NULL AS nvarchar(120)) AS IdempotencyKey,
                    CAST(NULL AS nvarchar(250)) AS Endpoint,
                    CAST(NULL AS uniqueidentifier) AS CustomerAccountId,
                    CAST(NULL AS nvarchar(128)) AS RequestHash,
                    CAST(NULL AS int) AS ResponseStatusCode,
                    CAST(NULL AS nvarchar(max)) AS ResponseBody,
                    CAST(NULL AS datetime2) AS ExpiresOnUtc,
                    CAST(NULL AS datetime2) AS CreatedOnUtc;
                RETURN;
            END;

            SELECT TOP (1)
                Id,
                IdempotencyKey,
                Endpoint,
                CustomerAccountId,
                RequestHash,
                ResponseStatusCode,
                ResponseBody,
                ExpiresOnUtc,
                CreatedOnUtc
            FROM dbo.ApiIdempotencyKeys
            WHERE Endpoint = @Endpoint
              AND IdempotencyKey = @IdempotencyKey
              AND ExpiresOnUtc > SYSUTCDATETIME();
            """,
            new { Endpoint = endpoint, IdempotencyKey = idempotencyKey },
            cancellationToken: cancellationToken));
    }

    public async Task<CustomerApiIdempotencyKeyRecord?> CompleteApiIdempotencyKeyAsync(CustomerApiIdempotencyKeyCompleteCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<CustomerApiIdempotencyKeyRecord>(new CommandDefinition(
            """
            IF OBJECT_ID(N'dbo.ApiIdempotencyKeys', N'U') IS NULL
            BEGIN
                SELECT TOP (0)
                    CAST(NULL AS uniqueidentifier) AS Id,
                    CAST(NULL AS nvarchar(120)) AS IdempotencyKey,
                    CAST(NULL AS nvarchar(250)) AS Endpoint,
                    CAST(NULL AS uniqueidentifier) AS CustomerAccountId,
                    CAST(NULL AS nvarchar(128)) AS RequestHash,
                    CAST(NULL AS int) AS ResponseStatusCode,
                    CAST(NULL AS nvarchar(max)) AS ResponseBody,
                    CAST(NULL AS datetime2) AS ExpiresOnUtc,
                    CAST(NULL AS datetime2) AS CreatedOnUtc;
                RETURN;
            END;

            UPDATE dbo.ApiIdempotencyKeys WITH (UPDLOCK, HOLDLOCK)
            SET ResponseStatusCode = @ResponseStatusCode,
                ResponseBody = @ResponseBody
            WHERE Endpoint = @Endpoint
              AND IdempotencyKey = @IdempotencyKey
              AND ExpiresOnUtc > SYSUTCDATETIME();

            SELECT TOP (1)
                Id,
                IdempotencyKey,
                Endpoint,
                CustomerAccountId,
                RequestHash,
                ResponseStatusCode,
                ResponseBody,
                ExpiresOnUtc,
                CreatedOnUtc
            FROM dbo.ApiIdempotencyKeys
            WHERE Endpoint = @Endpoint
              AND IdempotencyKey = @IdempotencyKey
              AND ExpiresOnUtc > SYSUTCDATETIME();
            """,
            command,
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
        var row = await connection.QuerySingleOrDefaultAsync<OwnedBookingSqlRow>(new CommandDefinition(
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
        var row = await connection.QuerySingleOrDefaultAsync<OwnedBookingSqlRow>(new CommandDefinition(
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
        return await connection.QuerySingleOrDefaultAsync<CustomerOwnedPaymentRecord>(new CommandDefinition(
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
        EnsureOpen(connection);
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);

        try
        {
            var expiresOnUtc = command.HoldExpiresOnUtc ?? DateTime.UtcNow.AddMinutes(20);
            if (!await TableExistsAsync(connection, transaction, "CustomerPaymentSessions", cancellationToken))
            {
                transaction.Commit();
                return new CustomerPaymentSessionRecord
                {
                    PaymentSessionId = $"cust_{Guid.NewGuid():N}",
                    BookingId = command.BookingId,
                    AmountDue = command.AmountDue,
                    CurrencyCode = command.CurrencyCode,
                    ProviderName = command.ProviderName,
                    Status = "Pending",
                    ExpiresOnUtc = expiresOnUtc
                };
            }

            var hasIdempotencyKey = await ColumnExistsAsync(connection, transaction, "CustomerPaymentSessions", "IdempotencyKey", cancellationToken);
            var normalizedIdempotencyKey = string.IsNullOrWhiteSpace(command.IdempotencyKey) ? null : command.IdempotencyKey.Trim();
            if (hasIdempotencyKey && normalizedIdempotencyKey is not null)
            {
                var replay = await connection.QuerySingleOrDefaultAsync<CustomerPaymentSessionRecord>(new CommandDefinition(
                    """
                    SELECT TOP (1)
                        PaymentSessionId,
                        BookingId,
                        AmountDue,
                        CurrencyCode,
                        ProviderName,
                        Status,
                        ProviderPaymentId,
                        ProviderOrderId,
                        MaskedProviderReference,
                        ExpiresOnUtc,
                        CAST(1 AS bit) AS Replayed
                    FROM dbo.CustomerPaymentSessions WITH (UPDLOCK, HOLDLOCK)
                    WHERE BookingId = @BookingId
                      AND IdempotencyKey = @IdempotencyKey
                      AND Status IN ('Pending','Created','Succeeded','Success')
                      AND ExpiresOnUtc > SYSUTCDATETIME()
                    ORDER BY CreatedOnUtc DESC;
                    """,
                    new { command.BookingId, IdempotencyKey = normalizedIdempotencyKey },
                    transaction,
                    cancellationToken: cancellationToken));

                if (replay is not null)
                {
                    transaction.Commit();
                    return replay;
                }
            }

            await connection.ExecuteAsync(new CommandDefinition(
                """
                UPDATE dbo.CustomerPaymentSessions
                SET Status = 'Expired',
                    ModifiedOnUtc = SYSUTCDATETIME()
                WHERE BookingId = @BookingId
                  AND Status IN ('Pending','Created')
                  AND ExpiresOnUtc <= SYSUTCDATETIME();

                UPDATE dbo.CustomerPaymentSessions
                SET Status = 'Cancelled',
                    ModifiedOnUtc = SYSUTCDATETIME()
                WHERE BookingId = @BookingId
                  AND Status IN ('Pending','Created')
                  AND ExpiresOnUtc > SYSUTCDATETIME();
                """,
                new { command.BookingId },
                transaction,
                cancellationToken: cancellationToken));

            var session = new CustomerPaymentSessionRecord
            {
                PaymentSessionId = $"cust_{Guid.NewGuid():N}",
                BookingId = command.BookingId,
                AmountDue = command.AmountDue,
                CurrencyCode = command.CurrencyCode,
                ProviderName = command.ProviderName,
                Status = "Pending",
                ExpiresOnUtc = expiresOnUtc
            };

            var parameters = new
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
                CreatedBy = command.ActorUserId,
                IdempotencyKey = normalizedIdempotencyKey,
                PaymentPurpose = string.IsNullOrWhiteSpace(command.PaymentPurpose) ? "BookingPayment" : command.PaymentPurpose.Trim()
            };

            var insertSql = hasIdempotencyKey
                ? """
                  INSERT INTO dbo.CustomerPaymentSessions
                      (PaymentSessionId, BookingId, AmountDue, CurrencyCode, ProviderName, PaymentPurpose, Status, ReturnUrl, CancelUrl, IdempotencyKey, ExpiresOnUtc, CreatedBy, CreatedOnUtc)
                  VALUES
                      (@PaymentSessionId, @BookingId, @AmountDue, @CurrencyCode, @ProviderName, @PaymentPurpose, @Status, @ReturnUrl, @CancelUrl, @IdempotencyKey, @ExpiresOnUtc, @CreatedBy, SYSUTCDATETIME());
                  """
                : """
                  INSERT INTO dbo.CustomerPaymentSessions
                      (PaymentSessionId, BookingId, AmountDue, CurrencyCode, ProviderName, Status, ReturnUrl, CancelUrl, ExpiresOnUtc, CreatedBy, CreatedOnUtc)
                  VALUES
                      (@PaymentSessionId, @BookingId, @AmountDue, @CurrencyCode, @ProviderName, @Status, @ReturnUrl, @CancelUrl, @ExpiresOnUtc, @CreatedBy, SYSUTCDATETIME());
                  """;

            await connection.ExecuteAsync(new CommandDefinition(insertSql, parameters, transaction, cancellationToken: cancellationToken));

            if (await TableExistsAsync(connection, transaction, "BookingHolds", cancellationToken))
            {
                await connection.ExecuteAsync(new CommandDefinition(
                    """
                    UPDATE dbo.BookingHolds
                    SET Status = 'Released',
                        ReleasedOnUtc = SYSUTCDATETIME()
                    WHERE BookingId = @BookingId
                      AND Status = 'Active';

                    INSERT INTO dbo.BookingHolds
                        (BookingId, HoldExpiresOnUtc, Status, CreatedOnUtc)
                    VALUES
                        (@BookingId, @ExpiresOnUtc, 'Active', SYSUTCDATETIME());
                    """,
                    new { command.BookingId, session.ExpiresOnUtc },
                    transaction,
                    cancellationToken: cancellationToken));
            }

            await connection.ExecuteAsync(new CommandDefinition(
                """
                UPDATE dbo.Bookings
                SET BookingStatus = CASE WHEN BookingStatus IN ('Confirmed','CheckedIn','CheckedOut') THEN BookingStatus ELSE 'PendingPayment' END,
                    PaymentStatus = CASE WHEN ISNULL(PaymentStatus, 'Unpaid') = 'Paid' THEN PaymentStatus ELSE 'Pending' END,
                    HoldExpiresOnUtc = @ExpiresOnUtc,
                    ModifiedBy = @ActorUserId,
                    ModifiedOnUtc = SYSUTCDATETIME()
                WHERE BookingId = @BookingId;
                """,
                new { command.BookingId, session.ExpiresOnUtc, command.ActorUserId },
                transaction,
                cancellationToken: cancellationToken));

            transaction.Commit();
            return session;
        }
        catch
        {
            RollbackQuietly(transaction);
            throw;
        }
    }

    public async Task<CustomerPaymentSessionRecord?> GetCustomerPaymentSessionAsync(string paymentSessionId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        if (!await TableExistsAsync(connection, "CustomerPaymentSessions", cancellationToken))
        {
            return null;
        }

        return await connection.QuerySingleOrDefaultAsync<CustomerPaymentSessionRecord>(new CommandDefinition(
            """
            SELECT TOP (1)
                PaymentSessionId,
                BookingId,
                AmountDue,
                CurrencyCode,
                ProviderName,
                Status,
                ProviderPaymentId,
                ProviderOrderId,
                MaskedProviderReference,
                ExpiresOnUtc
            FROM dbo.CustomerPaymentSessions
            WHERE PaymentSessionId = @PaymentSessionId;
            """,
            new { PaymentSessionId = paymentSessionId },
            cancellationToken: cancellationToken));
    }

    public async Task<CustomerPaymentSessionRecord?> MarkCustomerPaymentSessionSucceededAsync(CustomerPaymentSessionSuccessCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        EnsureOpen(connection);
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);

        try
        {
            var session = await connection.QuerySingleOrDefaultAsync<CustomerPaymentSessionRecord>(new CommandDefinition(
                """
                SELECT TOP (1)
                    PaymentSessionId,
                    BookingId,
                    AmountDue,
                    CurrencyCode,
                    ProviderName,
                    Status,
                    ProviderPaymentId,
                    ProviderOrderId,
                    MaskedProviderReference,
                    ExpiresOnUtc
                FROM dbo.CustomerPaymentSessions WITH (UPDLOCK, HOLDLOCK)
                WHERE PaymentSessionId = @PaymentSessionId;
                """,
                new { command.PaymentSessionId },
                transaction,
                cancellationToken: cancellationToken));

            if (session is null)
            {
                transaction.Commit();
                return null;
            }

            if (!session.Status.Equals("Succeeded", StringComparison.OrdinalIgnoreCase) &&
                !session.Status.Equals("Success", StringComparison.OrdinalIgnoreCase))
            {
                var amountPaid = command.AmountPaid.GetValueOrDefault(session.AmountDue);
                await connection.ExecuteAsync(new CommandDefinition(
                    """
                    UPDATE dbo.CustomerPaymentSessions
                    SET Status = 'Succeeded',
                        ProviderPaymentId = @ProviderPaymentId,
                        ProviderOrderId = @ProviderOrderId,
                        MaskedProviderReference = @MaskedProviderReference,
                        ConfirmedOnUtc = @PaidOnUtc,
                        ModifiedOnUtc = SYSUTCDATETIME()
                    WHERE PaymentSessionId = @PaymentSessionId;

                    UPDATE dbo.Bookings
                    SET BookingStatus = 'Confirmed',
                        PaymentStatus = CASE
                            WHEN COALESCE(PaidAmount, AmountPaid, 0) + @AmountPaid >= COALESCE(GrandTotalAmount, TotalAmount, 0) THEN 'Paid'
                            ELSE 'PartiallyPaid'
                        END,
                        PaidAmount = COALESCE(PaidAmount, AmountPaid, 0) + @AmountPaid,
                        AmountPaid = COALESCE(PaidAmount, AmountPaid, 0) + @AmountPaid,
                        BalanceAmount = CASE
                            WHEN COALESCE(GrandTotalAmount, TotalAmount, 0) - (COALESCE(PaidAmount, AmountPaid, 0) + @AmountPaid) < 0 THEN 0
                            ELSE COALESCE(GrandTotalAmount, TotalAmount, 0) - (COALESCE(PaidAmount, AmountPaid, 0) + @AmountPaid)
                        END,
                        ModifiedBy = @ActorUserId,
                        ModifiedOnUtc = SYSUTCDATETIME()
                    WHERE BookingId = @BookingId;

                    UPDATE dbo.BookingHolds
                    SET Status = 'Released',
                        ReleasedOnUtc = SYSUTCDATETIME()
                    WHERE BookingId = @BookingId
                      AND Status = 'Active';
                    """,
                    new
                    {
                        command.PaymentSessionId,
                        session.BookingId,
                        command.ProviderPaymentId,
                        command.ProviderOrderId,
                        command.MaskedProviderReference,
                        command.PaidOnUtc,
                        AmountPaid = amountPaid,
                        command.ActorUserId
                    },
                    transaction,
                    cancellationToken: cancellationToken));
            }

            transaction.Commit();
            return await GetCustomerPaymentSessionAsync(command.PaymentSessionId, cancellationToken);
        }
        catch
        {
            RollbackQuietly(transaction);
            throw;
        }
    }

    public async Task<CustomerPaymentSessionRecord?> MarkCustomerPaymentSessionFailedAsync(CustomerPaymentSessionFailureCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        EnsureOpen(connection);
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);

        try
        {
            var session = await connection.QuerySingleOrDefaultAsync<CustomerPaymentSessionRecord>(new CommandDefinition(
                """
                SELECT TOP (1)
                    PaymentSessionId,
                    BookingId,
                    AmountDue,
                    CurrencyCode,
                    ProviderName,
                    Status,
                    ProviderPaymentId,
                    ProviderOrderId,
                    MaskedProviderReference,
                    ExpiresOnUtc
                FROM dbo.CustomerPaymentSessions WITH (UPDLOCK, HOLDLOCK)
                WHERE PaymentSessionId = @PaymentSessionId;
                """,
                new { command.PaymentSessionId },
                transaction,
                cancellationToken: cancellationToken));

            if (session is null)
            {
                transaction.Commit();
                return null;
            }

            await connection.ExecuteAsync(new CommandDefinition(
                """
                UPDATE dbo.CustomerPaymentSessions
                SET Status = 'Failed',
                    ProviderPaymentId = COALESCE(@ProviderPaymentId, ProviderPaymentId),
                    ProviderOrderId = COALESCE(@ProviderOrderId, ProviderOrderId),
                    ModifiedOnUtc = SYSUTCDATETIME()
                WHERE PaymentSessionId = @PaymentSessionId
                  AND Status NOT IN ('Succeeded','Success');

                UPDATE dbo.Bookings
                SET PaymentStatus = CASE WHEN ISNULL(PaymentStatus, 'Pending') = 'Paid' THEN PaymentStatus ELSE 'Failed' END,
                    ModifiedBy = @ActorUserId,
                    ModifiedOnUtc = SYSUTCDATETIME()
                WHERE BookingId = @BookingId;
                """,
                new
                {
                    command.PaymentSessionId,
                    session.BookingId,
                    command.ProviderPaymentId,
                    command.ProviderOrderId,
                    command.ActorUserId
                },
                transaction,
                cancellationToken: cancellationToken));

            transaction.Commit();
            return await GetCustomerPaymentSessionAsync(command.PaymentSessionId, cancellationToken);
        }
        catch
        {
            RollbackQuietly(transaction);
            throw;
        }
    }

    public async Task<int> ExpireCustomerPaymentHoldsAsync(DateTime utcNow, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        EnsureOpen(connection);
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);

        try
        {
            if (!await TableExistsAsync(connection, transaction, "BookingHolds", cancellationToken) ||
                !await TableExistsAsync(connection, transaction, "CustomerPaymentSessions", cancellationToken))
            {
                transaction.Commit();
                return 0;
            }

            var bookingIds = (await connection.QueryAsync<Guid>(new CommandDefinition(
                """
                SELECT DISTINCT bh.BookingId
                FROM dbo.BookingHolds bh WITH (UPDLOCK, HOLDLOCK)
                INNER JOIN dbo.Bookings b WITH (UPDLOCK, HOLDLOCK) ON b.BookingId = bh.BookingId
                WHERE bh.Status = 'Active'
                  AND bh.HoldExpiresOnUtc <= @UtcNow
                  AND b.BookingStatus IN ('Hold','PendingPayment')
                  AND NOT EXISTS (
                      SELECT 1
                      FROM dbo.CustomerPaymentSessions cps
                      WHERE cps.BookingId = bh.BookingId
                        AND cps.Status IN ('Succeeded','Success')
                  );
                """,
                new { UtcNow = utcNow },
                transaction,
                cancellationToken: cancellationToken))).ToArray();

            if (bookingIds.Length == 0)
            {
                transaction.Commit();
                return 0;
            }

            await connection.ExecuteAsync(new CommandDefinition(
                """
                UPDATE dbo.CustomerPaymentSessions
                SET Status = 'Expired',
                    ModifiedOnUtc = SYSUTCDATETIME()
                WHERE BookingId IN @BookingIds
                  AND Status IN ('Pending','Created','Failed');

                UPDATE dbo.BookingHolds
                SET Status = 'Expired',
                    ReleasedOnUtc = SYSUTCDATETIME()
                WHERE BookingId IN @BookingIds
                  AND Status = 'Active';

                UPDATE dbo.Bookings
                SET BookingStatus = 'Expired',
                    PaymentStatus = CASE WHEN ISNULL(PaidAmount, 0) > 0 THEN PaymentStatus ELSE 'Failed' END,
                    ModifiedBy = @ActorUserId,
                    ModifiedOnUtc = SYSUTCDATETIME()
                WHERE BookingId IN @BookingIds;
                """,
                new { BookingIds = bookingIds, ActorUserId = actorUserId },
                transaction,
                cancellationToken: cancellationToken));

            await ReleaseInventoryForBookingsAsync(connection, transaction, bookingIds, cancellationToken);

            transaction.Commit();
            return bookingIds.Length;
        }
        catch
        {
            RollbackQuietly(transaction);
            throw;
        }
    }

    public async Task<CustomerProfileRecord?> GetProfileAsync(CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<CustomerProfileRecord>(new CommandDefinition(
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

    public async Task<string> UpdatePreferredLanguageAsync(CustomerLanguageUpdateCommandRecord command, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        if (await TableExistsAsync(connection, "CustomerNotificationPreferences", cancellationToken))
        {
            var accountId = await EnsureCustomerAccountAsync(connection, scope, cancellationToken);
            await connection.ExecuteAsync(new CommandDefinition(
                """
                MERGE dbo.CustomerNotificationPreferences AS target
                USING (SELECT @CustomerAccountId AS CustomerAccountId) AS source
                ON target.CustomerAccountId = source.CustomerAccountId
                WHEN MATCHED THEN
                    UPDATE SET PreferredLanguageCode = @PreferredLanguageCode, ModifiedOnUtc = SYSUTCDATETIME()
                WHEN NOT MATCHED THEN
                    INSERT (CustomerAccountId, PreferredLanguageCode, CreatedOnUtc)
                    VALUES (@CustomerAccountId, @PreferredLanguageCode, SYSUTCDATETIME());
                """,
                new { CustomerAccountId = accountId, command.PreferredLanguageCode },
                cancellationToken: cancellationToken));
        }

        return command.PreferredLanguageCode;
    }

    public async Task<CustomerNotificationPreferencesRecord?> GetNotificationPreferencesAsync(CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default)
    {
        if (!scope.CustomerAccountId.HasValue)
        {
            return null;
        }

        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<CustomerNotificationPreferencesRecord>(new CommandDefinition(
            """
            IF OBJECT_ID(N'dbo.CustomerNotificationPreferences', N'U') IS NOT NULL
            BEGIN
                SELECT TOP (1)
                    AllowEmail,
                    AllowSms,
                    AllowWhatsApp,
                    AllowPush,
                    BookingUpdates,
                    PaymentUpdates,
                    MarketingMessages,
                    PreferredLanguageCode
                FROM dbo.CustomerNotificationPreferences
                WHERE CustomerAccountId = @CustomerAccountId;
            END
            """,
            new { scope.CustomerAccountId },
            cancellationToken: cancellationToken));
    }

    public async Task<CustomerNotificationPreferencesRecord> UpsertNotificationPreferencesAsync(CustomerNotificationPreferencesCommand command, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        if (await TableExistsAsync(connection, "CustomerNotificationPreferences", cancellationToken))
        {
            var accountId = await EnsureCustomerAccountAsync(connection, scope, cancellationToken);
            await connection.ExecuteAsync(new CommandDefinition(
                """
                MERGE dbo.CustomerNotificationPreferences AS target
                USING (SELECT @CustomerAccountId AS CustomerAccountId) AS source
                ON target.CustomerAccountId = source.CustomerAccountId
                WHEN MATCHED THEN
                    UPDATE SET
                        AllowEmail = @AllowEmail,
                        AllowSms = @AllowSms,
                        AllowWhatsApp = @AllowWhatsApp,
                        AllowPush = @AllowPush,
                        BookingUpdates = @BookingUpdates,
                        PaymentUpdates = @PaymentUpdates,
                        MarketingMessages = @MarketingMessages,
                        PreferredLanguageCode = @PreferredLanguageCode,
                        ModifiedOnUtc = SYSUTCDATETIME()
                WHEN NOT MATCHED THEN
                    INSERT
                        (CustomerAccountId, AllowEmail, AllowSms, AllowWhatsApp, AllowPush, BookingUpdates, PaymentUpdates, MarketingMessages, PreferredLanguageCode, CreatedOnUtc)
                    VALUES
                        (@CustomerAccountId, @AllowEmail, @AllowSms, @AllowWhatsApp, @AllowPush, @BookingUpdates, @PaymentUpdates, @MarketingMessages, @PreferredLanguageCode, SYSUTCDATETIME());
                """,
                new
                {
                    CustomerAccountId = accountId,
                    command.AllowEmail,
                    command.AllowSms,
                    command.AllowWhatsApp,
                    command.AllowPush,
                    command.BookingUpdates,
                    command.PaymentUpdates,
                    command.MarketingMessages,
                    command.PreferredLanguageCode
                },
                cancellationToken: cancellationToken));
        }

        return new CustomerNotificationPreferencesRecord
        {
            AllowEmail = command.AllowEmail,
            AllowSms = command.AllowSms,
            AllowWhatsApp = command.AllowWhatsApp,
            AllowPush = command.AllowPush,
            BookingUpdates = command.BookingUpdates,
            PaymentUpdates = command.PaymentUpdates,
            MarketingMessages = command.MarketingMessages,
            PreferredLanguageCode = command.PreferredLanguageCode
        };
    }

    public async Task<CustomerReviewRecord?> GetReviewForBookingAsync(Guid bookingId, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var parameters = ScopeParameters(scope);
        parameters.Add("BookingId", bookingId);
        return await connection.QuerySingleOrDefaultAsync<CustomerReviewRecord>(new CommandDefinition(
            $"""
            IF OBJECT_ID(N'dbo.CustomerReviews', N'U') IS NOT NULL
            BEGIN
                SELECT TOP (1)
                    cr.ReviewId,
                    cr.BookingId,
                    cr.HotelId,
                    COALESCE(NULLIF(LTRIM(RTRIM(CONCAT(c.FirstName, ' ', c.LastName))), ''), 'Guest') AS ReviewerName,
                    cr.Rating,
                    cr.Title,
                    cr.Comment,
                    cr.Status,
                    cr.SubmittedOnUtc
                FROM dbo.CustomerReviews cr
                INNER JOIN dbo.Bookings b ON b.BookingId = cr.BookingId
                LEFT JOIN dbo.Customers c ON c.CustomerId = b.CustomerId
                LEFT JOIN dbo.Guests pg ON pg.GuestId = b.PrimaryGuestId
                WHERE cr.BookingId = @BookingId
                  AND {OwnershipPredicate(scope)}
                ORDER BY cr.SubmittedOnUtc DESC;
            END
            """,
            parameters,
            cancellationToken: cancellationToken));
    }

    public async Task<CustomerReviewRecord> SubmitReviewAsync(CustomerReviewCommand command, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default)
    {
        var booking = await GetOwnedBookingAsync(command.BookingId, scope, cancellationToken)
            ?? throw new InvalidOperationException("Owned booking was not found.");

        var existing = await GetReviewForBookingAsync(command.BookingId, scope, cancellationToken);
        if (existing is not null)
        {
            return existing;
        }

        using var connection = _db.CreateConnection();
        var reviewId = Guid.NewGuid();
        var submittedOnUtc = DateTime.UtcNow;
        if (await TableExistsAsync(connection, "CustomerReviews", cancellationToken))
        {
            var accountId = await EnsureCustomerAccountAsync(connection, scope, cancellationToken);
            await connection.ExecuteAsync(new CommandDefinition(
                """
                INSERT INTO dbo.CustomerReviews
                    (ReviewId, BookingId, CustomerAccountId, HotelId, Rating, Title, Comment, Status, SubmittedOnUtc)
                VALUES
                    (@ReviewId, @BookingId, @CustomerAccountId, @HotelId, @Rating, @Title, @Comment, 'PendingModeration', @SubmittedOnUtc);
                """,
                new
                {
                    ReviewId = reviewId,
                    command.BookingId,
                    CustomerAccountId = accountId,
                    booking.HotelId,
                    command.Rating,
                    command.Title,
                    command.Comment,
                    SubmittedOnUtc = submittedOnUtc
                },
                cancellationToken: cancellationToken));
        }

        return new CustomerReviewRecord
        {
            ReviewId = reviewId,
            BookingId = command.BookingId,
            HotelId = booking.HotelId,
            ReviewerName = booking.GuestName,
            Rating = command.Rating,
            Title = command.Title,
            Comment = command.Comment,
            Status = "PendingModeration",
            SubmittedOnUtc = submittedOnUtc
        };
    }

    public async Task<MobileDeviceRegistrationRecord> UpsertMobileDeviceAsync(MobileDeviceRegistrationCommand command, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var now = DateTime.UtcNow;
        if (!await TableExistsAsync(connection, "UserNotificationDevices", cancellationToken))
        {
            return new MobileDeviceRegistrationRecord
            {
                DeviceRegistrationId = Guid.NewGuid(),
                DeviceToken = command.DeviceToken,
                Platform = command.Platform,
                LastSeenOnUtc = now
            };
        }

        var accountId = await EnsureCustomerAccountAsync(connection, scope, cancellationToken);
        var id = await connection.ExecuteScalarAsync<Guid>(new CommandDefinition(
            """
            DECLARE @Id UNIQUEIDENTIFIER;

            SELECT TOP (1) @Id = Id
            FROM dbo.UserNotificationDevices
            WHERE DeviceToken = @DeviceToken;

            IF @Id IS NULL
            BEGIN
                SET @Id = NEWID();
                INSERT INTO dbo.UserNotificationDevices
                    (Id, CustomerAccountId, DeviceId, DeviceToken, Platform, PushProvider, DeviceName, AppVersion, OsVersion, IsActive, LastSeenOnUtc, CreatedOnUtc)
                VALUES
                    (@Id, @CustomerAccountId, @DeviceId, @DeviceToken, @Platform, @PushProvider, @DeviceName, @AppVersion, @OsVersion, 1, SYSUTCDATETIME(), SYSUTCDATETIME());
            END
            ELSE
            BEGIN
                UPDATE dbo.UserNotificationDevices
                SET CustomerAccountId = @CustomerAccountId,
                    DeviceId = @DeviceId,
                    Platform = @Platform,
                    PushProvider = @PushProvider,
                    DeviceName = @DeviceName,
                    AppVersion = @AppVersion,
                    OsVersion = @OsVersion,
                    IsActive = 1,
                    LastSeenOnUtc = SYSUTCDATETIME(),
                    ModifiedOnUtc = SYSUTCDATETIME()
                WHERE Id = @Id;
            END

            SELECT @Id;
            """,
            new
            {
                CustomerAccountId = accountId,
                command.DeviceId,
                command.DeviceToken,
                command.Platform,
                command.PushProvider,
                command.DeviceName,
                command.AppVersion,
                command.OsVersion
            },
            cancellationToken: cancellationToken));

        return new MobileDeviceRegistrationRecord
        {
            DeviceRegistrationId = id,
            DeviceToken = command.DeviceToken,
            Platform = command.Platform,
            LastSeenOnUtc = now
        };
    }

    public async Task<bool> UnregisterMobileDeviceAsync(MobileDeviceUnregisterCommand command, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        if (!await TableExistsAsync(connection, "UserNotificationDevices", cancellationToken))
        {
            return true;
        }

        var accountId = await EnsureCustomerAccountAsync(connection, scope, cancellationToken);
        var affected = await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE dbo.UserNotificationDevices
            SET IsActive = 0,
                ModifiedOnUtc = SYSUTCDATETIME()
            WHERE CustomerAccountId = @CustomerAccountId
              AND (
                    (@DeviceToken IS NOT NULL AND DeviceToken = @DeviceToken)
                    OR (@DeviceId IS NOT NULL AND DeviceId = @DeviceId)
                  );
            """,
            new { CustomerAccountId = accountId, command.DeviceToken, command.DeviceId },
            cancellationToken: cancellationToken));
        return affected > 0;
    }

    public async Task<CustomerPagedResultRecord<CustomerNotificationRecord>> ListNotificationsAsync(CustomerNotificationCriteria criteria, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        if (!await TableExistsAsync(connection, "InAppNotifications", cancellationToken))
        {
            return new CustomerPagedResultRecord<CustomerNotificationRecord>
            {
                Items = Array.Empty<CustomerNotificationRecord>(),
                Page = Math.Max(1, criteria.Page),
                PageSize = Math.Clamp(criteria.PageSize, 1, 100)
            };
        }

        var page = Math.Max(1, criteria.Page);
        var pageSize = Math.Clamp(criteria.PageSize, 1, 100);
        var isRead = criteria.UnreadOnly ? false : (bool?)null;
        var rows = (await connection.QueryAsync<CustomerNotificationRecord>(new CommandDefinition(
            """
            SELECT
                Id AS NotificationId,
                EventCode,
                Title,
                Message AS Body,
                'InApp' AS Channel,
                IsRead,
                CreatedOnUtc,
                ReadOnUtc,
                RelatedEntityType,
                RelatedEntityId
            FROM dbo.InAppNotifications
            WHERE UserId = @UserId
              AND (@IsRead IS NULL OR IsRead = @IsRead)
            ORDER BY CreatedOnUtc DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
            """,
            new { scope.UserId, IsRead = isRead, Offset = (page - 1) * pageSize, PageSize = pageSize },
            cancellationToken: cancellationToken))).ToList();

        var total = await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            """
            SELECT COUNT(1)
            FROM dbo.InAppNotifications
            WHERE UserId = @UserId
              AND (@IsRead IS NULL OR IsRead = @IsRead);
            """,
            new { scope.UserId, IsRead = isRead },
            cancellationToken: cancellationToken));

        return new CustomerPagedResultRecord<CustomerNotificationRecord>
        {
            Items = rows,
            TotalCount = total,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<CustomerNotificationRecord?> MarkNotificationReadAsync(Guid notificationId, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        if (!await TableExistsAsync(connection, "InAppNotifications", cancellationToken))
        {
            return null;
        }

        return await connection.QuerySingleOrDefaultAsync<CustomerNotificationRecord>(new CommandDefinition(
            """
            UPDATE dbo.InAppNotifications
            SET IsRead = 1,
                ReadOnUtc = COALESCE(ReadOnUtc, SYSUTCDATETIME())
            WHERE Id = @NotificationId
              AND UserId = @UserId;

            SELECT TOP (1)
                Id AS NotificationId,
                EventCode,
                Title,
                Message AS Body,
                'InApp' AS Channel,
                IsRead,
                CreatedOnUtc,
                ReadOnUtc,
                RelatedEntityType,
                RelatedEntityId
            FROM dbo.InAppNotifications
            WHERE Id = @NotificationId
              AND UserId = @UserId;
            """,
            new { NotificationId = notificationId, scope.UserId },
            cancellationToken: cancellationToken));
    }

    private static async Task<Guid> EnsureCustomerAccountAsync(IDbConnection connection, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken)
    {
        if (scope.CustomerAccountId.HasValue)
        {
            return scope.CustomerAccountId.Value;
        }

        var existing = await connection.ExecuteScalarAsync<Guid?>(new CommandDefinition(
            """
            SELECT TOP (1) CustomerAccountId
            FROM dbo.CustomerAccounts
            WHERE ISNULL(Status, 'Active') = 'Active'
              AND (
                    CustomerId IN @CustomerIds
                    OR GuestId IN @GuestIds
                    OR (@Email IS NOT NULL AND Email = @Email)
                    OR (@MobileNumber IS NOT NULL AND MobileNumber = @MobileNumber)
                  )
            ORDER BY LastLoginOnUtc DESC, CreatedOnUtc DESC;
            """,
            new { scope.CustomerIds, scope.GuestIds, scope.Email, scope.MobileNumber },
            cancellationToken: cancellationToken));

        if (existing.HasValue)
        {
            scope.CustomerAccountId = existing.Value;
            return existing.Value;
        }

        var accountId = Guid.NewGuid();
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.CustomerAccounts
                (CustomerAccountId, CustomerId, GuestId, MobileNumber, Email, IsMobileVerified, IsEmailVerified, Status, CreatedOnUtc)
            VALUES
                (@CustomerAccountId, @CustomerId, @GuestId, @MobileNumber, @Email, @IsMobileVerified, @IsEmailVerified, 'Active', SYSUTCDATETIME());
            """,
            new
            {
                CustomerAccountId = accountId,
                CustomerId = scope.CustomerIds.FirstOrDefault() == Guid.Empty ? (Guid?)null : scope.CustomerIds.FirstOrDefault(),
                GuestId = scope.GuestIds.FirstOrDefault() == Guid.Empty ? (Guid?)null : scope.GuestIds.FirstOrDefault(),
                scope.MobileNumber,
                scope.Email,
                IsMobileVerified = !string.IsNullOrWhiteSpace(scope.MobileNumber),
                IsEmailVerified = !string.IsNullOrWhiteSpace(scope.Email)
            },
            cancellationToken: cancellationToken));

        scope.CustomerAccountId = accountId;
        return accountId;
    }

    private static Task<bool> TableExistsAsync(IDbConnection connection, string tableName, CancellationToken cancellationToken) =>
        TableExistsAsync(connection, null, tableName, cancellationToken);

    private static async Task<bool> TableExistsAsync(IDbConnection connection, IDbTransaction? transaction, string tableName, CancellationToken cancellationToken) =>
        await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            "SELECT CASE WHEN OBJECT_ID(CONCAT(N'dbo.', @TableName), N'U') IS NULL THEN 0 ELSE 1 END;",
            new { TableName = tableName },
            transaction,
            cancellationToken: cancellationToken)) == 1;

    private static async Task<bool> ColumnExistsAsync(IDbConnection connection, IDbTransaction? transaction, string tableName, string columnName, CancellationToken cancellationToken) =>
        await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            "SELECT CASE WHEN COL_LENGTH(CONCAT(N'dbo.', @TableName), @ColumnName) IS NULL THEN 0 ELSE 1 END;",
            new { TableName = tableName, ColumnName = columnName },
            transaction,
            cancellationToken: cancellationToken)) == 1;

    private static async Task ReleaseInventoryForBookingsAsync(IDbConnection connection, IDbTransaction transaction, IReadOnlyCollection<Guid> bookingIds, CancellationToken cancellationToken)
    {
        if (bookingIds.Count == 0)
        {
            return;
        }

        await connection.ExecuteAsync(new CommandDefinition(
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
                WHERE b.BookingId IN @BookingIds
                  AND ISNULL(brl.LineStatus, 'Active') <> 'Cancelled'
                GROUP BY b.HotelId, brl.RoomTypeId, b.CheckInDate, b.CheckoutDate
            )
            UPDATE ri
            SET BookedRooms = CASE
                    WHEN ri.BookedRooms >= rl.NumberOfRooms THEN ri.BookedRooms - rl.NumberOfRooms
                    ELSE 0
                END
            FROM dbo.RoomInventories ri WITH (UPDLOCK, HOLDLOCK)
            INNER JOIN ReleaseLines rl
                ON rl.HotelId = ri.HotelId
               AND rl.RoomTypeId = ri.RoomTypeId
               AND ri.InventoryDate >= rl.CheckInDate
               AND ri.InventoryDate < rl.CheckoutDate;
            """,
            new { BookingIds = bookingIds },
            transaction,
            cancellationToken: cancellationToken));
    }

    private static void EnsureOpen(IDbConnection connection)
    {
        if (connection.State != ConnectionState.Open)
        {
            connection.Open();
        }
    }

    private static void RollbackQuietly(IDbTransaction transaction)
    {
        try { transaction.Rollback(); }
        catch { }
    }

    private static async Task<IReadOnlyList<PublicRoomTypeRecord>> GetRoomTypesAsync(IDbConnection connection, Guid hotelId, Guid? roomTypeId, string languageCode, CancellationToken cancellationToken)
    {
        var rows = (await connection.QueryAsync<PublicRoomTypeSqlRow>(new CommandDefinition(
            $"""
            SELECT
                rt.RoomTypeId,
                rt.HotelId,
                LOWER(REPLACE(LTRIM(RTRIM(COALESCE(NULLIF(rt.RoomTypeName, ''), rt.Name, ''))), N' ', N'-')) AS Slug,
                COALESCE(NULLIF(rtt.RoomTypeName, N''), NULLIF(rt.RoomTypeName, ''), rt.Name, '') AS RoomTypeName,
                COALESCE(NULLIF(rtt.Description, N''), rt.Description) AS Description,
                @LanguageCode AS LanguageCode,
                CAST(CASE
                    WHEN @LanguageCode <> N'en-IN'
                     AND (
                            rtt.Id IS NULL
                            OR NULLIF(rtt.RoomTypeName, N'') IS NULL
                            OR NULLIF(rtt.Description, N'') IS NULL
                            OR NULLIF(rtt.SeoTitle, N'') IS NULL
                            OR NULLIF(rtt.SeoDescription, N'') IS NULL
                        )
                    THEN 1 ELSE 0 END AS bit) AS TranslationFallbackUsed,
                COALESCE(NULLIF(rtt.SeoTitle, N''), NULLIF(rt.RoomTypeName, ''), rt.Name, '') AS SeoTitle,
                COALESCE(NULLIF(rtt.SeoDescription, N''), NULLIF(rtt.Description, N''), rt.Description) AS SeoDescription,
                rt.BaseOccupancy,
                rt.MaxOccupancy,
                rt.MaxAdults,
                rt.MaxChildren,
                COALESCE(rt.BaseRate, rt.BasePrice, price.LowestRate, 0) AS BaseRate,
                ISNULL(inv.AvailableRooms, availableRooms.RoomCount) AS AvailableRooms
            FROM dbo.RoomTypes rt
            LEFT JOIN dbo.RoomTypeTranslations rtt ON rtt.RoomTypeId = rt.RoomTypeId AND rtt.LanguageCode = @LanguageCode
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
            new { HotelId = hotelId, RoomTypeId = roomTypeId, LanguageCode = languageCode },
            cancellationToken: cancellationToken))).ToList();

        var rooms = new List<PublicRoomTypeRecord>();
        foreach (var row in rows)
        {
            var room = new PublicRoomTypeRecord
            {
                RoomTypeId = row.RoomTypeId,
                HotelId = row.HotelId,
                Slug = row.Slug,
                RoomTypeName = row.RoomTypeName,
                Description = row.Description,
                LanguageCode = row.LanguageCode,
                TranslationFallbackUsed = row.TranslationFallbackUsed,
                SeoTitle = row.SeoTitle,
                SeoDescription = row.SeoDescription,
                BaseOccupancy = row.BaseOccupancy,
                MaxOccupancy = row.MaxOccupancy,
                MaxAdults = row.MaxAdults,
                MaxChildren = row.MaxChildren,
                BaseRate = row.BaseRate,
                AvailableRooms = row.AvailableRooms,
                ImageUrls = await GetRoomTypeImagesAsync(connection, row.RoomTypeId, cancellationToken),
                Amenities = await GetRoomTypeAmenitiesAsync(connection, row.RoomTypeId, languageCode, cancellationToken),
                RatePlans = await GetRatePlansAsync(connection, hotelId, row.RoomTypeId, languageCode, cancellationToken)
            };
            rooms.Add(room);
        }

        return rooms;
    }

    private static async Task<IReadOnlyList<PublicRatePlanRecord>> GetRatePlansAsync(IDbConnection connection, Guid hotelId, Guid roomTypeId, string languageCode, CancellationToken cancellationToken)
    {
        var rows = await connection.QueryAsync<PublicRatePlanRecord>(new CommandDefinition(
            """
            SELECT DISTINCT
                rp.Id AS RatePlanId,
                COALESCE(NULLIF(rpt.RatePlanName, N''), rp.RatePlanName) AS RatePlanName,
                COALESCE(NULLIF(rpt.Description, N''), rp.Description) AS Description,
                rp.IsRefundable,
                rp.PayAtHotelAllowed,
                rp.OnlinePaymentRequired,
                rp.MinimumStayNights,
                rp.MaximumStayNights,
                rp.CancellationPolicyId,
                COALESCE(NULLIF(cpt.PolicyName, N''), cp.PolicyName) AS CancellationPolicyName,
                COALESCE(NULLIF(cpt.Description, N''), cp.Description) AS CancellationPolicySummary,
                CAST(ISNULL(cp.RefundAllowed, rp.IsRefundable) AS bit) AS CancellationRefundAllowed
            FROM dbo.RatePlans rp
            LEFT JOIN dbo.CancellationPolicies cp ON cp.Id = rp.CancellationPolicyId
            LEFT JOIN dbo.RatePlanTranslations rpt ON rpt.RatePlanId = rp.Id AND rpt.LanguageCode = @LanguageCode
            LEFT JOIN dbo.CancellationPolicyTranslations cpt ON cpt.PolicyId = cp.Id AND cpt.LanguageCode = @LanguageCode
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
            ORDER BY RatePlanName;
            """,
            new { HotelId = hotelId, RoomTypeId = roomTypeId, LanguageCode = languageCode },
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

    private static async Task<IReadOnlyList<string>> GetHotelAmenitiesAsync(IDbConnection connection, Guid hotelId, string languageCode, CancellationToken cancellationToken)
    {
        var rows = await connection.QueryAsync<string>(new CommandDefinition(
            """
            SELECT COALESCE(NULLIF(amt.AmenityName, N''), a.AmenityName)
            FROM dbo.HotelAmenities ha
            INNER JOIN dbo.Amenities a ON a.Id = ha.AmenityId
            LEFT JOIN dbo.AmenityTranslations amt ON amt.AmenityId = a.Id AND amt.LanguageCode = @LanguageCode
            WHERE ha.HotelId = @HotelId
              AND ISNULL(ha.IsDeleted, 0) = 0
              AND ISNULL(ha.IsAvailable, 1) = 1
              AND ISNULL(ha.Status, 'Active') = 'Active'
              AND ISNULL(a.IsDeleted, 0) = 0
              AND ISNULL(a.Status, 'Active') = 'Active'
            ORDER BY ha.DisplayOrder, a.AmenityName;
            """,
            new { HotelId = hotelId, LanguageCode = languageCode },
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

    private static async Task<IReadOnlyList<string>> GetRoomTypeAmenitiesAsync(IDbConnection connection, Guid roomTypeId, string languageCode, CancellationToken cancellationToken)
    {
        var rows = await connection.QueryAsync<string>(new CommandDefinition(
            """
            SELECT COALESCE(NULLIF(amt.AmenityName, N''), a.AmenityName)
            FROM dbo.RoomTypeAmenities rta
            INNER JOIN dbo.Amenities a ON a.Id = rta.AmenityId
            LEFT JOIN dbo.AmenityTranslations amt ON amt.AmenityId = a.Id AND amt.LanguageCode = @LanguageCode
            WHERE rta.RoomTypeId = @RoomTypeId
              AND ISNULL(rta.IsDeleted, 0) = 0
              AND ISNULL(rta.IsAvailable, 1) = 1
              AND ISNULL(rta.Status, 'Active') = 'Active'
              AND ISNULL(a.IsDeleted, 0) = 0
              AND ISNULL(a.Status, 'Active') = 'Active'
            ORDER BY rta.DisplayOrder, a.AmenityName;
            """,
            new { RoomTypeId = roomTypeId, LanguageCode = languageCode },
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    private static PublicHotelRecord MapHotel(PublicHotelSqlRow row) => new()
    {
        HotelId = row.HotelId,
        Slug = row.Slug,
        HotelName = row.HotelName,
        Description = row.Description,
        LanguageCode = row.LanguageCode,
        TranslationFallbackUsed = row.TranslationFallbackUsed,
        SeoTitle = row.SeoTitle,
        SeoDescription = row.SeoDescription,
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
        public string Slug { get; set; } = string.Empty;
        public string HotelName { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string LanguageCode { get; set; } = "en-IN";
        public bool TranslationFallbackUsed { get; set; }
        public string? SeoTitle { get; set; }
        public string? SeoDescription { get; set; }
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
        public string Slug { get; set; } = string.Empty;
        public string RoomTypeName { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string LanguageCode { get; set; } = "en-IN";
        public bool TranslationFallbackUsed { get; set; }
        public string? SeoTitle { get; set; }
        public string? SeoDescription { get; set; }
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
