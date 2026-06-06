SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

/* Customer Website / Mobile API additive support.
   Safe to run repeatedly against an existing Atithi Suite database.
   This script supersedes customer-booking-api.sql by carrying forward its
   payment-session and ownership indexes plus the revised mobile/customer tables.

   Production review notes:
   - Query plans are backed by ownership, expiry, idempotency, private-document,
     notification, and mobile-device indexes named IX_/UX_*_CustomerApi_*.
   - Booking holds and payment sessions use UPDLOCK/HOLDLOCK in mutation paths so
     expiry, replay, and inventory release cannot race normal booking/payment flows.
   - Customer document outputs use masked numbers and private FileStoragePath metadata;
     public URLs are not returned from customer ID-proof upload paths.
   - Retention is handled by ApiIdempotencyKeys expiry cleanup here and the shared
     DatabaseCleanupJob retention settings in production-readiness hardening. */

IF OBJECT_ID(N'dbo.CustomerAccounts', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CustomerAccounts
    (
        CustomerAccountId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_CustomerAccounts_Id DEFAULT NEWID(),
        CustomerId UNIQUEIDENTIFIER NULL,
        GuestId UNIQUEIDENTIFIER NULL,
        MobileNumber NVARCHAR(30) NULL,
        Email NVARCHAR(256) NULL,
        IsMobileVerified BIT NOT NULL CONSTRAINT DF_CustomerAccounts_IsMobileVerified DEFAULT 0,
        IsEmailVerified BIT NOT NULL CONSTRAINT DF_CustomerAccounts_IsEmailVerified DEFAULT 0,
        Status NVARCHAR(30) NOT NULL CONSTRAINT DF_CustomerAccounts_Status DEFAULT 'Active',
        LastLoginOnUtc DATETIME2(7) NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_CustomerAccounts_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedOnUtc DATETIME2(7) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_CustomerAccounts PRIMARY KEY CLUSTERED (CustomerAccountId)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_CustomerAccounts_Mobile' AND object_id = OBJECT_ID(N'dbo.CustomerAccounts'))
    CREATE INDEX IX_CustomerAccounts_Mobile ON dbo.CustomerAccounts (MobileNumber, Status) INCLUDE (CustomerId, GuestId, Email, IsMobileVerified);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_CustomerAccounts_Email' AND object_id = OBJECT_ID(N'dbo.CustomerAccounts'))
    CREATE INDEX IX_CustomerAccounts_Email ON dbo.CustomerAccounts (Email, Status) INCLUDE (CustomerId, GuestId, MobileNumber, IsEmailVerified);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_CustomerAccounts_CustomerGuest' AND object_id = OBJECT_ID(N'dbo.CustomerAccounts'))
    CREATE INDEX IX_CustomerAccounts_CustomerGuest ON dbo.CustomerAccounts (CustomerId, GuestId, Status) INCLUDE (MobileNumber, Email, LastLoginOnUtc);
GO

IF OBJECT_ID(N'dbo.CustomerOtpRequests', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CustomerOtpRequests
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_CustomerOtpRequests_Id DEFAULT NEWID(),
        MobileNumber NVARCHAR(30) NULL,
        Email NVARCHAR(256) NULL,
        OtpHash NVARCHAR(256) NOT NULL,
        Purpose NVARCHAR(50) NOT NULL,
        ExpiresOnUtc DATETIME2(7) NOT NULL,
        VerifiedOnUtc DATETIME2(7) NULL,
        AttemptCount INT NOT NULL CONSTRAINT DF_CustomerOtpRequests_AttemptCount DEFAULT 0,
        IsUsed BIT NOT NULL CONSTRAINT DF_CustomerOtpRequests_IsUsed DEFAULT 0,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_CustomerOtpRequests_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_CustomerOtpRequests PRIMARY KEY CLUSTERED (Id)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_CustomerOtpRequests_TargetPurpose' AND object_id = OBJECT_ID(N'dbo.CustomerOtpRequests'))
    CREATE INDEX IX_CustomerOtpRequests_TargetPurpose ON dbo.CustomerOtpRequests (MobileNumber, Email, Purpose, IsUsed, ExpiresOnUtc) INCLUDE (AttemptCount, VerifiedOnUtc);
GO

IF OBJECT_ID(N'dbo.CustomerSessions', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CustomerSessions
    (
        SessionId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_CustomerSessions_Id DEFAULT NEWID(),
        CustomerAccountId UNIQUEIDENTIFIER NOT NULL,
        RefreshTokenHash NVARCHAR(256) NOT NULL,
        DeviceId NVARCHAR(120) NULL,
        UserAgent NVARCHAR(500) NULL,
        IpAddressHash NVARCHAR(256) NULL,
        ExpiresOnUtc DATETIME2(7) NOT NULL,
        RevokedOnUtc DATETIME2(7) NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_CustomerSessions_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_CustomerSessions PRIMARY KEY CLUSTERED (SessionId)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_CustomerSessions_AccountActive' AND object_id = OBJECT_ID(N'dbo.CustomerSessions'))
    CREATE INDEX IX_CustomerSessions_AccountActive ON dbo.CustomerSessions (CustomerAccountId, RevokedOnUtc, ExpiresOnUtc);
GO

IF OBJECT_ID(N'dbo.ApiIdempotencyKeys', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ApiIdempotencyKeys
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_ApiIdempotencyKeys_Id DEFAULT NEWID(),
        IdempotencyKey NVARCHAR(120) NOT NULL,
        Endpoint NVARCHAR(250) NOT NULL,
        CustomerAccountId UNIQUEIDENTIFIER NULL,
        RequestHash NVARCHAR(128) NOT NULL,
        ResponseStatusCode INT NULL,
        ResponseBody NVARCHAR(MAX) NULL,
        ExpiresOnUtc DATETIME2(7) NOT NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_ApiIdempotencyKeys_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_ApiIdempotencyKeys PRIMARY KEY CLUSTERED (Id)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_ApiIdempotencyKeys_KeyEndpoint' AND object_id = OBJECT_ID(N'dbo.ApiIdempotencyKeys'))
    CREATE UNIQUE INDEX UX_ApiIdempotencyKeys_KeyEndpoint ON dbo.ApiIdempotencyKeys (IdempotencyKey, Endpoint);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ApiIdempotencyKeys_Expiry' AND object_id = OBJECT_ID(N'dbo.ApiIdempotencyKeys'))
    CREATE INDEX IX_ApiIdempotencyKeys_Expiry ON dbo.ApiIdempotencyKeys (ExpiresOnUtc);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ApiIdempotencyKeys_AccountEndpoint' AND object_id = OBJECT_ID(N'dbo.ApiIdempotencyKeys'))
    CREATE INDEX IX_ApiIdempotencyKeys_AccountEndpoint ON dbo.ApiIdempotencyKeys (CustomerAccountId, Endpoint, ExpiresOnUtc) INCLUDE (IdempotencyKey, RequestHash, ResponseStatusCode);
GO

CREATE OR ALTER PROCEDURE dbo.sp_CustomerApi_Idempotency_TryCreate
    @IdempotencyKey NVARCHAR(120),
    @Endpoint NVARCHAR(250),
    @CustomerAccountId UNIQUEIDENTIFIER = NULL,
    @RequestHash NVARCHAR(128),
    @ExpiresOnUtc DATETIME2(7)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRANSACTION;

    DELETE FROM dbo.ApiIdempotencyKeys
    WHERE ExpiresOnUtc <= SYSUTCDATETIME();

    IF NOT EXISTS (
        SELECT 1
        FROM dbo.ApiIdempotencyKeys WITH (UPDLOCK, HOLDLOCK)
        WHERE IdempotencyKey = @IdempotencyKey
          AND Endpoint = @Endpoint
    )
    BEGIN
        INSERT INTO dbo.ApiIdempotencyKeys
            (IdempotencyKey, Endpoint, CustomerAccountId, RequestHash, ExpiresOnUtc)
        VALUES
            (@IdempotencyKey, @Endpoint, @CustomerAccountId, @RequestHash, @ExpiresOnUtc);
    END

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
    WHERE IdempotencyKey = @IdempotencyKey
      AND Endpoint = @Endpoint;

    COMMIT TRANSACTION;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_CustomerApi_Idempotency_Get
    @IdempotencyKey NVARCHAR(120),
    @Endpoint NVARCHAR(250)
AS
BEGIN
    SET NOCOUNT ON;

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
    WHERE IdempotencyKey = @IdempotencyKey
      AND Endpoint = @Endpoint
      AND ExpiresOnUtc > SYSUTCDATETIME();
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_CustomerApi_Idempotency_Complete
    @IdempotencyKey NVARCHAR(120),
    @Endpoint NVARCHAR(250),
    @ResponseStatusCode INT,
    @ResponseBody NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRANSACTION;

    UPDATE dbo.ApiIdempotencyKeys WITH (UPDLOCK, HOLDLOCK)
    SET ResponseStatusCode = @ResponseStatusCode,
        ResponseBody = @ResponseBody
    WHERE IdempotencyKey = @IdempotencyKey
      AND Endpoint = @Endpoint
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
    WHERE IdempotencyKey = @IdempotencyKey
      AND Endpoint = @Endpoint
      AND ExpiresOnUtc > SYSUTCDATETIME();

    COMMIT TRANSACTION;
END
GO

IF OBJECT_ID(N'dbo.UserNotificationDevices', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.UserNotificationDevices
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_UserNotificationDevices_Id DEFAULT NEWID(),
        CustomerAccountId UNIQUEIDENTIFIER NOT NULL,
        DeviceId NVARCHAR(120) NULL,
        DeviceToken NVARCHAR(1000) NOT NULL,
        Platform NVARCHAR(30) NOT NULL,
        PushProvider NVARCHAR(30) NULL,
        DeviceName NVARCHAR(150) NULL,
        AppVersion NVARCHAR(40) NULL,
        OsVersion NVARCHAR(80) NULL,
        IsActive BIT NOT NULL CONSTRAINT DF_UserNotificationDevices_IsActive DEFAULT 1,
        LastSeenOnUtc DATETIME2(7) NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_UserNotificationDevices_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedOnUtc DATETIME2(7) NULL,
        CONSTRAINT PK_UserNotificationDevices PRIMARY KEY CLUSTERED (Id)
    );
END
GO

IF OBJECT_ID(N'dbo.UserNotificationDevices', N'U') IS NOT NULL
   AND COL_LENGTH(N'dbo.UserNotificationDevices', N'DeviceId') IS NULL
    ALTER TABLE dbo.UserNotificationDevices ADD DeviceId NVARCHAR(120) NULL;
GO

IF OBJECT_ID(N'dbo.UserNotificationDevices', N'U') IS NOT NULL
   AND COL_LENGTH(N'dbo.UserNotificationDevices', N'CustomerAccountId') IS NULL
BEGIN
    ALTER TABLE dbo.UserNotificationDevices ADD CustomerAccountId UNIQUEIDENTIFIER NULL;

    EXEC sys.sp_executesql N'
        UPDATE d
        SET CustomerAccountId = ca.CustomerAccountId
        FROM dbo.UserNotificationDevices d
        CROSS APPLY
        (
            SELECT TOP (1) CustomerAccountId
            FROM dbo.CustomerAccounts ca
            WHERE (d.CustomerId IS NOT NULL AND ca.CustomerId = d.CustomerId)
               OR (d.GuestId IS NOT NULL AND ca.GuestId = d.GuestId)
            ORDER BY ca.CreatedOnUtc DESC
        ) ca
        WHERE d.CustomerAccountId IS NULL;';
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_UserNotificationDevices_Token' AND object_id = OBJECT_ID(N'dbo.UserNotificationDevices'))
    CREATE UNIQUE INDEX UX_UserNotificationDevices_Token ON dbo.UserNotificationDevices (DeviceToken);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_UserNotificationDevices_AccountActive' AND object_id = OBJECT_ID(N'dbo.UserNotificationDevices'))
    CREATE INDEX IX_UserNotificationDevices_AccountActive ON dbo.UserNotificationDevices (CustomerAccountId, IsActive, LastSeenOnUtc);
GO

IF OBJECT_ID(N'dbo.CustomerNotificationPreferences', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CustomerNotificationPreferences
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_CustomerNotificationPreferences_Id DEFAULT NEWID(),
        CustomerAccountId UNIQUEIDENTIFIER NOT NULL,
        AllowEmail BIT NOT NULL CONSTRAINT DF_CustomerNotificationPreferences_AllowEmail DEFAULT 1,
        AllowSms BIT NOT NULL CONSTRAINT DF_CustomerNotificationPreferences_AllowSms DEFAULT 1,
        AllowWhatsApp BIT NOT NULL CONSTRAINT DF_CustomerNotificationPreferences_AllowWhatsApp DEFAULT 1,
        AllowPush BIT NOT NULL CONSTRAINT DF_CustomerNotificationPreferences_AllowPush DEFAULT 1,
        BookingUpdates BIT NOT NULL CONSTRAINT DF_CustomerNotificationPreferences_BookingUpdates DEFAULT 1,
        PaymentUpdates BIT NOT NULL CONSTRAINT DF_CustomerNotificationPreferences_PaymentUpdates DEFAULT 1,
        MarketingMessages BIT NOT NULL CONSTRAINT DF_CustomerNotificationPreferences_MarketingMessages DEFAULT 0,
        PreferredLanguageCode NVARCHAR(10) NOT NULL CONSTRAINT DF_CustomerNotificationPreferences_Language DEFAULT 'en-IN',
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_CustomerNotificationPreferences_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedOnUtc DATETIME2(7) NULL,
        CONSTRAINT PK_CustomerNotificationPreferences PRIMARY KEY CLUSTERED (Id)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_CustomerNotificationPreferences_Account' AND object_id = OBJECT_ID(N'dbo.CustomerNotificationPreferences'))
    CREATE UNIQUE INDEX UX_CustomerNotificationPreferences_Account ON dbo.CustomerNotificationPreferences (CustomerAccountId);
GO

IF OBJECT_ID(N'dbo.CustomerAuditLogs', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CustomerAuditLogs
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_CustomerAuditLogs_Id DEFAULT NEWID(),
        CustomerAccountId UNIQUEIDENTIFIER NULL,
        Action NVARCHAR(80) NOT NULL,
        TargetType NVARCHAR(80) NULL,
        TargetId NVARCHAR(120) NULL,
        CorrelationId NVARCHAR(120) NULL,
        IpAddressHash NVARCHAR(256) NULL,
        UserAgent NVARCHAR(500) NULL,
        Result NVARCHAR(30) NOT NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_CustomerAuditLogs_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_CustomerAuditLogs PRIMARY KEY CLUSTERED (Id)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_CustomerAuditLogs_ActorTime' AND object_id = OBJECT_ID(N'dbo.CustomerAuditLogs'))
    CREATE INDEX IX_CustomerAuditLogs_ActorTime ON dbo.CustomerAuditLogs (CustomerAccountId, CreatedOnUtc DESC) INCLUDE (Action, TargetType, TargetId, Result);
GO

IF OBJECT_ID(N'dbo.CustomerReviews', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CustomerReviews
    (
        ReviewId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_CustomerReviews_Id DEFAULT NEWID(),
        BookingId UNIQUEIDENTIFIER NOT NULL,
        CustomerAccountId UNIQUEIDENTIFIER NOT NULL,
        HotelId UNIQUEIDENTIFIER NOT NULL,
        Rating INT NOT NULL,
        Title NVARCHAR(160) NULL,
        Comment NVARCHAR(2000) NULL,
        Status NVARCHAR(30) NOT NULL CONSTRAINT DF_CustomerReviews_Status DEFAULT 'PendingModeration',
        SubmittedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_CustomerReviews_SubmittedOnUtc DEFAULT SYSUTCDATETIME(),
        ApprovedOnUtc DATETIME2(7) NULL,
        CONSTRAINT PK_CustomerReviews PRIMARY KEY CLUSTERED (ReviewId),
        CONSTRAINT CK_CustomerReviews_Rating CHECK (Rating BETWEEN 1 AND 5)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_CustomerReviews_BookingAccount' AND object_id = OBJECT_ID(N'dbo.CustomerReviews'))
    CREATE UNIQUE INDEX UX_CustomerReviews_BookingAccount ON dbo.CustomerReviews (BookingId, CustomerAccountId);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_CustomerReviews_PublicHotel' AND object_id = OBJECT_ID(N'dbo.CustomerReviews'))
    CREATE INDEX IX_CustomerReviews_PublicHotel ON dbo.CustomerReviews (HotelId, Status, SubmittedOnUtc DESC) INCLUDE (Rating, Title);
GO

IF OBJECT_ID(N'dbo.BookingHolds', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.BookingHolds
    (
        HoldId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_BookingHolds_Id DEFAULT NEWID(),
        BookingId UNIQUEIDENTIFIER NOT NULL,
        CustomerAccountId UNIQUEIDENTIFIER NULL,
        HoldExpiresOnUtc DATETIME2(7) NOT NULL,
        Status NVARCHAR(30) NOT NULL CONSTRAINT DF_BookingHolds_Status DEFAULT 'Active',
        ReleasedOnUtc DATETIME2(7) NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_BookingHolds_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_BookingHolds PRIMARY KEY CLUSTERED (HoldId)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BookingHolds_Expiry' AND object_id = OBJECT_ID(N'dbo.BookingHolds'))
    CREATE INDEX IX_BookingHolds_Expiry ON dbo.BookingHolds (Status, HoldExpiresOnUtc) INCLUDE (BookingId, CustomerAccountId);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BookingHolds_BookingActive' AND object_id = OBJECT_ID(N'dbo.BookingHolds'))
    CREATE INDEX IX_BookingHolds_BookingActive ON dbo.BookingHolds (BookingId, Status, HoldExpiresOnUtc);
GO

IF OBJECT_ID(N'dbo.CustomerPaymentSessions', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CustomerPaymentSessions
    (
        PaymentSessionId NVARCHAR(80) NOT NULL,
        BookingId UNIQUEIDENTIFIER NOT NULL,
        AmountDue DECIMAL(18,2) NOT NULL,
        CurrencyCode CHAR(3) NOT NULL,
        ProviderName NVARCHAR(80) NOT NULL,
        PaymentPurpose NVARCHAR(40) NOT NULL CONSTRAINT DF_CustomerPaymentSessions_Purpose DEFAULT 'BookingPayment',
        Status NVARCHAR(30) NOT NULL CONSTRAINT DF_CustomerPaymentSessions_Status DEFAULT 'Pending',
        ReturnUrl NVARCHAR(1000) NULL,
        CancelUrl NVARCHAR(1000) NULL,
        IdempotencyKey NVARCHAR(120) NULL,
        ProviderPaymentId NVARCHAR(150) NULL,
        ProviderOrderId NVARCHAR(150) NULL,
        MaskedProviderReference NVARCHAR(80) NULL,
        FailureReason NVARCHAR(500) NULL,
        ExpiresOnUtc DATETIME2(7) NOT NULL,
        ConfirmedOnUtc DATETIME2(7) NULL,
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_CustomerPaymentSessions_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedOnUtc DATETIME2(7) NULL,
        CONSTRAINT PK_CustomerPaymentSessions PRIMARY KEY CLUSTERED (PaymentSessionId)
    );
END
GO

IF OBJECT_ID(N'dbo.CustomerPaymentSessions', N'U') IS NOT NULL
   AND COL_LENGTH('dbo.CustomerPaymentSessions', 'PaymentPurpose') IS NULL
    ALTER TABLE dbo.CustomerPaymentSessions ADD PaymentPurpose NVARCHAR(40) NOT NULL CONSTRAINT DF_CustomerPaymentSessions_Purpose_Add DEFAULT 'BookingPayment';
GO

IF OBJECT_ID(N'dbo.CustomerPaymentSessions', N'U') IS NOT NULL
   AND COL_LENGTH('dbo.CustomerPaymentSessions', 'IdempotencyKey') IS NULL
    ALTER TABLE dbo.CustomerPaymentSessions ADD IdempotencyKey NVARCHAR(120) NULL;
GO

IF OBJECT_ID(N'dbo.CustomerPaymentSessions', N'U') IS NOT NULL
   AND COL_LENGTH('dbo.CustomerPaymentSessions', 'FailureReason') IS NULL
    ALTER TABLE dbo.CustomerPaymentSessions ADD FailureReason NVARCHAR(500) NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_CustomerPaymentSessions_Booking' AND object_id = OBJECT_ID(N'dbo.CustomerPaymentSessions'))
    CREATE INDEX IX_CustomerPaymentSessions_Booking ON dbo.CustomerPaymentSessions (BookingId, Status, ExpiresOnUtc);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_CustomerPaymentSessions_Expiry' AND object_id = OBJECT_ID(N'dbo.CustomerPaymentSessions'))
    CREATE INDEX IX_CustomerPaymentSessions_Expiry ON dbo.CustomerPaymentSessions (Status, ExpiresOnUtc) INCLUDE (BookingId, AmountDue, CurrencyCode);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_CustomerPaymentSessions_Idempotency' AND object_id = OBJECT_ID(N'dbo.CustomerPaymentSessions'))
    CREATE UNIQUE INDEX UX_CustomerPaymentSessions_Idempotency ON dbo.CustomerPaymentSessions (BookingId, IdempotencyKey) WHERE IdempotencyKey IS NOT NULL;
GO

IF OBJECT_ID(N'dbo.Bookings', N'U') IS NOT NULL
   AND COL_LENGTH('dbo.Bookings', 'HoldExpiresOnUtc') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Bookings_CustomerApi_HoldExpiry' AND object_id = OBJECT_ID(N'dbo.Bookings'))
    CREATE INDEX IX_Bookings_CustomerApi_HoldExpiry ON dbo.Bookings (BookingStatus, HoldExpiresOnUtc) INCLUDE (BookingId, HotelId, PaymentStatus, PaidAmount);
GO

IF OBJECT_ID(N'dbo.Bookings', N'U') IS NOT NULL
   AND COL_LENGTH('dbo.Bookings', 'CustomerId') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Bookings_CustomerApi_Customer' AND object_id = OBJECT_ID(N'dbo.Bookings'))
    CREATE INDEX IX_Bookings_CustomerApi_Customer ON dbo.Bookings (CustomerId, BookingStatus, CheckInDate) INCLUDE (BookingNumber, PaymentStatus, GrandTotalAmount, PaidAmount, BalanceAmount, RefundDueAmount);
GO

CREATE OR ALTER PROCEDURE dbo.sp_CustomerApi_PaymentSession_CreateOrReplay
    @PaymentSessionId NVARCHAR(80),
    @BookingId UNIQUEIDENTIFIER,
    @AmountDue DECIMAL(18,2),
    @CurrencyCode CHAR(3),
    @ProviderName NVARCHAR(80),
    @PaymentPurpose NVARCHAR(40) = N'BookingPayment',
    @ReturnUrl NVARCHAR(1000) = NULL,
    @CancelUrl NVARCHAR(1000) = NULL,
    @IdempotencyKey NVARCHAR(120) = NULL,
    @ExpiresOnUtc DATETIME2(7),
    @ActorUserId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRANSACTION;

    DECLARE @ReplayPaymentSessionId NVARCHAR(80);

    IF @IdempotencyKey IS NOT NULL
    BEGIN
        SELECT TOP (1) @ReplayPaymentSessionId = PaymentSessionId
        FROM dbo.CustomerPaymentSessions WITH (UPDLOCK, HOLDLOCK)
        WHERE BookingId = @BookingId
          AND IdempotencyKey = @IdempotencyKey
          AND Status IN (N'Pending', N'Created', N'Succeeded', N'Success')
          AND ExpiresOnUtc > SYSUTCDATETIME()
        ORDER BY CreatedOnUtc DESC;
    END

    IF @ReplayPaymentSessionId IS NULL
    BEGIN
        UPDATE dbo.CustomerPaymentSessions
        SET Status = N'Expired',
            ModifiedOnUtc = SYSUTCDATETIME()
        WHERE BookingId = @BookingId
          AND Status IN (N'Pending', N'Created')
          AND ExpiresOnUtc <= SYSUTCDATETIME();

        UPDATE dbo.CustomerPaymentSessions
        SET Status = N'Cancelled',
            ModifiedOnUtc = SYSUTCDATETIME()
        WHERE BookingId = @BookingId
          AND Status IN (N'Pending', N'Created')
          AND ExpiresOnUtc > SYSUTCDATETIME();

        INSERT INTO dbo.CustomerPaymentSessions
            (PaymentSessionId, BookingId, AmountDue, CurrencyCode, ProviderName, PaymentPurpose, Status, ReturnUrl, CancelUrl, IdempotencyKey, ExpiresOnUtc, CreatedBy)
        VALUES
            (@PaymentSessionId, @BookingId, @AmountDue, @CurrencyCode, @ProviderName, @PaymentPurpose, N'Pending', @ReturnUrl, @CancelUrl, @IdempotencyKey, @ExpiresOnUtc, @ActorUserId);

        UPDATE dbo.BookingHolds
        SET Status = N'Released',
            ReleasedOnUtc = SYSUTCDATETIME()
        WHERE BookingId = @BookingId
          AND Status = N'Active';

        INSERT INTO dbo.BookingHolds (BookingId, HoldExpiresOnUtc, Status)
        VALUES (@BookingId, @ExpiresOnUtc, N'Active');

        UPDATE dbo.Bookings
        SET BookingStatus = CASE WHEN BookingStatus IN (N'Confirmed', N'CheckedIn', N'CheckedOut') THEN BookingStatus ELSE N'PendingPayment' END,
            PaymentStatus = CASE WHEN ISNULL(PaymentStatus, N'Unpaid') = N'Paid' THEN PaymentStatus ELSE N'Pending' END,
            HoldExpiresOnUtc = @ExpiresOnUtc,
            ModifiedBy = @ActorUserId,
            ModifiedOnUtc = SYSUTCDATETIME()
        WHERE BookingId = @BookingId;

        SET @ReplayPaymentSessionId = @PaymentSessionId;
    END

    COMMIT TRANSACTION;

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
        CAST(CASE WHEN PaymentSessionId <> @PaymentSessionId THEN 1 ELSE 0 END AS bit) AS Replayed
    FROM dbo.CustomerPaymentSessions
    WHERE PaymentSessionId = @ReplayPaymentSessionId;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_CustomerApi_PaymentSession_Succeed
    @PaymentSessionId NVARCHAR(80),
    @ProviderPaymentId NVARCHAR(150) = NULL,
    @ProviderOrderId NVARCHAR(150) = NULL,
    @MaskedProviderReference NVARCHAR(80) = NULL,
    @AmountPaid DECIMAL(18,2) = NULL,
    @PaidOnUtc DATETIME2(7) = NULL,
    @ActorUserId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRANSACTION;

    DECLARE @BookingId UNIQUEIDENTIFIER;
    DECLARE @Due DECIMAL(18,2);

    SELECT TOP (1)
        @BookingId = BookingId,
        @Due = AmountDue
    FROM dbo.CustomerPaymentSessions WITH (UPDLOCK, HOLDLOCK)
    WHERE PaymentSessionId = @PaymentSessionId;

    IF @BookingId IS NOT NULL
    BEGIN
        SET @AmountPaid = ISNULL(@AmountPaid, @Due);
        SET @PaidOnUtc = ISNULL(@PaidOnUtc, SYSUTCDATETIME());

        UPDATE dbo.CustomerPaymentSessions
        SET Status = N'Succeeded',
            ProviderPaymentId = @ProviderPaymentId,
            ProviderOrderId = @ProviderOrderId,
            MaskedProviderReference = @MaskedProviderReference,
            ConfirmedOnUtc = @PaidOnUtc,
            ModifiedOnUtc = SYSUTCDATETIME()
        WHERE PaymentSessionId = @PaymentSessionId;

        UPDATE dbo.Bookings
        SET BookingStatus = N'Confirmed',
            PaymentStatus = CASE
                WHEN COALESCE(PaidAmount, AmountPaid, 0) + @AmountPaid >= COALESCE(GrandTotalAmount, TotalAmount, 0) THEN N'Paid'
                ELSE N'PartiallyPaid'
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
        SET Status = N'Released',
            ReleasedOnUtc = SYSUTCDATETIME()
        WHERE BookingId = @BookingId
          AND Status = N'Active';
    END

    COMMIT TRANSACTION;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_CustomerApi_PaymentSession_Fail
    @PaymentSessionId NVARCHAR(80),
    @ProviderPaymentId NVARCHAR(150) = NULL,
    @ProviderOrderId NVARCHAR(150) = NULL,
    @FailureReason NVARCHAR(500) = NULL,
    @ActorUserId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    UPDATE cps
    SET Status = N'Failed',
        ProviderPaymentId = COALESCE(@ProviderPaymentId, ProviderPaymentId),
        ProviderOrderId = COALESCE(@ProviderOrderId, ProviderOrderId),
        FailureReason = @FailureReason,
        ModifiedOnUtc = SYSUTCDATETIME()
    FROM dbo.CustomerPaymentSessions cps WITH (UPDLOCK, HOLDLOCK)
    WHERE cps.PaymentSessionId = @PaymentSessionId
      AND cps.Status NOT IN (N'Succeeded', N'Success');

    UPDATE b
    SET PaymentStatus = CASE WHEN ISNULL(b.PaymentStatus, N'Pending') = N'Paid' THEN b.PaymentStatus ELSE N'Failed' END,
        ModifiedBy = @ActorUserId,
        ModifiedOnUtc = SYSUTCDATETIME()
    FROM dbo.Bookings b
    INNER JOIN dbo.CustomerPaymentSessions cps ON cps.BookingId = b.BookingId
    WHERE cps.PaymentSessionId = @PaymentSessionId;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_CustomerApi_BookingHold_Expire
    @UtcNow DATETIME2(7),
    @ActorUserId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @ExpiredBookings TABLE (BookingId UNIQUEIDENTIFIER NOT NULL PRIMARY KEY);

    BEGIN TRANSACTION;

    INSERT INTO @ExpiredBookings (BookingId)
    SELECT DISTINCT bh.BookingId
    FROM dbo.BookingHolds bh WITH (UPDLOCK, HOLDLOCK)
    INNER JOIN dbo.Bookings b WITH (UPDLOCK, HOLDLOCK) ON b.BookingId = bh.BookingId
    WHERE bh.Status = N'Active'
      AND bh.HoldExpiresOnUtc <= @UtcNow
      AND b.BookingStatus IN (N'Hold', N'PendingPayment')
      AND NOT EXISTS (
          SELECT 1
          FROM dbo.CustomerPaymentSessions cps
          WHERE cps.BookingId = bh.BookingId
            AND cps.Status IN (N'Succeeded', N'Success')
      );

    UPDATE cps
    SET Status = N'Expired',
        ModifiedOnUtc = SYSUTCDATETIME()
    FROM dbo.CustomerPaymentSessions cps
    INNER JOIN @ExpiredBookings eb ON eb.BookingId = cps.BookingId
    WHERE cps.Status IN (N'Pending', N'Created', N'Failed');

    UPDATE bh
    SET Status = N'Expired',
        ReleasedOnUtc = SYSUTCDATETIME()
    FROM dbo.BookingHolds bh
    INNER JOIN @ExpiredBookings eb ON eb.BookingId = bh.BookingId
    WHERE bh.Status = N'Active';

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
        INNER JOIN @ExpiredBookings eb ON eb.BookingId = b.BookingId
        WHERE ISNULL(brl.LineStatus, N'Active') <> N'Cancelled'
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

    UPDATE b
    SET BookingStatus = N'Expired',
        PaymentStatus = CASE WHEN ISNULL(b.PaidAmount, 0) > 0 THEN b.PaymentStatus ELSE N'Failed' END,
        ModifiedBy = @ActorUserId,
        ModifiedOnUtc = SYSUTCDATETIME()
    FROM dbo.Bookings b
    INNER JOIN @ExpiredBookings eb ON eb.BookingId = b.BookingId;

    COMMIT TRANSACTION;

    SELECT COUNT(1) AS ExpiredBookingCount
    FROM @ExpiredBookings;
END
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

IF OBJECT_ID(N'dbo.Guests', N'U') IS NOT NULL
   AND COL_LENGTH('dbo.Guests', 'Email') IS NOT NULL
   AND COL_LENGTH('dbo.Guests', 'MobileNumber') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Guests_CustomerApi_EmailMobile' AND object_id = OBJECT_ID(N'dbo.Guests'))
    CREATE INDEX IX_Guests_CustomerApi_EmailMobile ON dbo.Guests (Email, MobileNumber, Status) INCLUDE (GuestId, FirstName, LastName);
GO

IF OBJECT_ID(N'dbo.BookingSources', N'U') IS NOT NULL
   AND COL_LENGTH('dbo.BookingSources', 'BookingSourceCode') IS NOT NULL
   AND COL_LENGTH('dbo.BookingSources', 'SourceType') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BookingSources_CustomerApi_Public' AND object_id = OBJECT_ID(N'dbo.BookingSources'))
    CREATE INDEX IX_BookingSources_CustomerApi_Public ON dbo.BookingSources (Status, IsDeleted, BookingSourceCode, SourceType) INCLUDE (Id, DisplayOrder);
GO

IF OBJECT_ID(N'dbo.Bookings', N'U') IS NOT NULL
   AND COL_LENGTH('dbo.Bookings', 'BookingNumber') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Bookings_CustomerApi_Number' AND object_id = OBJECT_ID(N'dbo.Bookings'))
    CREATE INDEX IX_Bookings_CustomerApi_Number ON dbo.Bookings (BookingNumber) INCLUDE (BookingId, CustomerId, PrimaryGuestId, HotelId, BookingStatus, PaymentStatus, CheckInDate, CheckoutDate);
GO

IF OBJECT_ID(N'dbo.BookingRoomLines', N'U') IS NOT NULL
   AND COL_LENGTH('dbo.BookingRoomLines', 'BookingId') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BookingRoomLines_CustomerApi_Booking' AND object_id = OBJECT_ID(N'dbo.BookingRoomLines'))
    CREATE INDEX IX_BookingRoomLines_CustomerApi_Booking ON dbo.BookingRoomLines (BookingId, LineStatus, LineNumber) INCLUDE (RoomTypeId, RatePlanId, Rooms, NumberOfRooms, Adults, Children, LineTotalAmount);
GO

IF OBJECT_ID(N'dbo.BookingPayments', N'U') IS NOT NULL
   AND COL_LENGTH('dbo.BookingPayments', 'BookingId') IS NOT NULL
   AND COL_LENGTH('dbo.BookingPayments', 'PaymentStatus') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BookingPayments_CustomerApi_Booking' AND object_id = OBJECT_ID(N'dbo.BookingPayments'))
    CREATE INDEX IX_BookingPayments_CustomerApi_Booking ON dbo.BookingPayments (BookingId, PaymentStatus, PaidOnUtc) INCLUDE (Id, BookingPaymentId, ReceiptNumber, PaymentType, PaymentMode, PaymentAmount, Amount, CurrencyCode, TransactionReference, CreatedOnUtc);
GO

IF OBJECT_ID(N'dbo.BookingPayments', N'U') IS NOT NULL
   AND COL_LENGTH('dbo.BookingPayments', 'BookingPaymentId') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BookingPayments_CustomerApi_PaymentId' AND object_id = OBJECT_ID(N'dbo.BookingPayments'))
    CREATE INDEX IX_BookingPayments_CustomerApi_PaymentId ON dbo.BookingPayments (BookingPaymentId) INCLUDE (Id, BookingId, PaymentStatus, ReceiptNumber, PaymentAmount, Amount, CurrencyCode, PaidOnUtc);
GO

IF OBJECT_ID(N'dbo.Invoices', N'U') IS NOT NULL
   AND COL_LENGTH('dbo.Invoices', 'BookingId') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Invoices_CustomerApi_Booking' AND object_id = OBJECT_ID(N'dbo.Invoices'))
    CREATE INDEX IX_Invoices_CustomerApi_Booking ON dbo.Invoices (BookingId, InvoiceStatus, InvoiceDateUtc) INCLUDE (InvoiceId, InvoiceNumber, CurrencyCode, GrandTotalAmount, PaidAmount, BalanceAmount);
GO

IF OBJECT_ID(N'dbo.GuestDocuments', N'U') IS NOT NULL
   AND COL_LENGTH('dbo.GuestDocuments', 'GuestId') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_GuestDocuments_CustomerApi_Guest' AND object_id = OBJECT_ID(N'dbo.GuestDocuments'))
    CREATE INDEX IX_GuestDocuments_CustomerApi_Guest ON dbo.GuestDocuments (GuestId, IsDeleted, Status, CreatedOnUtc) INCLUDE (Id, DocumentTypeId, DocumentNumber, IsVerified);
GO

IF OBJECT_ID(N'dbo.InAppNotifications', N'U') IS NOT NULL
   AND COL_LENGTH('dbo.InAppNotifications', 'UserId') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_InAppNotifications_CustomerApi_UserRead' AND object_id = OBJECT_ID(N'dbo.InAppNotifications'))
    CREATE INDEX IX_InAppNotifications_CustomerApi_UserRead ON dbo.InAppNotifications (UserId, IsRead, CreatedOnUtc DESC) INCLUDE (Id, EventCode, Title, Message, RelatedEntityType, RelatedEntityId, ReadOnUtc);
GO

IF OBJECT_ID(N'dbo.Bookings', N'U') IS NOT NULL
   AND COL_LENGTH('dbo.Bookings', 'BookingId') IS NOT NULL
   AND COL_LENGTH('dbo.Bookings', 'BookingStatus') IS NOT NULL
   AND COL_LENGTH('dbo.Bookings', 'RowVersion') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Bookings_CustomerApi_CancellationState' AND object_id = OBJECT_ID(N'dbo.Bookings'))
    CREATE INDEX IX_Bookings_CustomerApi_CancellationState ON dbo.Bookings (BookingId, BookingStatus, CustomerId, PrimaryGuestId) INCLUDE (BookingNumber, HotelId, PaymentStatus, CheckInDate, CheckoutDate, GrandTotalAmount, PaidAmount, BalanceAmount, RefundDueAmount, RowVersion);
GO

CREATE OR ALTER PROCEDURE dbo.sp_CustomerApi_Booking_ListOwned
    @UserId UNIQUEIDENTIFIER,
    @CustomerId UNIQUEIDENTIFIER = NULL,
    @GuestId UNIQUEIDENTIFIER = NULL,
    @Email NVARCHAR(256) = NULL,
    @MobileNumber NVARCHAR(30) = NULL,
    @Status NVARCHAR(30) = NULL,
    @FromDate DATE = NULL,
    @ToDate DATE = NULL,
    @Page INT = 1,
    @PageSize INT = 20
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @SafePage INT = CASE WHEN @Page < 1 THEN 1 ELSE @Page END;
    DECLARE @SafePageSize INT = CASE WHEN @PageSize < 1 THEN 20 WHEN @PageSize > 100 THEN 100 ELSE @PageSize END;

    SELECT
        b.BookingId,
        ISNULL(b.BookingNumber, '') AS BookingNumber,
        b.HotelId,
        h.HotelName,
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
        media.FileUrl AS HeroImageUrl,
        COUNT(1) OVER() AS TotalCount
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
    WHERE ISNULL(b.IsDeleted, 0) = 0
      AND (@Status IS NULL OR b.BookingStatus = @Status)
      AND (@FromDate IS NULL OR b.CheckInDate >= @FromDate)
      AND (@ToDate IS NULL OR b.CheckInDate <= @ToDate)
      AND (
            c.LinkedUserId = @UserId
            OR (@CustomerId IS NOT NULL AND b.CustomerId = @CustomerId)
            OR (@GuestId IS NOT NULL AND b.PrimaryGuestId = @GuestId)
            OR (@Email IS NOT NULL AND (c.Email = @Email OR pg.Email = @Email))
            OR (@MobileNumber IS NOT NULL AND (c.MobileNumber = @MobileNumber OR pg.MobileNumber = @MobileNumber OR pg.Phone = @MobileNumber))
          )
    ORDER BY b.CheckInDate DESC, b.CreatedOnUtc DESC
    OFFSET (@SafePage - 1) * @SafePageSize ROWS FETCH NEXT @SafePageSize ROWS ONLY;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_CustomerApi_Booking_GetOwned
    @UserId UNIQUEIDENTIFIER,
    @BookingId UNIQUEIDENTIFIER = NULL,
    @BookingNumber NVARCHAR(50) = NULL,
    @CustomerId UNIQUEIDENTIFIER = NULL,
    @GuestId UNIQUEIDENTIFIER = NULL,
    @Email NVARCHAR(256) = NULL,
    @MobileNumber NVARCHAR(30) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (1)
        b.BookingId,
        ISNULL(b.BookingNumber, '') AS BookingNumber,
        b.HotelId,
        h.HotelName,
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
    WHERE ISNULL(b.IsDeleted, 0) = 0
      AND (@BookingId IS NULL OR b.BookingId = @BookingId)
      AND (@BookingNumber IS NULL OR b.BookingNumber = @BookingNumber)
      AND (
            c.LinkedUserId = @UserId
            OR (@CustomerId IS NOT NULL AND b.CustomerId = @CustomerId)
            OR (@GuestId IS NOT NULL AND b.PrimaryGuestId = @GuestId)
            OR (@Email IS NOT NULL AND (c.Email = @Email OR pg.Email = @Email))
            OR (@MobileNumber IS NOT NULL AND (c.MobileNumber = @MobileNumber OR pg.MobileNumber = @MobileNumber OR pg.Phone = @MobileNumber))
          );
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_CustomerApi_BookingRooms_GetOwned
    @UserId UNIQUEIDENTIFIER,
    @BookingId UNIQUEIDENTIFIER,
    @CustomerId UNIQUEIDENTIFIER = NULL,
    @GuestId UNIQUEIDENTIFIER = NULL,
    @Email NVARCHAR(256) = NULL,
    @MobileNumber NVARCHAR(30) = NULL
AS
BEGIN
    SET NOCOUNT ON;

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
    INNER JOIN dbo.Bookings b ON b.BookingId = brl.BookingId
    LEFT JOIN dbo.Customers c ON c.CustomerId = b.CustomerId
    LEFT JOIN dbo.Guests pg ON pg.GuestId = b.PrimaryGuestId
    LEFT JOIN dbo.RoomTypes rt ON rt.RoomTypeId = brl.RoomTypeId
    LEFT JOIN dbo.RatePlans rp ON rp.Id = brl.RatePlanId
    WHERE brl.BookingId = @BookingId
      AND ISNULL(brl.LineStatus, 'Active') <> 'Cancelled'
      AND ISNULL(b.IsDeleted, 0) = 0
      AND (
            c.LinkedUserId = @UserId
            OR (@CustomerId IS NOT NULL AND b.CustomerId = @CustomerId)
            OR (@GuestId IS NOT NULL AND b.PrimaryGuestId = @GuestId)
            OR (@Email IS NOT NULL AND (c.Email = @Email OR pg.Email = @Email))
            OR (@MobileNumber IS NOT NULL AND (c.MobileNumber = @MobileNumber OR pg.MobileNumber = @MobileNumber OR pg.Phone = @MobileNumber))
          )
    ORDER BY brl.LineNumber;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_CustomerApi_BookingPayments_GetOwned
    @UserId UNIQUEIDENTIFIER,
    @BookingId UNIQUEIDENTIFIER = NULL,
    @PaymentId UNIQUEIDENTIFIER = NULL,
    @CustomerId UNIQUEIDENTIFIER = NULL,
    @GuestId UNIQUEIDENTIFIER = NULL,
    @Email NVARCHAR(256) = NULL,
    @MobileNumber NVARCHAR(30) = NULL
AS
BEGIN
    SET NOCOUNT ON;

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
    WHERE (@BookingId IS NULL OR bp.BookingId = @BookingId)
      AND (@PaymentId IS NULL OR COALESCE(bp.Id, bp.BookingPaymentId) = @PaymentId)
      AND ISNULL(b.IsDeleted, 0) = 0
      AND (
            c.LinkedUserId = @UserId
            OR (@CustomerId IS NOT NULL AND b.CustomerId = @CustomerId)
            OR (@GuestId IS NOT NULL AND b.PrimaryGuestId = @GuestId)
            OR (@Email IS NOT NULL AND (c.Email = @Email OR pg.Email = @Email))
            OR (@MobileNumber IS NOT NULL AND (c.MobileNumber = @MobileNumber OR pg.MobileNumber = @MobileNumber OR pg.Phone = @MobileNumber))
          )
    ORDER BY COALESCE(bp.PaidOnUtc, bp.CreatedOnUtc) DESC, bp.CreatedOnUtc DESC;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_CustomerApi_Documents_ListOwned
    @UserId UNIQUEIDENTIFIER,
    @BookingId UNIQUEIDENTIFIER,
    @CustomerId UNIQUEIDENTIFIER = NULL,
    @GuestId UNIQUEIDENTIFIER = NULL,
    @Email NVARCHAR(256) = NULL,
    @MobileNumber NVARCHAR(30) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        gd.Id AS DocumentId,
        b.BookingId,
        COALESCE(dt.DocumentTypeName, CONCAT('Document ', gd.DocumentTypeId)) AS DocumentType,
        CONCAT(COALESCE(dt.DocumentTypeName, 'Document'), ' ending ', RIGHT(gd.DocumentNumber, 4)) AS DisplayName,
        CASE WHEN gd.IsVerified = 1 THEN 'Verified' ELSE 'PendingVerification' END AS Status,
        gd.CreatedOnUtc AS UploadedOnUtc,
        NULL AS DownloadUrl
    FROM dbo.Bookings b
    INNER JOIN dbo.Guests g ON g.GuestId = b.PrimaryGuestId
    INNER JOIN dbo.GuestDocuments gd ON gd.GuestId = g.GuestId
    LEFT JOIN dbo.DocumentTypes dt ON dt.Id = gd.DocumentTypeId
    LEFT JOIN dbo.Customers c ON c.CustomerId = b.CustomerId
    LEFT JOIN dbo.Guests pg ON pg.GuestId = b.PrimaryGuestId
    WHERE b.BookingId = @BookingId
      AND ISNULL(gd.IsDeleted, 0) = 0
      AND ISNULL(gd.Status, 'Active') = 'Active'
      AND ISNULL(b.IsDeleted, 0) = 0
      AND (
            c.LinkedUserId = @UserId
            OR (@CustomerId IS NOT NULL AND b.CustomerId = @CustomerId)
            OR (@GuestId IS NOT NULL AND b.PrimaryGuestId = @GuestId)
            OR (@Email IS NOT NULL AND (c.Email = @Email OR pg.Email = @Email))
            OR (@MobileNumber IS NOT NULL AND (c.MobileNumber = @MobileNumber OR pg.MobileNumber = @MobileNumber OR pg.Phone = @MobileNumber))
          )
    ORDER BY gd.CreatedOnUtc DESC;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_CustomerApi_Invoices_GetOwned
    @UserId UNIQUEIDENTIFIER,
    @BookingId UNIQUEIDENTIFIER = NULL,
    @InvoiceId UNIQUEIDENTIFIER = NULL,
    @LatestOnly BIT = 0,
    @CustomerId UNIQUEIDENTIFIER = NULL,
    @GuestId UNIQUEIDENTIFIER = NULL,
    @Email NVARCHAR(256) = NULL,
    @MobileNumber NVARCHAR(30) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (CASE WHEN @LatestOnly = 1 THEN 1 ELSE 2147483647 END)
        i.InvoiceId,
        i.BookingId,
        i.InvoiceNumber,
        i.InvoiceDateUtc,
        i.CurrencyCode,
        i.GrandTotalAmount,
        i.PaidAmount,
        i.BalanceAmount,
        i.InvoiceStatus
    FROM dbo.Invoices i
    INNER JOIN dbo.Bookings b ON b.BookingId = i.BookingId
    LEFT JOIN dbo.Customers c ON c.CustomerId = b.CustomerId
    LEFT JOIN dbo.Guests pg ON pg.GuestId = b.PrimaryGuestId
    WHERE (@BookingId IS NULL OR i.BookingId = @BookingId)
      AND (@InvoiceId IS NULL OR i.InvoiceId = @InvoiceId)
      AND ISNULL(i.InvoiceStatus, '') NOT IN ('Cancelled', 'Voided')
      AND ISNULL(b.IsDeleted, 0) = 0
      AND (
            c.LinkedUserId = @UserId
            OR (@CustomerId IS NOT NULL AND b.CustomerId = @CustomerId)
            OR (@GuestId IS NOT NULL AND b.PrimaryGuestId = @GuestId)
            OR (@Email IS NOT NULL AND (c.Email = @Email OR pg.Email = @Email))
            OR (@MobileNumber IS NOT NULL AND (c.MobileNumber = @MobileNumber OR pg.MobileNumber = @MobileNumber OR pg.Phone = @MobileNumber))
          )
    ORDER BY i.InvoiceDateUtc DESC, i.InvoiceNumber DESC;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_CustomerApi_Receipts_GetOwned
    @UserId UNIQUEIDENTIFIER,
    @BookingId UNIQUEIDENTIFIER = NULL,
    @PaymentId UNIQUEIDENTIFIER = NULL,
    @CustomerId UNIQUEIDENTIFIER = NULL,
    @GuestId UNIQUEIDENTIFIER = NULL,
    @Email NVARCHAR(256) = NULL,
    @MobileNumber NVARCHAR(30) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        COALESCE(bp.Id, bp.BookingPaymentId) AS PaymentId,
        bp.BookingId,
        ISNULL(b.BookingNumber, '') AS BookingNumber,
        bp.ReceiptNumber,
        COALESCE(bp.PaymentAmount, bp.Amount, 0) AS Amount,
        ISNULL(bp.CurrencyCode, b.CurrencyCode) AS CurrencyCode,
        ISNULL(bp.PaymentStatus, '') AS PaymentStatus,
        bp.PaidOnUtc
    FROM dbo.BookingPayments bp
    INNER JOIN dbo.Bookings b ON b.BookingId = bp.BookingId
    LEFT JOIN dbo.Customers c ON c.CustomerId = b.CustomerId
    LEFT JOIN dbo.Guests pg ON pg.GuestId = b.PrimaryGuestId
    WHERE (@BookingId IS NULL OR bp.BookingId = @BookingId)
      AND (@PaymentId IS NULL OR COALESCE(bp.Id, bp.BookingPaymentId) = @PaymentId)
      AND (@PaymentId IS NOT NULL OR ISNULL(bp.PaymentStatus, '') IN ('Paid', 'Captured', 'Success', 'Succeeded'))
      AND ISNULL(b.IsDeleted, 0) = 0
      AND (
            c.LinkedUserId = @UserId
            OR (@CustomerId IS NOT NULL AND b.CustomerId = @CustomerId)
            OR (@GuestId IS NOT NULL AND b.PrimaryGuestId = @GuestId)
            OR (@Email IS NOT NULL AND (c.Email = @Email OR pg.Email = @Email))
            OR (@MobileNumber IS NOT NULL AND (c.MobileNumber = @MobileNumber OR pg.MobileNumber = @MobileNumber OR pg.Phone = @MobileNumber))
          )
    ORDER BY bp.PaidOnUtc DESC, bp.CreatedOnUtc DESC;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_CustomerApi_Cancellation_StateGetOwned
    @UserId UNIQUEIDENTIFIER,
    @BookingId UNIQUEIDENTIFIER,
    @CustomerId UNIQUEIDENTIFIER = NULL,
    @GuestId UNIQUEIDENTIFIER = NULL,
    @Email NVARCHAR(256) = NULL,
    @MobileNumber NVARCHAR(30) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (1)
        b.BookingId,
        ISNULL(b.BookingNumber, '') AS BookingNumber,
        b.HotelId,
        b.CustomerId,
        b.PrimaryGuestId,
        b.CheckInDate,
        b.CheckoutDate,
        ISNULL(b.BookingStatus, '') AS BookingStatus,
        ISNULL(b.PaymentStatus, 'Unpaid') AS PaymentStatus,
        COALESCE(b.GrandTotalAmount, b.TotalAmount, 0) AS GrandTotalAmount,
        COALESCE(b.PaidAmount, b.AmountPaid, 0) AS PaidAmount,
        ISNULL(b.BalanceAmount, 0) AS BalanceAmount,
        ISNULL(b.RefundDueAmount, 0) AS RefundDueAmount,
        b.CancellationPolicyId,
        rp.CancellationPolicyId AS RatePlanCancellationPolicyId,
        hbs.DefaultCancellationPolicyId,
        b.RowVersion
    FROM dbo.Bookings b WITH (UPDLOCK, HOLDLOCK)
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
    LEFT JOIN dbo.RatePlans rp ON rp.Id = firstLine.RatePlanId
    LEFT JOIN dbo.HotelBookingPolicySettings hbs ON hbs.HotelId = b.HotelId
    WHERE b.BookingId = @BookingId
      AND ISNULL(b.IsDeleted, 0) = 0
      AND (
            c.LinkedUserId = @UserId
            OR (@CustomerId IS NOT NULL AND b.CustomerId = @CustomerId)
            OR (@GuestId IS NOT NULL AND b.PrimaryGuestId = @GuestId)
            OR (@Email IS NOT NULL AND (c.Email = @Email OR pg.Email = @Email))
            OR (@MobileNumber IS NOT NULL AND (c.MobileNumber = @MobileNumber OR pg.MobileNumber = @MobileNumber OR pg.Phone = @MobileNumber))
          );
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_CustomerApi_Cancellation_CancelOwned
    @UserId UNIQUEIDENTIFIER,
    @BookingId UNIQUEIDENTIFIER,
    @ExpectedRowVersion VARBINARY(8),
    @CancellationReason NVARCHAR(500),
    @CancellationRemarks NVARCHAR(1000) = NULL,
    @CancellationPolicyId INT = NULL,
    @CancellationCharge DECIMAL(18, 2) = 0,
    @RefundDueAmount DECIMAL(18, 2) = 0,
    @BalanceToCollect DECIMAL(18, 2) = 0,
    @ActorUserId UNIQUEIDENTIFIER = NULL,
    @CustomerId UNIQUEIDENTIFIER = NULL,
    @GuestId UNIQUEIDENTIFIER = NULL,
    @Email NVARCHAR(256) = NULL,
    @MobileNumber NVARCHAR(30) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Cancelled TABLE
    (
        BookingId UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
        BookingNumber NVARCHAR(50) NULL,
        HotelId UNIQUEIDENTIFIER NOT NULL,
        BookingStatus NVARCHAR(30) NOT NULL,
        PaymentStatus NVARCHAR(30) NULL,
        GrandTotalAmount DECIMAL(18, 2) NOT NULL,
        PaidAmount DECIMAL(18, 2) NOT NULL,
        BalanceToCollect DECIMAL(18, 2) NOT NULL,
        RefundDueAmount DECIMAL(18, 2) NOT NULL
    );

    BEGIN TRANSACTION;

    UPDATE b
    SET BookingStatus = N'Cancelled',
        PaymentStatus = CASE
            WHEN @RefundDueAmount > 0 THEN N'RefundDue'
            WHEN @BalanceToCollect > 0 THEN N'BalanceDue'
            ELSE ISNULL(b.PaymentStatus, N'Unpaid')
        END,
        CancellationReason = @CancellationReason,
        CancellationPolicyId = COALESCE(@CancellationPolicyId, b.CancellationPolicyId),
        RefundDueAmount = @RefundDueAmount,
        BalanceAmount = @BalanceToCollect,
        CancelledOnUtc = SYSUTCDATETIME(),
        ModifiedBy = @ActorUserId,
        ModifiedOnUtc = SYSUTCDATETIME()
    OUTPUT inserted.BookingId,
           inserted.BookingNumber,
           inserted.HotelId,
           inserted.BookingStatus,
           inserted.PaymentStatus,
           COALESCE(inserted.GrandTotalAmount, inserted.TotalAmount, 0),
           COALESCE(inserted.PaidAmount, inserted.AmountPaid, 0),
           @BalanceToCollect,
           @RefundDueAmount
      INTO @Cancelled
    FROM dbo.Bookings b WITH (UPDLOCK, HOLDLOCK)
    LEFT JOIN dbo.Customers c ON c.CustomerId = b.CustomerId
    LEFT JOIN dbo.Guests pg ON pg.GuestId = b.PrimaryGuestId
    WHERE b.BookingId = @BookingId
      AND b.RowVersion = @ExpectedRowVersion
      AND ISNULL(b.BookingStatus, N'') IN (N'Draft', N'Hold', N'PendingPayment', N'Confirmed')
      AND ISNULL(b.IsDeleted, 0) = 0
      AND (
            c.LinkedUserId = @UserId
            OR (@CustomerId IS NOT NULL AND b.CustomerId = @CustomerId)
            OR (@GuestId IS NOT NULL AND b.PrimaryGuestId = @GuestId)
            OR (@Email IS NOT NULL AND (c.Email = @Email OR pg.Email = @Email))
            OR (@MobileNumber IS NOT NULL AND (c.MobileNumber = @MobileNumber OR pg.MobileNumber = @MobileNumber OR pg.Phone = @MobileNumber))
          );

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
        INNER JOIN @Cancelled cb ON cb.BookingId = b.BookingId
        WHERE ISNULL(brl.LineStatus, N'Active') <> N'Cancelled'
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

    UPDATE bh
    SET Status = N'Released',
        ReleasedOnUtc = SYSUTCDATETIME()
    FROM dbo.BookingHolds bh
    INNER JOIN @Cancelled cb ON cb.BookingId = bh.BookingId
    WHERE bh.Status = N'Active';

    COMMIT TRANSACTION;

    SELECT
        cb.BookingId,
        cb.BookingNumber,
        cb.BookingStatus,
        cb.PaymentStatus,
        cb.GrandTotalAmount,
        cb.PaidAmount,
        @CancellationCharge AS CancellationCharge,
        cb.RefundDueAmount,
        cb.BalanceToCollect,
        CAST(CASE WHEN EXISTS (SELECT 1 FROM @Cancelled) THEN 1 ELSE 0 END AS bit) AS InventoryReleased,
        SYSUTCDATETIME() AS CancelledOnUtc
    FROM @Cancelled cb;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_CustomerApi_BookingSource_GetPublic
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (1)
        Id AS BookingSourceId
    FROM dbo.BookingSources
    WHERE ISNULL(IsDeleted, 0) = 0
      AND ISNULL(Status, 'Active') = 'Active'
      AND (
            BookingSourceCode IN (N'WEBSITE', N'ONLINE', N'DIRECT_ONLINE', N'CUSTOMER_WEB')
            OR SourceType IN (N'Online', N'Direct')
          )
    ORDER BY CASE WHEN BookingSourceCode IN (N'WEBSITE', N'CUSTOMER_WEB') THEN 0 ELSE 1 END,
             DisplayOrder,
             Id;
END
GO

IF OBJECT_ID(N'dbo.Customers', N'U') IS NOT NULL
   AND COL_LENGTH(N'dbo.Customers', N'PreferredCurrency') IS NULL
    ALTER TABLE dbo.Customers ADD PreferredCurrency NVARCHAR(3) NULL;
GO

IF OBJECT_ID(N'dbo.Customers', N'U') IS NOT NULL
   AND COL_LENGTH(N'dbo.Customers', N'City') IS NULL
    ALTER TABLE dbo.Customers ADD City NVARCHAR(120) NULL;
GO

IF OBJECT_ID(N'dbo.Customers', N'U') IS NOT NULL
   AND COL_LENGTH(N'dbo.Customers', N'State') IS NULL
    ALTER TABLE dbo.Customers ADD [State] NVARCHAR(120) NULL;
GO

IF OBJECT_ID(N'dbo.Customers', N'U') IS NOT NULL
   AND COL_LENGTH(N'dbo.Customers', N'Country') IS NULL
    ALTER TABLE dbo.Customers ADD Country NVARCHAR(120) NULL;
GO

IF OBJECT_ID(N'dbo.Customers', N'U') IS NOT NULL
   AND COL_LENGTH(N'dbo.Customers', N'PostalCode') IS NULL
    ALTER TABLE dbo.Customers ADD PostalCode NVARCHAR(30) NULL;
GO

IF OBJECT_ID(N'dbo.Customers', N'U') IS NOT NULL
   AND COL_LENGTH(N'dbo.Customers', N'PreferredLanguageCode') IS NULL
    ALTER TABLE dbo.Customers ADD PreferredLanguageCode NVARCHAR(10) NULL;
GO

CREATE OR ALTER PROCEDURE dbo.sp_CustomerApi_Profile_Lookup
    @UserId UNIQUEIDENTIFIER,
    @Email NVARCHAR(256) = NULL,
    @MobileNumber NVARCHAR(30) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (1)
        c.CustomerId,
        c.LinkedUserId AS UserId,
        c.FirstName,
        c.LastName,
        c.Email,
        c.MobileNumber,
        ISNULL(c.PreferredCurrency, N'INR') AS PreferredCurrency,
        c.City,
        c.State,
        c.Country,
        c.PostalCode,
        ISNULL(c.PreferredLanguageCode, N'en-IN') AS PreferredLanguageCode
    FROM dbo.Customers c
    WHERE ISNULL(c.IsDeleted, 0) = 0
      AND ISNULL(c.Status, N'Active') = N'Active'
      AND (
            c.LinkedUserId = @UserId
            OR (@Email IS NOT NULL AND c.Email = @Email)
            OR (@MobileNumber IS NOT NULL AND c.MobileNumber = @MobileNumber)
          )
    ORDER BY CASE WHEN c.LinkedUserId = @UserId THEN 0 ELSE 1 END,
             c.ModifiedOnUtc DESC,
             c.CreatedOnUtc DESC;
END
GO

IF OBJECT_ID(N'dbo.GuestDocuments', N'U') IS NOT NULL
   AND COL_LENGTH('dbo.GuestDocuments', 'ContentType') IS NULL
    ALTER TABLE dbo.GuestDocuments ADD ContentType NVARCHAR(120) NULL;
GO

IF OBJECT_ID(N'dbo.GuestDocuments', N'U') IS NOT NULL
   AND COL_LENGTH('dbo.GuestDocuments', 'FileSizeInBytes') IS NULL
    ALTER TABLE dbo.GuestDocuments ADD FileSizeInBytes BIGINT NULL;
GO

IF OBJECT_ID(N'dbo.GuestDocuments', N'U') IS NOT NULL
   AND COL_LENGTH('dbo.GuestDocuments', 'FileStoragePath') IS NULL
    ALTER TABLE dbo.GuestDocuments ADD FileStoragePath NVARCHAR(1000) NULL;
GO

IF OBJECT_ID(N'dbo.GuestDocuments', N'U') IS NOT NULL
   AND COL_LENGTH('dbo.GuestDocuments', 'FileName') IS NULL
    ALTER TABLE dbo.GuestDocuments ADD FileName NVARCHAR(255) NULL;
GO

IF OBJECT_ID(N'dbo.GuestDocuments', N'U') IS NOT NULL
   AND COL_LENGTH('dbo.GuestDocuments', 'FileUrl') IS NULL
    ALTER TABLE dbo.GuestDocuments ADD FileUrl NVARCHAR(1000) NULL;
GO

IF OBJECT_ID(N'dbo.CustomerReviews', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_CustomerReviews_Status' AND parent_object_id = OBJECT_ID(N'dbo.CustomerReviews'))
    ALTER TABLE dbo.CustomerReviews WITH NOCHECK ADD CONSTRAINT CK_CustomerReviews_Status CHECK (Status IN (N'PendingModeration', N'Approved', N'Rejected', N'Hidden'));
GO

IF OBJECT_ID(N'dbo.GuestDocuments', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_GuestDocuments_CustomerApi_PrivateStorage' AND object_id = OBJECT_ID(N'dbo.GuestDocuments'))
    CREATE INDEX IX_GuestDocuments_CustomerApi_PrivateStorage ON dbo.GuestDocuments (GuestId, Status, IsVerified, CreatedOnUtc DESC) INCLUDE (Id, DocumentTypeId, DocumentNumber, FileName, FileStoragePath, ContentType, FileSizeInBytes);
GO

CREATE OR ALTER PROCEDURE dbo.sp_CustomerApi_Document_BookingStateGetOwned
    @UserId UNIQUEIDENTIFIER,
    @BookingId UNIQUEIDENTIFIER,
    @CustomerId UNIQUEIDENTIFIER = NULL,
    @GuestId UNIQUEIDENTIFIER = NULL,
    @Email NVARCHAR(256) = NULL,
    @MobileNumber NVARCHAR(30) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (1)
        b.BookingId,
        b.HotelId,
        b.CustomerId,
        b.PrimaryGuestId,
        ISNULL(b.BookingStatus, N'') AS BookingStatus,
        b.CheckInDate,
        b.CheckoutDate
    FROM dbo.Bookings b
    LEFT JOIN dbo.Customers c ON c.CustomerId = b.CustomerId
    LEFT JOIN dbo.Guests pg ON pg.GuestId = b.PrimaryGuestId
    WHERE b.BookingId = @BookingId
      AND ISNULL(b.IsDeleted, 0) = 0
      AND (
            c.LinkedUserId = @UserId
            OR (@CustomerId IS NOT NULL AND b.CustomerId = @CustomerId)
            OR (@GuestId IS NOT NULL AND b.PrimaryGuestId = @GuestId)
            OR (@Email IS NOT NULL AND (c.Email = @Email OR pg.Email = @Email))
            OR (@MobileNumber IS NOT NULL AND (c.MobileNumber = @MobileNumber OR pg.MobileNumber = @MobileNumber OR pg.Phone = @MobileNumber))
          );
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_CustomerApi_Document_AddIdProof
    @BookingId UNIQUEIDENTIFIER,
    @DocumentId UNIQUEIDENTIFIER,
    @DocumentTypeId INT,
    @DocumentNumber NVARCHAR(100),
    @IssuingCountry NVARCHAR(80) = NULL,
    @FileName NVARCHAR(255) = NULL,
    @FileStoragePath NVARCHAR(1000) = NULL,
    @ContentType NVARCHAR(120) = NULL,
    @FileSizeInBytes BIGINT = NULL,
    @ActorUserId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @GuestId UNIQUEIDENTIFIER;
    SELECT TOP (1) @GuestId = COALESCE(b.PrimaryGuestId, bg.GuestId)
    FROM dbo.Bookings b
    OUTER APPLY
    (
        SELECT TOP (1) GuestId
        FROM dbo.BookingGuests
        WHERE BookingId = b.BookingId
          AND ISNULL(Status, N'Active') <> N'Cancelled'
        ORDER BY IsPrimaryGuest DESC, IsPrimary DESC, CreatedOnUtc
    ) bg
    WHERE b.BookingId = @BookingId
      AND ISNULL(b.BookingStatus, N'') IN (N'Draft', N'Hold', N'PendingPayment', N'Confirmed');

    IF @GuestId IS NULL
    BEGIN
        RAISERROR('Owned booking or primary guest was not found.', 16, 1);
        RETURN;
    END

    INSERT INTO dbo.GuestDocuments
        (Id, GuestId, DocumentTypeId, DocumentNumber, IssuingCountry, FileName, FileUrl, FileStoragePath, ContentType, FileSizeInBytes, IsVerified, Status, CreatedBy, CreatedOnUtc)
    VALUES
        (@DocumentId, @GuestId, @DocumentTypeId, @DocumentNumber, @IssuingCountry, @FileName, NULL, @FileStoragePath, @ContentType, @FileSizeInBytes, 0, N'Active', @ActorUserId, SYSUTCDATETIME());
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_CustomerApi_Document_DeleteOwned
    @UserId UNIQUEIDENTIFIER,
    @BookingId UNIQUEIDENTIFIER,
    @DocumentId UNIQUEIDENTIFIER,
    @ActorUserId UNIQUEIDENTIFIER = NULL,
    @CustomerId UNIQUEIDENTIFIER = NULL,
    @GuestId UNIQUEIDENTIFIER = NULL,
    @Email NVARCHAR(256) = NULL,
    @MobileNumber NVARCHAR(30) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE gd
    SET IsDeleted = 1,
        Status = N'Inactive',
        ModifiedBy = @ActorUserId,
        ModifiedOnUtc = SYSUTCDATETIME()
    FROM dbo.GuestDocuments gd
    INNER JOIN dbo.Guests g ON g.GuestId = gd.GuestId
    INNER JOIN dbo.Bookings b ON b.PrimaryGuestId = g.GuestId
    LEFT JOIN dbo.Customers c ON c.CustomerId = b.CustomerId
    LEFT JOIN dbo.Guests pg ON pg.GuestId = b.PrimaryGuestId
    WHERE b.BookingId = @BookingId
      AND gd.Id = @DocumentId
      AND ISNULL(gd.IsDeleted, 0) = 0
      AND ISNULL(gd.IsVerified, 0) = 0
      AND (
            c.LinkedUserId = @UserId
            OR (@CustomerId IS NOT NULL AND b.CustomerId = @CustomerId)
            OR (@GuestId IS NOT NULL AND b.PrimaryGuestId = @GuestId)
            OR (@Email IS NOT NULL AND (c.Email = @Email OR pg.Email = @Email))
            OR (@MobileNumber IS NOT NULL AND (c.MobileNumber = @MobileNumber OR pg.MobileNumber = @MobileNumber OR pg.Phone = @MobileNumber))
          );
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_CustomerApi_Review_SubmitOwned
    @ReviewId UNIQUEIDENTIFIER,
    @BookingId UNIQUEIDENTIFIER,
    @CustomerAccountId UNIQUEIDENTIFIER,
    @HotelId UNIQUEIDENTIFIER,
    @Rating INT,
    @Title NVARCHAR(160) = NULL,
    @Comment NVARCHAR(2000) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO dbo.CustomerReviews
        (ReviewId, BookingId, CustomerAccountId, HotelId, Rating, Title, Comment, Status, SubmittedOnUtc)
    VALUES
        (@ReviewId, @BookingId, @CustomerAccountId, @HotelId, @Rating, @Title, @Comment, N'PendingModeration', SYSUTCDATETIME());
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_CustomerApi_Review_GetOwned
    @BookingId UNIQUEIDENTIFIER,
    @CustomerAccountId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (1)
        ReviewId,
        BookingId,
        HotelId,
        Rating,
        Title,
        Comment,
        Status,
        SubmittedOnUtc
    FROM dbo.CustomerReviews
    WHERE BookingId = @BookingId
      AND CustomerAccountId = @CustomerAccountId;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_CustomerApi_Reviews_PublicApproved
    @HotelId UNIQUEIDENTIFIER,
    @PageSize INT = 10
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (CASE WHEN @PageSize < 1 THEN 10 WHEN @PageSize > 50 THEN 50 ELSE @PageSize END)
        cr.ReviewId,
        cr.HotelId,
        COALESCE(NULLIF(LTRIM(RTRIM(CONCAT(c.FirstName, N' ', c.LastName))), N''), N'Guest') AS ReviewerName,
        cr.Rating,
        cr.Title,
        cr.Comment,
        cr.SubmittedOnUtc
    FROM dbo.CustomerReviews cr
    LEFT JOIN dbo.CustomerAccounts ca ON ca.CustomerAccountId = cr.CustomerAccountId
    LEFT JOIN dbo.Customers c ON c.CustomerId = ca.CustomerId
    WHERE cr.HotelId = @HotelId
      AND cr.Status = N'Approved'
    ORDER BY cr.SubmittedOnUtc DESC;
END
GO

IF OBJECT_ID(N'dbo.UserNotificationDevices', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_UserNotificationDevices_DeviceId' AND object_id = OBJECT_ID(N'dbo.UserNotificationDevices'))
    CREATE INDEX IX_UserNotificationDevices_DeviceId ON dbo.UserNotificationDevices (CustomerAccountId, DeviceId, IsActive) INCLUDE (DeviceToken, Platform, LastSeenOnUtc);
GO

IF OBJECT_ID(N'dbo.InAppNotifications', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_InAppNotifications_CustomerApi_UserCreated' AND object_id = OBJECT_ID(N'dbo.InAppNotifications'))
    CREATE INDEX IX_InAppNotifications_CustomerApi_UserCreated ON dbo.InAppNotifications (UserId, CreatedOnUtc DESC) INCLUDE (Id, EventCode, Title, Message, IsRead, RelatedEntityType, RelatedEntityId);
GO

CREATE OR ALTER PROCEDURE dbo.sp_CustomerApi_MobileDevice_Upsert
    @CustomerAccountId UNIQUEIDENTIFIER,
    @DeviceId NVARCHAR(120) = NULL,
    @DeviceToken NVARCHAR(1000),
    @Platform NVARCHAR(30),
    @PushProvider NVARCHAR(30) = NULL,
    @DeviceName NVARCHAR(150) = NULL,
    @AppVersion NVARCHAR(40) = NULL,
    @OsVersion NVARCHAR(80) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Id UNIQUEIDENTIFIER;

    SELECT TOP (1) @Id = Id
    FROM dbo.UserNotificationDevices WITH (UPDLOCK, HOLDLOCK)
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

    SELECT
        @Id AS DeviceRegistrationId,
        @DeviceToken AS DeviceToken,
        @Platform AS Platform,
        CAST(1 AS bit) AS IsActive,
        SYSUTCDATETIME() AS LastSeenOnUtc;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_CustomerApi_MobileDevice_Unregister
    @CustomerAccountId UNIQUEIDENTIFIER,
    @DeviceId NVARCHAR(120) = NULL,
    @DeviceToken NVARCHAR(1000) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.UserNotificationDevices
    SET IsActive = 0,
        ModifiedOnUtc = SYSUTCDATETIME()
    WHERE CustomerAccountId = @CustomerAccountId
      AND (
            (@DeviceToken IS NOT NULL AND DeviceToken = @DeviceToken)
            OR (@DeviceId IS NOT NULL AND DeviceId = @DeviceId)
          );
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_CustomerApi_Notifications_List
    @UserId UNIQUEIDENTIFIER,
    @UnreadOnly BIT = 0,
    @Page INT = 1,
    @PageSize INT = 20
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @SafePage INT = CASE WHEN @Page < 1 THEN 1 ELSE @Page END;
    DECLARE @SafePageSize INT = CASE WHEN @PageSize < 1 THEN 20 WHEN @PageSize > 100 THEN 100 ELSE @PageSize END;

    SELECT
        Id AS NotificationId,
        EventCode,
        Title,
        Message AS Body,
        N'InApp' AS Channel,
        IsRead,
        CreatedOnUtc,
        ReadOnUtc,
        RelatedEntityType,
        RelatedEntityId,
        COUNT(1) OVER() AS TotalCount
    FROM dbo.InAppNotifications
    WHERE UserId = @UserId
      AND (@UnreadOnly = 0 OR IsRead = 0)
    ORDER BY CreatedOnUtc DESC
    OFFSET (@SafePage - 1) * @SafePageSize ROWS FETCH NEXT @SafePageSize ROWS ONLY;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_CustomerApi_Notifications_MarkReadOwned
    @UserId UNIQUEIDENTIFIER,
    @NotificationId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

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
        N'InApp' AS Channel,
        IsRead,
        CreatedOnUtc,
        ReadOnUtc,
        RelatedEntityType,
        RelatedEntityId
    FROM dbo.InAppNotifications
    WHERE Id = @NotificationId
      AND UserId = @UserId;
END
GO
