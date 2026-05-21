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
