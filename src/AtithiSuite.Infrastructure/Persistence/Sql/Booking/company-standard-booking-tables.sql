SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
SET ANSI_PADDING ON
GO
SET ANSI_WARNINGS ON
GO
SET ARITHABORT ON
GO
SET CONCAT_NULL_YIELDS_NULL ON
GO
SET NUMERIC_ROUNDABORT OFF
GO

/*
    Company-standard booking schema migration.

    This script is intentionally additive for existing AtithiSuite_V1 databases:
    - If a booking table does not exist, it creates the company-standard shape.
    - If a legacy table exists, it adds missing company-standard columns and indexes.
    - Legacy primary key names such as BookingRoomLineId are preserved for compatibility;
      new code should use the company-standard columns where present.
*/

IF OBJECT_ID(N'dbo.Customers', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Customers
    (
        CustomerId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_Customers_CustomerId DEFAULT NEWSEQUENTIALID(),
        OwnerId UNIQUEIDENTIFIER NOT NULL,
        CustomerTypeId INT NOT NULL,
        LinkedUserId UNIQUEIDENTIFIER NULL,
        CustomerCode NVARCHAR(30) NULL,
        FirstName NVARCHAR(100) NULL,
        LastName NVARCHAR(100) NULL,
        CompanyName NVARCHAR(200) NULL,
        MobileNumber NVARCHAR(30) NOT NULL,
        Email NVARCHAR(254) NULL,
        TaxRegistrationNumber NVARCHAR(80) NULL,
        BillingName NVARCHAR(250) NULL,
        BillingAddress NVARCHAR(1000) NULL,
        IsVip BIT NOT NULL CONSTRAINT DF_Customers_IsVip DEFAULT 0,
        IsBlacklisted BIT NOT NULL CONSTRAINT DF_Customers_IsBlacklisted DEFAULT 0,
        BlacklistReason NVARCHAR(500) NULL,
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_Customers_Status DEFAULT 'Active',
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_Customers_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        IsDeleted BIT NOT NULL CONSTRAINT DF_Customers_IsDeleted DEFAULT 0,
        DeletedBy UNIQUEIDENTIFIER NULL,
        DeletedOnUtc DATETIME2(7) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_Customers PRIMARY KEY CLUSTERED (CustomerId),
        CONSTRAINT FK_Customers_Owner FOREIGN KEY (OwnerId) REFERENCES dbo.Users (UserId),
        CONSTRAINT FK_Customers_CustomerTypes FOREIGN KEY (CustomerTypeId) REFERENCES dbo.CustomerTypes (Id),
        CONSTRAINT FK_Customers_LinkedUser FOREIGN KEY (LinkedUserId) REFERENCES dbo.Users (UserId),
        CONSTRAINT CK_Customers_Status CHECK (Status IN ('Active', 'Inactive', 'Blocked'))
    );
END
ELSE
BEGIN
    IF COL_LENGTH('dbo.Customers', 'OwnerId') IS NULL ALTER TABLE dbo.Customers ADD OwnerId UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.Customers', 'CustomerTypeId') IS NULL ALTER TABLE dbo.Customers ADD CustomerTypeId INT NULL;
    IF COL_LENGTH('dbo.Customers', 'LinkedUserId') IS NULL ALTER TABLE dbo.Customers ADD LinkedUserId UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.Customers', 'CustomerCode') IS NULL ALTER TABLE dbo.Customers ADD CustomerCode NVARCHAR(30) NULL;
    IF COL_LENGTH('dbo.Customers', 'CompanyName') IS NULL ALTER TABLE dbo.Customers ADD CompanyName NVARCHAR(200) NULL;
    IF COL_LENGTH('dbo.Customers', 'MobileNumber') IS NULL ALTER TABLE dbo.Customers ADD MobileNumber NVARCHAR(30) NULL;
    IF COL_LENGTH('dbo.Customers', 'Phone') IS NOT NULL AND COL_LENGTH('dbo.Customers', 'MobileNumber') IS NOT NULL
        EXEC(N'UPDATE dbo.Customers SET MobileNumber = COALESCE(MobileNumber, Phone) WHERE MobileNumber IS NULL;');
    IF COL_LENGTH('dbo.Customers', 'TaxRegistrationNumber') IS NULL ALTER TABLE dbo.Customers ADD TaxRegistrationNumber NVARCHAR(80) NULL;
    IF COL_LENGTH('dbo.Customers', 'BillingName') IS NULL ALTER TABLE dbo.Customers ADD BillingName NVARCHAR(250) NULL;
    IF COL_LENGTH('dbo.Customers', 'BillingAddress') IS NULL ALTER TABLE dbo.Customers ADD BillingAddress NVARCHAR(1000) NULL;
    IF COL_LENGTH('dbo.Customers', 'IsVip') IS NULL ALTER TABLE dbo.Customers ADD IsVip BIT NOT NULL CONSTRAINT DF_Customers_IsVip DEFAULT 0;
    IF COL_LENGTH('dbo.Customers', 'IsBlacklisted') IS NULL ALTER TABLE dbo.Customers ADD IsBlacklisted BIT NOT NULL CONSTRAINT DF_Customers_IsBlacklisted DEFAULT 0;
    IF COL_LENGTH('dbo.Customers', 'BlacklistReason') IS NULL ALTER TABLE dbo.Customers ADD BlacklistReason NVARCHAR(500) NULL;
    IF COL_LENGTH('dbo.Customers', 'CreatedBy') IS NULL ALTER TABLE dbo.Customers ADD CreatedBy UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.Customers', 'ModifiedBy') IS NULL ALTER TABLE dbo.Customers ADD ModifiedBy UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.Customers', 'ModifiedOnUtc') IS NULL ALTER TABLE dbo.Customers ADD ModifiedOnUtc DATETIME2(7) NULL;
    IF COL_LENGTH('dbo.Customers', 'IsDeleted') IS NULL ALTER TABLE dbo.Customers ADD IsDeleted BIT NOT NULL CONSTRAINT DF_Customers_IsDeleted DEFAULT 0;
    IF COL_LENGTH('dbo.Customers', 'DeletedBy') IS NULL ALTER TABLE dbo.Customers ADD DeletedBy UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.Customers', 'DeletedOnUtc') IS NULL ALTER TABLE dbo.Customers ADD DeletedOnUtc DATETIME2(7) NULL;
    IF COL_LENGTH('dbo.Customers', 'RowVersion') IS NULL ALTER TABLE dbo.Customers ADD RowVersion ROWVERSION NOT NULL;
END
GO

IF OBJECT_ID(N'dbo.UX_Customers_Owner_CustomerCode_NotDeleted', N'UQ') IS NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Customers_Owner_CustomerCode_NotDeleted' AND object_id = OBJECT_ID(N'dbo.Customers'))
   AND COL_LENGTH('dbo.Customers', 'OwnerId') IS NOT NULL
   AND COL_LENGTH('dbo.Customers', 'CustomerCode') IS NOT NULL
   AND COL_LENGTH('dbo.Customers', 'IsDeleted') IS NOT NULL
    CREATE UNIQUE INDEX UX_Customers_Owner_CustomerCode_NotDeleted ON dbo.Customers (OwnerId, CustomerCode) WHERE CustomerCode IS NOT NULL AND IsDeleted = 0;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Customers_Owner_Mobile' AND object_id = OBJECT_ID(N'dbo.Customers'))
   AND COL_LENGTH('dbo.Customers', 'OwnerId') IS NOT NULL
   AND COL_LENGTH('dbo.Customers', 'MobileNumber') IS NOT NULL
    CREATE INDEX IX_Customers_Owner_Mobile ON dbo.Customers (OwnerId, MobileNumber, IsDeleted);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Customers_Owner_Email' AND object_id = OBJECT_ID(N'dbo.Customers'))
   AND COL_LENGTH('dbo.Customers', 'OwnerId') IS NOT NULL
    CREATE INDEX IX_Customers_Owner_Email ON dbo.Customers (OwnerId, Email, IsDeleted);
GO

IF OBJECT_ID(N'dbo.Guests', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Guests
    (
        GuestId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_Guests_GuestId DEFAULT NEWSEQUENTIALID(),
        OwnerId UNIQUEIDENTIFIER NOT NULL,
        GuestCode NVARCHAR(30) NULL,
        GuestCategoryId INT NULL,
        FirstName NVARCHAR(100) NOT NULL,
        LastName NVARCHAR(100) NULL,
        Gender NVARCHAR(20) NULL,
        DateOfBirth DATE NULL,
        MobileNumber NVARCHAR(30) NULL,
        Email NVARCHAR(254) NULL,
        Nationality NVARCHAR(100) NULL,
        AddressLine NVARCHAR(1000) NULL,
        City NVARCHAR(100) NULL,
        State NVARCHAR(100) NULL,
        Country NVARCHAR(100) NULL,
        PostalCode NVARCHAR(20) NULL,
        IsVip BIT NOT NULL CONSTRAINT DF_Guests_IsVip DEFAULT 0,
        IsBlacklisted BIT NOT NULL CONSTRAINT DF_Guests_IsBlacklisted DEFAULT 0,
        BlacklistReason NVARCHAR(500) NULL,
        Preferences NVARCHAR(1000) NULL,
        Remarks NVARCHAR(1000) NULL,
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_Guests_Status DEFAULT 'Active',
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_Guests_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        IsDeleted BIT NOT NULL CONSTRAINT DF_Guests_IsDeleted DEFAULT 0,
        DeletedBy UNIQUEIDENTIFIER NULL,
        DeletedOnUtc DATETIME2(7) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_Guests PRIMARY KEY CLUSTERED (GuestId),
        CONSTRAINT FK_Guests_Owner FOREIGN KEY (OwnerId) REFERENCES dbo.Users (UserId),
        CONSTRAINT FK_Guests_GuestCategories FOREIGN KEY (GuestCategoryId) REFERENCES dbo.GuestCategories (Id),
        CONSTRAINT CK_Guests_Gender CHECK (Gender IS NULL OR Gender IN ('Male', 'Female', 'Other', 'PreferNotToSay')),
        CONSTRAINT CK_Guests_Status CHECK (Status IN ('Active', 'Inactive', 'Blocked'))
    );
END
ELSE
BEGIN
    IF COL_LENGTH('dbo.Guests', 'OwnerId') IS NULL ALTER TABLE dbo.Guests ADD OwnerId UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.Guests', 'GuestCode') IS NULL ALTER TABLE dbo.Guests ADD GuestCode NVARCHAR(30) NULL;
    IF COL_LENGTH('dbo.Guests', 'GuestCategoryId') IS NULL ALTER TABLE dbo.Guests ADD GuestCategoryId INT NULL;
    IF COL_LENGTH('dbo.Guests', 'DateOfBirth') IS NULL ALTER TABLE dbo.Guests ADD DateOfBirth DATE NULL;
    IF COL_LENGTH('dbo.Guests', 'MobileNumber') IS NULL ALTER TABLE dbo.Guests ADD MobileNumber NVARCHAR(30) NULL;
    IF COL_LENGTH('dbo.Guests', 'Phone') IS NOT NULL AND COL_LENGTH('dbo.Guests', 'MobileNumber') IS NOT NULL
        EXEC(N'UPDATE dbo.Guests SET MobileNumber = COALESCE(MobileNumber, Phone) WHERE MobileNumber IS NULL;');
    IF COL_LENGTH('dbo.Guests', 'Nationality') IS NULL ALTER TABLE dbo.Guests ADD Nationality NVARCHAR(100) NULL;
    IF COL_LENGTH('dbo.Guests', 'AddressLine') IS NULL ALTER TABLE dbo.Guests ADD AddressLine NVARCHAR(1000) NULL;
    IF COL_LENGTH('dbo.Guests', 'City') IS NULL ALTER TABLE dbo.Guests ADD City NVARCHAR(100) NULL;
    IF COL_LENGTH('dbo.Guests', 'State') IS NULL ALTER TABLE dbo.Guests ADD State NVARCHAR(100) NULL;
    IF COL_LENGTH('dbo.Guests', 'Country') IS NULL ALTER TABLE dbo.Guests ADD Country NVARCHAR(100) NULL;
    IF COL_LENGTH('dbo.Guests', 'PostalCode') IS NULL ALTER TABLE dbo.Guests ADD PostalCode NVARCHAR(20) NULL;
    IF COL_LENGTH('dbo.Guests', 'IsVip') IS NULL ALTER TABLE dbo.Guests ADD IsVip BIT NOT NULL CONSTRAINT DF_Guests_IsVip DEFAULT 0;
    IF COL_LENGTH('dbo.Guests', 'IsBlacklisted') IS NULL ALTER TABLE dbo.Guests ADD IsBlacklisted BIT NOT NULL CONSTRAINT DF_Guests_IsBlacklisted DEFAULT 0;
    IF COL_LENGTH('dbo.Guests', 'BlacklistReason') IS NULL ALTER TABLE dbo.Guests ADD BlacklistReason NVARCHAR(500) NULL;
    IF COL_LENGTH('dbo.Guests', 'Preferences') IS NULL ALTER TABLE dbo.Guests ADD Preferences NVARCHAR(1000) NULL;
    IF COL_LENGTH('dbo.Guests', 'Remarks') IS NULL ALTER TABLE dbo.Guests ADD Remarks NVARCHAR(1000) NULL;
    IF COL_LENGTH('dbo.Guests', 'CreatedBy') IS NULL ALTER TABLE dbo.Guests ADD CreatedBy UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.Guests', 'ModifiedBy') IS NULL ALTER TABLE dbo.Guests ADD ModifiedBy UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.Guests', 'ModifiedOnUtc') IS NULL ALTER TABLE dbo.Guests ADD ModifiedOnUtc DATETIME2(7) NULL;
    IF COL_LENGTH('dbo.Guests', 'IsDeleted') IS NULL ALTER TABLE dbo.Guests ADD IsDeleted BIT NOT NULL CONSTRAINT DF_Guests_IsDeleted DEFAULT 0;
    IF COL_LENGTH('dbo.Guests', 'DeletedBy') IS NULL ALTER TABLE dbo.Guests ADD DeletedBy UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.Guests', 'DeletedOnUtc') IS NULL ALTER TABLE dbo.Guests ADD DeletedOnUtc DATETIME2(7) NULL;
    IF COL_LENGTH('dbo.Guests', 'RowVersion') IS NULL ALTER TABLE dbo.Guests ADD RowVersion ROWVERSION NOT NULL;
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Guests_Owner_Mobile' AND object_id = OBJECT_ID(N'dbo.Guests'))
   AND COL_LENGTH('dbo.Guests', 'OwnerId') IS NOT NULL
   AND COL_LENGTH('dbo.Guests', 'MobileNumber') IS NOT NULL
    CREATE INDEX IX_Guests_Owner_Mobile ON dbo.Guests (OwnerId, MobileNumber, IsDeleted);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Guests_Owner_Email' AND object_id = OBJECT_ID(N'dbo.Guests'))
   AND COL_LENGTH('dbo.Guests', 'OwnerId') IS NOT NULL
    CREATE INDEX IX_Guests_Owner_Email ON dbo.Guests (OwnerId, Email, IsDeleted);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Guests_Name' AND object_id = OBJECT_ID(N'dbo.Guests'))
    CREATE INDEX IX_Guests_Name ON dbo.Guests (FirstName, LastName);
GO

IF OBJECT_ID(N'dbo.GuestDocuments', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.GuestDocuments
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_GuestDocuments_Id DEFAULT NEWSEQUENTIALID(),
        GuestId UNIQUEIDENTIFIER NOT NULL,
        DocumentTypeId INT NOT NULL,
        DocumentNumber NVARCHAR(100) NOT NULL,
        IssuingCountry NVARCHAR(100) NULL,
        IssueDate DATE NULL,
        ExpiryDate DATE NULL,
        FileName NVARCHAR(255) NULL,
        FileUrl NVARCHAR(1000) NULL,
        FileStoragePath NVARCHAR(1000) NULL,
        IsVerified BIT NOT NULL CONSTRAINT DF_GuestDocuments_IsVerified DEFAULT 0,
        VerifiedBy UNIQUEIDENTIFIER NULL,
        VerifiedOnUtc DATETIME2(7) NULL,
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_GuestDocuments_Status DEFAULT 'Active',
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_GuestDocuments_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        IsDeleted BIT NOT NULL CONSTRAINT DF_GuestDocuments_IsDeleted DEFAULT 0,
        CONSTRAINT PK_GuestDocuments PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_GuestDocuments_Guests FOREIGN KEY (GuestId) REFERENCES dbo.Guests (GuestId),
        CONSTRAINT FK_GuestDocuments_DocumentTypes FOREIGN KEY (DocumentTypeId) REFERENCES dbo.DocumentTypes (Id),
        CONSTRAINT FK_GuestDocuments_VerifiedBy FOREIGN KEY (VerifiedBy) REFERENCES dbo.Users (UserId),
        CONSTRAINT CK_GuestDocuments_Status CHECK (Status IN ('Active', 'Inactive', 'Expired'))
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_GuestDocuments_GuestId' AND object_id = OBJECT_ID(N'dbo.GuestDocuments'))
    CREATE INDEX IX_GuestDocuments_GuestId ON dbo.GuestDocuments (GuestId, IsDeleted);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_GuestDocuments_DocumentNumber' AND object_id = OBJECT_ID(N'dbo.GuestDocuments'))
    CREATE INDEX IX_GuestDocuments_DocumentNumber ON dbo.GuestDocuments (DocumentNumber);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_GuestDocuments_DocumentType' AND object_id = OBJECT_ID(N'dbo.GuestDocuments'))
    CREATE INDEX IX_GuestDocuments_DocumentType ON dbo.GuestDocuments (DocumentTypeId, Status);
GO

IF OBJECT_ID(N'dbo.Bookings', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Bookings
    (
        BookingId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_Bookings_BookingId DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NOT NULL,
        CustomerId UNIQUEIDENTIFIER NULL,
        PrimaryGuestId UNIQUEIDENTIFIER NULL,
        BookingNumber NVARCHAR(50) NOT NULL,
        BookingType NVARCHAR(30) NOT NULL,
        BookingSourceId INT NOT NULL,
        CorporateCustomerId UNIQUEIDENTIFIER NULL,
        TravelAgentId UNIQUEIDENTIFIER NULL,
        SourceReferenceNumber NVARCHAR(100) NULL,
        CheckInDate DATE NOT NULL,
        CheckoutDate DATE NOT NULL,
        TotalNights AS DATEDIFF(DAY, CheckInDate, CheckoutDate) PERSISTED,
        Adults INT NOT NULL,
        Children INT NOT NULL CONSTRAINT DF_Bookings_Children DEFAULT 0,
        Infants INT NOT NULL CONSTRAINT DF_Bookings_Infants DEFAULT 0,
        TotalGuests AS (Adults + Children + Infants) PERSISTED,
        TotalRooms INT NOT NULL,
        CurrencyCode NVARCHAR(10) NOT NULL,
        SubTotalAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_Bookings_SubTotalAmount DEFAULT 0,
        DiscountAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_Bookings_DiscountAmount DEFAULT 0,
        TaxAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_Bookings_TaxAmount DEFAULT 0,
        GrandTotalAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_Bookings_GrandTotalAmount DEFAULT 0,
        PaidAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_Bookings_PaidAmount DEFAULT 0,
        BalanceAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_Bookings_BalanceAmount DEFAULT 0,
        RefundDueAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_Bookings_RefundDueAmount DEFAULT 0,
        PromoCodeId UNIQUEIDENTIFIER NULL,
        PromoCode NVARCHAR(50) NULL,
        CancellationPolicyId INT NULL,
        NoShowPolicyId INT NULL,
        ExpectedArrivalTime TIME(7) NULL,
        SpecialRequest NVARCHAR(1000) NULL,
        PaymentOption NVARCHAR(30) NOT NULL CONSTRAINT DF_Bookings_PaymentOption DEFAULT 'PayAtHotel',
        BookingStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_Bookings_BookingStatus DEFAULT 'Draft',
        PaymentStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_Bookings_PaymentStatus DEFAULT 'Unpaid',
        HoldExpiresOnUtc DATETIME2(7) NULL,
        ConfirmedOnUtc DATETIME2(7) NULL,
        CancelledOnUtc DATETIME2(7) NULL,
        NoShowOnUtc DATETIME2(7) NULL,
        CheckedInOnUtc DATETIME2(7) NULL,
        CheckedOutOnUtc DATETIME2(7) NULL,
        CancellationReason NVARCHAR(500) NULL,
        NoShowReason NVARCHAR(500) NULL,
        Remarks NVARCHAR(1000) NULL,
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_Bookings_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        IsDeleted BIT NOT NULL CONSTRAINT DF_Bookings_IsDeleted DEFAULT 0,
        DeletedBy UNIQUEIDENTIFIER NULL,
        DeletedOnUtc DATETIME2(7) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_Bookings PRIMARY KEY CLUSTERED (BookingId),
        CONSTRAINT CK_Bookings_Dates CHECK (CheckoutDate > CheckInDate),
        CONSTRAINT CK_Bookings_Party CHECK (Adults >= 1 AND Children >= 0 AND Infants >= 0 AND TotalRooms >= 1),
        CONSTRAINT CK_Bookings_Amounts CHECK (SubTotalAmount >= 0 AND DiscountAmount >= 0 AND TaxAmount >= 0 AND GrandTotalAmount >= 0 AND PaidAmount >= 0 AND BalanceAmount >= 0 AND RefundDueAmount >= 0),
        CONSTRAINT CK_Bookings_BookingType CHECK (BookingType IN ('Online','WalkIn','Phone','Corporate','TravelAgent','OTA','StaffBooking')),
        CONSTRAINT CK_Bookings_PaymentOption CHECK (PaymentOption IN ('PayNow','PayAtHotel','Hold','CorporateCredit','TravelAgentCredit','NoPayment')),
        CONSTRAINT CK_Bookings_BookingStatus CHECK (BookingStatus IN ('Draft','PendingPayment','Hold','Confirmed','Cancelled','CheckedIn','CheckedOut','NoShow','Failed','Expired')),
        CONSTRAINT CK_Bookings_PaymentStatus CHECK (PaymentStatus IN ('Unpaid','PartiallyPaid','Paid','RefundDue','Refunded','Failed'))
    );
END
ELSE
BEGIN
    IF COL_LENGTH('dbo.Bookings', 'PrimaryGuestId') IS NULL ALTER TABLE dbo.Bookings ADD PrimaryGuestId UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.Bookings', 'BookingType') IS NULL ALTER TABLE dbo.Bookings ADD BookingType NVARCHAR(30) NULL;
    IF COL_LENGTH('dbo.Bookings', 'BookingSourceId') IS NULL ALTER TABLE dbo.Bookings ADD BookingSourceId INT NULL;
    IF COL_LENGTH('dbo.Bookings', 'CorporateCustomerId') IS NULL ALTER TABLE dbo.Bookings ADD CorporateCustomerId UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.Bookings', 'TravelAgentId') IS NULL ALTER TABLE dbo.Bookings ADD TravelAgentId UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.Bookings', 'SourceReferenceNumber') IS NULL ALTER TABLE dbo.Bookings ADD SourceReferenceNumber NVARCHAR(100) NULL;
    IF COL_LENGTH('dbo.Bookings', 'Adults') IS NULL ALTER TABLE dbo.Bookings ADD Adults INT NOT NULL CONSTRAINT DF_Bookings_Adults DEFAULT 1;
    IF COL_LENGTH('dbo.Bookings', 'Children') IS NULL ALTER TABLE dbo.Bookings ADD Children INT NOT NULL CONSTRAINT DF_Bookings_Children DEFAULT 0;
    IF COL_LENGTH('dbo.Bookings', 'Infants') IS NULL ALTER TABLE dbo.Bookings ADD Infants INT NOT NULL CONSTRAINT DF_Bookings_Infants DEFAULT 0;
    IF COL_LENGTH('dbo.Bookings', 'TotalRooms') IS NULL ALTER TABLE dbo.Bookings ADD TotalRooms INT NOT NULL CONSTRAINT DF_Bookings_TotalRooms DEFAULT 1;
    IF COL_LENGTH('dbo.Bookings', 'SubTotalAmount') IS NULL ALTER TABLE dbo.Bookings ADD SubTotalAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_Bookings_SubTotalAmount DEFAULT 0;
    IF COL_LENGTH('dbo.Bookings', 'PaidAmount') IS NULL ALTER TABLE dbo.Bookings ADD PaidAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_Bookings_PaidAmount DEFAULT 0;
    IF COL_LENGTH('dbo.Bookings', 'AmountPaid') IS NOT NULL AND COL_LENGTH('dbo.Bookings', 'PaidAmount') IS NOT NULL
        EXEC(N'UPDATE dbo.Bookings SET PaidAmount = COALESCE(NULLIF(PaidAmount, 0), AmountPaid) WHERE AmountPaid IS NOT NULL;');
    IF COL_LENGTH('dbo.Bookings', 'RefundDueAmount') IS NULL ALTER TABLE dbo.Bookings ADD RefundDueAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_Bookings_RefundDueAmount DEFAULT 0;
    IF COL_LENGTH('dbo.Bookings', 'PromoCodeId') IS NULL ALTER TABLE dbo.Bookings ADD PromoCodeId UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.Bookings', 'PromoCode') IS NULL ALTER TABLE dbo.Bookings ADD PromoCode NVARCHAR(50) NULL;
    IF COL_LENGTH('dbo.Bookings', 'CancellationPolicyId') IS NULL ALTER TABLE dbo.Bookings ADD CancellationPolicyId INT NULL;
    IF COL_LENGTH('dbo.Bookings', 'NoShowPolicyId') IS NULL ALTER TABLE dbo.Bookings ADD NoShowPolicyId INT NULL;
    IF COL_LENGTH('dbo.Bookings', 'ExpectedArrivalTime') IS NULL ALTER TABLE dbo.Bookings ADD ExpectedArrivalTime TIME(7) NULL;
    IF COL_LENGTH('dbo.Bookings', 'SpecialRequest') IS NULL ALTER TABLE dbo.Bookings ADD SpecialRequest NVARCHAR(1000) NULL;
    IF COL_LENGTH('dbo.Bookings', 'PaymentOption') IS NULL ALTER TABLE dbo.Bookings ADD PaymentOption NVARCHAR(30) NOT NULL CONSTRAINT DF_Bookings_PaymentOption DEFAULT 'PayAtHotel';
    IF COL_LENGTH('dbo.Bookings', 'BookingStatus') IS NULL ALTER TABLE dbo.Bookings ADD BookingStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_Bookings_BookingStatus DEFAULT 'Draft';
    IF COL_LENGTH('dbo.Bookings', 'Status') IS NOT NULL AND COL_LENGTH('dbo.Bookings', 'BookingStatus') IS NOT NULL
        EXEC(N'UPDATE dbo.Bookings SET BookingStatus = CASE WHEN Status = ''Pending'' THEN ''PendingPayment'' WHEN Status = ''Reserved'' THEN ''Hold'' WHEN Status = ''Completed'' THEN ''CheckedOut'' ELSE Status END WHERE BookingStatus = ''Draft'' AND Status IS NOT NULL;');
    IF COL_LENGTH('dbo.Bookings', 'BookingStatus') IS NOT NULL
        EXEC(N'UPDATE dbo.Bookings SET BookingStatus = CASE WHEN BookingStatus = ''Pending'' THEN ''PendingPayment'' WHEN BookingStatus = ''Reserved'' THEN ''Hold'' WHEN BookingStatus = ''Completed'' THEN ''CheckedOut'' ELSE BookingStatus END WHERE BookingStatus IN (''Pending'', ''Reserved'', ''Completed'');');
    IF COL_LENGTH('dbo.Bookings', 'PaymentStatus') IS NULL ALTER TABLE dbo.Bookings ADD PaymentStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_Bookings_PaymentStatus DEFAULT 'Unpaid';
    IF COL_LENGTH('dbo.Bookings', 'HoldExpiresOnUtc') IS NULL ALTER TABLE dbo.Bookings ADD HoldExpiresOnUtc DATETIME2(7) NULL;
    IF COL_LENGTH('dbo.Bookings', 'ConfirmedOnUtc') IS NULL ALTER TABLE dbo.Bookings ADD ConfirmedOnUtc DATETIME2(7) NULL;
    IF COL_LENGTH('dbo.Bookings', 'CancelledOnUtc') IS NULL ALTER TABLE dbo.Bookings ADD CancelledOnUtc DATETIME2(7) NULL;
    IF COL_LENGTH('dbo.Bookings', 'NoShowOnUtc') IS NULL ALTER TABLE dbo.Bookings ADD NoShowOnUtc DATETIME2(7) NULL;
    IF COL_LENGTH('dbo.Bookings', 'CheckedInOnUtc') IS NULL ALTER TABLE dbo.Bookings ADD CheckedInOnUtc DATETIME2(7) NULL;
    IF COL_LENGTH('dbo.Bookings', 'CheckedOutOnUtc') IS NULL ALTER TABLE dbo.Bookings ADD CheckedOutOnUtc DATETIME2(7) NULL;
    IF COL_LENGTH('dbo.Bookings', 'CancellationReason') IS NULL ALTER TABLE dbo.Bookings ADD CancellationReason NVARCHAR(500) NULL;
    IF COL_LENGTH('dbo.Bookings', 'NoShowReason') IS NULL ALTER TABLE dbo.Bookings ADD NoShowReason NVARCHAR(500) NULL;
    IF COL_LENGTH('dbo.Bookings', 'Remarks') IS NULL ALTER TABLE dbo.Bookings ADD Remarks NVARCHAR(1000) NULL;
    IF COL_LENGTH('dbo.Bookings', 'CreatedBy') IS NULL ALTER TABLE dbo.Bookings ADD CreatedBy UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.Bookings', 'CreatedOnUtc') IS NULL ALTER TABLE dbo.Bookings ADD CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_Bookings_CreatedOnUtc DEFAULT SYSUTCDATETIME();
    IF COL_LENGTH('dbo.Bookings', 'ModifiedBy') IS NULL ALTER TABLE dbo.Bookings ADD ModifiedBy UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.Bookings', 'IsDeleted') IS NULL ALTER TABLE dbo.Bookings ADD IsDeleted BIT NOT NULL CONSTRAINT DF_Bookings_IsDeleted DEFAULT 0;
    IF COL_LENGTH('dbo.Bookings', 'DeletedBy') IS NULL ALTER TABLE dbo.Bookings ADD DeletedBy UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.Bookings', 'DeletedOnUtc') IS NULL ALTER TABLE dbo.Bookings ADD DeletedOnUtc DATETIME2(7) NULL;
    IF COL_LENGTH('dbo.Bookings', 'RowVersion') IS NULL ALTER TABLE dbo.Bookings ADD RowVersion ROWVERSION NOT NULL;
END
GO

IF OBJECT_ID(N'dbo.Bookings', N'U') IS NOT NULL
   AND COL_LENGTH('dbo.Bookings', 'Status') IS NOT NULL
BEGIN
    IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Bookings_Status' AND parent_object_id = OBJECT_ID(N'dbo.Bookings'))
        ALTER TABLE dbo.Bookings DROP CONSTRAINT CK_Bookings_Status;

    IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Bookings_HotelId' AND object_id = OBJECT_ID(N'dbo.Bookings'))
        DROP INDEX IX_Bookings_HotelId ON dbo.Bookings;

    DECLARE @BookingsStatusDefaultConstraint sysname;
    SELECT @BookingsStatusDefaultConstraint = dc.name
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c ON c.default_object_id = dc.object_id
    WHERE dc.parent_object_id = OBJECT_ID(N'dbo.Bookings')
      AND c.name = N'Status';

    IF @BookingsStatusDefaultConstraint IS NOT NULL
        EXEC(N'ALTER TABLE dbo.Bookings DROP CONSTRAINT [' + @BookingsStatusDefaultConstraint + N']');

    ALTER TABLE dbo.Bookings DROP COLUMN Status;
END
GO

IF OBJECT_ID(N'dbo.Bookings', N'U') IS NOT NULL
   AND COL_LENGTH('dbo.Bookings', 'BookingStatus') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Bookings_HotelId' AND object_id = OBJECT_ID(N'dbo.Bookings'))
    CREATE INDEX IX_Bookings_HotelId ON dbo.Bookings (HotelId, BookingStatus, CheckInDate);
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Bookings_Dates' AND parent_object_id = OBJECT_ID(N'dbo.Bookings'))
   AND COL_LENGTH('dbo.Bookings', 'CheckoutDate') IS NOT NULL
   AND COL_LENGTH('dbo.Bookings', 'CheckInDate') IS NOT NULL
    ALTER TABLE dbo.Bookings WITH NOCHECK ADD CONSTRAINT CK_Bookings_Dates CHECK (CheckoutDate > CheckInDate);
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Bookings_Party' AND parent_object_id = OBJECT_ID(N'dbo.Bookings'))
   AND COL_LENGTH('dbo.Bookings', 'Adults') IS NOT NULL
   AND COL_LENGTH('dbo.Bookings', 'Children') IS NOT NULL
   AND COL_LENGTH('dbo.Bookings', 'Infants') IS NOT NULL
   AND COL_LENGTH('dbo.Bookings', 'TotalRooms') IS NOT NULL
    ALTER TABLE dbo.Bookings WITH NOCHECK ADD CONSTRAINT CK_Bookings_Party CHECK (Adults >= 1 AND Children >= 0 AND Infants >= 0 AND TotalRooms >= 1);
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Bookings_Amounts' AND parent_object_id = OBJECT_ID(N'dbo.Bookings'))
   AND COL_LENGTH('dbo.Bookings', 'SubTotalAmount') IS NOT NULL
   AND COL_LENGTH('dbo.Bookings', 'DiscountAmount') IS NOT NULL
   AND COL_LENGTH('dbo.Bookings', 'TaxAmount') IS NOT NULL
   AND COL_LENGTH('dbo.Bookings', 'GrandTotalAmount') IS NOT NULL
   AND COL_LENGTH('dbo.Bookings', 'PaidAmount') IS NOT NULL
   AND COL_LENGTH('dbo.Bookings', 'BalanceAmount') IS NOT NULL
   AND COL_LENGTH('dbo.Bookings', 'RefundDueAmount') IS NOT NULL
    ALTER TABLE dbo.Bookings WITH NOCHECK ADD CONSTRAINT CK_Bookings_Amounts CHECK (SubTotalAmount >= 0 AND DiscountAmount >= 0 AND TaxAmount >= 0 AND GrandTotalAmount >= 0 AND PaidAmount >= 0 AND BalanceAmount >= 0 AND RefundDueAmount >= 0);
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Bookings_BookingType' AND parent_object_id = OBJECT_ID(N'dbo.Bookings'))
   AND COL_LENGTH('dbo.Bookings', 'BookingType') IS NOT NULL
    ALTER TABLE dbo.Bookings WITH NOCHECK ADD CONSTRAINT CK_Bookings_BookingType CHECK (BookingType IN ('Online','WalkIn','Phone','Corporate','TravelAgent','OTA','StaffBooking'));
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Bookings_PaymentOption' AND parent_object_id = OBJECT_ID(N'dbo.Bookings'))
   AND COL_LENGTH('dbo.Bookings', 'PaymentOption') IS NOT NULL
    ALTER TABLE dbo.Bookings WITH NOCHECK ADD CONSTRAINT CK_Bookings_PaymentOption CHECK (PaymentOption IN ('PayNow','PayAtHotel','Hold','CorporateCredit','TravelAgentCredit','NoPayment'));
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Bookings_BookingStatus' AND parent_object_id = OBJECT_ID(N'dbo.Bookings'))
   AND COL_LENGTH('dbo.Bookings', 'BookingStatus') IS NOT NULL
    ALTER TABLE dbo.Bookings WITH NOCHECK ADD CONSTRAINT CK_Bookings_BookingStatus CHECK (BookingStatus IN ('Draft','PendingPayment','Hold','Confirmed','Cancelled','CheckedIn','CheckedOut','NoShow','Failed','Expired'));
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Bookings_PaymentStatus' AND parent_object_id = OBJECT_ID(N'dbo.Bookings'))
   AND COL_LENGTH('dbo.Bookings', 'PaymentStatus') IS NOT NULL
    ALTER TABLE dbo.Bookings WITH NOCHECK ADD CONSTRAINT CK_Bookings_PaymentStatus CHECK (PaymentStatus IN ('Unpaid','PartiallyPaid','Paid','RefundDue','Refunded','Failed'));
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Bookings_Hotel_BookingNumber_NotDeleted' AND object_id = OBJECT_ID(N'dbo.Bookings'))
   AND COL_LENGTH('dbo.Bookings', 'IsDeleted') IS NOT NULL
    CREATE UNIQUE INDEX UX_Bookings_Hotel_BookingNumber_NotDeleted ON dbo.Bookings (HotelId, BookingNumber) WHERE IsDeleted = 0;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Bookings_Hotel_SourceReference_NotDeleted' AND object_id = OBJECT_ID(N'dbo.Bookings'))
   AND COL_LENGTH('dbo.Bookings', 'BookingSourceId') IS NOT NULL
   AND COL_LENGTH('dbo.Bookings', 'SourceReferenceNumber') IS NOT NULL
   AND COL_LENGTH('dbo.Bookings', 'IsDeleted') IS NOT NULL
    CREATE UNIQUE INDEX UX_Bookings_Hotel_SourceReference_NotDeleted ON dbo.Bookings (HotelId, BookingSourceId, SourceReferenceNumber) WHERE SourceReferenceNumber IS NOT NULL AND IsDeleted = 0;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Bookings_Hotel_CheckIn' AND object_id = OBJECT_ID(N'dbo.Bookings'))
    CREATE INDEX IX_Bookings_Hotel_CheckIn ON dbo.Bookings (HotelId, CheckInDate, BookingStatus, IsDeleted);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Bookings_Hotel_Checkout' AND object_id = OBJECT_ID(N'dbo.Bookings'))
    CREATE INDEX IX_Bookings_Hotel_Checkout ON dbo.Bookings (HotelId, CheckOutDate, BookingStatus, IsDeleted);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Bookings_Hotel_Status' AND object_id = OBJECT_ID(N'dbo.Bookings'))
    CREATE INDEX IX_Bookings_Hotel_Status ON dbo.Bookings (HotelId, BookingStatus, PaymentStatus, IsDeleted);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Bookings_Hotel_CancelledOn' AND object_id = OBJECT_ID(N'dbo.Bookings'))
   AND COL_LENGTH('dbo.Bookings', 'CancelledOnUtc') IS NOT NULL
    CREATE INDEX IX_Bookings_Hotel_CancelledOn ON dbo.Bookings (HotelId, BookingStatus, CancelledOnUtc, IsDeleted);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Bookings_Hotel_NoShowOn' AND object_id = OBJECT_ID(N'dbo.Bookings'))
   AND COL_LENGTH('dbo.Bookings', 'NoShowOnUtc') IS NOT NULL
    CREATE INDEX IX_Bookings_Hotel_NoShowOn ON dbo.Bookings (HotelId, BookingStatus, NoShowOnUtc, IsDeleted);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Bookings_Source' AND object_id = OBJECT_ID(N'dbo.Bookings'))
   AND COL_LENGTH('dbo.Bookings', 'BookingSourceId') IS NOT NULL
    CREATE INDEX IX_Bookings_Source ON dbo.Bookings (HotelId, BookingSourceId, BookingStatus);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Bookings_CustomerId' AND object_id = OBJECT_ID(N'dbo.Bookings'))
   AND COL_LENGTH('dbo.Bookings', 'CustomerId') IS NOT NULL
    CREATE INDEX IX_Bookings_CustomerId ON dbo.Bookings (CustomerId);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Bookings_PrimaryGuestId' AND object_id = OBJECT_ID(N'dbo.Bookings'))
   AND COL_LENGTH('dbo.Bookings', 'PrimaryGuestId') IS NOT NULL
    CREATE INDEX IX_Bookings_PrimaryGuestId ON dbo.Bookings (PrimaryGuestId);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Bookings_PlannerOverlap' AND object_id = OBJECT_ID(N'dbo.Bookings'))
    CREATE INDEX IX_Bookings_PlannerOverlap ON dbo.Bookings (HotelId, CheckInDate, CheckOutDate, BookingStatus) WHERE IsDeleted = 0;
GO

IF OBJECT_ID(N'dbo.BookingRoomLines', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.BookingRoomLines
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_BookingRoomLines_CompanyId DEFAULT NEWSEQUENTIALID(),
        BookingId UNIQUEIDENTIFIER NOT NULL,
        HotelId UNIQUEIDENTIFIER NOT NULL,
        LineNumber INT NOT NULL CONSTRAINT DF_BookingRoomLines_LineNumber DEFAULT 1,
        RoomTypeId UNIQUEIDENTIFIER NOT NULL,
        RatePlanId UNIQUEIDENTIFIER NOT NULL,
        RoomTypeNameSnapshot NVARCHAR(150) NULL,
        RatePlanNameSnapshot NVARCHAR(150) NULL,
        NumberOfRooms INT NOT NULL,
        Adults INT NOT NULL,
        Children INT NOT NULL CONSTRAINT DF_BookingRoomLines_Children DEFAULT 0,
        ExtraBedRequired BIT NOT NULL CONSTRAINT DF_BookingRoomLines_ExtraBedRequired DEFAULT 0,
        ExtraBedCount INT NOT NULL CONSTRAINT DF_BookingRoomLines_ExtraBedCount DEFAULT 0,
        RoomPreference NVARCHAR(250) NULL,
        BaseAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_BookingRoomLines_BaseAmount DEFAULT 0,
        ExtraAdultAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_BookingRoomLines_ExtraAdultAmount DEFAULT 0,
        ExtraChildAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_BookingRoomLines_ExtraChildAmount DEFAULT 0,
        ExtraBedAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_BookingRoomLines_ExtraBedAmount DEFAULT 0,
        DiscountAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_BookingRoomLines_DiscountAmount DEFAULT 0,
        TaxAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_BookingRoomLines_TaxAmount DEFAULT 0,
        LineTotalAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_BookingRoomLines_LineTotalAmount DEFAULT 0,
        LineStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_BookingRoomLines_LineStatus DEFAULT 'Active',
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_BookingRoomLines_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_BookingRoomLines PRIMARY KEY CLUSTERED (Id)
    );
END
ELSE
BEGIN
    IF COL_LENGTH('dbo.BookingRoomLines', 'Id') IS NULL ALTER TABLE dbo.BookingRoomLines ADD Id UNIQUEIDENTIFIER NULL CONSTRAINT DF_BookingRoomLines_CompanyId DEFAULT NEWSEQUENTIALID();
    IF COL_LENGTH('dbo.BookingRoomLines', 'LineNumber') IS NULL ALTER TABLE dbo.BookingRoomLines ADD LineNumber INT NOT NULL CONSTRAINT DF_BookingRoomLines_LineNumber DEFAULT 1;
    IF COL_LENGTH('dbo.BookingRoomLines', 'RoomTypeNameSnapshot') IS NULL ALTER TABLE dbo.BookingRoomLines ADD RoomTypeNameSnapshot NVARCHAR(150) NULL;
    IF COL_LENGTH('dbo.BookingRoomLines', 'RatePlanNameSnapshot') IS NULL ALTER TABLE dbo.BookingRoomLines ADD RatePlanNameSnapshot NVARCHAR(150) NULL;
    IF COL_LENGTH('dbo.BookingRoomLines', 'NumberOfRooms') IS NULL ALTER TABLE dbo.BookingRoomLines ADD NumberOfRooms INT NULL;
    IF COL_LENGTH('dbo.BookingRoomLines', 'Rooms') IS NOT NULL AND COL_LENGTH('dbo.BookingRoomLines', 'NumberOfRooms') IS NOT NULL
        EXEC(N'UPDATE dbo.BookingRoomLines SET NumberOfRooms = COALESCE(NumberOfRooms, Rooms) WHERE NumberOfRooms IS NULL;');
    IF COL_LENGTH('dbo.BookingRoomLines', 'ExtraBedRequired') IS NULL ALTER TABLE dbo.BookingRoomLines ADD ExtraBedRequired BIT NOT NULL CONSTRAINT DF_BookingRoomLines_ExtraBedRequired DEFAULT 0;
    IF COL_LENGTH('dbo.BookingRoomLines', 'ExtraBedCount') IS NULL ALTER TABLE dbo.BookingRoomLines ADD ExtraBedCount INT NOT NULL CONSTRAINT DF_BookingRoomLines_ExtraBedCount DEFAULT 0;
    IF COL_LENGTH('dbo.BookingRoomLines', 'ExtraBeds') IS NOT NULL
        EXEC(N'UPDATE dbo.BookingRoomLines SET ExtraBedCount = COALESCE(NULLIF(ExtraBedCount, 0), ExtraBeds), ExtraBedRequired = CASE WHEN ExtraBeds > 0 THEN 1 ELSE ExtraBedRequired END;');
    IF COL_LENGTH('dbo.BookingRoomLines', 'RoomPreference') IS NULL ALTER TABLE dbo.BookingRoomLines ADD RoomPreference NVARCHAR(250) NULL;
    IF COL_LENGTH('dbo.BookingRoomLines', 'BaseAmount') IS NULL ALTER TABLE dbo.BookingRoomLines ADD BaseAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_BookingRoomLines_BaseAmount DEFAULT 0;
    IF COL_LENGTH('dbo.BookingRoomLines', 'ExtraAdultAmount') IS NULL ALTER TABLE dbo.BookingRoomLines ADD ExtraAdultAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_BookingRoomLines_ExtraAdultAmount DEFAULT 0;
    IF COL_LENGTH('dbo.BookingRoomLines', 'ExtraChildAmount') IS NULL ALTER TABLE dbo.BookingRoomLines ADD ExtraChildAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_BookingRoomLines_ExtraChildAmount DEFAULT 0;
    IF COL_LENGTH('dbo.BookingRoomLines', 'ExtraBedAmount') IS NULL ALTER TABLE dbo.BookingRoomLines ADD ExtraBedAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_BookingRoomLines_ExtraBedAmount DEFAULT 0;
    IF COL_LENGTH('dbo.BookingRoomLines', 'DiscountAmount') IS NULL ALTER TABLE dbo.BookingRoomLines ADD DiscountAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_BookingRoomLines_DiscountAmount DEFAULT 0;
    IF COL_LENGTH('dbo.BookingRoomLines', 'TaxAmount') IS NULL ALTER TABLE dbo.BookingRoomLines ADD TaxAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_BookingRoomLines_TaxAmount DEFAULT 0;
    IF COL_LENGTH('dbo.BookingRoomLines', 'LineStatus') IS NULL ALTER TABLE dbo.BookingRoomLines ADD LineStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_BookingRoomLines_LineStatus DEFAULT 'Active';
    IF COL_LENGTH('dbo.BookingRoomLines', 'CreatedBy') IS NULL ALTER TABLE dbo.BookingRoomLines ADD CreatedBy UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.BookingRoomLines', 'ModifiedBy') IS NULL ALTER TABLE dbo.BookingRoomLines ADD ModifiedBy UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.BookingRoomLines', 'ModifiedOnUtc') IS NULL ALTER TABLE dbo.BookingRoomLines ADD ModifiedOnUtc DATETIME2(7) NULL;
    IF COL_LENGTH('dbo.BookingRoomLines', 'RowVersion') IS NULL ALTER TABLE dbo.BookingRoomLines ADD RowVersion ROWVERSION NOT NULL;
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BookingRoomLines_BookingId_Status' AND object_id = OBJECT_ID(N'dbo.BookingRoomLines'))
    CREATE INDEX IX_BookingRoomLines_BookingId_Status ON dbo.BookingRoomLines (BookingId, LineStatus);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BookingRoomLines_Hotel_RoomType' AND object_id = OBJECT_ID(N'dbo.BookingRoomLines'))
    CREATE INDEX IX_BookingRoomLines_Hotel_RoomType ON dbo.BookingRoomLines (HotelId, RoomTypeId, LineStatus);
GO

IF OBJECT_ID(N'dbo.BookingRoomAssignments', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.BookingRoomAssignments
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_BookingRoomAssignments_Id DEFAULT NEWSEQUENTIALID(),
        BookingId UNIQUEIDENTIFIER NOT NULL,
        BookingRoomLineId UNIQUEIDENTIFIER NOT NULL,
        HotelId UNIQUEIDENTIFIER NOT NULL,
        RoomId UNIQUEIDENTIFIER NOT NULL,
        GuestId UNIQUEIDENTIFIER NULL,
        AssignedFromDate DATE NULL,
        AssignedToDate DATE NULL,
        AssignmentStatus NVARCHAR(20) NOT NULL CONSTRAINT DF_BookingRoomAssignments_Status DEFAULT 'Active',
        AssignedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_BookingRoomAssignments_AssignedOnUtc DEFAULT SYSUTCDATETIME(),
        AssignedBy UNIQUEIDENTIFIER NULL,
        ReleasedOnUtc DATETIME2(7) NULL,
        ReleasedBy UNIQUEIDENTIFIER NULL,
        ReleaseReason NVARCHAR(250) NULL,
        Remarks NVARCHAR(500) NULL,
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_BookingRoomAssignments_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_BookingRoomAssignments PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_BookingRoomAssignments_Status CHECK (AssignmentStatus IN ('Active','Assigned','CheckedIn','Changed','Released','CheckedOut','Cancelled'))
    );
END
ELSE
BEGIN
    IF COL_LENGTH('dbo.BookingRoomAssignments', 'GuestId') IS NULL ALTER TABLE dbo.BookingRoomAssignments ADD GuestId UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.BookingRoomAssignments', 'AssignedFromDate') IS NULL ALTER TABLE dbo.BookingRoomAssignments ADD AssignedFromDate DATE NULL;
    IF COL_LENGTH('dbo.BookingRoomAssignments', 'AssignedToDate') IS NULL ALTER TABLE dbo.BookingRoomAssignments ADD AssignedToDate DATE NULL;
    IF COL_LENGTH('dbo.BookingRoomAssignments', 'CreatedBy') IS NULL ALTER TABLE dbo.BookingRoomAssignments ADD CreatedBy UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.BookingRoomAssignments', 'ModifiedBy') IS NULL ALTER TABLE dbo.BookingRoomAssignments ADD ModifiedBy UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.BookingRoomAssignments', 'ModifiedOnUtc') IS NULL ALTER TABLE dbo.BookingRoomAssignments ADD ModifiedOnUtc DATETIME2(7) NULL;
END
GO
DECLARE @BookingRoomAssignmentsStatusConstraint sysname;
SELECT @BookingRoomAssignmentsStatusConstraint = cc.name
FROM sys.check_constraints cc
WHERE cc.parent_object_id = OBJECT_ID(N'dbo.BookingRoomAssignments')
  AND cc.name = N'CK_BookingRoomAssignments_Status';

IF @BookingRoomAssignmentsStatusConstraint IS NOT NULL
BEGIN
    DECLARE @DropBookingRoomAssignmentsStatusConstraintSql NVARCHAR(MAX) =
        N'ALTER TABLE dbo.BookingRoomAssignments DROP CONSTRAINT ' + QUOTENAME(@BookingRoomAssignmentsStatusConstraint);

    EXEC sys.sp_executesql @DropBookingRoomAssignmentsStatusConstraintSql;
END

IF NOT EXISTS (
    SELECT 1
    FROM sys.check_constraints
    WHERE parent_object_id = OBJECT_ID(N'dbo.BookingRoomAssignments')
      AND name = N'CK_BookingRoomAssignments_Status'
)
    ALTER TABLE dbo.BookingRoomAssignments WITH NOCHECK
    ADD CONSTRAINT CK_BookingRoomAssignments_Status CHECK (AssignmentStatus IN ('Active','Assigned','CheckedIn','Changed','Released','CheckedOut','Cancelled'));
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BookingRoomAssignments_Booking_Line' AND object_id = OBJECT_ID(N'dbo.BookingRoomAssignments'))
    CREATE INDEX IX_BookingRoomAssignments_Booking_Line ON dbo.BookingRoomAssignments (BookingId, BookingRoomLineId, AssignmentStatus);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BookingRoomAssignments_Room_Active' AND object_id = OBJECT_ID(N'dbo.BookingRoomAssignments'))
    CREATE INDEX IX_BookingRoomAssignments_Room_Active ON dbo.BookingRoomAssignments (RoomId, AssignmentStatus, BookingId);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BookingRoomAssignments_Room_Dates' AND object_id = OBJECT_ID(N'dbo.BookingRoomAssignments'))
    CREATE INDEX IX_BookingRoomAssignments_Room_Dates ON dbo.BookingRoomAssignments (RoomId, AssignedFromDate, AssignedToDate, AssignmentStatus);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BookingRoomAssignments_Hotel_Dates' AND object_id = OBJECT_ID(N'dbo.BookingRoomAssignments'))
    CREATE INDEX IX_BookingRoomAssignments_Hotel_Dates ON dbo.BookingRoomAssignments (HotelId, AssignedFromDate, AssignedToDate, AssignmentStatus);
GO

IF OBJECT_ID(N'dbo.CheckInRecords', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CheckInRecords
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_CheckInRecords_Id DEFAULT NEWSEQUENTIALID(),
        BookingId UNIQUEIDENTIFIER NOT NULL,
        HotelId UNIQUEIDENTIFIER NOT NULL,
        PrimaryGuestId UNIQUEIDENTIFIER NOT NULL,
        ActualCheckInOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_CheckInRecords_ActualCheckInOnUtc DEFAULT SYSUTCDATETIME(),
        CheckedInBy UNIQUEIDENTIFIER NULL,
        IdentityVerified BIT NOT NULL CONSTRAINT DF_CheckInRecords_IdentityVerified DEFAULT 0,
        PaymentVerified BIT NOT NULL CONSTRAINT DF_CheckInRecords_PaymentVerified DEFAULT 0,
        BalanceAllowed BIT NOT NULL CONSTRAINT DF_CheckInRecords_BalanceAllowed DEFAULT 0,
        BalanceAllowedBy UNIQUEIDENTIFIER NULL,
        BalanceAllowedReason NVARCHAR(500) NULL,
        VehicleNumber NVARCHAR(50) NULL,
        GuestSignatureUrl NVARCHAR(1000) NULL,
        Remarks NVARCHAR(1000) NULL,
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_CheckInRecords_Status DEFAULT 'Active',
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_CheckInRecords_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_CheckInRecords PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_CheckInRecords_Status CHECK (Status IN ('Active','Cancelled'))
    );
END
ELSE
BEGIN
    IF COL_LENGTH('dbo.CheckInRecords', 'PrimaryGuestId') IS NULL ALTER TABLE dbo.CheckInRecords ADD PrimaryGuestId UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.CheckInRecords', 'ActualCheckInOnUtc') IS NULL ALTER TABLE dbo.CheckInRecords ADD ActualCheckInOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_CheckInRecords_ActualCheckInOnUtc DEFAULT SYSUTCDATETIME();
    IF COL_LENGTH('dbo.CheckInRecords', 'CheckedInBy') IS NULL ALTER TABLE dbo.CheckInRecords ADD CheckedInBy UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.CheckInRecords', 'IdentityVerified') IS NULL ALTER TABLE dbo.CheckInRecords ADD IdentityVerified BIT NOT NULL CONSTRAINT DF_CheckInRecords_IdentityVerified DEFAULT 0;
    IF COL_LENGTH('dbo.CheckInRecords', 'PaymentVerified') IS NULL ALTER TABLE dbo.CheckInRecords ADD PaymentVerified BIT NOT NULL CONSTRAINT DF_CheckInRecords_PaymentVerified DEFAULT 0;
    IF COL_LENGTH('dbo.CheckInRecords', 'BalanceAllowed') IS NULL ALTER TABLE dbo.CheckInRecords ADD BalanceAllowed BIT NOT NULL CONSTRAINT DF_CheckInRecords_BalanceAllowed DEFAULT 0;
    IF COL_LENGTH('dbo.CheckInRecords', 'BalanceAllowedBy') IS NULL ALTER TABLE dbo.CheckInRecords ADD BalanceAllowedBy UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.CheckInRecords', 'BalanceAllowedReason') IS NULL ALTER TABLE dbo.CheckInRecords ADD BalanceAllowedReason NVARCHAR(500) NULL;
    IF COL_LENGTH('dbo.CheckInRecords', 'VehicleNumber') IS NULL ALTER TABLE dbo.CheckInRecords ADD VehicleNumber NVARCHAR(50) NULL;
    IF COL_LENGTH('dbo.CheckInRecords', 'GuestSignatureUrl') IS NULL ALTER TABLE dbo.CheckInRecords ADD GuestSignatureUrl NVARCHAR(1000) NULL;
    IF COL_LENGTH('dbo.CheckInRecords', 'Remarks') IS NULL ALTER TABLE dbo.CheckInRecords ADD Remarks NVARCHAR(1000) NULL;
    IF COL_LENGTH('dbo.CheckInRecords', 'Status') IS NULL ALTER TABLE dbo.CheckInRecords ADD Status NVARCHAR(20) NOT NULL CONSTRAINT DF_CheckInRecords_Status DEFAULT 'Active';
    IF COL_LENGTH('dbo.CheckInRecords', 'CreatedBy') IS NULL ALTER TABLE dbo.CheckInRecords ADD CreatedBy UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.CheckInRecords', 'CreatedOnUtc') IS NULL ALTER TABLE dbo.CheckInRecords ADD CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_CheckInRecords_CreatedOnUtc DEFAULT SYSUTCDATETIME();
    IF COL_LENGTH('dbo.CheckInRecords', 'ModifiedBy') IS NULL ALTER TABLE dbo.CheckInRecords ADD ModifiedBy UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.CheckInRecords', 'ModifiedOnUtc') IS NULL ALTER TABLE dbo.CheckInRecords ADD ModifiedOnUtc DATETIME2(7) NULL;
    IF COL_LENGTH('dbo.CheckInRecords', 'RowVersion') IS NULL ALTER TABLE dbo.CheckInRecords ADD RowVersion ROWVERSION NOT NULL;
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_CheckInRecords_BookingId_Active' AND object_id = OBJECT_ID(N'dbo.CheckInRecords'))
    CREATE UNIQUE INDEX UX_CheckInRecords_BookingId_Active ON dbo.CheckInRecords (BookingId) WHERE Status = 'Active';
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_CheckInRecords_Hotel_Date' AND object_id = OBJECT_ID(N'dbo.CheckInRecords'))
    CREATE INDEX IX_CheckInRecords_Hotel_Date ON dbo.CheckInRecords (HotelId, ActualCheckInOnUtc);
GO

IF OBJECT_ID(N'dbo.RoomMoveHistories', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.RoomMoveHistories
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_RoomMoveHistories_Id DEFAULT NEWSEQUENTIALID(),
        BookingId UNIQUEIDENTIFIER NOT NULL,
        HotelId UNIQUEIDENTIFIER NOT NULL,
        GuestId UNIQUEIDENTIFIER NULL,
        OldRoomAssignmentId UNIQUEIDENTIFIER NOT NULL,
        NewRoomAssignmentId UNIQUEIDENTIFIER NOT NULL,
        OldRoomId UNIQUEIDENTIFIER NOT NULL,
        NewRoomId UNIQUEIDENTIFIER NOT NULL,
        OldRoomTypeId UNIQUEIDENTIFIER NOT NULL,
        NewRoomTypeId UNIQUEIDENTIFIER NOT NULL,
        MoveReason NVARCHAR(100) NOT NULL,
        MoveRemarks NVARCHAR(1000) NULL,
        MovedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_RoomMoveHistories_MovedOnUtc DEFAULT SYSUTCDATETIME(),
        MovedBy UNIQUEIDENTIFIER NOT NULL,
        OldRoomStatusAfterMove NVARCHAR(100) NOT NULL,
        NewRoomStatusAfterMove NVARCHAR(100) NOT NULL,
        RateDifferenceAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_RoomMoveHistories_RateDifference DEFAULT 0,
        ChargeAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_RoomMoveHistories_Charge DEFAULT 0,
        RefundAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_RoomMoveHistories_Refund DEFAULT 0,
        NotifyHousekeeping BIT NOT NULL CONSTRAINT DF_RoomMoveHistories_NotifyHousekeeping DEFAULT 1,
        MarkOldRoomDirty BIT NOT NULL CONSTRAINT DF_RoomMoveHistories_MarkOldRoomDirty DEFAULT 1,
        CreateMaintenanceRequest BIT NOT NULL CONSTRAINT DF_RoomMoveHistories_CreateMaintenance DEFAULT 0,
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_RoomMoveHistories_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_RoomMoveHistories PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_RoomMoveHistories_Amounts CHECK (RateDifferenceAmount >= 0 AND ChargeAmount >= 0 AND RefundAmount >= 0)
    );
END
ELSE
BEGIN
    IF COL_LENGTH('dbo.RoomMoveHistories', 'GuestId') IS NULL ALTER TABLE dbo.RoomMoveHistories ADD GuestId UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.RoomMoveHistories', 'RateDifferenceAmount') IS NULL ALTER TABLE dbo.RoomMoveHistories ADD RateDifferenceAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_RoomMoveHistories_RateDifference DEFAULT 0;
    IF COL_LENGTH('dbo.RoomMoveHistories', 'ChargeAmount') IS NULL ALTER TABLE dbo.RoomMoveHistories ADD ChargeAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_RoomMoveHistories_Charge DEFAULT 0;
    IF COL_LENGTH('dbo.RoomMoveHistories', 'RefundAmount') IS NULL ALTER TABLE dbo.RoomMoveHistories ADD RefundAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_RoomMoveHistories_Refund DEFAULT 0;
    IF COL_LENGTH('dbo.RoomMoveHistories', 'NotifyHousekeeping') IS NULL ALTER TABLE dbo.RoomMoveHistories ADD NotifyHousekeeping BIT NOT NULL CONSTRAINT DF_RoomMoveHistories_NotifyHousekeeping DEFAULT 1;
    IF COL_LENGTH('dbo.RoomMoveHistories', 'MarkOldRoomDirty') IS NULL ALTER TABLE dbo.RoomMoveHistories ADD MarkOldRoomDirty BIT NOT NULL CONSTRAINT DF_RoomMoveHistories_MarkOldRoomDirty DEFAULT 1;
    IF COL_LENGTH('dbo.RoomMoveHistories', 'CreateMaintenanceRequest') IS NULL ALTER TABLE dbo.RoomMoveHistories ADD CreateMaintenanceRequest BIT NOT NULL CONSTRAINT DF_RoomMoveHistories_CreateMaintenance DEFAULT 0;
    IF COL_LENGTH('dbo.RoomMoveHistories', 'CreatedBy') IS NULL ALTER TABLE dbo.RoomMoveHistories ADD CreatedBy UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.RoomMoveHistories', 'CreatedOnUtc') IS NULL ALTER TABLE dbo.RoomMoveHistories ADD CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_RoomMoveHistories_CreatedOnUtc DEFAULT SYSUTCDATETIME();
    IF COL_LENGTH('dbo.RoomMoveHistories', 'RowVersion') IS NULL ALTER TABLE dbo.RoomMoveHistories ADD RowVersion ROWVERSION NOT NULL;
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_RoomMoveHistories_Booking_MovedOn' AND object_id = OBJECT_ID(N'dbo.RoomMoveHistories'))
    CREATE INDEX IX_RoomMoveHistories_Booking_MovedOn ON dbo.RoomMoveHistories (BookingId, MovedOnUtc DESC);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_RoomMoveHistories_Hotel_MovedOn' AND object_id = OBJECT_ID(N'dbo.RoomMoveHistories'))
    CREATE INDEX IX_RoomMoveHistories_Hotel_MovedOn ON dbo.RoomMoveHistories (HotelId, MovedOnUtc DESC);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_RoomMoveHistories_OldRoom' AND object_id = OBJECT_ID(N'dbo.RoomMoveHistories'))
    CREATE INDEX IX_RoomMoveHistories_OldRoom ON dbo.RoomMoveHistories (OldRoomId, MovedOnUtc DESC);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_RoomMoveHistories_NewRoom' AND object_id = OBJECT_ID(N'dbo.RoomMoveHistories'))
    CREATE INDEX IX_RoomMoveHistories_NewRoom ON dbo.RoomMoveHistories (NewRoomId, MovedOnUtc DESC);
GO

IF OBJECT_ID(N'dbo.BookingDailyRates', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.BookingDailyRates
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_BookingDailyRates_CompanyId DEFAULT NEWSEQUENTIALID(),
        BookingId UNIQUEIDENTIFIER NOT NULL,
        BookingRoomLineId UNIQUEIDENTIFIER NOT NULL,
        StayDate DATE NOT NULL,
        RoomRate DECIMAL(18,2) NOT NULL,
        ExtraAdultRate DECIMAL(18,2) NOT NULL CONSTRAINT DF_BookingDailyRates_ExtraAdultRate DEFAULT 0,
        ExtraChildRate DECIMAL(18,2) NOT NULL CONSTRAINT DF_BookingDailyRates_ExtraChildRate DEFAULT 0,
        ExtraBedRate DECIMAL(18,2) NOT NULL CONSTRAINT DF_BookingDailyRates_ExtraBedRate DEFAULT 0,
        DiscountAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_BookingDailyRates_DiscountAmount DEFAULT 0,
        TaxProfileId INT NULL,
        TaxPercentage DECIMAL(7,4) NOT NULL CONSTRAINT DF_BookingDailyRates_TaxPercentage DEFAULT 0,
        TaxAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_BookingDailyRates_TaxAmount DEFAULT 0,
        TotalAmount DECIMAL(18,2) NOT NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_BookingDailyRates_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_BookingDailyRates PRIMARY KEY CLUSTERED (Id)
    );
END
ELSE
BEGIN
    IF COL_LENGTH('dbo.BookingDailyRates', 'Id') IS NULL ALTER TABLE dbo.BookingDailyRates ADD Id UNIQUEIDENTIFIER NULL CONSTRAINT DF_BookingDailyRates_CompanyId DEFAULT NEWSEQUENTIALID();
    IF COL_LENGTH('dbo.BookingDailyRates', 'StayDate') IS NULL ALTER TABLE dbo.BookingDailyRates ADD StayDate DATE NULL;
    IF COL_LENGTH('dbo.BookingDailyRates', 'RateDate') IS NOT NULL AND COL_LENGTH('dbo.BookingDailyRates', 'StayDate') IS NOT NULL
        EXEC(N'UPDATE dbo.BookingDailyRates SET StayDate = COALESCE(StayDate, RateDate) WHERE StayDate IS NULL;');
    IF COL_LENGTH('dbo.BookingDailyRates', 'RoomRate') IS NULL ALTER TABLE dbo.BookingDailyRates ADD RoomRate DECIMAL(18,2) NULL;
    IF COL_LENGTH('dbo.BookingDailyRates', 'BaseRate') IS NOT NULL AND COL_LENGTH('dbo.BookingDailyRates', 'RoomRate') IS NOT NULL
        EXEC(N'UPDATE dbo.BookingDailyRates SET RoomRate = COALESCE(RoomRate, BaseRate) WHERE RoomRate IS NULL;');
    IF COL_LENGTH('dbo.BookingDailyRates', 'ExtraAdultRate') IS NULL ALTER TABLE dbo.BookingDailyRates ADD ExtraAdultRate DECIMAL(18,2) NOT NULL CONSTRAINT DF_BookingDailyRates_ExtraAdultRate DEFAULT 0;
    IF COL_LENGTH('dbo.BookingDailyRates', 'ExtraChildRate') IS NULL ALTER TABLE dbo.BookingDailyRates ADD ExtraChildRate DECIMAL(18,2) NOT NULL CONSTRAINT DF_BookingDailyRates_ExtraChildRate DEFAULT 0;
    IF COL_LENGTH('dbo.BookingDailyRates', 'ExtraBedRate') IS NULL ALTER TABLE dbo.BookingDailyRates ADD ExtraBedRate DECIMAL(18,2) NOT NULL CONSTRAINT DF_BookingDailyRates_ExtraBedRate DEFAULT 0;
    IF COL_LENGTH('dbo.BookingDailyRates', 'TaxPercentage') IS NULL ALTER TABLE dbo.BookingDailyRates ADD TaxPercentage DECIMAL(7,4) NOT NULL CONSTRAINT DF_BookingDailyRates_TaxPercentage DEFAULT 0;
    IF COL_LENGTH('dbo.BookingDailyRates', 'CreatedOnUtc') IS NULL ALTER TABLE dbo.BookingDailyRates ADD CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_BookingDailyRates_CreatedOnUtc DEFAULT SYSUTCDATETIME();
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_BookingDailyRates_Line_StayDate' AND object_id = OBJECT_ID(N'dbo.BookingDailyRates'))
   AND COL_LENGTH('dbo.BookingDailyRates', 'StayDate') IS NOT NULL
    CREATE UNIQUE INDEX UX_BookingDailyRates_Line_StayDate ON dbo.BookingDailyRates (BookingRoomLineId, StayDate);
GO

IF OBJECT_ID(N'dbo.BookingGuests', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.BookingGuests
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_BookingGuests_CompanyId DEFAULT NEWSEQUENTIALID(),
        BookingId UNIQUEIDENTIFIER NOT NULL,
        BookingRoomLineId UNIQUEIDENTIFIER NULL,
        GuestId UNIQUEIDENTIFIER NOT NULL,
        GuestTypeId INT NOT NULL,
        IsPrimaryGuest BIT NOT NULL CONSTRAINT DF_BookingGuests_IsPrimaryGuest DEFAULT 0,
        IsBooker BIT NOT NULL CONSTRAINT DF_BookingGuests_IsBooker DEFAULT 0,
        IsPayer BIT NOT NULL CONSTRAINT DF_BookingGuests_IsPayer DEFAULT 0,
        AgeAtCheckIn INT NULL,
        IdentityVerified BIT NOT NULL CONSTRAINT DF_BookingGuests_IdentityVerified DEFAULT 0,
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_BookingGuests_Status DEFAULT 'Active',
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_BookingGuests_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        CONSTRAINT PK_BookingGuests PRIMARY KEY CLUSTERED (Id)
    );
END
ELSE
BEGIN
    IF COL_LENGTH('dbo.BookingGuests', 'Id') IS NULL ALTER TABLE dbo.BookingGuests ADD Id UNIQUEIDENTIFIER NULL CONSTRAINT DF_BookingGuests_CompanyId DEFAULT NEWSEQUENTIALID();
    IF COL_LENGTH('dbo.BookingGuests', 'GuestTypeId') IS NULL ALTER TABLE dbo.BookingGuests ADD GuestTypeId INT NULL;
    IF COL_LENGTH('dbo.BookingGuests', 'IsPrimaryGuest') IS NULL ALTER TABLE dbo.BookingGuests ADD IsPrimaryGuest BIT NOT NULL CONSTRAINT DF_BookingGuests_IsPrimaryGuest DEFAULT 0;
    IF COL_LENGTH('dbo.BookingGuests', 'IsPrimary') IS NOT NULL
        EXEC(N'UPDATE dbo.BookingGuests SET IsPrimaryGuest = CASE WHEN IsPrimary = 1 THEN 1 ELSE IsPrimaryGuest END;');
    IF COL_LENGTH('dbo.BookingGuests', 'IsBooker') IS NULL ALTER TABLE dbo.BookingGuests ADD IsBooker BIT NOT NULL CONSTRAINT DF_BookingGuests_IsBooker DEFAULT 0;
    IF COL_LENGTH('dbo.BookingGuests', 'IsPayer') IS NULL ALTER TABLE dbo.BookingGuests ADD IsPayer BIT NOT NULL CONSTRAINT DF_BookingGuests_IsPayer DEFAULT 0;
    IF COL_LENGTH('dbo.BookingGuests', 'AgeAtCheckIn') IS NULL ALTER TABLE dbo.BookingGuests ADD AgeAtCheckIn INT NULL;
    IF COL_LENGTH('dbo.BookingGuests', 'IdentityVerified') IS NULL ALTER TABLE dbo.BookingGuests ADD IdentityVerified BIT NOT NULL CONSTRAINT DF_BookingGuests_IdentityVerified DEFAULT 0;
    IF COL_LENGTH('dbo.BookingGuests', 'Status') IS NULL ALTER TABLE dbo.BookingGuests ADD Status NVARCHAR(20) NOT NULL CONSTRAINT DF_BookingGuests_Status DEFAULT 'Active';
    IF COL_LENGTH('dbo.BookingGuests', 'CreatedBy') IS NULL ALTER TABLE dbo.BookingGuests ADD CreatedBy UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.BookingGuests', 'CreatedOnUtc') IS NULL ALTER TABLE dbo.BookingGuests ADD CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_BookingGuests_CreatedOnUtc DEFAULT SYSUTCDATETIME();
    IF COL_LENGTH('dbo.BookingGuests', 'ModifiedBy') IS NULL ALTER TABLE dbo.BookingGuests ADD ModifiedBy UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.BookingGuests', 'ModifiedOnUtc') IS NULL ALTER TABLE dbo.BookingGuests ADD ModifiedOnUtc DATETIME2(7) NULL;
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_BookingGuests_OnePrimaryGuest' AND object_id = OBJECT_ID(N'dbo.BookingGuests'))
    CREATE UNIQUE INDEX UX_BookingGuests_OnePrimaryGuest ON dbo.BookingGuests (BookingId) WHERE IsPrimaryGuest = 1 AND Status <> 'Cancelled';
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BookingGuests_BookingId' AND object_id = OBJECT_ID(N'dbo.BookingGuests'))
    CREATE INDEX IX_BookingGuests_BookingId ON dbo.BookingGuests (BookingId, Status);
GO

IF OBJECT_ID(N'dbo.BookingPayments', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.BookingPayments
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_BookingPayments_CompanyId DEFAULT NEWSEQUENTIALID(),
        BookingPaymentId UNIQUEIDENTIFIER NULL,
        BookingId UNIQUEIDENTIFIER NOT NULL,
        HotelId UNIQUEIDENTIFIER NOT NULL,
        PaymentMethodId INT NULL,
        PaymentType NVARCHAR(30) NOT NULL CONSTRAINT DF_BookingPayments_PaymentType DEFAULT 'BookingPayment',
        PaymentDirection NVARCHAR(10) NOT NULL CONSTRAINT DF_BookingPayments_PaymentDirection DEFAULT 'In',
        PaymentAmount DECIMAL(18,2) NOT NULL,
        Amount DECIMAL(18,2) NULL,
        CurrencyCode CHAR(3) NOT NULL,
        PaymentStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_BookingPayments_PaymentStatus DEFAULT 'Pending',
        PaymentMode NVARCHAR(30) NOT NULL,
        ReceiptNumber NVARCHAR(50) NULL,
        TransactionReference NVARCHAR(150) NULL,
        GatewayTransactionId NVARCHAR(150) NULL,
        PaidOnUtc DATETIME2(7) NULL,
        Remarks NVARCHAR(500) NULL,
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_BookingPayments_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_BookingPayments PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_BookingPayments_PaymentType CHECK (PaymentType IN ('Advance','BookingPayment','BalancePayment','Refund','Deposit','Adjustment')),
        CONSTRAINT CK_BookingPayments_PaymentDirection CHECK (PaymentDirection IN ('In','Out')),
        CONSTRAINT CK_BookingPayments_PaymentAmount CHECK (PaymentAmount > 0),
        CONSTRAINT CK_BookingPayments_PaymentStatus CHECK (PaymentStatus IN ('Pending','Success','Failed','Cancelled','Refunded')),
        CONSTRAINT CK_BookingPayments_PaymentMode CHECK (PaymentMode IN ('Cash','Card','UPI','BankTransfer','PaymentGateway','PayAtHotel','CorporateCredit','TravelAgentCredit'))
    );
END
ELSE
BEGIN
    IF COL_LENGTH('dbo.BookingPayments', 'Id') IS NULL ALTER TABLE dbo.BookingPayments ADD Id UNIQUEIDENTIFIER NULL CONSTRAINT DF_BookingPayments_CompanyId DEFAULT NEWSEQUENTIALID();
    IF COL_LENGTH('dbo.BookingPayments', 'BookingPaymentId') IS NULL ALTER TABLE dbo.BookingPayments ADD BookingPaymentId UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.BookingPayments', 'HotelId') IS NULL ALTER TABLE dbo.BookingPayments ADD HotelId UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.BookingPayments', 'PaymentType') IS NULL ALTER TABLE dbo.BookingPayments ADD PaymentType NVARCHAR(30) NOT NULL CONSTRAINT DF_BookingPayments_PaymentType DEFAULT 'BookingPayment';
    IF COL_LENGTH('dbo.BookingPayments', 'PaymentDirection') IS NULL ALTER TABLE dbo.BookingPayments ADD PaymentDirection NVARCHAR(10) NOT NULL CONSTRAINT DF_BookingPayments_PaymentDirection DEFAULT 'In';
    IF COL_LENGTH('dbo.BookingPayments', 'PaymentAmount') IS NULL ALTER TABLE dbo.BookingPayments ADD PaymentAmount DECIMAL(18,2) NULL;
    IF COL_LENGTH('dbo.BookingPayments', 'Amount') IS NULL ALTER TABLE dbo.BookingPayments ADD Amount DECIMAL(18,2) NULL;
    IF COL_LENGTH('dbo.BookingPayments', 'Amount') IS NOT NULL AND COL_LENGTH('dbo.BookingPayments', 'PaymentAmount') IS NOT NULL
        EXEC(N'UPDATE dbo.BookingPayments SET PaymentAmount = COALESCE(PaymentAmount, Amount) WHERE PaymentAmount IS NULL;');
    IF COL_LENGTH('dbo.BookingPayments', 'Amount') IS NOT NULL AND COL_LENGTH('dbo.BookingPayments', 'PaymentAmount') IS NOT NULL
        EXEC(N'UPDATE dbo.BookingPayments SET Amount = COALESCE(Amount, PaymentAmount) WHERE Amount IS NULL;');
    IF COL_LENGTH('dbo.BookingPayments', 'CurrencyCode') IS NULL ALTER TABLE dbo.BookingPayments ADD CurrencyCode CHAR(3) NULL;
    IF COL_LENGTH('dbo.BookingPayments', 'PaymentMode') IS NULL ALTER TABLE dbo.BookingPayments ADD PaymentMode NVARCHAR(30) NULL;
    IF COL_LENGTH('dbo.BookingPayments', 'ReceiptNumber') IS NULL ALTER TABLE dbo.BookingPayments ADD ReceiptNumber NVARCHAR(50) NULL;
    IF COL_LENGTH('dbo.BookingPayments', 'GatewayTransactionId') IS NULL ALTER TABLE dbo.BookingPayments ADD GatewayTransactionId NVARCHAR(150) NULL;
    IF COL_LENGTH('dbo.BookingPayments', 'Remarks') IS NULL ALTER TABLE dbo.BookingPayments ADD Remarks NVARCHAR(500) NULL;
    IF COL_LENGTH('dbo.BookingPayments', 'CreatedBy') IS NULL ALTER TABLE dbo.BookingPayments ADD CreatedBy UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.BookingPayments', 'ModifiedBy') IS NULL ALTER TABLE dbo.BookingPayments ADD ModifiedBy UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.BookingPayments', 'ModifiedOnUtc') IS NULL ALTER TABLE dbo.BookingPayments ADD ModifiedOnUtc DATETIME2(7) NULL;
    IF COL_LENGTH('dbo.BookingPayments', 'RowVersion') IS NULL ALTER TABLE dbo.BookingPayments ADD RowVersion ROWVERSION NOT NULL;
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_BookingPayments_PaymentType' AND parent_object_id = OBJECT_ID(N'dbo.BookingPayments'))
   AND COL_LENGTH('dbo.BookingPayments', 'PaymentType') IS NOT NULL
    ALTER TABLE dbo.BookingPayments WITH NOCHECK ADD CONSTRAINT CK_BookingPayments_PaymentType CHECK (PaymentType IN ('Advance','BookingPayment','BalancePayment','Refund','Deposit','Adjustment'));
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_BookingPayments_PaymentDirection' AND parent_object_id = OBJECT_ID(N'dbo.BookingPayments'))
   AND COL_LENGTH('dbo.BookingPayments', 'PaymentDirection') IS NOT NULL
    ALTER TABLE dbo.BookingPayments WITH NOCHECK ADD CONSTRAINT CK_BookingPayments_PaymentDirection CHECK (PaymentDirection IN ('In','Out'));
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_BookingPayments_PaymentAmount' AND parent_object_id = OBJECT_ID(N'dbo.BookingPayments'))
   AND COL_LENGTH('dbo.BookingPayments', 'PaymentAmount') IS NOT NULL
    ALTER TABLE dbo.BookingPayments WITH NOCHECK ADD CONSTRAINT CK_BookingPayments_PaymentAmount CHECK (PaymentAmount > 0);
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_BookingPayments_PaymentStatus' AND parent_object_id = OBJECT_ID(N'dbo.BookingPayments'))
   AND COL_LENGTH('dbo.BookingPayments', 'PaymentStatus') IS NOT NULL
    ALTER TABLE dbo.BookingPayments WITH NOCHECK ADD CONSTRAINT CK_BookingPayments_PaymentStatus CHECK (PaymentStatus IN ('Pending','Success','Failed','Cancelled','Refunded'));
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_BookingPayments_PaymentMode' AND parent_object_id = OBJECT_ID(N'dbo.BookingPayments'))
   AND COL_LENGTH('dbo.BookingPayments', 'PaymentMode') IS NOT NULL
    ALTER TABLE dbo.BookingPayments WITH NOCHECK ADD CONSTRAINT CK_BookingPayments_PaymentMode CHECK (PaymentMode IN ('Cash','Card','UPI','BankTransfer','PaymentGateway','PayAtHotel','CorporateCredit','TravelAgentCredit'));
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_BookingPayments_Hotel_ReceiptNumber' AND object_id = OBJECT_ID(N'dbo.BookingPayments'))
    CREATE UNIQUE INDEX UX_BookingPayments_Hotel_ReceiptNumber ON dbo.BookingPayments (HotelId, ReceiptNumber) WHERE ReceiptNumber IS NOT NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BookingPayments_BookingId' AND object_id = OBJECT_ID(N'dbo.BookingPayments'))
    CREATE INDEX IX_BookingPayments_BookingId ON dbo.BookingPayments (BookingId, PaymentStatus);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BookingPayments_Hotel_Date' AND object_id = OBJECT_ID(N'dbo.BookingPayments'))
   AND COL_LENGTH('dbo.BookingPayments', 'HotelId') IS NOT NULL
   AND COL_LENGTH('dbo.BookingPayments', 'CreatedOnUtc') IS NOT NULL
   AND COL_LENGTH('dbo.BookingPayments', 'PaymentStatus') IS NOT NULL
    CREATE INDEX IX_BookingPayments_Hotel_Date ON dbo.BookingPayments (HotelId, CreatedOnUtc, PaymentStatus);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BookingPayments_Method' AND object_id = OBJECT_ID(N'dbo.BookingPayments'))
   AND COL_LENGTH('dbo.BookingPayments', 'PaymentMethodId') IS NOT NULL
   AND COL_LENGTH('dbo.BookingPayments', 'PaymentStatus') IS NOT NULL
    CREATE INDEX IX_BookingPayments_Method ON dbo.BookingPayments (PaymentMethodId, PaymentStatus);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BookingPayments_TransactionReference' AND object_id = OBJECT_ID(N'dbo.BookingPayments'))
   AND COL_LENGTH('dbo.BookingPayments', 'TransactionReference') IS NOT NULL
    CREATE INDEX IX_BookingPayments_TransactionReference ON dbo.BookingPayments (TransactionReference) WHERE TransactionReference IS NOT NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Bookings_Hotel_PaymentStatus' AND object_id = OBJECT_ID(N'dbo.Bookings'))
   AND COL_LENGTH('dbo.Bookings', 'HotelId') IS NOT NULL
   AND COL_LENGTH('dbo.Bookings', 'PaymentStatus') IS NOT NULL
   AND COL_LENGTH('dbo.Bookings', 'BookingStatus') IS NOT NULL
   AND COL_LENGTH('dbo.Bookings', 'IsDeleted') IS NOT NULL
    CREATE INDEX IX_Bookings_Hotel_PaymentStatus ON dbo.Bookings (HotelId, PaymentStatus, BookingStatus, IsDeleted);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Bookings_Hotel_Balance' AND object_id = OBJECT_ID(N'dbo.Bookings'))
   AND COL_LENGTH('dbo.Bookings', 'HotelId') IS NOT NULL
   AND COL_LENGTH('dbo.Bookings', 'BalanceAmount') IS NOT NULL
   AND COL_LENGTH('dbo.Bookings', 'PaymentStatus') IS NOT NULL
   AND COL_LENGTH('dbo.Bookings', 'IsDeleted') IS NOT NULL
    CREATE INDEX IX_Bookings_Hotel_Balance ON dbo.Bookings (HotelId, BalanceAmount, PaymentStatus) WHERE IsDeleted = 0;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Bookings_Hotel_RefundDue' AND object_id = OBJECT_ID(N'dbo.Bookings'))
   AND COL_LENGTH('dbo.Bookings', 'HotelId') IS NOT NULL
   AND COL_LENGTH('dbo.Bookings', 'RefundDueAmount') IS NOT NULL
   AND COL_LENGTH('dbo.Bookings', 'PaymentStatus') IS NOT NULL
   AND COL_LENGTH('dbo.Bookings', 'IsDeleted') IS NOT NULL
    CREATE INDEX IX_Bookings_Hotel_RefundDue ON dbo.Bookings (HotelId, RefundDueAmount, PaymentStatus) WHERE IsDeleted = 0;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Bookings_Arrivals' AND object_id = OBJECT_ID(N'dbo.Bookings'))
   AND COL_LENGTH('dbo.Bookings', 'HotelId') IS NOT NULL
   AND COL_LENGTH('dbo.Bookings', 'CheckInDate') IS NOT NULL
   AND COL_LENGTH('dbo.Bookings', 'BookingStatus') IS NOT NULL
   AND COL_LENGTH('dbo.Bookings', 'PaymentStatus') IS NOT NULL
   AND COL_LENGTH('dbo.Bookings', 'IsDeleted') IS NOT NULL
    CREATE INDEX IX_Bookings_Arrivals ON dbo.Bookings (HotelId, CheckInDate, BookingStatus, PaymentStatus, IsDeleted);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Bookings_InHouse' AND object_id = OBJECT_ID(N'dbo.Bookings'))
   AND COL_LENGTH('dbo.Bookings', 'HotelId') IS NOT NULL
   AND COL_LENGTH('dbo.Bookings', 'BookingStatus') IS NOT NULL
   AND COL_LENGTH('dbo.Bookings', 'CheckInDate') IS NOT NULL
   AND COL_LENGTH('dbo.Bookings', 'CheckoutDate') IS NOT NULL
   AND COL_LENGTH('dbo.Bookings', 'IsDeleted') IS NOT NULL
    CREATE INDEX IX_Bookings_InHouse ON dbo.Bookings (HotelId, BookingStatus, CheckInDate, CheckoutDate, IsDeleted);
GO
IF OBJECT_ID(N'dbo.Rooms', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Rooms_AssignmentSearch' AND object_id = OBJECT_ID(N'dbo.Rooms'))
   AND COL_LENGTH('dbo.Rooms', 'HotelId') IS NOT NULL
   AND COL_LENGTH('dbo.Rooms', 'RoomTypeId') IS NOT NULL
   AND COL_LENGTH('dbo.Rooms', 'OperationalStatus') IS NOT NULL
   AND COL_LENGTH('dbo.Rooms', 'OccupancyStatus') IS NOT NULL
   AND COL_LENGTH('dbo.Rooms', 'HousekeepingStatus') IS NOT NULL
   AND COL_LENGTH('dbo.Rooms', 'MaintenanceStatus') IS NOT NULL
   AND COL_LENGTH('dbo.Rooms', 'IsAvailableForBooking') IS NOT NULL
    CREATE INDEX IX_Rooms_AssignmentSearch ON dbo.Rooms
    (
        HotelId,
        RoomTypeId,
        OperationalStatus,
        OccupancyStatus,
        HousekeepingStatus,
        MaintenanceStatus,
        IsAvailableForBooking
    );
GO

IF OBJECT_ID(N'dbo.BookingCancellations', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.BookingCancellations
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_BookingCancellations_Id DEFAULT NEWSEQUENTIALID(),
        BookingId UNIQUEIDENTIFIER NOT NULL,
        HotelId UNIQUEIDENTIFIER NOT NULL,
        CancellationPolicyId INT NULL,
        CancelledBy UNIQUEIDENTIFIER NULL,
        CancelledOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_BookingCancellations_CancelledOnUtc DEFAULT SYSUTCDATETIME(),
        CancellationReason NVARCHAR(500) NOT NULL,
        CancellationRemarks NVARCHAR(1000) NULL,
        GrandTotalAmount DECIMAL(18,2) NOT NULL,
        PaidAmount DECIMAL(18,2) NOT NULL,
        CancellationCharge DECIMAL(18,2) NOT NULL,
        RefundDueAmount DECIMAL(18,2) NOT NULL,
        BalanceToCollect DECIMAL(18,2) NOT NULL,
        InventoryReleased BIT NOT NULL CONSTRAINT DF_BookingCancellations_InventoryReleased DEFAULT 0,
        Status NVARCHAR(30) NOT NULL CONSTRAINT DF_BookingCancellations_Status DEFAULT 'Active',
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_BookingCancellations_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_BookingCancellations PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_BookingCancellations_Amounts CHECK (GrandTotalAmount >= 0 AND PaidAmount >= 0 AND CancellationCharge >= 0 AND RefundDueAmount >= 0 AND BalanceToCollect >= 0),
        CONSTRAINT CK_BookingCancellations_Status CHECK (Status IN ('Active','Voided'))
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BookingCancellations_BookingId' AND object_id = OBJECT_ID(N'dbo.BookingCancellations'))
    CREATE INDEX IX_BookingCancellations_BookingId ON dbo.BookingCancellations (BookingId, Status);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BookingCancellations_HotelId_CancelledOnUtc' AND object_id = OBJECT_ID(N'dbo.BookingCancellations'))
    CREATE INDEX IX_BookingCancellations_HotelId_CancelledOnUtc ON dbo.BookingCancellations (HotelId, CancelledOnUtc, Status);
GO

IF OBJECT_ID(N'dbo.BookingNoShows', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.BookingNoShows
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_BookingNoShows_Id DEFAULT NEWSEQUENTIALID(),
        BookingId UNIQUEIDENTIFIER NOT NULL,
        HotelId UNIQUEIDENTIFIER NOT NULL,
        NoShowPolicyId INT NULL,
        MarkedBy UNIQUEIDENTIFIER NULL,
        MarkedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_BookingNoShows_MarkedOnUtc DEFAULT SYSUTCDATETIME(),
        NoShowReason NVARCHAR(500) NOT NULL,
        NoShowRemarks NVARCHAR(1000) NULL,
        GrandTotalAmount DECIMAL(18,2) NOT NULL,
        PaidAmount DECIMAL(18,2) NOT NULL,
        NoShowCharge DECIMAL(18,2) NOT NULL,
        RefundDueAmount DECIMAL(18,2) NOT NULL,
        BalanceToCollect DECIMAL(18,2) NOT NULL,
        InventoryReleased BIT NOT NULL CONSTRAINT DF_BookingNoShows_InventoryReleased DEFAULT 0,
        Status NVARCHAR(30) NOT NULL CONSTRAINT DF_BookingNoShows_Status DEFAULT 'Active',
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_BookingNoShows_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_BookingNoShows PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_BookingNoShows_Amounts CHECK (GrandTotalAmount >= 0 AND PaidAmount >= 0 AND NoShowCharge >= 0 AND RefundDueAmount >= 0 AND BalanceToCollect >= 0),
        CONSTRAINT CK_BookingNoShows_Status CHECK (Status IN ('Active','Voided'))
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BookingNoShows_BookingId' AND object_id = OBJECT_ID(N'dbo.BookingNoShows'))
    CREATE INDEX IX_BookingNoShows_BookingId ON dbo.BookingNoShows (BookingId, Status);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BookingNoShows_HotelId_MarkedOnUtc' AND object_id = OBJECT_ID(N'dbo.BookingNoShows'))
    CREATE INDEX IX_BookingNoShows_HotelId_MarkedOnUtc ON dbo.BookingNoShows (HotelId, MarkedOnUtc, Status);
GO

IF OBJECT_ID(N'dbo.BookingStatusHistories', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.BookingStatusHistories
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_BookingStatusHistories_CompanyId DEFAULT NEWSEQUENTIALID(),
        BookingId UNIQUEIDENTIFIER NOT NULL,
        FromStatus NVARCHAR(30) NULL,
        ToStatus NVARCHAR(30) NOT NULL,
        Reason NVARCHAR(250) NULL,
        Remarks NVARCHAR(1000) NULL,
        ChangedBy UNIQUEIDENTIFIER NULL,
        ChangedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_BookingStatusHistories_ChangedOnUtc DEFAULT SYSUTCDATETIME(),
        SourceAction NVARCHAR(50) NULL,
        CONSTRAINT PK_BookingStatusHistories PRIMARY KEY CLUSTERED (Id)
    );
END
ELSE
BEGIN
    IF COL_LENGTH('dbo.BookingStatusHistories', 'Id') IS NULL ALTER TABLE dbo.BookingStatusHistories ADD Id UNIQUEIDENTIFIER NULL CONSTRAINT DF_BookingStatusHistories_CompanyId DEFAULT NEWSEQUENTIALID();
    IF COL_LENGTH('dbo.BookingStatusHistories', 'FromStatus') IS NULL ALTER TABLE dbo.BookingStatusHistories ADD FromStatus NVARCHAR(30) NULL;
    IF COL_LENGTH('dbo.BookingStatusHistories', 'ToStatus') IS NULL ALTER TABLE dbo.BookingStatusHistories ADD ToStatus NVARCHAR(30) NULL;
    IF COL_LENGTH('dbo.BookingStatusHistories', 'OldStatus') IS NOT NULL
        EXEC(N'UPDATE dbo.BookingStatusHistories SET FromStatus = COALESCE(FromStatus, OldStatus) WHERE FromStatus IS NULL;');
    IF COL_LENGTH('dbo.BookingStatusHistories', 'NewStatus') IS NOT NULL
        EXEC(N'UPDATE dbo.BookingStatusHistories SET ToStatus = COALESCE(ToStatus, NewStatus) WHERE ToStatus IS NULL;');
    EXEC(N'UPDATE dbo.BookingStatusHistories SET ToStatus = COALESCE(ToStatus, N''Unknown'') WHERE ToStatus IS NULL;');
    ALTER TABLE dbo.BookingStatusHistories ALTER COLUMN FromStatus NVARCHAR(30) NULL;
    ALTER TABLE dbo.BookingStatusHistories ALTER COLUMN ToStatus NVARCHAR(30) NOT NULL;
    IF COL_LENGTH('dbo.BookingStatusHistories', 'OldStatus') IS NOT NULL ALTER TABLE dbo.BookingStatusHistories DROP COLUMN OldStatus;
    IF COL_LENGTH('dbo.BookingStatusHistories', 'NewStatus') IS NOT NULL ALTER TABLE dbo.BookingStatusHistories DROP COLUMN NewStatus;
    IF COL_LENGTH('dbo.BookingStatusHistories', 'Reason') IS NULL ALTER TABLE dbo.BookingStatusHistories ADD Reason NVARCHAR(250) NULL;
    IF COL_LENGTH('dbo.BookingStatusHistories', 'SourceAction') IS NULL ALTER TABLE dbo.BookingStatusHistories ADD SourceAction NVARCHAR(50) NULL;
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BookingStatusHistories_BookingId' AND object_id = OBJECT_ID(N'dbo.BookingStatusHistories'))
    CREATE INDEX IX_BookingStatusHistories_BookingId ON dbo.BookingStatusHistories (BookingId, ChangedOnUtc);
GO

IF OBJECT_ID(N'dbo.RoomInventories', N'U') IS NOT NULL
BEGIN
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_RoomInventories_Hotel_RoomType_Date' AND object_id = OBJECT_ID(N'dbo.RoomInventories'))
        CREATE UNIQUE INDEX UX_RoomInventories_Hotel_RoomType_Date ON dbo.RoomInventories (HotelId, RoomTypeId, InventoryDate);

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_RoomInventories_AvailabilitySearch' AND object_id = OBJECT_ID(N'dbo.RoomInventories'))
        CREATE INDEX IX_RoomInventories_AvailabilitySearch ON dbo.RoomInventories (HotelId, RoomTypeId, InventoryDate, StopSell, Status);
END
GO

IF OBJECT_ID(N'dbo.HotelNumberSequences', N'U') IS NOT NULL
BEGIN
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_HotelNumberSequences_Hotel_Status' AND object_id = OBJECT_ID(N'dbo.HotelNumberSequences'))
        CREATE INDEX IX_HotelNumberSequences_Hotel_Status ON dbo.HotelNumberSequences (HotelId, Status);
END
GO

IF OBJECT_ID(N'dbo.ChargeTypes', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ChargeTypes
    (
        Id INT IDENTITY(1,1) NOT NULL,
        ChargeTypeCode NVARCHAR(30) NOT NULL,
        ChargeTypeName NVARCHAR(100) NOT NULL,
        ChargeCategory NVARCHAR(50) NOT NULL,
        DefaultTaxProfileId INT NULL,
        DefaultRate DECIMAL(18,2) NULL,
        IsTaxable BIT NOT NULL CONSTRAINT DF_ChargeTypes_IsTaxable DEFAULT 1,
        AllowManualRate BIT NOT NULL CONSTRAINT DF_ChargeTypes_AllowManualRate DEFAULT 1,
        RequiresQuantity BIT NOT NULL CONSTRAINT DF_ChargeTypes_RequiresQuantity DEFAULT 1,
        IsRefundable BIT NOT NULL CONSTRAINT DF_ChargeTypes_IsRefundable DEFAULT 0,
        DisplayOrder INT NOT NULL CONSTRAINT DF_ChargeTypes_DisplayOrder DEFAULT 0,
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_ChargeTypes_Status DEFAULT 'Active',
        Description NVARCHAR(500) NULL,
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_ChargeTypes_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        CONSTRAINT PK_ChargeTypes PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT UQ_ChargeTypes_Code UNIQUE (ChargeTypeCode),
        CONSTRAINT CK_ChargeTypes_Category CHECK (ChargeCategory IN ('Room','FoodAndBeverage','Laundry','MiniBar','Transport','Spa','Parking','Damage','Service','Adjustment','Other')),
        CONSTRAINT CK_ChargeTypes_Status CHECK (Status IN ('Active','Inactive'))
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ChargeTypes_Category_Status' AND object_id = OBJECT_ID(N'dbo.ChargeTypes'))
    CREATE INDEX IX_ChargeTypes_Category_Status ON dbo.ChargeTypes (ChargeCategory, Status);
GO
MERGE dbo.ChargeTypes AS target
USING (VALUES
    (N'ROOM_SERVICE', N'Room Service', N'Service', 1),
    (N'RESTAURANT', N'Restaurant', N'FoodAndBeverage', 2),
    (N'LAUNDRY', N'Laundry', N'Laundry', 3),
    (N'MINIBAR', N'Mini Bar', N'MiniBar', 4),
    (N'SPA', N'Spa', N'Spa', 5),
    (N'AIRPORT_PICKUP', N'Airport Pickup', N'Transport', 6),
    (N'AIRPORT_DROP', N'Airport Drop', N'Transport', 7),
    (N'EXTRA_BED', N'Extra Bed', N'Room', 8),
    (N'LATE_CHECKOUT', N'Late Checkout', N'Room', 9),
    (N'EARLY_CHECKIN', N'Early Check-in', N'Room', 10),
    (N'PARKING', N'Parking', N'Parking', 11),
    (N'ROOM_DAMAGE', N'Room Damage', N'Damage', 12),
    (N'TELEPHONE', N'Telephone', N'Service', 13),
    (N'MISC', N'Miscellaneous', N'Other', 99)
) AS source (ChargeTypeCode, ChargeTypeName, ChargeCategory, DisplayOrder)
ON target.ChargeTypeCode = source.ChargeTypeCode
WHEN NOT MATCHED THEN
    INSERT (ChargeTypeCode, ChargeTypeName, ChargeCategory, DisplayOrder, Status)
    VALUES (source.ChargeTypeCode, source.ChargeTypeName, source.ChargeCategory, source.DisplayOrder, N'Active');
GO

IF OBJECT_ID(N'dbo.GuestFolios', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.GuestFolios
    (
        FolioId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_GuestFolios_FolioId DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NOT NULL,
        BookingId UNIQUEIDENTIFIER NOT NULL,
        PrimaryGuestId UNIQUEIDENTIFIER NULL,
        FolioNumber NVARCHAR(50) NOT NULL,
        FolioType NVARCHAR(30) NOT NULL CONSTRAINT DF_GuestFolios_FolioType DEFAULT 'Main',
        BillingName NVARCHAR(250) NULL,
        CurrencyCode CHAR(3) NOT NULL,
        OpenedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_GuestFolios_OpenedOnUtc DEFAULT SYSUTCDATETIME(),
        ClosedOnUtc DATETIME2(7) NULL,
        TotalRoomChargeAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_GuestFolios_TotalRoomChargeAmount DEFAULT 0,
        TotalExtraChargeAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_GuestFolios_TotalExtraChargeAmount DEFAULT 0,
        TotalTaxAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_GuestFolios_TotalTaxAmount DEFAULT 0,
        TotalDiscountAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_GuestFolios_TotalDiscountAmount DEFAULT 0,
        TotalChargeAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_GuestFolios_TotalChargeAmount DEFAULT 0,
        TotalPaymentAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_GuestFolios_TotalPaymentAmount DEFAULT 0,
        BalanceAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_GuestFolios_BalanceAmount DEFAULT 0,
        FolioStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_GuestFolios_FolioStatus DEFAULT 'Open',
        Remarks NVARCHAR(1000) NULL,
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_GuestFolios_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_GuestFolios PRIMARY KEY CLUSTERED (FolioId),
        CONSTRAINT CK_GuestFolios_FolioType CHECK (FolioType IN ('Main','Guest','Company','Extras')),
        CONSTRAINT CK_GuestFolios_Status CHECK (FolioStatus IN ('Open','Closed','Voided','Transferred')),
        CONSTRAINT CK_GuestFolios_Amounts CHECK (TotalRoomChargeAmount >= 0 AND TotalExtraChargeAmount >= 0 AND TotalTaxAmount >= 0 AND TotalDiscountAmount >= 0 AND TotalChargeAmount >= 0 AND TotalPaymentAmount >= 0 AND BalanceAmount >= 0)
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_GuestFolios_Hotel_FolioNumber' AND object_id = OBJECT_ID(N'dbo.GuestFolios'))
    CREATE UNIQUE INDEX UX_GuestFolios_Hotel_FolioNumber ON dbo.GuestFolios (HotelId, FolioNumber);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_GuestFolios_Booking_Main_Open' AND object_id = OBJECT_ID(N'dbo.GuestFolios'))
    CREATE UNIQUE INDEX UX_GuestFolios_Booking_Main_Open ON dbo.GuestFolios (BookingId) WHERE FolioType = 'Main' AND FolioStatus = 'Open';
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_GuestFolios_Hotel_Status' AND object_id = OBJECT_ID(N'dbo.GuestFolios'))
    CREATE INDEX IX_GuestFolios_Hotel_Status ON dbo.GuestFolios (HotelId, FolioStatus);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_GuestFolios_BookingId' AND object_id = OBJECT_ID(N'dbo.GuestFolios'))
    CREATE INDEX IX_GuestFolios_BookingId ON dbo.GuestFolios (BookingId);
GO

IF OBJECT_ID(N'dbo.FolioCharges', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.FolioCharges
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_FolioCharges_Id DEFAULT NEWSEQUENTIALID(),
        FolioId UNIQUEIDENTIFIER NOT NULL,
        BookingId UNIQUEIDENTIFIER NOT NULL,
        HotelId UNIQUEIDENTIFIER NOT NULL,
        RoomId UNIQUEIDENTIFIER NULL,
        GuestId UNIQUEIDENTIFIER NULL,
        ChargeTypeId INT NOT NULL,
        TaxProfileId INT NULL,
        ChargeDateUtc DATETIME2(7) NOT NULL CONSTRAINT DF_FolioCharges_ChargeDateUtc DEFAULT SYSUTCDATETIME(),
        ServiceDate DATE NULL,
        Description NVARCHAR(500) NOT NULL,
        Quantity DECIMAL(10,2) NOT NULL CONSTRAINT DF_FolioCharges_Quantity DEFAULT 1,
        UnitAmount DECIMAL(18,2) NOT NULL,
        GrossAmount DECIMAL(18,2) NOT NULL,
        DiscountAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_FolioCharges_DiscountAmount DEFAULT 0,
        TaxPercentage DECIMAL(7,4) NOT NULL CONSTRAINT DF_FolioCharges_TaxPercentage DEFAULT 0,
        TaxAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_FolioCharges_TaxAmount DEFAULT 0,
        NetAmount DECIMAL(18,2) NOT NULL,
        ChargeSource NVARCHAR(30) NOT NULL CONSTRAINT DF_FolioCharges_ChargeSource DEFAULT 'Manual',
        SourceReferenceNumber NVARCHAR(100) NULL,
        ChargeStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_FolioCharges_ChargeStatus DEFAULT 'Posted',
        ParentChargeId UNIQUEIDENTIFIER NULL,
        VoidReason NVARCHAR(500) NULL,
        VoidedBy UNIQUEIDENTIFIER NULL,
        VoidedOnUtc DATETIME2(7) NULL,
        PostedBy UNIQUEIDENTIFIER NULL,
        PostedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_FolioCharges_PostedOnUtc DEFAULT SYSUTCDATETIME(),
        Remarks NVARCHAR(1000) NULL,
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_FolioCharges_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_FolioCharges PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_FolioCharges_GuestFolios FOREIGN KEY (FolioId) REFERENCES dbo.GuestFolios (FolioId),
        CONSTRAINT FK_FolioCharges_ChargeTypes FOREIGN KEY (ChargeTypeId) REFERENCES dbo.ChargeTypes (Id),
        CONSTRAINT FK_FolioCharges_ParentCharge FOREIGN KEY (ParentChargeId) REFERENCES dbo.FolioCharges (Id),
        CONSTRAINT CK_FolioCharges_Amounts CHECK (Quantity > 0 AND UnitAmount >= 0 AND GrossAmount >= 0 AND DiscountAmount >= 0 AND TaxPercentage >= 0 AND TaxAmount >= 0 AND NetAmount >= 0),
        CONSTRAINT CK_FolioCharges_Source CHECK (ChargeSource IN ('Manual','POS','Laundry','MiniBar','Restaurant','RoomService','Spa','Transport','System','NightAudit')),
        CONSTRAINT CK_FolioCharges_Status CHECK (ChargeStatus IN ('Posted','Voided','Reversed','Transferred'))
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_FolioCharges_FolioId' AND object_id = OBJECT_ID(N'dbo.FolioCharges'))
    CREATE INDEX IX_FolioCharges_FolioId ON dbo.FolioCharges (FolioId, ChargeStatus);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_FolioCharges_BookingId' AND object_id = OBJECT_ID(N'dbo.FolioCharges'))
    CREATE INDEX IX_FolioCharges_BookingId ON dbo.FolioCharges (BookingId, ChargeStatus);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_FolioCharges_Hotel_Date' AND object_id = OBJECT_ID(N'dbo.FolioCharges'))
    CREATE INDEX IX_FolioCharges_Hotel_Date ON dbo.FolioCharges (HotelId, ChargeDateUtc, ChargeStatus);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_FolioCharges_ChargeType' AND object_id = OBJECT_ID(N'dbo.FolioCharges'))
    CREATE INDEX IX_FolioCharges_ChargeType ON dbo.FolioCharges (ChargeTypeId, ChargeStatus);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_FolioCharges_SourceReference' AND object_id = OBJECT_ID(N'dbo.FolioCharges'))
    CREATE INDEX IX_FolioCharges_SourceReference ON dbo.FolioCharges (SourceReferenceNumber) WHERE SourceReferenceNumber IS NOT NULL;
GO

IF OBJECT_ID(N'dbo.Invoices', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Invoices
    (
        InvoiceId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_Invoices_InvoiceId DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NOT NULL,
        BookingId UNIQUEIDENTIFIER NOT NULL,
        FolioId UNIQUEIDENTIFIER NOT NULL,
        InvoiceNumber NVARCHAR(50) NOT NULL,
        InvoiceType NVARCHAR(30) NOT NULL CONSTRAINT DF_Invoices_InvoiceType DEFAULT 'TaxInvoice',
        InvoiceDateUtc DATETIME2(7) NOT NULL CONSTRAINT DF_Invoices_InvoiceDateUtc DEFAULT SYSUTCDATETIME(),
        BillingTo NVARCHAR(30) NOT NULL CONSTRAINT DF_Invoices_BillingTo DEFAULT 'Guest',
        BillingName NVARCHAR(250) NOT NULL,
        BillingEmail NVARCHAR(254) NULL,
        BillingPhone NVARCHAR(30) NULL,
        BillingAddress NVARCHAR(1000) NULL,
        TaxRegistrationNumber NVARCHAR(80) NULL,
        PlaceOfSupply NVARCHAR(100) NULL,
        CurrencyCode NVARCHAR(10) NOT NULL,
        SubTotalAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_Invoices_SubTotalAmount DEFAULT 0,
        DiscountAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_Invoices_DiscountAmount DEFAULT 0,
        TaxableAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_Invoices_TaxableAmount DEFAULT 0,
        TaxAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_Invoices_TaxAmount DEFAULT 0,
        RoundOffAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_Invoices_RoundOffAmount DEFAULT 0,
        GrandTotalAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_Invoices_GrandTotalAmount DEFAULT 0,
        PaidAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_Invoices_PaidAmount DEFAULT 0,
        BalanceAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_Invoices_BalanceAmount DEFAULT 0,
        InvoiceStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_Invoices_InvoiceStatus DEFAULT 'Issued',
        Notes NVARCHAR(1000) NULL,
        FooterText NVARCHAR(1000) NULL,
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_Invoices_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_Invoices PRIMARY KEY CLUSTERED (InvoiceId),
        CONSTRAINT FK_Invoices_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT FK_Invoices_Bookings FOREIGN KEY (BookingId) REFERENCES dbo.Bookings (BookingId),
        CONSTRAINT FK_Invoices_GuestFolios FOREIGN KEY (FolioId) REFERENCES dbo.GuestFolios (FolioId),
        CONSTRAINT FK_Invoices_Currency FOREIGN KEY (CurrencyCode) REFERENCES dbo.Currencies (CurrencyCode),
        CONSTRAINT CK_Invoices_InvoiceType CHECK (InvoiceType IN ('TaxInvoice','BillOfSupply','Proforma')),
        CONSTRAINT CK_Invoices_BillingTo CHECK (BillingTo IN ('Guest','Corporate','TravelAgent','OTA','Company')),
        CONSTRAINT CK_Invoices_Status CHECK (InvoiceStatus IN ('Draft','Issued','Paid','PartiallyPaid','Cancelled','Voided')),
        CONSTRAINT CK_Invoices_Amounts CHECK
        (
            SubTotalAmount >= 0 AND DiscountAmount >= 0 AND TaxableAmount >= 0 AND TaxAmount >= 0
            AND GrandTotalAmount >= 0 AND PaidAmount >= 0 AND BalanceAmount >= 0
        )
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Invoices_Hotel_InvoiceNumber' AND object_id = OBJECT_ID(N'dbo.Invoices'))
    CREATE UNIQUE INDEX UX_Invoices_Hotel_InvoiceNumber ON dbo.Invoices (HotelId, InvoiceNumber);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Invoices_BookingId' AND object_id = OBJECT_ID(N'dbo.Invoices'))
    CREATE INDEX IX_Invoices_BookingId ON dbo.Invoices (BookingId);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Invoices_FolioId' AND object_id = OBJECT_ID(N'dbo.Invoices'))
    CREATE INDEX IX_Invoices_FolioId ON dbo.Invoices (FolioId);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Invoices_Hotel_Date_Status' AND object_id = OBJECT_ID(N'dbo.Invoices'))
    CREATE INDEX IX_Invoices_Hotel_Date_Status ON dbo.Invoices (HotelId, InvoiceDateUtc, InvoiceStatus);
GO

IF OBJECT_ID(N'dbo.InvoiceLines', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.InvoiceLines
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_InvoiceLines_Id DEFAULT NEWSEQUENTIALID(),
        InvoiceId UNIQUEIDENTIFIER NOT NULL,
        HotelId UNIQUEIDENTIFIER NOT NULL,
        BookingId UNIQUEIDENTIFIER NOT NULL,
        BookingDailyRateId UNIQUEIDENTIFIER NULL,
        FolioChargeId UNIQUEIDENTIFIER NULL,
        LineType NVARCHAR(30) NOT NULL,
        ServiceDate DATE NULL,
        Description NVARCHAR(500) NOT NULL,
        Quantity DECIMAL(10,2) NOT NULL CONSTRAINT DF_InvoiceLines_Quantity DEFAULT 1,
        UnitAmount DECIMAL(18,2) NOT NULL,
        GrossAmount DECIMAL(18,2) NOT NULL,
        DiscountAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_InvoiceLines_DiscountAmount DEFAULT 0,
        TaxProfileId INT NULL,
        TaxPercentage DECIMAL(7,4) NOT NULL CONSTRAINT DF_InvoiceLines_TaxPercentage DEFAULT 0,
        TaxAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_InvoiceLines_TaxAmount DEFAULT 0,
        NetAmount DECIMAL(18,2) NOT NULL,
        DisplayOrder INT NOT NULL CONSTRAINT DF_InvoiceLines_DisplayOrder DEFAULT 0,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_InvoiceLines_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_InvoiceLines PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_InvoiceLines_Invoices FOREIGN KEY (InvoiceId) REFERENCES dbo.Invoices (InvoiceId) ON DELETE CASCADE,
        CONSTRAINT FK_InvoiceLines_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT FK_InvoiceLines_Bookings FOREIGN KEY (BookingId) REFERENCES dbo.Bookings (BookingId),
        CONSTRAINT FK_InvoiceLines_BookingDailyRates FOREIGN KEY (BookingDailyRateId) REFERENCES dbo.BookingDailyRates (BookingDailyRateId),
        CONSTRAINT FK_InvoiceLines_FolioCharges FOREIGN KEY (FolioChargeId) REFERENCES dbo.FolioCharges (Id),
        CONSTRAINT FK_InvoiceLines_TaxProfiles FOREIGN KEY (TaxProfileId) REFERENCES dbo.TaxProfiles (Id),
        CONSTRAINT CK_InvoiceLines_LineType CHECK (LineType IN ('RoomCharge','ExtraCharge','Discount','Adjustment','RoundOff')),
        CONSTRAINT CK_InvoiceLines_Amounts CHECK
        (
            Quantity > 0 AND UnitAmount >= 0 AND GrossAmount >= 0 AND DiscountAmount >= 0
            AND TaxPercentage >= 0 AND TaxAmount >= 0 AND NetAmount >= 0
        )
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_InvoiceLines_InvoiceId' AND object_id = OBJECT_ID(N'dbo.InvoiceLines'))
    CREATE INDEX IX_InvoiceLines_InvoiceId ON dbo.InvoiceLines (InvoiceId);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_InvoiceLines_BookingId' AND object_id = OBJECT_ID(N'dbo.InvoiceLines'))
    CREATE INDEX IX_InvoiceLines_BookingId ON dbo.InvoiceLines (BookingId);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_InvoiceLines_LineType' AND object_id = OBJECT_ID(N'dbo.InvoiceLines'))
    CREATE INDEX IX_InvoiceLines_LineType ON dbo.InvoiceLines (LineType);
GO

IF OBJECT_ID(N'dbo.InvoiceTaxBreakdowns', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.InvoiceTaxBreakdowns
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_InvoiceTaxBreakdowns_Id DEFAULT NEWSEQUENTIALID(),
        InvoiceId UNIQUEIDENTIFIER NOT NULL,
        TaxProfileId INT NULL,
        TaxName NVARCHAR(100) NOT NULL,
        TaxPercentage DECIMAL(7,4) NOT NULL,
        TaxableAmount DECIMAL(18,2) NOT NULL,
        TaxAmount DECIMAL(18,2) NOT NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_InvoiceTaxBreakdowns_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_InvoiceTaxBreakdowns PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_InvoiceTaxBreakdowns_Invoices FOREIGN KEY (InvoiceId) REFERENCES dbo.Invoices (InvoiceId) ON DELETE CASCADE,
        CONSTRAINT FK_InvoiceTaxBreakdowns_TaxProfiles FOREIGN KEY (TaxProfileId) REFERENCES dbo.TaxProfiles (Id),
        CONSTRAINT CK_InvoiceTaxBreakdowns_Amounts CHECK (TaxPercentage >= 0 AND TaxableAmount >= 0 AND TaxAmount >= 0)
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_InvoiceTaxBreakdowns_InvoiceId' AND object_id = OBJECT_ID(N'dbo.InvoiceTaxBreakdowns'))
    CREATE INDEX IX_InvoiceTaxBreakdowns_InvoiceId ON dbo.InvoiceTaxBreakdowns (InvoiceId);
GO

IF OBJECT_ID(N'dbo.CheckOutRecords', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CheckOutRecords
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_CheckOutRecords_Id DEFAULT NEWSEQUENTIALID(),
        BookingId UNIQUEIDENTIFIER NOT NULL,
        HotelId UNIQUEIDENTIFIER NOT NULL,
        FolioId UNIQUEIDENTIFIER NOT NULL,
        InvoiceId UNIQUEIDENTIFIER NULL,
        PrimaryGuestId UNIQUEIDENTIFIER NULL,
        ActualCheckoutOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_CheckOutRecords_ActualCheckoutOnUtc DEFAULT SYSUTCDATETIME(),
        CheckedOutBy UNIQUEIDENTIFIER NULL,
        BalanceSettled BIT NOT NULL CONSTRAINT DF_CheckOutRecords_BalanceSettled DEFAULT 1,
        BalanceAllowed BIT NOT NULL CONSTRAINT DF_CheckOutRecords_BalanceAllowed DEFAULT 0,
        BalanceAllowedBy UNIQUEIDENTIFIER NULL,
        BalanceAllowedReason NVARCHAR(500) NULL,
        RoomKeysReturned BIT NOT NULL CONSTRAINT DF_CheckOutRecords_RoomKeysReturned DEFAULT 0,
        MiniBarChecked BIT NOT NULL CONSTRAINT DF_CheckOutRecords_MiniBarChecked DEFAULT 0,
        HousekeepingNotified BIT NOT NULL CONSTRAINT DF_CheckOutRecords_HousekeepingNotified DEFAULT 1,
        Remarks NVARCHAR(1000) NULL,
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_CheckOutRecords_Status DEFAULT 'Active',
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_CheckOutRecords_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_CheckOutRecords PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_CheckOutRecords_Bookings FOREIGN KEY (BookingId) REFERENCES dbo.Bookings (BookingId),
        CONSTRAINT FK_CheckOutRecords_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT FK_CheckOutRecords_GuestFolios FOREIGN KEY (FolioId) REFERENCES dbo.GuestFolios (FolioId),
        CONSTRAINT FK_CheckOutRecords_Invoices FOREIGN KEY (InvoiceId) REFERENCES dbo.Invoices (InvoiceId),
        CONSTRAINT FK_CheckOutRecords_PrimaryGuests FOREIGN KEY (PrimaryGuestId) REFERENCES dbo.Guests (GuestId),
        CONSTRAINT FK_CheckOutRecords_CheckedOutBy FOREIGN KEY (CheckedOutBy) REFERENCES dbo.Users (UserId),
        CONSTRAINT FK_CheckOutRecords_BalanceAllowedBy FOREIGN KEY (BalanceAllowedBy) REFERENCES dbo.Users (UserId),
        CONSTRAINT CK_CheckOutRecords_Status CHECK (Status IN ('Active','Cancelled'))
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_CheckOutRecords_BookingId_Active' AND object_id = OBJECT_ID(N'dbo.CheckOutRecords'))
    CREATE UNIQUE INDEX UX_CheckOutRecords_BookingId_Active ON dbo.CheckOutRecords (BookingId) WHERE Status = 'Active';
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_CheckOutRecords_Hotel_Date' AND object_id = OBJECT_ID(N'dbo.CheckOutRecords'))
    CREATE INDEX IX_CheckOutRecords_Hotel_Date ON dbo.CheckOutRecords (HotelId, ActualCheckoutOnUtc);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Bookings_Departures' AND object_id = OBJECT_ID(N'dbo.Bookings'))
    CREATE INDEX IX_Bookings_Departures ON dbo.Bookings (HotelId, CheckoutDate, BookingStatus, PaymentStatus, IsDeleted);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_GuestFolios_Checkout' AND object_id = OBJECT_ID(N'dbo.GuestFolios'))
    CREATE INDEX IX_GuestFolios_Checkout ON dbo.GuestFolios (HotelId, BookingId, FolioStatus);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_RoomAssignments_Checkout' AND object_id = OBJECT_ID(N'dbo.BookingRoomAssignments'))
    CREATE INDEX IX_RoomAssignments_Checkout ON dbo.BookingRoomAssignments (BookingId, AssignmentStatus);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Rooms_Status_Checkout' AND object_id = OBJECT_ID(N'dbo.Rooms'))
    CREATE INDEX IX_Rooms_Status_Checkout ON dbo.Rooms (HotelId, OccupancyStatus, HousekeepingStatus, MaintenanceStatus, OperationalStatus);
GO

/*
    Checkout + Invoice deployment note:
    Each hotel must have an active dbo.HotelNumberSequences row with SequenceType = 'Invoice'
    before checkout is enabled in production. The checkout transaction locks that sequence row
    while issuing invoice numbers so invoice numbers remain unique per hotel.
*/

IF OBJECT_ID(N'dbo.HousekeepingTasks', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.HousekeepingTasks
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_HousekeepingTasks_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NOT NULL,
        RoomId UNIQUEIDENTIFIER NOT NULL,
        BookingId UNIQUEIDENTIFIER NULL,
        CheckOutRecordId UNIQUEIDENTIFIER NULL,
        TaskNumber NVARCHAR(50) NOT NULL,
        TaskType NVARCHAR(30) NOT NULL,
        Priority NVARCHAR(20) NOT NULL CONSTRAINT DF_HousekeepingTasks_Priority DEFAULT 'Normal',
        TaskStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_HousekeepingTasks_TaskStatus DEFAULT 'Pending',
        AssignedTo UNIQUEIDENTIFIER NULL,
        AssignedBy UNIQUEIDENTIFIER NULL,
        AssignedOnUtc DATETIME2(7) NULL,
        ScheduledDate DATE NULL,
        StartedOnUtc DATETIME2(7) NULL,
        CompletedOnUtc DATETIME2(7) NULL,
        InspectedBy UNIQUEIDENTIFIER NULL,
        InspectedOnUtc DATETIME2(7) NULL,
        FailureReason NVARCHAR(500) NULL,
        Remarks NVARCHAR(1000) NULL,
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_HousekeepingTasks_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_HousekeepingTasks PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_HousekeepingTasks_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT FK_HousekeepingTasks_Rooms FOREIGN KEY (RoomId) REFERENCES dbo.Rooms (RoomId),
        CONSTRAINT FK_HousekeepingTasks_Bookings FOREIGN KEY (BookingId) REFERENCES dbo.Bookings (BookingId),
        CONSTRAINT FK_HousekeepingTasks_CheckOutRecords FOREIGN KEY (CheckOutRecordId) REFERENCES dbo.CheckOutRecords (Id),
        CONSTRAINT FK_HousekeepingTasks_AssignedTo FOREIGN KEY (AssignedTo) REFERENCES dbo.Users (UserId),
        CONSTRAINT FK_HousekeepingTasks_AssignedBy FOREIGN KEY (AssignedBy) REFERENCES dbo.Users (UserId),
        CONSTRAINT FK_HousekeepingTasks_InspectedBy FOREIGN KEY (InspectedBy) REFERENCES dbo.Users (UserId),
        CONSTRAINT CK_HousekeepingTasks_TaskType CHECK (TaskType IN ('CheckoutCleaning','StayoverCleaning','DeepCleaning','Inspection','ReCleaning','ManualCleaning')),
        CONSTRAINT CK_HousekeepingTasks_Priority CHECK (Priority IN ('Low','Normal','High','Urgent')),
        CONSTRAINT CK_HousekeepingTasks_Status CHECK (TaskStatus IN ('Pending','Assigned','InProgress','Completed','InspectionPending','Inspected','FailedInspection','Cancelled'))
    );
END
GO
IF OBJECT_ID(N'dbo.HousekeepingTasks', N'U') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_HousekeepingTasks_Hotel_TaskNumber' AND object_id = OBJECT_ID(N'dbo.HousekeepingTasks'))
    CREATE UNIQUE INDEX UX_HousekeepingTasks_Hotel_TaskNumber ON dbo.HousekeepingTasks (HotelId, TaskNumber);
GO
IF OBJECT_ID(N'dbo.HousekeepingTasks', N'U') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_HousekeepingTasks_Hotel_Status' AND object_id = OBJECT_ID(N'dbo.HousekeepingTasks'))
    CREATE INDEX IX_HousekeepingTasks_Hotel_Status ON dbo.HousekeepingTasks (HotelId, TaskStatus, ScheduledDate);
GO
IF OBJECT_ID(N'dbo.HousekeepingTasks', N'U') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_HousekeepingTasks_Room' AND object_id = OBJECT_ID(N'dbo.HousekeepingTasks'))
    CREATE INDEX IX_HousekeepingTasks_Room ON dbo.HousekeepingTasks (RoomId, TaskStatus);
GO
IF OBJECT_ID(N'dbo.HousekeepingTasks', N'U') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_HousekeepingTasks_AssignedTo' AND object_id = OBJECT_ID(N'dbo.HousekeepingTasks'))
    CREATE INDEX IX_HousekeepingTasks_AssignedTo ON dbo.HousekeepingTasks (AssignedTo, TaskStatus, ScheduledDate);
GO

IF OBJECT_ID(N'dbo.MaintenanceRequests', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.MaintenanceRequests
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_MaintenanceRequests_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NOT NULL,
        RoomId UNIQUEIDENTIFIER NOT NULL,
        RequestNumber NVARCHAR(50) NOT NULL,
        IssueType NVARCHAR(50) NOT NULL,
        Priority NVARCHAR(20) NOT NULL CONSTRAINT DF_MaintenanceRequests_Priority DEFAULT 'Normal',
        Description NVARCHAR(1000) NOT NULL,
        ReportedBy UNIQUEIDENTIFIER NULL,
        ReportedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_MaintenanceRequests_ReportedOnUtc DEFAULT SYSUTCDATETIME(),
        AssignedTo UNIQUEIDENTIFIER NULL,
        AssignedBy UNIQUEIDENTIFIER NULL,
        AssignedOnUtc DATETIME2(7) NULL,
        StartedOnUtc DATETIME2(7) NULL,
        CompletedOnUtc DATETIME2(7) NULL,
        ExpectedCompletionOnUtc DATETIME2(7) NULL,
        ResolutionRemarks NVARCHAR(1000) NULL,
        RequestStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_MaintenanceRequests_RequestStatus DEFAULT 'Open',
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_MaintenanceRequests_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_MaintenanceRequests PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_MaintenanceRequests_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT FK_MaintenanceRequests_Rooms FOREIGN KEY (RoomId) REFERENCES dbo.Rooms (RoomId),
        CONSTRAINT FK_MaintenanceRequests_ReportedBy FOREIGN KEY (ReportedBy) REFERENCES dbo.Users (UserId),
        CONSTRAINT FK_MaintenanceRequests_AssignedTo FOREIGN KEY (AssignedTo) REFERENCES dbo.Users (UserId),
        CONSTRAINT FK_MaintenanceRequests_AssignedBy FOREIGN KEY (AssignedBy) REFERENCES dbo.Users (UserId),
        CONSTRAINT CK_MaintenanceRequests_Priority CHECK (Priority IN ('Low','Normal','High','Urgent')),
        CONSTRAINT CK_MaintenanceRequests_Status CHECK (RequestStatus IN ('Open','Assigned','InProgress','Completed','Cancelled','Reopened'))
    );
END
GO
IF OBJECT_ID(N'dbo.MaintenanceRequests', N'U') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_MaintenanceRequests_Hotel_RequestNumber' AND object_id = OBJECT_ID(N'dbo.MaintenanceRequests'))
    CREATE UNIQUE INDEX UX_MaintenanceRequests_Hotel_RequestNumber ON dbo.MaintenanceRequests (HotelId, RequestNumber);
GO
IF OBJECT_ID(N'dbo.MaintenanceRequests', N'U') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_MaintenanceRequests_Hotel_Status' AND object_id = OBJECT_ID(N'dbo.MaintenanceRequests'))
    CREATE INDEX IX_MaintenanceRequests_Hotel_Status ON dbo.MaintenanceRequests (HotelId, RequestStatus, Priority);
GO
IF OBJECT_ID(N'dbo.MaintenanceRequests', N'U') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_MaintenanceRequests_Room' AND object_id = OBJECT_ID(N'dbo.MaintenanceRequests'))
    CREATE INDEX IX_MaintenanceRequests_Room ON dbo.MaintenanceRequests (RoomId, RequestStatus);
GO
IF OBJECT_ID(N'dbo.MaintenanceRequests', N'U') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_MaintenanceRequests_AssignedTo' AND object_id = OBJECT_ID(N'dbo.MaintenanceRequests'))
    CREATE INDEX IX_MaintenanceRequests_AssignedTo ON dbo.MaintenanceRequests (AssignedTo, RequestStatus);
GO

IF OBJECT_ID(N'dbo.RoomMaintenanceBlocks', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.RoomMaintenanceBlocks
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_RoomMaintenanceBlocks_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NOT NULL,
        RoomId UNIQUEIDENTIFIER NOT NULL,
        MaintenanceRequestId UNIQUEIDENTIFIER NULL,
        BlockType NVARCHAR(30) NOT NULL,
        Reason NVARCHAR(250) NOT NULL,
        FromDate DATE NOT NULL,
        ToDate DATE NOT NULL,
        FromDateTime DATETIME2(7) NULL,
        ToDateTime DATETIME2(7) NULL,
        Description NVARCHAR(1000) NULL,
        BlockStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_RoomMaintenanceBlocks_BlockStatus DEFAULT 'Active',
        ReleasedOnUtc DATETIME2(7) NULL,
        ReleasedBy UNIQUEIDENTIFIER NULL,
        ReleaseRemarks NVARCHAR(500) NULL,
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_RoomMaintenanceBlocks_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_RoomMaintenanceBlocks PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_RoomMaintenanceBlocks_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT FK_RoomMaintenanceBlocks_Rooms FOREIGN KEY (RoomId) REFERENCES dbo.Rooms (RoomId),
        CONSTRAINT FK_RoomMaintenanceBlocks_MaintenanceRequests FOREIGN KEY (MaintenanceRequestId) REFERENCES dbo.MaintenanceRequests (Id),
        CONSTRAINT FK_RoomMaintenanceBlocks_ReleasedBy FOREIGN KEY (ReleasedBy) REFERENCES dbo.Users (UserId),
        CONSTRAINT CK_RoomMaintenanceBlocks_Dates CHECK (ToDate > FromDate),
        CONSTRAINT CK_RoomMaintenanceBlocks_Type CHECK (BlockType IN ('OutOfService','OutOfOrder','Maintenance','Renovation','DeepCleaning','OwnerBlocked')),
        CONSTRAINT CK_RoomMaintenanceBlocks_Status CHECK (BlockStatus IN ('Active','Released','Cancelled','Expired'))
    );
END
GO
IF OBJECT_ID(N'dbo.RoomMaintenanceBlocks', N'U') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_RoomMaintenanceBlocks_Hotel_Status' AND object_id = OBJECT_ID(N'dbo.RoomMaintenanceBlocks'))
    CREATE INDEX IX_RoomMaintenanceBlocks_Hotel_Status ON dbo.RoomMaintenanceBlocks (HotelId, BlockStatus, FromDate, ToDate);
GO
IF OBJECT_ID(N'dbo.RoomMaintenanceBlocks', N'U') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_RoomMaintenanceBlocks_Room_Dates' AND object_id = OBJECT_ID(N'dbo.RoomMaintenanceBlocks'))
    CREATE INDEX IX_RoomMaintenanceBlocks_Room_Dates ON dbo.RoomMaintenanceBlocks (RoomId, FromDate, ToDate, BlockStatus);
GO
IF OBJECT_ID(N'dbo.RoomMaintenanceBlocks', N'U') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_RoomMaintenanceBlocks_MaintenanceRequest' AND object_id = OBJECT_ID(N'dbo.RoomMaintenanceBlocks'))
    CREATE INDEX IX_RoomMaintenanceBlocks_MaintenanceRequest ON dbo.RoomMaintenanceBlocks (MaintenanceRequestId);
GO

IF OBJECT_ID(N'dbo.RoomStatusHistory', N'U') IS NOT NULL
BEGIN
    IF COL_LENGTH('dbo.RoomStatusHistory', 'HotelId') IS NULL ALTER TABLE dbo.RoomStatusHistory ADD HotelId UNIQUEIDENTIFIER NULL;
    IF COL_LENGTH('dbo.RoomStatusHistory', 'StatusCategory') IS NULL ALTER TABLE dbo.RoomStatusHistory ADD StatusCategory NVARCHAR(40) NULL;
    IF COL_LENGTH('dbo.RoomStatusHistory', 'OldStatus') IS NULL ALTER TABLE dbo.RoomStatusHistory ADD OldStatus NVARCHAR(50) NULL;
    IF COL_LENGTH('dbo.RoomStatusHistory', 'NewStatus') IS NULL ALTER TABLE dbo.RoomStatusHistory ADD NewStatus NVARCHAR(50) NULL;
    IF COL_LENGTH('dbo.RoomStatusHistory', 'Remarks') IS NULL ALTER TABLE dbo.RoomStatusHistory ADD Remarks NVARCHAR(1000) NULL;
    IF COL_LENGTH('dbo.RoomStatusHistory', 'SourceTransactionType') IS NULL ALTER TABLE dbo.RoomStatusHistory ADD SourceTransactionType NVARCHAR(50) NULL;
    IF COL_LENGTH('dbo.RoomStatusHistory', 'SourceTransactionId') IS NULL ALTER TABLE dbo.RoomStatusHistory ADD SourceTransactionId UNIQUEIDENTIFIER NULL;
END
GO
IF OBJECT_ID(N'dbo.Rooms', N'U') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Rooms_HousekeepingBoard' AND object_id = OBJECT_ID(N'dbo.Rooms'))
    CREATE INDEX IX_Rooms_HousekeepingBoard ON dbo.Rooms (HotelId, OccupancyStatus, HousekeepingStatus, MaintenanceStatus, OperationalStatus, RoomTypeId, FloorId);
GO
IF OBJECT_ID(N'dbo.RoomStatusHistory', N'U') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_RoomStatusHistories_RoomId' AND object_id = OBJECT_ID(N'dbo.RoomStatusHistory'))
    CREATE INDEX IX_RoomStatusHistories_RoomId ON dbo.RoomStatusHistory (RoomId, CreatedOnUtc DESC);
GO
