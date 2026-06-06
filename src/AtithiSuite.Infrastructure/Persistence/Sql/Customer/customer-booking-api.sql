SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

/* Customer Website / Mobile API additive support.
   Safe to run repeatedly against an existing Atithi Suite database. */

IF OBJECT_ID(N'dbo.CustomerPaymentSessions', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CustomerPaymentSessions
    (
        PaymentSessionId NVARCHAR(80) NOT NULL,
        BookingId UNIQUEIDENTIFIER NOT NULL,
        AmountDue DECIMAL(18,2) NOT NULL,
        CurrencyCode CHAR(3) NOT NULL,
        ProviderName NVARCHAR(80) NOT NULL,
        Status NVARCHAR(30) NOT NULL CONSTRAINT DF_CustomerPaymentSessions_Status DEFAULT 'Pending',
        ReturnUrl NVARCHAR(1000) NULL,
        CancelUrl NVARCHAR(1000) NULL,
        ProviderPaymentId NVARCHAR(150) NULL,
        ProviderOrderId NVARCHAR(150) NULL,
        MaskedProviderReference NVARCHAR(80) NULL,
        ExpiresOnUtc DATETIME2(7) NOT NULL,
        ConfirmedOnUtc DATETIME2(7) NULL,
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_CustomerPaymentSessions_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedOnUtc DATETIME2(7) NULL,
        CONSTRAINT PK_CustomerPaymentSessions PRIMARY KEY CLUSTERED (PaymentSessionId)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_CustomerPaymentSessions_Booking' AND object_id = OBJECT_ID(N'dbo.CustomerPaymentSessions'))
    CREATE INDEX IX_CustomerPaymentSessions_Booking ON dbo.CustomerPaymentSessions (BookingId, Status, ExpiresOnUtc);
GO

IF OBJECT_ID(N'dbo.Bookings', N'U') IS NOT NULL
   AND COL_LENGTH('dbo.Bookings', 'CustomerId') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Bookings_CustomerApi_Customer' AND object_id = OBJECT_ID(N'dbo.Bookings'))
    CREATE INDEX IX_Bookings_CustomerApi_Customer ON dbo.Bookings (CustomerId, BookingStatus, CheckInDate) INCLUDE (BookingNumber, PaymentStatus, GrandTotalAmount, PaidAmount, BalanceAmount, RefundDueAmount);
GO

IF OBJECT_ID(N'dbo.Bookings', N'U') IS NOT NULL
   AND COL_LENGTH('dbo.Bookings', 'PrimaryGuestId') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Bookings_CustomerApi_PrimaryGuest' AND object_id = OBJECT_ID(N'dbo.Bookings'))
    CREATE INDEX IX_Bookings_CustomerApi_PrimaryGuest ON dbo.Bookings (PrimaryGuestId, BookingStatus, CheckInDate) INCLUDE (BookingNumber, PaymentStatus);
GO

IF OBJECT_ID(N'dbo.Customers', N'U') IS NOT NULL
   AND COL_LENGTH('dbo.Customers', 'LinkedUserId') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Customers_CustomerApi_LinkedUser' AND object_id = OBJECT_ID(N'dbo.Customers'))
    CREATE INDEX IX_Customers_CustomerApi_LinkedUser ON dbo.Customers (LinkedUserId, IsDeleted, Status) INCLUDE (CustomerId, Email, MobileNumber);
GO

IF OBJECT_ID(N'dbo.GuestDocuments', N'U') IS NOT NULL
   AND COL_LENGTH('dbo.GuestDocuments', 'ContentType') IS NULL
    ALTER TABLE dbo.GuestDocuments ADD ContentType NVARCHAR(120) NULL;
GO

IF OBJECT_ID(N'dbo.GuestDocuments', N'U') IS NOT NULL
   AND COL_LENGTH('dbo.GuestDocuments', 'FileSizeInBytes') IS NULL
    ALTER TABLE dbo.GuestDocuments ADD FileSizeInBytes BIGINT NULL;
GO

/* Language-aware public/customer projections.
   These covering indexes support COALESCE fallback joins used by the customer website and mobile API. */

IF OBJECT_ID(N'dbo.HotelContentTranslations', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_CustomerApi_HotelContentTranslations_Language' AND object_id = OBJECT_ID(N'dbo.HotelContentTranslations'))
    CREATE INDEX IX_CustomerApi_HotelContentTranslations_Language
    ON dbo.HotelContentTranslations (HotelId, LanguageCode)
    INCLUDE (DisplayName, ShortDescription, SeoTitle, SeoDescription);
GO

IF OBJECT_ID(N'dbo.RoomTypeTranslations', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_CustomerApi_RoomTypeTranslations_Language' AND object_id = OBJECT_ID(N'dbo.RoomTypeTranslations'))
    CREATE INDEX IX_CustomerApi_RoomTypeTranslations_Language
    ON dbo.RoomTypeTranslations (RoomTypeId, LanguageCode)
    INCLUDE (RoomTypeName, Description, SeoTitle, SeoDescription);
GO

IF OBJECT_ID(N'dbo.AmenityTranslations', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_CustomerApi_AmenityTranslations_Language' AND object_id = OBJECT_ID(N'dbo.AmenityTranslations'))
    CREATE INDEX IX_CustomerApi_AmenityTranslations_Language
    ON dbo.AmenityTranslations (AmenityId, LanguageCode)
    INCLUDE (AmenityName, Description);
GO

IF OBJECT_ID(N'dbo.RatePlanTranslations', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_CustomerApi_RatePlanTranslations_Language' AND object_id = OBJECT_ID(N'dbo.RatePlanTranslations'))
    CREATE INDEX IX_CustomerApi_RatePlanTranslations_Language
    ON dbo.RatePlanTranslations (RatePlanId, LanguageCode)
    INCLUDE (RatePlanName, Description);
GO

IF OBJECT_ID(N'dbo.CancellationPolicyTranslations', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_CustomerApi_CancellationPolicyTranslations_Language' AND object_id = OBJECT_ID(N'dbo.CancellationPolicyTranslations'))
    CREATE INDEX IX_CustomerApi_CancellationPolicyTranslations_Language
    ON dbo.CancellationPolicyTranslations (PolicyId, LanguageCode)
    INCLUDE (PolicyName, Description);
GO

/* Public hotel/detail/room SEO projection contract.
   The live Dapper projections in CustomerBookingRepository keep English slugs stable
   while localized content and SEO fields follow @LanguageCode:

   Hotels:
     LOWER(REPLACE(LTRIM(RTRIM(h.HotelName)), N' ', N'-')) AS Slug,
     @LanguageCode AS LanguageCode,
     CAST(CASE WHEN @LanguageCode <> N'en-IN' AND hct.Id IS NULL THEN 1 ELSE 0 END AS bit) AS TranslationFallbackUsed,
     COALESCE(NULLIF(hct.SeoTitle, N''), h.HotelName) AS SeoTitle,
     COALESCE(NULLIF(hct.SeoDescription, N''), NULLIF(hct.ShortDescription, N''), h.Description) AS SeoDescription

   Room types:
     LOWER(REPLACE(LTRIM(RTRIM(COALESCE(NULLIF(rt.RoomTypeName, ''), rt.Name, ''))), N' ', N'-')) AS Slug,
     @LanguageCode AS LanguageCode,
     CAST(CASE WHEN @LanguageCode <> N'en-IN' AND rtt.Id IS NULL THEN 1 ELSE 0 END AS bit) AS TranslationFallbackUsed,
     COALESCE(NULLIF(rtt.SeoTitle, N''), NULLIF(rt.RoomTypeName, ''), rt.Name, '') AS SeoTitle,
     COALESCE(NULLIF(rtt.SeoDescription, N''), NULLIF(rtt.Description, N''), rt.Description) AS SeoDescription. */
