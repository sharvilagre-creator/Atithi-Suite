SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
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
        CurrencyCode CHAR(3) NOT NULL,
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
    EXEC(N'ALTER TABLE dbo.BookingRoomAssignments DROP CONSTRAINT ' + QUOTENAME(@BookingRoomAssignmentsStatusConstraint));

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
        OldStatus NVARCHAR(30) NULL,
        NewStatus NVARCHAR(30) NOT NULL,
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
    IF COL_LENGTH('dbo.BookingStatusHistories', 'OldStatus') IS NULL ALTER TABLE dbo.BookingStatusHistories ADD OldStatus NVARCHAR(30) NULL;
    IF COL_LENGTH('dbo.BookingStatusHistories', 'FromStatus') IS NOT NULL AND COL_LENGTH('dbo.BookingStatusHistories', 'OldStatus') IS NOT NULL
        EXEC(N'UPDATE dbo.BookingStatusHistories SET OldStatus = COALESCE(OldStatus, FromStatus) WHERE OldStatus IS NULL;');
    IF COL_LENGTH('dbo.BookingStatusHistories', 'NewStatus') IS NULL ALTER TABLE dbo.BookingStatusHistories ADD NewStatus NVARCHAR(30) NULL;
    IF COL_LENGTH('dbo.BookingStatusHistories', 'ToStatus') IS NOT NULL AND COL_LENGTH('dbo.BookingStatusHistories', 'NewStatus') IS NOT NULL
        EXEC(N'UPDATE dbo.BookingStatusHistories SET NewStatus = COALESCE(NewStatus, ToStatus) WHERE NewStatus IS NULL;');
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
