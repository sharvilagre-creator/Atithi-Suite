/*
    AtithiSuite - Final database schema

    Source of truth used for this script:
    - AtithiSuite.Core.Entities
    - AtithiSuite.Infrastructure.Data.AppDbContext
    - Existing hotel_booking_master_tables.sql master/support tables

    Run on a fresh database/server. This script creates the database when it
    does not exist, then creates all tables required by the current DbContext
    and preserves the existing booking/hotel master support tables.
*/

IF DB_ID(N'AtithiSuite_V1') IS NULL
BEGIN
    CREATE DATABASE [AtithiSuite_V1];
END
GO

USE [AtithiSuite_V1];
GO

SET ANSI_NULLS ON;
GO
SET QUOTED_IDENTIFIER ON;
GO

/* ============================================================
   1. Auth / Users
   ============================================================ */

CREATE TABLE dbo.Roles
(
    RoleId INT NOT NULL,
    RoleName NVARCHAR(50) NOT NULL,
    CONSTRAINT PK_Roles PRIMARY KEY CLUSTERED (RoleId),
    CONSTRAINT UQ_Roles_RoleName UNIQUE (RoleName)
);
GO

CREATE TABLE dbo.Users
(
    UserId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_Users_UserId DEFAULT NEWSEQUENTIALID(),
    FirstName NVARCHAR(100) NOT NULL,
    LastName NVARCHAR(100) NULL,
    Email NVARCHAR(254) NOT NULL,
    PasswordHash NVARCHAR(200) NOT NULL,
    Phone NVARCHAR(30) NULL,
    IsActive BIT NOT NULL CONSTRAINT DF_Users_IsActive DEFAULT 1,
    CreatedAt DATETIME2(7) NOT NULL CONSTRAINT DF_Users_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_Users PRIMARY KEY CLUSTERED (UserId),
    CONSTRAINT UQ_Users_Email UNIQUE (Email)
);
GO

CREATE TABLE dbo.UserRoles
(
    UserId UNIQUEIDENTIFIER NOT NULL,
    RoleId INT NOT NULL,
    CONSTRAINT PK_UserRoles PRIMARY KEY CLUSTERED (UserId, RoleId),
    CONSTRAINT FK_UserRoles_Users FOREIGN KEY (UserId) REFERENCES dbo.Users(UserId) ON DELETE CASCADE,
    CONSTRAINT FK_UserRoles_Roles FOREIGN KEY (RoleId) REFERENCES dbo.Roles(RoleId) ON DELETE CASCADE
);
GO
CREATE INDEX IX_UserRoles_RoleId ON dbo.UserRoles(RoleId);
GO

CREATE TABLE dbo.RefreshTokens
(
    RefreshTokenId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_RefreshTokens_RefreshTokenId DEFAULT NEWSEQUENTIALID(),
    UserId UNIQUEIDENTIFIER NOT NULL,
    Token NVARCHAR(500) NOT NULL,
    ExpiresAt DATETIME2(7) NOT NULL,
    CreatedAt DATETIME2(7) NOT NULL CONSTRAINT DF_RefreshTokens_CreatedAt DEFAULT SYSUTCDATETIME(),
    RevokedAt DATETIME2(7) NULL,
    ReplacedBy NVARCHAR(500) NULL,
    CONSTRAINT PK_RefreshTokens PRIMARY KEY CLUSTERED (RefreshTokenId),
    CONSTRAINT FK_RefreshTokens_Users FOREIGN KEY (UserId) REFERENCES dbo.Users(UserId) ON DELETE CASCADE
);
GO
CREATE UNIQUE INDEX UX_RefreshTokens_Token ON dbo.RefreshTokens(Token);
GO
CREATE INDEX IX_RefreshTokens_UserId ON dbo.RefreshTokens(UserId);
GO

/* ============================================================
   2. Global lookup and master tables
   ============================================================ */

CREATE TABLE dbo.PropertyTypes
(
    Id INT IDENTITY(1,1) NOT NULL,
    PropertyTypeCode NVARCHAR(30) NOT NULL,
    PropertyTypeName NVARCHAR(100) NOT NULL,
    Description NVARCHAR(500) NULL,
    DisplayOrder INT NOT NULL CONSTRAINT DF_PropertyTypes_DisplayOrder DEFAULT 0,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_PropertyTypes_Status DEFAULT 'Active',
    CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_PropertyTypes_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
    IsDeleted BIT NOT NULL CONSTRAINT DF_PropertyTypes_IsDeleted DEFAULT 0,
    CONSTRAINT PK_PropertyTypes PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_PropertyTypes_Status CHECK (Status IN ('Active','Inactive'))
);
GO
CREATE UNIQUE INDEX UX_PropertyTypes_Code_NotDeleted
ON dbo.PropertyTypes(PropertyTypeCode)
WHERE IsDeleted = 0;
GO

CREATE TABLE dbo.Currencies
(
    CurrencyCode NVARCHAR(10) NOT NULL,
    CurrencyName NVARCHAR(100) NOT NULL,
    Symbol NVARCHAR(10) NOT NULL,
    DecimalPlaces INT NOT NULL CONSTRAINT DF_Currencies_DecimalPlaces DEFAULT 2,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_Currencies_Status DEFAULT 'Active',
    CONSTRAINT PK_Currencies PRIMARY KEY CLUSTERED (CurrencyCode),
    CONSTRAINT CK_Currencies_DecimalPlaces CHECK (DecimalPlaces BETWEEN 0 AND 4),
    CONSTRAINT CK_Currencies_Status CHECK (Status IN ('Active','Inactive'))
);
GO

CREATE TABLE dbo.TimeZones
(
    Id INT IDENTITY(1,1) NOT NULL,
    TimeZoneCode NVARCHAR(100) NOT NULL,
    DisplayName NVARCHAR(150) NOT NULL,
    UtcOffset NVARCHAR(10) NOT NULL,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_TimeZones_Status DEFAULT 'Active',
    CONSTRAINT PK_TimeZones PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_TimeZones_Status CHECK (Status IN ('Active','Inactive'))
);
GO
CREATE UNIQUE INDEX UX_TimeZones_Code ON dbo.TimeZones(TimeZoneCode);
GO

CREATE TABLE dbo.PaymentMethods
(
    Id INT IDENTITY(1,1) NOT NULL,
    PaymentMethodCode NVARCHAR(30) NOT NULL,
    PaymentMethodName NVARCHAR(100) NOT NULL,
    RequiresReferenceNumber BIT NOT NULL CONSTRAINT DF_PaymentMethods_RequiresReferenceNumber DEFAULT 0,
    IsOnline BIT NOT NULL CONSTRAINT DF_PaymentMethods_IsOnline DEFAULT 0,
    DisplayOrder INT NOT NULL CONSTRAINT DF_PaymentMethods_DisplayOrder DEFAULT 0,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_PaymentMethods_Status DEFAULT 'Active',
    CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_PaymentMethods_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
    IsDeleted BIT NOT NULL CONSTRAINT DF_PaymentMethods_IsDeleted DEFAULT 0,
    CONSTRAINT PK_PaymentMethods PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_PaymentMethods_Status CHECK (Status IN ('Active','Inactive'))
);
GO
CREATE UNIQUE INDEX UX_PaymentMethods_Code_NotDeleted
ON dbo.PaymentMethods(PaymentMethodCode)
WHERE IsDeleted = 0;
GO

CREATE TABLE dbo.TaxProfiles
(
    Id INT IDENTITY(1,1) NOT NULL,
    TaxProfileCode NVARCHAR(30) NOT NULL,
    TaxProfileName NVARCHAR(150) NOT NULL,
    TaxPercentage DECIMAL(7,4) NOT NULL,
    TaxType NVARCHAR(30) NOT NULL,
    EffectiveFrom DATE NOT NULL,
    EffectiveTo DATE NULL,
    ApplicableOn NVARCHAR(30) NOT NULL CONSTRAINT DF_TaxProfiles_ApplicableOn DEFAULT 'RoomAmount',
    DisplayOrder INT NOT NULL CONSTRAINT DF_TaxProfiles_DisplayOrder DEFAULT 0,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_TaxProfiles_Status DEFAULT 'Active',
    CONSTRAINT PK_TaxProfiles PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_TaxProfiles_Percentage CHECK (TaxPercentage >= 0),
    CONSTRAINT CK_TaxProfiles_Dates CHECK (EffectiveTo IS NULL OR EffectiveTo >= EffectiveFrom),
    CONSTRAINT CK_TaxProfiles_Status CHECK (Status IN ('Active','Inactive'))
);
GO
CREATE UNIQUE INDEX UX_TaxProfiles_Code ON dbo.TaxProfiles(TaxProfileCode);
GO

CREATE TABLE dbo.CancellationPolicies
(
    Id INT IDENTITY(1,1) NOT NULL,
    PolicyCode NVARCHAR(30) NOT NULL,
    PolicyName NVARCHAR(150) NOT NULL,
    PolicyType NVARCHAR(30) NOT NULL CONSTRAINT DF_CancellationPolicies_PolicyType DEFAULT 'Both',
    Description NVARCHAR(1000) NULL,
    FreeCancellationBeforeHours INT NOT NULL CONSTRAINT DF_CancellationPolicies_FreeHours DEFAULT 0,
    CancellationChargeType NVARCHAR(30) NOT NULL CONSTRAINT DF_CancellationPolicies_CancelChargeType DEFAULT 'None',
    CancellationChargeValue DECIMAL(18,2) NOT NULL CONSTRAINT DF_CancellationPolicies_CancelChargeValue DEFAULT 0,
    NoShowChargeType NVARCHAR(30) NOT NULL CONSTRAINT DF_CancellationPolicies_NoShowChargeType DEFAULT 'None',
    NoShowChargeValue DECIMAL(18,2) NOT NULL CONSTRAINT DF_CancellationPolicies_NoShowChargeValue DEFAULT 0,
    RefundAllowed BIT NOT NULL CONSTRAINT DF_CancellationPolicies_RefundAllowed DEFAULT 1,
    DisplayOrder INT NOT NULL CONSTRAINT DF_CancellationPolicies_DisplayOrder DEFAULT 0,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_CancellationPolicies_Status DEFAULT 'Active',
    CONSTRAINT PK_CancellationPolicies PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_CancellationPolicies_Values CHECK (FreeCancellationBeforeHours >= 0 AND CancellationChargeValue >= 0 AND NoShowChargeValue >= 0),
    CONSTRAINT CK_CancellationPolicies_Status CHECK (Status IN ('Active','Inactive'))
);
GO
CREATE UNIQUE INDEX UX_CancellationPolicies_Code ON dbo.CancellationPolicies(PolicyCode);
GO

CREATE TABLE dbo.BedTypes
(
    Id BIGINT IDENTITY(1,1) NOT NULL,
    BedTypeCode NVARCHAR(30) NOT NULL,
    BedTypeName NVARCHAR(100) NOT NULL,
    Description NVARCHAR(500) NULL,
    DisplayOrder INT NOT NULL CONSTRAINT DF_BedTypes_DisplayOrder DEFAULT 0,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_BedTypes_Status DEFAULT 'Active',
    CreatedBy BIGINT NULL,
    CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_BedTypes_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
    ModifiedBy BIGINT NULL,
    ModifiedOnUtc DATETIME2(7) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_BedTypes_IsDeleted DEFAULT 0,
    DeletedBy BIGINT NULL,
    DeletedOnUtc DATETIME2(7) NULL,
    RowVersion ROWVERSION NOT NULL,
    CONSTRAINT PK_BedTypes PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_BedTypes_Status CHECK (Status IN ('Active','Inactive'))
);
GO
CREATE UNIQUE INDEX UX_BedTypes_Code_NotDeleted
ON dbo.BedTypes(BedTypeCode)
WHERE IsDeleted = 0 AND BedTypeCode IS NOT NULL;
GO

CREATE TABLE dbo.RoomViewTypes
(
    Id BIGINT IDENTITY(1,1) NOT NULL,
    ViewTypeCode NVARCHAR(30) NOT NULL,
    ViewTypeName NVARCHAR(100) NOT NULL,
    Description NVARCHAR(500) NULL,
    DisplayOrder INT NOT NULL CONSTRAINT DF_RoomViewTypes_DisplayOrder DEFAULT 0,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_RoomViewTypes_Status DEFAULT 'Active',
    CreatedBy BIGINT NULL,
    CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_RoomViewTypes_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
    ModifiedBy BIGINT NULL,
    ModifiedOnUtc DATETIME2(7) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_RoomViewTypes_IsDeleted DEFAULT 0,
    DeletedBy BIGINT NULL,
    DeletedOnUtc DATETIME2(7) NULL,
    RowVersion ROWVERSION NOT NULL,
    CONSTRAINT PK_RoomViewTypes PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_RoomViewTypes_Status CHECK (Status IN ('Active','Inactive'))
);
GO
CREATE UNIQUE INDEX UX_RoomViewTypes_Code_NotDeleted
ON dbo.RoomViewTypes(ViewTypeCode)
WHERE IsDeleted = 0 AND ViewTypeCode IS NOT NULL;
GO

CREATE TABLE dbo.MealPlans
(
    Id INT IDENTITY(1,1) NOT NULL,
    MealPlanCode NVARCHAR(30) NOT NULL,
    MealPlanName NVARCHAR(100) NOT NULL,
    Description NVARCHAR(500) NULL,
    DisplayOrder INT NOT NULL CONSTRAINT DF_MealPlans_DisplayOrder DEFAULT 0,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_MealPlans_Status DEFAULT 'Active',
    CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_MealPlans_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
    IsDeleted BIT NOT NULL CONSTRAINT DF_MealPlans_IsDeleted DEFAULT 0,
    CONSTRAINT PK_MealPlans PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_MealPlans_Status CHECK (Status IN ('Active','Inactive'))
);
GO
CREATE UNIQUE INDEX UX_MealPlans_Code_NotDeleted ON dbo.MealPlans(MealPlanCode) WHERE IsDeleted = 0;
GO

CREATE TABLE dbo.BookingSources
(
    Id INT IDENTITY(1,1) NOT NULL,
    BookingSourceCode NVARCHAR(30) NOT NULL,
    BookingSourceName NVARCHAR(100) NOT NULL,
    SourceType NVARCHAR(30) NOT NULL,
    CommissionApplicable BIT NOT NULL CONSTRAINT DF_BookingSources_CommissionApplicable DEFAULT 0,
    DefaultCommissionType NVARCHAR(20) NULL,
    DefaultCommissionValue DECIMAL(18,2) NULL,
    ExternalSourceCode NVARCHAR(100) NULL,
    DisplayOrder INT NOT NULL CONSTRAINT DF_BookingSources_DisplayOrder DEFAULT 0,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_BookingSources_Status DEFAULT 'Active',
    CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_BookingSources_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
    IsDeleted BIT NOT NULL CONSTRAINT DF_BookingSources_IsDeleted DEFAULT 0,
    CONSTRAINT PK_BookingSources PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_BookingSources_SourceType CHECK (SourceType IN ('Direct','OTA','Agent','Corporate','Internal','Mobile','Website')),
    CONSTRAINT CK_BookingSources_Status CHECK (Status IN ('Active','Inactive'))
);
GO
CREATE UNIQUE INDEX UX_BookingSources_Code_NotDeleted ON dbo.BookingSources(BookingSourceCode) WHERE IsDeleted = 0;
GO

CREATE TABLE dbo.CustomerTypes
(
    Id INT IDENTITY(1,1) NOT NULL,
    CustomerTypeCode NVARCHAR(30) NOT NULL,
    CustomerTypeName NVARCHAR(100) NOT NULL,
    Description NVARCHAR(500) NULL,
    DisplayOrder INT NOT NULL CONSTRAINT DF_CustomerTypes_DisplayOrder DEFAULT 0,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_CustomerTypes_Status DEFAULT 'Active',
    CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_CustomerTypes_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
    IsDeleted BIT NOT NULL CONSTRAINT DF_CustomerTypes_IsDeleted DEFAULT 0,
    CONSTRAINT PK_CustomerTypes PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_CustomerTypes_Status CHECK (Status IN ('Active','Inactive'))
);
GO
CREATE UNIQUE INDEX UX_CustomerTypes_Code_NotDeleted ON dbo.CustomerTypes(CustomerTypeCode) WHERE IsDeleted = 0;
GO

CREATE TABLE dbo.GuestTypes
(
    Id INT IDENTITY(1,1) NOT NULL,
    GuestTypeCode NVARCHAR(30) NOT NULL,
    GuestTypeName NVARCHAR(100) NOT NULL,
    Description NVARCHAR(500) NULL,
    DisplayOrder INT NOT NULL CONSTRAINT DF_GuestTypes_DisplayOrder DEFAULT 0,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_GuestTypes_Status DEFAULT 'Active',
    CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_GuestTypes_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
    IsDeleted BIT NOT NULL CONSTRAINT DF_GuestTypes_IsDeleted DEFAULT 0,
    CONSTRAINT PK_GuestTypes PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_GuestTypes_Status CHECK (Status IN ('Active','Inactive'))
);
GO
CREATE UNIQUE INDEX UX_GuestTypes_Code_NotDeleted ON dbo.GuestTypes(GuestTypeCode) WHERE IsDeleted = 0;
GO

CREATE TABLE dbo.GuestCategories
(
    Id INT IDENTITY(1,1) NOT NULL,
    GuestCategoryCode NVARCHAR(30) NOT NULL,
    GuestCategoryName NVARCHAR(100) NOT NULL,
    Description NVARCHAR(500) NULL,
    DisplayOrder INT NOT NULL CONSTRAINT DF_GuestCategories_DisplayOrder DEFAULT 0,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_GuestCategories_Status DEFAULT 'Active',
    CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_GuestCategories_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
    IsDeleted BIT NOT NULL CONSTRAINT DF_GuestCategories_IsDeleted DEFAULT 0,
    CONSTRAINT PK_GuestCategories PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_GuestCategories_Status CHECK (Status IN ('Active','Inactive'))
);
GO
CREATE UNIQUE INDEX UX_GuestCategories_Code_NotDeleted ON dbo.GuestCategories(GuestCategoryCode) WHERE IsDeleted = 0;
GO

CREATE TABLE dbo.DocumentTypes
(
    Id INT IDENTITY(1,1) NOT NULL,
    DocumentTypeCode NVARCHAR(30) NOT NULL,
    DocumentTypeName NVARCHAR(100) NOT NULL,
    Country NVARCHAR(100) NULL,
    IsMandatory BIT NOT NULL CONSTRAINT DF_DocumentTypes_IsMandatory DEFAULT 0,
    DisplayOrder INT NOT NULL CONSTRAINT DF_DocumentTypes_DisplayOrder DEFAULT 0,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_DocumentTypes_Status DEFAULT 'Active',
    CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_DocumentTypes_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
    IsDeleted BIT NOT NULL CONSTRAINT DF_DocumentTypes_IsDeleted DEFAULT 0,
    CONSTRAINT PK_DocumentTypes PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_DocumentTypes_Status CHECK (Status IN ('Active','Inactive'))
);
GO
CREATE UNIQUE INDEX UX_DocumentTypes_Code_NotDeleted ON dbo.DocumentTypes(DocumentTypeCode) WHERE IsDeleted = 0;
GO

/* ============================================================
   3. Amenities
   ============================================================ */

CREATE TABLE dbo.AmenityCategories
(
    Id INT IDENTITY(1,1) NOT NULL,
    CategoryCode NVARCHAR(30) NOT NULL,
    CategoryName NVARCHAR(100) NOT NULL,
    Description NVARCHAR(500) NULL,
    DisplayOrder INT NOT NULL CONSTRAINT DF_AmenityCategories_DisplayOrder DEFAULT 0,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_AmenityCategories_Status DEFAULT 'Active',
    CreatedBy UNIQUEIDENTIFIER NULL,
    CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_AmenityCategories_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
    ModifiedBy UNIQUEIDENTIFIER NULL,
    ModifiedOnUtc DATETIME2(7) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_AmenityCategories_IsDeleted DEFAULT 0,
    CONSTRAINT PK_AmenityCategories PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_AmenityCategories_Status CHECK (Status IN ('Active','Inactive'))
);
GO
CREATE UNIQUE INDEX UX_AmenityCategories_Code_NotDeleted ON dbo.AmenityCategories(CategoryCode) WHERE IsDeleted = 0;
GO

CREATE TABLE dbo.Amenities
(
    Id INT IDENTITY(1,1) NOT NULL,
    AmenityCode NVARCHAR(40) NOT NULL,
    AmenityName NVARCHAR(150) NOT NULL,
    AmenityCategoryId INT NULL,
    AmenityLevel NVARCHAR(20) NOT NULL CONSTRAINT DF_Amenities_AmenityLevel DEFAULT 'Both',
    Icon NVARCHAR(100) NULL,
    Description NVARCHAR(500) NULL,
    IsChargeable BIT NOT NULL CONSTRAINT DF_Amenities_IsChargeable DEFAULT 0,
    DefaultChargeAmount DECIMAL(18,2) NULL,
    DisplayOrder INT NOT NULL CONSTRAINT DF_Amenities_DisplayOrder DEFAULT 0,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_Amenities_Status DEFAULT 'Active',
    CreatedBy UNIQUEIDENTIFIER NULL,
    CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_Amenities_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
    ModifiedBy UNIQUEIDENTIFIER NULL,
    ModifiedOnUtc DATETIME2(7) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_Amenities_IsDeleted DEFAULT 0,
    CONSTRAINT PK_Amenities PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_Amenities_AmenityCategories FOREIGN KEY (AmenityCategoryId) REFERENCES dbo.AmenityCategories(Id),
    CONSTRAINT CK_Amenities_Level CHECK (AmenityLevel IN ('Hotel','RoomType','Room','Both')),
    CONSTRAINT CK_Amenities_DefaultCharge CHECK (DefaultChargeAmount IS NULL OR DefaultChargeAmount >= 0),
    CONSTRAINT CK_Amenities_Status CHECK (Status IN ('Active','Inactive'))
);
GO
CREATE UNIQUE INDEX UX_Amenities_Code_NotDeleted ON dbo.Amenities(AmenityCode) WHERE IsDeleted = 0;
GO
CREATE INDEX IX_Amenities_Category ON dbo.Amenities(AmenityCategoryId, Status, IsDeleted);
GO

/* ============================================================
   4. Hotels and direct child tables
   ============================================================ */

CREATE TABLE dbo.Hotels
(
    HotelId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_Hotels_HotelId DEFAULT NEWSEQUENTIALID(),
    OwnerId UNIQUEIDENTIFIER NOT NULL,
    HotelCode NVARCHAR(30) NOT NULL,
    HotelName NVARCHAR(200) NOT NULL,
    LegalName NVARCHAR(250) NULL,
    PropertyTypeId INT NULL,
    Description NVARCHAR(MAX) NULL,
    StarRating TINYINT NULL,
    EstablishedYear INT NULL,
    DefaultCurrencyCode NVARCHAR(10) NOT NULL CONSTRAINT DF_Hotels_DefaultCurrencyCode DEFAULT 'INR',
    TimeZoneId INT NULL,
    DefaultLanguageCode NVARCHAR(10) NOT NULL CONSTRAINT DF_Hotels_DefaultLanguageCode DEFAULT 'en-IN',
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_Hotels_Status DEFAULT 'Active',
    IsDefaultHotel BIT NOT NULL CONSTRAINT DF_Hotels_IsDefaultHotel DEFAULT 0,
    DisplayOrder INT NOT NULL CONSTRAINT DF_Hotels_DisplayOrder DEFAULT 0,
    Remarks NVARCHAR(1000) NULL,
    IsActive BIT NOT NULL CONSTRAINT DF_Hotels_IsActive DEFAULT 1,
    CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_Hotels_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
    CreatedBy UNIQUEIDENTIFIER NULL,
    ModifiedBy UNIQUEIDENTIFIER NULL,
    ModifiedOnUtc DATETIME2(7) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_Hotels_IsDeleted DEFAULT 0,
    DeletedBy UNIQUEIDENTIFIER NULL,
    DeletedOnUtc DATETIME2(7) NULL,
    RowVersion ROWVERSION NOT NULL,
    CONSTRAINT PK_Hotels PRIMARY KEY CLUSTERED (HotelId),
    CONSTRAINT FK_Hotels_Users_Owner FOREIGN KEY (OwnerId) REFERENCES dbo.Users(UserId),
    CONSTRAINT FK_Hotels_PropertyTypes FOREIGN KEY (PropertyTypeId) REFERENCES dbo.PropertyTypes(Id),
    CONSTRAINT FK_Hotels_Currencies FOREIGN KEY (DefaultCurrencyCode) REFERENCES dbo.Currencies(CurrencyCode),
    CONSTRAINT FK_Hotels_TimeZones FOREIGN KEY (TimeZoneId) REFERENCES dbo.TimeZones(Id),
    CONSTRAINT CK_Hotels_StarRating CHECK (StarRating IS NULL OR StarRating BETWEEN 1 AND 5),
    CONSTRAINT CK_Hotels_Status CHECK (Status IN ('Draft','Active','Inactive','Suspended'))
);
GO
CREATE UNIQUE INDEX UX_Hotels_HotelCode_NotDeleted ON dbo.Hotels(HotelCode) WHERE IsDeleted = 0 AND HotelCode IS NOT NULL;
GO
CREATE UNIQUE INDEX UX_Hotels_Owner_DefaultHotel_NotDeleted ON dbo.Hotels(OwnerId) WHERE IsDefaultHotel = 1 AND IsDeleted = 0;
GO
CREATE INDEX IX_Hotels_Owner_Status ON dbo.Hotels(OwnerId, Status, IsDeleted);
GO
CREATE INDEX IX_Hotels_HotelName ON dbo.Hotels(HotelName);
GO

CREATE TABLE dbo.HotelAddresses
(
    Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_HotelAddresses_Id DEFAULT NEWSEQUENTIALID(),
    HotelId UNIQUEIDENTIFIER NOT NULL,
    AddressType NVARCHAR(30) NOT NULL CONSTRAINT DF_HotelAddresses_AddressType DEFAULT 'Physical',
    AddressLine1 NVARCHAR(300) NULL,
    AddressLine2 NVARCHAR(300) NULL,
    Landmark NVARCHAR(200) NULL,
    City NVARCHAR(100) NULL,
    State NVARCHAR(100) NULL,
    Country NVARCHAR(100) NULL CONSTRAINT DF_HotelAddresses_Country DEFAULT 'India',
    PostalCode NVARCHAR(20) NULL,
    Latitude DECIMAL(10,7) NULL,
    Longitude DECIMAL(10,7) NULL,
    MapUrl NVARCHAR(1000) NULL,
    IsPrimary BIT NOT NULL CONSTRAINT DF_HotelAddresses_IsPrimary DEFAULT 1,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_HotelAddresses_Status DEFAULT 'Active',
    CreatedBy UNIQUEIDENTIFIER NULL,
    CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_HotelAddresses_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
    ModifiedBy UNIQUEIDENTIFIER NULL,
    ModifiedOnUtc DATETIME2(7) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_HotelAddresses_IsDeleted DEFAULT 0,
    CONSTRAINT PK_HotelAddresses PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_HotelAddresses_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels(HotelId) ON DELETE CASCADE,
    CONSTRAINT CK_HotelAddresses_AddressType CHECK (AddressType IN ('Physical','Billing','Corporate','Mailing')),
    CONSTRAINT CK_HotelAddresses_Latitude CHECK (Latitude IS NULL OR Latitude BETWEEN -90 AND 90),
    CONSTRAINT CK_HotelAddresses_Longitude CHECK (Longitude IS NULL OR Longitude BETWEEN -180 AND 180),
    CONSTRAINT CK_HotelAddresses_Status CHECK (Status IN ('Active','Inactive'))
);
GO
CREATE INDEX IX_HotelAddresses_HotelId ON dbo.HotelAddresses(HotelId, Status, IsDeleted);
GO
CREATE UNIQUE INDEX UX_HotelAddresses_OnePrimary_NotDeleted
ON dbo.HotelAddresses(HotelId, AddressType)
WHERE IsPrimary = 1 AND IsDeleted = 0;
GO

CREATE TABLE dbo.HotelContacts
(
    Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_HotelContacts_Id DEFAULT NEWSEQUENTIALID(),
    HotelId UNIQUEIDENTIFIER NOT NULL,
    ContactType NVARCHAR(40) NOT NULL,
    ContactValue NVARCHAR(300) NOT NULL,
    ContactPersonName NVARCHAR(150) NULL,
    Department NVARCHAR(100) NULL,
    IsPrimary BIT NOT NULL CONSTRAINT DF_HotelContacts_IsPrimary DEFAULT 0,
    IsVerified BIT NOT NULL CONSTRAINT DF_HotelContacts_IsVerified DEFAULT 0,
    DisplayOrder INT NOT NULL CONSTRAINT DF_HotelContacts_DisplayOrder DEFAULT 0,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_HotelContacts_Status DEFAULT 'Active',
    CreatedBy UNIQUEIDENTIFIER NULL,
    CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_HotelContacts_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
    ModifiedBy UNIQUEIDENTIFIER NULL,
    ModifiedOnUtc DATETIME2(7) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_HotelContacts_IsDeleted DEFAULT 0,
    CONSTRAINT PK_HotelContacts PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_HotelContacts_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels(HotelId) ON DELETE CASCADE,
    CONSTRAINT CK_HotelContacts_ContactType CHECK (ContactType IN ('PrimaryPhone','AlternatePhone','WhatsApp','PrimaryEmail','ReservationEmail','SupportEmail','Website','ManagerMobile')),
    CONSTRAINT CK_HotelContacts_Status CHECK (Status IN ('Active','Inactive'))
);
GO
CREATE INDEX IX_HotelContacts_HotelId ON dbo.HotelContacts(HotelId, ContactType, Status, IsDeleted);
GO
CREATE UNIQUE INDEX UX_HotelContacts_Primary_ByType_NotDeleted
ON dbo.HotelContacts(HotelId, ContactType)
WHERE IsPrimary = 1 AND IsDeleted = 0;
GO

CREATE TABLE dbo.HotelTaxRegistrations
(
    Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_HotelTaxRegistrations_Id DEFAULT NEWSEQUENTIALID(),
    HotelId UNIQUEIDENTIFIER NOT NULL,
    TaxRegistrationType NVARCHAR(40) NOT NULL,
    TaxRegistrationNumber NVARCHAR(80) NOT NULL,
    BusinessIdType NVARCHAR(40) NULL,
    BusinessIdNumber NVARCHAR(80) NULL,
    LegalBillingName NVARCHAR(250) NULL,
    PlaceOfSupply NVARCHAR(100) NULL,
    StateCode NVARCHAR(10) NULL,
    EffectiveFrom DATE NULL,
    EffectiveTo DATE NULL,
    IsDefault BIT NOT NULL CONSTRAINT DF_HotelTaxRegistrations_IsDefault DEFAULT 0,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_HotelTaxRegistrations_Status DEFAULT 'Active',
    CreatedBy UNIQUEIDENTIFIER NULL,
    CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_HotelTaxRegistrations_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
    ModifiedBy UNIQUEIDENTIFIER NULL,
    ModifiedOnUtc DATETIME2(7) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_HotelTaxRegistrations_IsDeleted DEFAULT 0,
    CONSTRAINT PK_HotelTaxRegistrations PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_HotelTaxRegistrations_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels(HotelId) ON DELETE CASCADE,
    CONSTRAINT CK_HotelTaxRegistrations_Status CHECK (Status IN ('Active','Inactive'))
);
GO
CREATE INDEX IX_HotelTaxRegistrations_HotelId ON dbo.HotelTaxRegistrations(HotelId, Status, IsDeleted);
GO
CREATE UNIQUE INDEX UX_HotelTaxRegistrations_Default_NotDeleted
ON dbo.HotelTaxRegistrations(HotelId, TaxRegistrationType)
WHERE IsDefault = 1 AND IsDeleted = 0;
GO

CREATE TABLE dbo.HotelOperationalSettings
(
    Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_HotelOperationalSettings_Id DEFAULT NEWSEQUENTIALID(),
    HotelId UNIQUEIDENTIFIER NOT NULL,
    DefaultCheckInTime TIME(7) NOT NULL CONSTRAINT DF_HotelOperationalSettings_DefaultCheckInTime DEFAULT '14:00',
    DefaultCheckoutTime TIME(7) NOT NULL CONSTRAINT DF_HotelOperationalSettings_DefaultCheckoutTime DEFAULT '11:00',
    EarlyCheckInAllowed BIT NOT NULL CONSTRAINT DF_HotelOperationalSettings_EarlyCheckInAllowed DEFAULT 0,
    LateCheckoutAllowed BIT NOT NULL CONSTRAINT DF_HotelOperationalSettings_LateCheckoutAllowed DEFAULT 0,
    MinimumBookingNights INT NOT NULL CONSTRAINT DF_HotelOperationalSettings_MinimumBookingNights DEFAULT 1,
    MaximumBookingNights INT NULL,
    AdvanceBookingDays INT NULL,
    SameDayBookingAllowed BIT NOT NULL CONSTRAINT DF_HotelOperationalSettings_SameDayBookingAllowed DEFAULT 1,
    AutoRoomAssignment BIT NOT NULL CONSTRAINT DF_HotelOperationalSettings_AutoRoomAssignment DEFAULT 1,
    OverbookingAllowed BIT NOT NULL CONSTRAINT DF_HotelOperationalSettings_OverbookingAllowed DEFAULT 0,
    HousekeepingRequiredBeforeCheckIn BIT NOT NULL CONSTRAINT DF_HotelOperationalSettings_HousekeepingRequired DEFAULT 1,
    DefaultRoomStatusOnCheckout NVARCHAR(30) NOT NULL CONSTRAINT DF_HotelOperationalSettings_DefaultRoomStatus DEFAULT 'Dirty',
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_HotelOperationalSettings_Status DEFAULT 'Active',
    CreatedBy UNIQUEIDENTIFIER NULL,
    CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_HotelOperationalSettings_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
    ModifiedBy UNIQUEIDENTIFIER NULL,
    ModifiedOnUtc DATETIME2(7) NULL,
    RowVersion ROWVERSION NOT NULL,
    CONSTRAINT PK_HotelOperationalSettings PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_HotelOperationalSettings_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels(HotelId) ON DELETE CASCADE,
    CONSTRAINT CK_HotelOperationalSettings_Nights CHECK (MinimumBookingNights >= 1 AND (MaximumBookingNights IS NULL OR MaximumBookingNights >= MinimumBookingNights)),
    CONSTRAINT CK_HotelOperationalSettings_Status CHECK (Status IN ('Active','Inactive'))
);
GO
CREATE UNIQUE INDEX UX_HotelOperationalSettings_HotelId ON dbo.HotelOperationalSettings(HotelId);
GO

CREATE TABLE dbo.HotelBookingPolicySettings
(
    Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_HotelBookingPolicySettings_Id DEFAULT NEWSEQUENTIALID(),
    HotelId UNIQUEIDENTIFIER NOT NULL,
    IdProofRequired BIT NOT NULL CONSTRAINT DF_HotelBookingPolicySettings_IdProofRequired DEFAULT 0,
    IdProofRequiredAt NVARCHAR(20) NOT NULL CONSTRAINT DF_HotelBookingPolicySettings_IdProofRequiredAt DEFAULT 'CheckIn',
    MinimumGuestAge INT NOT NULL CONSTRAINT DF_HotelBookingPolicySettings_MinimumGuestAge DEFAULT 18,
    ChildrenAllowed BIT NOT NULL CONSTRAINT DF_HotelBookingPolicySettings_ChildrenAllowed DEFAULT 1,
    ChildAgeLimit INT NULL,
    PetsAllowed BIT NOT NULL CONSTRAINT DF_HotelBookingPolicySettings_PetsAllowed DEFAULT 0,
    SmokingAllowed BIT NOT NULL CONSTRAINT DF_HotelBookingPolicySettings_SmokingAllowed DEFAULT 0,
    UnmarriedCouplesAllowed BIT NOT NULL CONSTRAINT DF_HotelBookingPolicySettings_UnmarriedAllowed DEFAULT 0,
    LocalIdAllowed BIT NOT NULL CONSTRAINT DF_HotelBookingPolicySettings_LocalIdAllowed DEFAULT 1,
    DefaultCancellationPolicyId INT NULL,
    DefaultNoShowPolicyId INT NULL,
    TermsAndConditions NVARCHAR(MAX) NULL,
    PrivacyPolicyText NVARCHAR(MAX) NULL,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_HotelBookingPolicySettings_Status DEFAULT 'Active',
    CreatedBy UNIQUEIDENTIFIER NULL,
    CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_HotelBookingPolicySettings_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
    ModifiedBy UNIQUEIDENTIFIER NULL,
    ModifiedOnUtc DATETIME2(7) NULL,
    CONSTRAINT PK_HotelBookingPolicySettings PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_HotelBookingPolicySettings_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels(HotelId) ON DELETE CASCADE,
    CONSTRAINT FK_HotelBookingPolicySettings_DefaultCancellation FOREIGN KEY (DefaultCancellationPolicyId) REFERENCES dbo.CancellationPolicies(Id),
    CONSTRAINT FK_HotelBookingPolicySettings_DefaultNoShow FOREIGN KEY (DefaultNoShowPolicyId) REFERENCES dbo.CancellationPolicies(Id),
    CONSTRAINT CK_HotelBookingPolicySettings_Age CHECK (MinimumGuestAge >= 0 AND (ChildAgeLimit IS NULL OR ChildAgeLimit >= 0)),
    CONSTRAINT CK_HotelBookingPolicySettings_Status CHECK (Status IN ('Active','Inactive'))
);
GO
CREATE UNIQUE INDEX UX_HotelBookingPolicySettings_HotelId ON dbo.HotelBookingPolicySettings(HotelId);
GO

CREATE TABLE dbo.HotelBillingSettings
(
    Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_HotelBillingSettings_Id DEFAULT NEWSEQUENTIALID(),
    HotelId UNIQUEIDENTIFIER NOT NULL,
    DefaultPaymentMethodId INT NULL,
    TaxApplicable BIT NOT NULL CONSTRAINT DF_HotelBillingSettings_TaxApplicable DEFAULT 1,
    DefaultTaxProfileId INT NULL,
    AdvancePaymentRequired BIT NOT NULL CONSTRAINT DF_HotelBillingSettings_AdvanceRequired DEFAULT 0,
    DefaultAdvancePercentage DECIMAL(18,2) NULL,
    AllowPayAtHotel BIT NOT NULL CONSTRAINT DF_HotelBillingSettings_AllowPayAtHotel DEFAULT 1,
    AllowOnlinePayment BIT NOT NULL CONSTRAINT DF_HotelBillingSettings_AllowOnlinePayment DEFAULT 1,
    AllowPartialPayment BIT NOT NULL CONSTRAINT DF_HotelBillingSettings_AllowPartialPayment DEFAULT 0,
    InvoiceFooterText NVARCHAR(1000) NULL,
    ReceiptFooterText NVARCHAR(1000) NULL,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_HotelBillingSettings_Status DEFAULT 'Active',
    CreatedBy UNIQUEIDENTIFIER NULL,
    CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_HotelBillingSettings_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
    ModifiedBy UNIQUEIDENTIFIER NULL,
    ModifiedOnUtc DATETIME2(7) NULL,
    CONSTRAINT PK_HotelBillingSettings PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_HotelBillingSettings_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels(HotelId) ON DELETE CASCADE,
    CONSTRAINT FK_HotelBillingSettings_PaymentMethods FOREIGN KEY (DefaultPaymentMethodId) REFERENCES dbo.PaymentMethods(Id),
    CONSTRAINT FK_HotelBillingSettings_TaxProfiles FOREIGN KEY (DefaultTaxProfileId) REFERENCES dbo.TaxProfiles(Id),
    CONSTRAINT CK_HotelBillingSettings_AdvancePercentage CHECK (DefaultAdvancePercentage IS NULL OR DefaultAdvancePercentage BETWEEN 0 AND 100),
    CONSTRAINT CK_HotelBillingSettings_Status CHECK (Status IN ('Active','Inactive'))
);
GO
CREATE UNIQUE INDEX UX_HotelBillingSettings_HotelId ON dbo.HotelBillingSettings(HotelId);
GO

CREATE TABLE dbo.HotelNumberSequences
(
    Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_HotelNumberSequences_Id DEFAULT NEWSEQUENTIALID(),
    HotelId UNIQUEIDENTIFIER NOT NULL,
    SequenceType NVARCHAR(30) NOT NULL,
    Prefix NVARCHAR(20) NULL,
    Suffix NVARCHAR(20) NULL,
    StartingNumber BIGINT NOT NULL CONSTRAINT DF_HotelNumberSequences_StartingNumber DEFAULT 1,
    CurrentNumber BIGINT NOT NULL CONSTRAINT DF_HotelNumberSequences_CurrentNumber DEFAULT 0,
    NumberLength INT NOT NULL CONSTRAINT DF_HotelNumberSequences_NumberLength DEFAULT 6,
    ResetFrequency NVARCHAR(20) NOT NULL CONSTRAINT DF_HotelNumberSequences_ResetFrequency DEFAULT 'Never',
    LastResetDate DATE NULL,
    FormatPreview NVARCHAR(100) NULL,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_HotelNumberSequences_Status DEFAULT 'Active',
    CreatedBy UNIQUEIDENTIFIER NULL,
    CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_HotelNumberSequences_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
    ModifiedBy UNIQUEIDENTIFIER NULL,
    ModifiedOnUtc DATETIME2(7) NULL,
    RowVersion ROWVERSION NOT NULL,
    CONSTRAINT PK_HotelNumberSequences PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_HotelNumberSequences_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels(HotelId) ON DELETE CASCADE,
    CONSTRAINT CK_HotelNumberSequences_Numbers CHECK (StartingNumber >= 0 AND CurrentNumber >= 0 AND NumberLength BETWEEN 1 AND 20),
    CONSTRAINT CK_HotelNumberSequences_Status CHECK (Status IN ('Active','Inactive'))
);
GO
CREATE UNIQUE INDEX UX_HotelNumberSequences_Hotel_SequenceType ON dbo.HotelNumberSequences(HotelId, SequenceType);
GO

CREATE TABLE dbo.HotelMediaAssets
(
    Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_HotelMediaAssets_Id DEFAULT NEWSEQUENTIALID(),
    HotelId UNIQUEIDENTIFIER NOT NULL,
    AssetType NVARCHAR(30) NOT NULL,
    FileName NVARCHAR(255) NULL,
    FileUrl NVARCHAR(1000) NULL,
    FileStoragePath NVARCHAR(1000) NULL,
    ContentType NVARCHAR(100) NULL,
    FileSizeInBytes BIGINT NULL,
    AltText NVARCHAR(250) NULL,
    DisplayOrder INT NOT NULL CONSTRAINT DF_HotelMediaAssets_DisplayOrder DEFAULT 0,
    IsPrimary BIT NOT NULL CONSTRAINT DF_HotelMediaAssets_IsPrimary DEFAULT 0,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_HotelMediaAssets_Status DEFAULT 'Active',
    CreatedBy UNIQUEIDENTIFIER NULL,
    CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_HotelMediaAssets_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
    ModifiedBy UNIQUEIDENTIFIER NULL,
    ModifiedOnUtc DATETIME2(7) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_HotelMediaAssets_IsDeleted DEFAULT 0,
    CONSTRAINT PK_HotelMediaAssets PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_HotelMediaAssets_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels(HotelId) ON DELETE CASCADE,
    CONSTRAINT CK_HotelMediaAssets_FileSize CHECK (FileSizeInBytes IS NULL OR FileSizeInBytes >= 0),
    CONSTRAINT CK_HotelMediaAssets_Status CHECK (Status IN ('Active','Inactive'))
);
GO
CREATE INDEX IX_HotelMediaAssets_HotelId ON dbo.HotelMediaAssets(HotelId, AssetType, Status, IsDeleted);
GO

CREATE TABLE dbo.HotelNotificationSettings
(
    Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_HotelNotificationSettings_Id DEFAULT NEWSEQUENTIALID(),
    HotelId UNIQUEIDENTIFIER NOT NULL,
    SendBookingConfirmationEmail BIT NOT NULL CONSTRAINT DF_HotelNotificationSettings_ConfirmationEmail DEFAULT 1,
    SendBookingConfirmationSms BIT NOT NULL CONSTRAINT DF_HotelNotificationSettings_ConfirmationSms DEFAULT 0,
    SendBookingConfirmationWhatsApp BIT NOT NULL CONSTRAINT DF_HotelNotificationSettings_ConfirmationWhatsApp DEFAULT 0,
    SendCheckInReminder BIT NOT NULL CONSTRAINT DF_HotelNotificationSettings_CheckInReminder DEFAULT 1,
    SendCheckoutReminder BIT NOT NULL CONSTRAINT DF_HotelNotificationSettings_CheckoutReminder DEFAULT 1,
    SendCancellationNotification BIT NOT NULL CONSTRAINT DF_HotelNotificationSettings_Cancellation DEFAULT 1,
    SenderEmailName NVARCHAR(150) NULL,
    ReplyToEmail NVARCHAR(254) NULL,
    SmsSenderId NVARCHAR(30) NULL,
    WhatsAppBusinessNumber NVARCHAR(30) NULL,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_HotelNotificationSettings_Status DEFAULT 'Active',
    CreatedBy UNIQUEIDENTIFIER NULL,
    CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_HotelNotificationSettings_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
    ModifiedBy UNIQUEIDENTIFIER NULL,
    ModifiedOnUtc DATETIME2(7) NULL,
    CONSTRAINT PK_HotelNotificationSettings PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_HotelNotificationSettings_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels(HotelId) ON DELETE CASCADE,
    CONSTRAINT CK_HotelNotificationSettings_Status CHECK (Status IN ('Active','Inactive'))
);
GO
CREATE UNIQUE INDEX UX_HotelNotificationSettings_HotelId ON dbo.HotelNotificationSettings(HotelId);
GO

CREATE TABLE dbo.HotelIntegrationSettings
(
    Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_HotelIntegrationSettings_Id DEFAULT NEWSEQUENTIALID(),
    HotelId UNIQUEIDENTIFIER NOT NULL,
    IntegrationType NVARCHAR(40) NOT NULL,
    ProviderName NVARCHAR(100) NOT NULL,
    ExternalHotelCode NVARCHAR(100) NULL,
    ApiBaseUrl NVARCHAR(1000) NULL,
    ApiKeyReference NVARCHAR(250) NULL,
    SecretReference NVARCHAR(250) NULL,
    WebhookUrl NVARCHAR(1000) NULL,
    Environment NVARCHAR(20) NOT NULL CONSTRAINT DF_HotelIntegrationSettings_Environment DEFAULT 'Sandbox',
    IsEnabled BIT NOT NULL CONSTRAINT DF_HotelIntegrationSettings_IsEnabled DEFAULT 0,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_HotelIntegrationSettings_Status DEFAULT 'Active',
    CreatedBy UNIQUEIDENTIFIER NULL,
    CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_HotelIntegrationSettings_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
    ModifiedBy UNIQUEIDENTIFIER NULL,
    ModifiedOnUtc DATETIME2(7) NULL,
    CONSTRAINT PK_HotelIntegrationSettings PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_HotelIntegrationSettings_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels(HotelId) ON DELETE CASCADE,
    CONSTRAINT CK_HotelIntegrationSettings_Environment CHECK (Environment IN ('Sandbox','Production')),
    CONSTRAINT CK_HotelIntegrationSettings_Status CHECK (Status IN ('Active','Inactive'))
);
GO
CREATE INDEX IX_HotelIntegrationSettings_HotelId ON dbo.HotelIntegrationSettings(HotelId, IntegrationType, ProviderName);
GO

CREATE TABLE dbo.HotelDepartments
(
    Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_HotelDepartments_Id DEFAULT NEWSEQUENTIALID(),
    HotelId UNIQUEIDENTIFIER NOT NULL,
    DepartmentCode NVARCHAR(30) NOT NULL,
    DepartmentName NVARCHAR(100) NOT NULL,
    Description NVARCHAR(500) NULL,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_HotelDepartments_Status DEFAULT 'Active',
    CreatedBy UNIQUEIDENTIFIER NULL,
    CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_HotelDepartments_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
    ModifiedBy UNIQUEIDENTIFIER NULL,
    ModifiedOnUtc DATETIME2(7) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_HotelDepartments_IsDeleted DEFAULT 0,
    CONSTRAINT PK_HotelDepartments PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_HotelDepartments_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels(HotelId) ON DELETE CASCADE,
    CONSTRAINT CK_HotelDepartments_Status CHECK (Status IN ('Active','Inactive'))
);
GO
CREATE UNIQUE INDEX UX_HotelDepartments_Hotel_Code_NotDeleted ON dbo.HotelDepartments(HotelId, DepartmentCode) WHERE IsDeleted = 0;
GO

CREATE TABLE dbo.HotelStaffAssignments
(
    Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_HotelStaffAssignments_Id DEFAULT NEWSEQUENTIALID(),
    HotelId UNIQUEIDENTIFIER NOT NULL,
    UserId UNIQUEIDENTIFIER NOT NULL,
    EmployeeId NVARCHAR(50) NULL,
    DepartmentId UNIQUEIDENTIFIER NULL,
    Designation NVARCHAR(100) NULL,
    CanAccessHotel BIT NOT NULL CONSTRAINT DF_HotelStaffAssignments_CanAccessHotel DEFAULT 1,
    IsPrimaryHotel BIT NOT NULL CONSTRAINT DF_HotelStaffAssignments_IsPrimaryHotel DEFAULT 0,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_HotelStaffAssignments_Status DEFAULT 'Active',
    CreatedBy UNIQUEIDENTIFIER NULL,
    CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_HotelStaffAssignments_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
    ModifiedBy UNIQUEIDENTIFIER NULL,
    ModifiedOnUtc DATETIME2(7) NULL,
    CONSTRAINT PK_HotelStaffAssignments PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_HotelStaffAssignments_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels(HotelId) ON DELETE CASCADE,
    CONSTRAINT FK_HotelStaffAssignments_Users FOREIGN KEY (UserId) REFERENCES dbo.Users(UserId),
    CONSTRAINT FK_HotelStaffAssignments_Departments FOREIGN KEY (DepartmentId) REFERENCES dbo.HotelDepartments(Id),
    CONSTRAINT CK_HotelStaffAssignments_Status CHECK (Status IN ('Active','Inactive'))
);
GO
CREATE INDEX IX_HotelStaffAssignments_HotelId ON dbo.HotelStaffAssignments(HotelId, Status);
GO
CREATE INDEX IX_HotelStaffAssignments_UserId ON dbo.HotelStaffAssignments(UserId);
GO

/* ============================================================
   5. Room setup and room inventory entities
   ============================================================ */

CREATE TABLE dbo.Buildings
(
    Id BIGINT IDENTITY(1,1) NOT NULL,
    HotelId UNIQUEIDENTIFIER NOT NULL,
    BuildingCode NVARCHAR(30) NOT NULL,
    BuildingName NVARCHAR(100) NOT NULL,
    Description NVARCHAR(500) NULL,
    DisplayOrder INT NOT NULL CONSTRAINT DF_Buildings_DisplayOrder DEFAULT 0,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_Buildings_Status DEFAULT 'Active',
    CreatedBy UNIQUEIDENTIFIER NULL,
    CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_Buildings_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
    ModifiedBy UNIQUEIDENTIFIER NULL,
    ModifiedOnUtc DATETIME2(7) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_Buildings_IsDeleted DEFAULT 0,
    DeletedBy UNIQUEIDENTIFIER NULL,
    DeletedOnUtc DATETIME2(7) NULL,
    RowVersion ROWVERSION NOT NULL,
    CONSTRAINT PK_Buildings PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_Buildings_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels(HotelId) ON DELETE CASCADE,
    CONSTRAINT CK_Buildings_Status CHECK (Status IN ('Active','Inactive'))
);
GO
CREATE UNIQUE INDEX UX_Buildings_Hotel_Code_NotDeleted ON dbo.Buildings(HotelId, BuildingCode) WHERE IsDeleted = 0;
GO
CREATE UNIQUE INDEX UQ_Buildings_HotelId_Id ON dbo.Buildings(HotelId, Id);
GO

CREATE TABLE dbo.Floors
(
    Id BIGINT IDENTITY(1,1) NOT NULL,
    HotelId UNIQUEIDENTIFIER NOT NULL,
    BuildingId BIGINT NOT NULL,
    FloorCode NVARCHAR(30) NOT NULL,
    FloorName NVARCHAR(100) NOT NULL,
    FloorNumber INT NULL,
    Description NVARCHAR(500) NULL,
    DisplayOrder INT NOT NULL CONSTRAINT DF_Floors_DisplayOrder DEFAULT 0,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_Floors_Status DEFAULT 'Active',
    CreatedBy UNIQUEIDENTIFIER NULL,
    CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_Floors_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
    ModifiedBy UNIQUEIDENTIFIER NULL,
    ModifiedOnUtc DATETIME2(7) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_Floors_IsDeleted DEFAULT 0,
    DeletedBy UNIQUEIDENTIFIER NULL,
    DeletedOnUtc DATETIME2(7) NULL,
    RowVersion ROWVERSION NOT NULL,
    CONSTRAINT PK_Floors PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_Floors_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels(HotelId) ON DELETE CASCADE,
    CONSTRAINT FK_Floors_Buildings FOREIGN KEY (HotelId, BuildingId) REFERENCES dbo.Buildings(HotelId, Id),
    CONSTRAINT CK_Floors_Status CHECK (Status IN ('Active','Inactive'))
);
GO
CREATE UNIQUE INDEX UX_Floors_Hotel_Code_NotDeleted ON dbo.Floors(HotelId, FloorCode) WHERE IsDeleted = 0;
GO
CREATE UNIQUE INDEX UQ_Floors_HotelId_BuildingId_Id ON dbo.Floors(HotelId, BuildingId, Id);
GO

CREATE TABLE dbo.RoomTypes
(
    RoomTypeId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_RoomTypes_RoomTypeId DEFAULT NEWSEQUENTIALID(),
    HotelId UNIQUEIDENTIFIER NOT NULL,
    Name NVARCHAR(100) NOT NULL,
    MaxAdults TINYINT NOT NULL CONSTRAINT DF_RoomTypes_MaxAdults DEFAULT 2,
    MaxChildren TINYINT NOT NULL CONSTRAINT DF_RoomTypes_MaxChildren DEFAULT 0,
    BasePrice DECIMAL(18,2) NOT NULL CONSTRAINT DF_RoomTypes_BasePrice DEFAULT 0,
    IsActive BIT NOT NULL CONSTRAINT DF_RoomTypes_IsActive DEFAULT 1,
    RoomTypeCode NVARCHAR(30) NOT NULL,
    RoomTypeName NVARCHAR(100) NOT NULL,
    Description NVARCHAR(1000) NULL,
    BaseOccupancy INT NOT NULL CONSTRAINT DF_RoomTypes_BaseOccupancy DEFAULT 1,
    MaxOccupancy INT NOT NULL CONSTRAINT DF_RoomTypes_MaxOccupancy DEFAULT 1,
    BaseRate DECIMAL(18,2) NULL,
    DisplayOrder INT NOT NULL CONSTRAINT DF_RoomTypes_DisplayOrder DEFAULT 0,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_RoomTypes_Status DEFAULT 'Active',
    CreatedBy UNIQUEIDENTIFIER NULL,
    CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_RoomTypes_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
    ModifiedBy UNIQUEIDENTIFIER NULL,
    ModifiedOnUtc DATETIME2(7) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_RoomTypes_IsDeleted DEFAULT 0,
    DeletedBy UNIQUEIDENTIFIER NULL,
    DeletedOnUtc DATETIME2(7) NULL,
    RowVersion ROWVERSION NOT NULL,
    CONSTRAINT PK_RoomTypes PRIMARY KEY CLUSTERED (RoomTypeId),
    CONSTRAINT FK_RoomTypes_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels(HotelId) ON DELETE CASCADE,
    CONSTRAINT CK_RoomTypes_Occupancy CHECK (BaseOccupancy >= 1 AND MaxOccupancy >= BaseOccupancy AND MaxAdults >= 1),
    CONSTRAINT CK_RoomTypes_Rates CHECK (BasePrice >= 0 AND (BaseRate IS NULL OR BaseRate >= 0)),
    CONSTRAINT CK_RoomTypes_Status CHECK (Status IN ('Active','Inactive'))
);
GO
CREATE UNIQUE INDEX UX_RoomTypes_Hotel_Code_NotDeleted
ON dbo.RoomTypes(HotelId, RoomTypeCode)
WHERE IsDeleted = 0 AND RoomTypeCode IS NOT NULL;
GO
CREATE UNIQUE INDEX UQ_RoomTypes_HotelId_RoomTypeId ON dbo.RoomTypes(HotelId, RoomTypeId);
GO
CREATE INDEX IX_RoomTypes_Hotel_Status ON dbo.RoomTypes(HotelId, Status, IsDeleted);
GO

CREATE TABLE dbo.Rooms
(
    RoomId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_Rooms_RoomId DEFAULT NEWSEQUENTIALID(),
    RoomTypeId UNIQUEIDENTIFIER NOT NULL,
    RoomNumber NVARCHAR(50) NOT NULL,
    Floor TINYINT NULL,
    IsActive BIT NOT NULL CONSTRAINT DF_Rooms_IsActive DEFAULT 1,
    HotelId UNIQUEIDENTIFIER NULL,
    BuildingId BIGINT NULL,
    FloorId BIGINT NULL,
    RoomName NVARCHAR(100) NULL,
    RoomDisplayName NVARCHAR(150) NULL,
    RoomDescription NVARCHAR(1000) NULL,
    BedTypeId BIGINT NULL,
    RoomViewTypeId BIGINT NULL,
    PhoneExtension NVARCHAR(20) NULL,
    KeyCardNumber NVARCHAR(100) NULL,
    DoorLockReference NVARCHAR(100) NULL,
    AreaSqFt DECIMAL(18,2) NULL,
    AreaSqMtr DECIMAL(18,2) NULL,
    SmokingAllowed BIT NOT NULL CONSTRAINT DF_Rooms_SmokingAllowed DEFAULT 0,
    ExtraBedAllowed BIT NOT NULL CONSTRAINT DF_Rooms_ExtraBedAllowed DEFAULT 0,
    MaxExtraBeds INT NOT NULL CONSTRAINT DF_Rooms_MaxExtraBeds DEFAULT 0,
    OccupancyStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_Rooms_OccupancyStatus DEFAULT 'Vacant',
    HousekeepingStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_Rooms_HousekeepingStatus DEFAULT 'Clean',
    MaintenanceStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_Rooms_MaintenanceStatus DEFAULT 'None',
    OperationalStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_Rooms_OperationalStatus DEFAULT 'Active',
    IsAvailableForBooking BIT NOT NULL CONSTRAINT DF_Rooms_IsAvailableForBooking DEFAULT 1,
    IsFeatured BIT NOT NULL CONSTRAINT DF_Rooms_IsFeatured DEFAULT 0,
    DisplayOrder INT NOT NULL CONSTRAINT DF_Rooms_DisplayOrder DEFAULT 0,
    Remarks NVARCHAR(500) NULL,
    CreatedBy UNIQUEIDENTIFIER NULL,
    CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_Rooms_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
    ModifiedBy UNIQUEIDENTIFIER NULL,
    ModifiedOnUtc DATETIME2(7) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_Rooms_IsDeleted DEFAULT 0,
    DeletedBy UNIQUEIDENTIFIER NULL,
    DeletedOnUtc DATETIME2(7) NULL,
    RowVersion ROWVERSION NOT NULL,
    CONSTRAINT PK_Rooms PRIMARY KEY CLUSTERED (RoomId),
    CONSTRAINT FK_Rooms_RoomTypes FOREIGN KEY (RoomTypeId) REFERENCES dbo.RoomTypes(RoomTypeId) ON DELETE CASCADE,
    CONSTRAINT FK_Rooms_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels(HotelId),
    CONSTRAINT FK_Rooms_Buildings FOREIGN KEY (HotelId, BuildingId) REFERENCES dbo.Buildings(HotelId, Id),
    CONSTRAINT FK_Rooms_Floors FOREIGN KEY (HotelId, BuildingId, FloorId) REFERENCES dbo.Floors(HotelId, BuildingId, Id),
    CONSTRAINT FK_Rooms_BedTypes FOREIGN KEY (BedTypeId) REFERENCES dbo.BedTypes(Id),
    CONSTRAINT FK_Rooms_RoomViewTypes FOREIGN KEY (RoomViewTypeId) REFERENCES dbo.RoomViewTypes(Id),
    CONSTRAINT CK_Rooms_Area CHECK ((AreaSqFt IS NULL OR AreaSqFt > 0) AND (AreaSqMtr IS NULL OR AreaSqMtr > 0)),
    CONSTRAINT CK_Rooms_MaxExtraBeds CHECK (MaxExtraBeds >= 0),
    CONSTRAINT CK_Rooms_OccupancyStatus CHECK (OccupancyStatus IN ('Vacant','Occupied','Reserved','DueIn','DueOut','CheckedOut')),
    CONSTRAINT CK_Rooms_HousekeepingStatus CHECK (HousekeepingStatus IN ('Clean','Dirty','InCleaning','Inspected','Blocked')),
    CONSTRAINT CK_Rooms_MaintenanceStatus CHECK (MaintenanceStatus IN ('None','UnderMaintenance','OutOfService','OutOfOrder')),
    CONSTRAINT CK_Rooms_OperationalStatus CHECK (OperationalStatus IN ('Active','Inactive'))
);
GO
CREATE UNIQUE INDEX UX_Rooms_Hotel_RoomNumber_NotDeleted
ON dbo.Rooms(HotelId, RoomNumber)
WHERE IsDeleted = 0 AND HotelId IS NOT NULL;
GO
CREATE INDEX IX_Rooms_RoomTypeId ON dbo.Rooms(RoomTypeId);
GO
CREATE INDEX IX_Rooms_Hotel_Building_Floor ON dbo.Rooms(HotelId, BuildingId, FloorId, IsDeleted);
GO
CREATE INDEX IX_Rooms_AvailableForBooking
ON dbo.Rooms(HotelId, RoomTypeId, IsAvailableForBooking, OperationalStatus, OccupancyStatus, HousekeepingStatus, MaintenanceStatus);
GO

CREATE TABLE dbo.RoomAvailability
(
    RoomId UNIQUEIDENTIFIER NOT NULL,
    [Date] DATE NOT NULL,
    IsBooked BIT NOT NULL CONSTRAINT DF_RoomAvailability_IsBooked DEFAULT 0,
    PriceOverride DECIMAL(18,2) NULL,
    CONSTRAINT PK_RoomAvailability PRIMARY KEY CLUSTERED (RoomId, [Date]),
    CONSTRAINT FK_RoomAvailability_Rooms FOREIGN KEY (RoomId) REFERENCES dbo.Rooms(RoomId) ON DELETE CASCADE,
    CONSTRAINT CK_RoomAvailability_PriceOverride CHECK (PriceOverride IS NULL OR PriceOverride >= 0)
);
GO

CREATE TABLE dbo.RoomStatusHistory
(
    Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_RoomStatusHistory_Id DEFAULT NEWSEQUENTIALID(),
    RoomId UNIQUEIDENTIFIER NOT NULL,
    PreviousOccupancyStatus NVARCHAR(30) NULL,
    NewOccupancyStatus NVARCHAR(30) NULL,
    PreviousHousekeepingStatus NVARCHAR(30) NULL,
    NewHousekeepingStatus NVARCHAR(30) NULL,
    PreviousMaintenanceStatus NVARCHAR(30) NULL,
    NewMaintenanceStatus NVARCHAR(30) NULL,
    PreviousOperationalStatus NVARCHAR(30) NULL,
    NewOperationalStatus NVARCHAR(30) NULL,
    PreviousIsAvailableForBooking BIT NULL,
    NewIsAvailableForBooking BIT NULL,
    EffectiveFrom DATE NULL,
    EffectiveTo DATE NULL,
    Reason NVARCHAR(500) NULL,
    OverrideAllowed BIT NOT NULL CONSTRAINT DF_RoomStatusHistory_OverrideAllowed DEFAULT 0,
    CreatedBy UNIQUEIDENTIFIER NULL,
    CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_RoomStatusHistory_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
    CorrelationId NVARCHAR(100) NULL,
    CONSTRAINT PK_RoomStatusHistory PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_RoomStatusHistory_Rooms FOREIGN KEY (RoomId) REFERENCES dbo.Rooms(RoomId) ON DELETE CASCADE,
    CONSTRAINT CK_RoomStatusHistory_Dates CHECK (EffectiveTo IS NULL OR EffectiveFrom IS NULL OR EffectiveTo >= EffectiveFrom)
);
GO
CREATE INDEX IX_RoomStatusHistory_RoomId ON dbo.RoomStatusHistory(RoomId, CreatedOnUtc);
GO

CREATE TABLE dbo.RoomMediaAssets
(
    Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_RoomMediaAssets_Id DEFAULT NEWSEQUENTIALID(),
    RoomId UNIQUEIDENTIFIER NOT NULL,
    HotelId UNIQUEIDENTIFIER NOT NULL,
    AssetType NVARCHAR(30) NOT NULL CONSTRAINT DF_RoomMediaAssets_AssetType DEFAULT 'Photo',
    FileName NVARCHAR(255) NULL,
    FileUrl NVARCHAR(1000) NULL,
    FileStoragePath NVARCHAR(1000) NULL,
    ContentType NVARCHAR(100) NULL,
    FileSizeInBytes BIGINT NULL,
    AltText NVARCHAR(250) NULL,
    DisplayOrder INT NOT NULL CONSTRAINT DF_RoomMediaAssets_DisplayOrder DEFAULT 0,
    IsPrimary BIT NOT NULL CONSTRAINT DF_RoomMediaAssets_IsPrimary DEFAULT 0,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_RoomMediaAssets_Status DEFAULT 'Active',
    CreatedBy UNIQUEIDENTIFIER NULL,
    CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_RoomMediaAssets_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
    ModifiedBy UNIQUEIDENTIFIER NULL,
    ModifiedOnUtc DATETIME2(7) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_RoomMediaAssets_IsDeleted DEFAULT 0,
    CONSTRAINT PK_RoomMediaAssets PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_RoomMediaAssets_Rooms FOREIGN KEY (RoomId) REFERENCES dbo.Rooms(RoomId) ON DELETE CASCADE,
    CONSTRAINT FK_RoomMediaAssets_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels(HotelId),
    CONSTRAINT CK_RoomMediaAssets_FileSize CHECK (FileSizeInBytes IS NULL OR FileSizeInBytes >= 0),
    CONSTRAINT CK_RoomMediaAssets_Status CHECK (Status IN ('Active','Inactive'))
);
GO
CREATE INDEX IX_RoomMediaAssets_RoomId ON dbo.RoomMediaAssets(RoomId, Status, IsDeleted);
GO
CREATE INDEX IX_RoomMediaAssets_HotelId ON dbo.RoomMediaAssets(HotelId, AssetType, Status, IsDeleted);
GO

CREATE TABLE dbo.RoomImportBatches
(
    Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_RoomImportBatches_Id DEFAULT NEWSEQUENTIALID(),
    HotelId UNIQUEIDENTIFIER NOT NULL,
    SourceType NVARCHAR(30) NOT NULL CONSTRAINT DF_RoomImportBatches_SourceType DEFAULT 'BulkCreate',
    FileName NVARCHAR(255) NULL,
    Status NVARCHAR(30) NOT NULL CONSTRAINT DF_RoomImportBatches_Status DEFAULT 'Draft',
    TotalRows INT NOT NULL CONSTRAINT DF_RoomImportBatches_TotalRows DEFAULT 0,
    ValidRows INT NOT NULL CONSTRAINT DF_RoomImportBatches_ValidRows DEFAULT 0,
    FailedRows INT NOT NULL CONSTRAINT DF_RoomImportBatches_FailedRows DEFAULT 0,
    CreatedBy UNIQUEIDENTIFIER NULL,
    CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_RoomImportBatches_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
    CompletedOnUtc DATETIME2(7) NULL,
    CONSTRAINT PK_RoomImportBatches PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_RoomImportBatches_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels(HotelId) ON DELETE CASCADE,
    CONSTRAINT CK_RoomImportBatches_Counts CHECK (TotalRows >= 0 AND ValidRows >= 0 AND FailedRows >= 0),
    CONSTRAINT CK_RoomImportBatches_Status CHECK (Status IN ('Draft','Processing','Completed','Failed'))
);
GO
CREATE INDEX IX_RoomImportBatches_HotelId ON dbo.RoomImportBatches(HotelId, CreatedOnUtc);
GO

CREATE TABLE dbo.RoomImportRows
(
    Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_RoomImportRows_Id DEFAULT NEWSEQUENTIALID(),
    BatchId UNIQUEIDENTIFIER NOT NULL,
    RowNumber INT NOT NULL,
    HotelCode NVARCHAR(30) NULL,
    BuildingCode NVARCHAR(30) NULL,
    FloorCode NVARCHAR(30) NULL,
    RoomTypeCode NVARCHAR(30) NULL,
    RoomNumber NVARCHAR(50) NULL,
    RoomName NVARCHAR(100) NULL,
    BedTypeCode NVARCHAR(30) NULL,
    RoomViewTypeCode NVARCHAR(30) NULL,
    ValidationStatus NVARCHAR(20) NOT NULL CONSTRAINT DF_RoomImportRows_ValidationStatus DEFAULT 'Valid',
    Message NVARCHAR(1000) NULL,
    CreatedRoomId UNIQUEIDENTIFIER NULL,
    CONSTRAINT PK_RoomImportRows PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_RoomImportRows_Batches FOREIGN KEY (BatchId) REFERENCES dbo.RoomImportBatches(Id) ON DELETE CASCADE,
    CONSTRAINT CK_RoomImportRows_RowNumber CHECK (RowNumber > 0),
    CONSTRAINT CK_RoomImportRows_ValidationStatus CHECK (ValidationStatus IN ('Valid','Invalid','Imported','Skipped'))
);
GO
CREATE INDEX IX_RoomImportRows_BatchId ON dbo.RoomImportRows(BatchId, RowNumber);
GO

/* ============================================================
   6. Amenity mapping tables
   ============================================================ */

CREATE TABLE dbo.HotelAmenities
(
    Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_HotelAmenities_Id DEFAULT NEWSEQUENTIALID(),
    HotelId UNIQUEIDENTIFIER NOT NULL,
    AmenityId INT NOT NULL,
    IsAvailable BIT NOT NULL CONSTRAINT DF_HotelAmenities_IsAvailable DEFAULT 1,
    IsFree BIT NOT NULL CONSTRAINT DF_HotelAmenities_IsFree DEFAULT 1,
    ChargeAmount DECIMAL(18,2) NULL,
    Description NVARCHAR(500) NULL,
    DisplayOrder INT NOT NULL CONSTRAINT DF_HotelAmenities_DisplayOrder DEFAULT 0,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_HotelAmenities_Status DEFAULT 'Active',
    CreatedBy UNIQUEIDENTIFIER NULL,
    CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_HotelAmenities_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
    ModifiedBy UNIQUEIDENTIFIER NULL,
    ModifiedOnUtc DATETIME2(7) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_HotelAmenities_IsDeleted DEFAULT 0,
    CONSTRAINT PK_HotelAmenities PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_HotelAmenities_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels(HotelId) ON DELETE CASCADE,
    CONSTRAINT FK_HotelAmenities_Amenities FOREIGN KEY (AmenityId) REFERENCES dbo.Amenities(Id) ON DELETE CASCADE,
    CONSTRAINT CK_HotelAmenities_ChargeAmount CHECK (ChargeAmount IS NULL OR ChargeAmount >= 0),
    CONSTRAINT CK_HotelAmenities_Status CHECK (Status IN ('Active','Inactive'))
);
GO
CREATE UNIQUE INDEX UX_HotelAmenities_Hotel_Amenity_NotDeleted ON dbo.HotelAmenities(HotelId, AmenityId) WHERE IsDeleted = 0;
GO

CREATE TABLE dbo.RoomTypeAmenities
(
    Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_RoomTypeAmenities_Id DEFAULT NEWSEQUENTIALID(),
    RoomTypeId UNIQUEIDENTIFIER NOT NULL,
    AmenityId INT NOT NULL,
    IsAvailable BIT NOT NULL CONSTRAINT DF_RoomTypeAmenities_IsAvailable DEFAULT 1,
    IsFree BIT NOT NULL CONSTRAINT DF_RoomTypeAmenities_IsFree DEFAULT 1,
    ChargeAmount DECIMAL(18,2) NULL,
    Description NVARCHAR(500) NULL,
    DisplayOrder INT NOT NULL CONSTRAINT DF_RoomTypeAmenities_DisplayOrder DEFAULT 0,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_RoomTypeAmenities_Status DEFAULT 'Active',
    CreatedBy UNIQUEIDENTIFIER NULL,
    CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_RoomTypeAmenities_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
    ModifiedBy UNIQUEIDENTIFIER NULL,
    ModifiedOnUtc DATETIME2(7) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_RoomTypeAmenities_IsDeleted DEFAULT 0,
    CONSTRAINT PK_RoomTypeAmenities PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_RoomTypeAmenities_RoomTypes FOREIGN KEY (RoomTypeId) REFERENCES dbo.RoomTypes(RoomTypeId) ON DELETE CASCADE,
    CONSTRAINT FK_RoomTypeAmenities_Amenities FOREIGN KEY (AmenityId) REFERENCES dbo.Amenities(Id) ON DELETE CASCADE,
    CONSTRAINT CK_RoomTypeAmenities_ChargeAmount CHECK (ChargeAmount IS NULL OR ChargeAmount >= 0),
    CONSTRAINT CK_RoomTypeAmenities_Status CHECK (Status IN ('Active','Inactive'))
);
GO
CREATE UNIQUE INDEX UX_RoomTypeAmenities_RoomType_Amenity_NotDeleted ON dbo.RoomTypeAmenities(RoomTypeId, AmenityId) WHERE IsDeleted = 0;
GO

CREATE TABLE dbo.RoomAmenities
(
    Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_RoomAmenities_Id DEFAULT NEWSEQUENTIALID(),
    RoomId UNIQUEIDENTIFIER NOT NULL,
    AmenityId INT NOT NULL,
    IsAvailable BIT NOT NULL CONSTRAINT DF_RoomAmenities_IsAvailable DEFAULT 1,
    IsFree BIT NOT NULL CONSTRAINT DF_RoomAmenities_IsFree DEFAULT 1,
    ChargeAmount DECIMAL(18,2) NULL,
    Description NVARCHAR(500) NULL,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_RoomAmenities_Status DEFAULT 'Active',
    CreatedBy UNIQUEIDENTIFIER NULL,
    CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_RoomAmenities_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
    ModifiedBy UNIQUEIDENTIFIER NULL,
    ModifiedOnUtc DATETIME2(7) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_RoomAmenities_IsDeleted DEFAULT 0,
    CONSTRAINT PK_RoomAmenities PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_RoomAmenities_Rooms FOREIGN KEY (RoomId) REFERENCES dbo.Rooms(RoomId) ON DELETE CASCADE,
    CONSTRAINT FK_RoomAmenities_Amenities FOREIGN KEY (AmenityId) REFERENCES dbo.Amenities(Id) ON DELETE CASCADE,
    CONSTRAINT CK_RoomAmenities_ChargeAmount CHECK (ChargeAmount IS NULL OR ChargeAmount >= 0),
    CONSTRAINT CK_RoomAmenities_Status CHECK (Status IN ('Active','Inactive'))
);
GO
CREATE UNIQUE INDEX UX_RoomAmenities_Room_Amenity_NotDeleted ON dbo.RoomAmenities(RoomId, AmenityId) WHERE IsDeleted = 0;
GO

/* ============================================================
   7. Rate, promo, corporate, and notification support masters
   ============================================================ */

CREATE TABLE dbo.RatePlans
(
    Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_RatePlans_Id DEFAULT NEWSEQUENTIALID(),
    HotelId UNIQUEIDENTIFIER NOT NULL,
    RatePlanCode NVARCHAR(30) NOT NULL,
    RatePlanName NVARCHAR(150) NOT NULL,
    Description NVARCHAR(1000) NULL,
    MealPlanId INT NULL,
    CancellationPolicyId INT NULL,
    NoShowPolicyId INT NULL,
    IsRefundable BIT NOT NULL CONSTRAINT DF_RatePlans_IsRefundable DEFAULT 1,
    PayAtHotelAllowed BIT NOT NULL CONSTRAINT DF_RatePlans_PayAtHotelAllowed DEFAULT 1,
    OnlinePaymentRequired BIT NOT NULL CONSTRAINT DF_RatePlans_OnlinePaymentRequired DEFAULT 0,
    MinimumStayNights INT NULL,
    MaximumStayNights INT NULL,
    DisplayOrder INT NOT NULL CONSTRAINT DF_RatePlans_DisplayOrder DEFAULT 0,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_RatePlans_Status DEFAULT 'Active',
    CreatedBy UNIQUEIDENTIFIER NULL,
    CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_RatePlans_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
    ModifiedBy UNIQUEIDENTIFIER NULL,
    ModifiedOnUtc DATETIME2(7) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_RatePlans_IsDeleted DEFAULT 0,
    RowVersion ROWVERSION NOT NULL,
    CONSTRAINT PK_RatePlans PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_RatePlans_HotelId_Id UNIQUE (HotelId, Id),
    CONSTRAINT FK_RatePlans_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels(HotelId) ON DELETE CASCADE,
    CONSTRAINT FK_RatePlans_MealPlans FOREIGN KEY (MealPlanId) REFERENCES dbo.MealPlans(Id),
    CONSTRAINT FK_RatePlans_CancellationPolicies FOREIGN KEY (CancellationPolicyId) REFERENCES dbo.CancellationPolicies(Id),
    CONSTRAINT FK_RatePlans_NoShowPolicies FOREIGN KEY (NoShowPolicyId) REFERENCES dbo.CancellationPolicies(Id),
    CONSTRAINT CK_RatePlans_StayNights CHECK ((MinimumStayNights IS NULL OR MinimumStayNights >= 1) AND (MaximumStayNights IS NULL OR MinimumStayNights IS NULL OR MaximumStayNights >= MinimumStayNights)),
    CONSTRAINT CK_RatePlans_Status CHECK (Status IN ('Active','Inactive'))
);
GO
CREATE UNIQUE INDEX UX_RatePlans_Hotel_Code_NotDeleted ON dbo.RatePlans(HotelId, RatePlanCode) WHERE IsDeleted = 0;
GO

CREATE TABLE dbo.RoomRateCalendars
(
    Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_RoomRateCalendars_Id DEFAULT NEWSEQUENTIALID(),
    HotelId UNIQUEIDENTIFIER NOT NULL,
    RoomTypeId UNIQUEIDENTIFIER NOT NULL,
    RatePlanId UNIQUEIDENTIFIER NOT NULL,
    RateDate DATE NOT NULL,
    BaseRate DECIMAL(18,2) NOT NULL,
    ExtraAdultRate DECIMAL(18,2) NOT NULL CONSTRAINT DF_RoomRateCalendars_ExtraAdultRate DEFAULT 0,
    ExtraChildRate DECIMAL(18,2) NOT NULL CONSTRAINT DF_RoomRateCalendars_ExtraChildRate DEFAULT 0,
    ExtraBedRate DECIMAL(18,2) NOT NULL CONSTRAINT DF_RoomRateCalendars_ExtraBedRate DEFAULT 0,
    MinimumStayNights INT NULL,
    MaximumStayNights INT NULL,
    StopSell BIT NOT NULL CONSTRAINT DF_RoomRateCalendars_StopSell DEFAULT 0,
    TaxProfileId INT NULL,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_RoomRateCalendars_Status DEFAULT 'Active',
    CreatedBy UNIQUEIDENTIFIER NULL,
    CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_RoomRateCalendars_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
    ModifiedBy UNIQUEIDENTIFIER NULL,
    ModifiedOnUtc DATETIME2(7) NULL,
    RowVersion ROWVERSION NOT NULL,
    CONSTRAINT PK_RoomRateCalendars PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_RoomRateCalendars_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels(HotelId) ON DELETE CASCADE,
    CONSTRAINT FK_RoomRateCalendars_RoomTypes FOREIGN KEY (HotelId, RoomTypeId) REFERENCES dbo.RoomTypes(HotelId, RoomTypeId),
    CONSTRAINT FK_RoomRateCalendars_RatePlans FOREIGN KEY (HotelId, RatePlanId) REFERENCES dbo.RatePlans(HotelId, Id),
    CONSTRAINT FK_RoomRateCalendars_TaxProfiles FOREIGN KEY (TaxProfileId) REFERENCES dbo.TaxProfiles(Id),
    CONSTRAINT CK_RoomRateCalendars_Rates CHECK (BaseRate >= 0 AND ExtraAdultRate >= 0 AND ExtraChildRate >= 0 AND ExtraBedRate >= 0),
    CONSTRAINT CK_RoomRateCalendars_Status CHECK (Status IN ('Active','Inactive'))
);
GO
CREATE UNIQUE INDEX UX_RoomRateCalendars_Hotel_RoomType_RatePlan_Date ON dbo.RoomRateCalendars(HotelId, RoomTypeId, RatePlanId, RateDate);
GO

CREATE TABLE dbo.RoomInventories
(
    Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_RoomInventories_Id DEFAULT NEWSEQUENTIALID(),
    HotelId UNIQUEIDENTIFIER NOT NULL,
    RoomTypeId UNIQUEIDENTIFIER NOT NULL,
    InventoryDate DATE NOT NULL,
    TotalRooms INT NOT NULL CONSTRAINT DF_RoomInventories_TotalRooms DEFAULT 0,
    BookedRooms INT NOT NULL CONSTRAINT DF_RoomInventories_BookedRooms DEFAULT 0,
    BlockedRooms INT NOT NULL CONSTRAINT DF_RoomInventories_BlockedRooms DEFAULT 0,
    AvailableRooms AS (TotalRooms - BookedRooms - BlockedRooms) PERSISTED,
    StopSell BIT NOT NULL CONSTRAINT DF_RoomInventories_StopSell DEFAULT 0,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_RoomInventories_Status DEFAULT 'Active',
    Remarks NVARCHAR(1000) NULL,
    CreatedBy UNIQUEIDENTIFIER NULL,
    CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_RoomInventories_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
    ModifiedBy UNIQUEIDENTIFIER NULL,
    ModifiedOnUtc DATETIME2(7) NULL,
    RowVersion ROWVERSION NOT NULL,
    CONSTRAINT PK_RoomInventories PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_RoomInventories_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels(HotelId) ON DELETE CASCADE,
    CONSTRAINT FK_RoomInventories_RoomTypes FOREIGN KEY (HotelId, RoomTypeId) REFERENCES dbo.RoomTypes(HotelId, RoomTypeId),
    CONSTRAINT CK_RoomInventories_Counts CHECK (TotalRooms >= 0 AND BookedRooms >= 0 AND BlockedRooms >= 0 AND (BookedRooms + BlockedRooms) <= TotalRooms),
    CONSTRAINT CK_RoomInventories_Status CHECK (Status IN ('Active','Inactive'))
);
GO
CREATE UNIQUE INDEX UX_RoomInventories_Hotel_RoomType_Date ON dbo.RoomInventories(HotelId, RoomTypeId, InventoryDate);
GO

CREATE TABLE dbo.PromoCodes
(
    Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_PromoCodes_Id DEFAULT NEWSEQUENTIALID(),
    HotelId UNIQUEIDENTIFIER NOT NULL,
    PromoCode NVARCHAR(50) NOT NULL,
    PromoName NVARCHAR(150) NOT NULL,
    Description NVARCHAR(1000) NULL,
    DiscountType NVARCHAR(20) NOT NULL,
    DiscountValue DECIMAL(18,2) NOT NULL,
    MinimumBookingAmount DECIMAL(18,2) NULL,
    MaximumDiscountAmount DECIMAL(18,2) NULL,
    ValidFrom DATETIME2(7) NOT NULL,
    ValidTo DATETIME2(7) NOT NULL,
    UsageLimit INT NULL,
    PerCustomerLimit INT NULL,
    UsedCount INT NOT NULL CONSTRAINT DF_PromoCodes_UsedCount DEFAULT 0,
    IsPublic BIT NOT NULL CONSTRAINT DF_PromoCodes_IsPublic DEFAULT 1,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_PromoCodes_Status DEFAULT 'Active',
    CreatedBy UNIQUEIDENTIFIER NULL,
    CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_PromoCodes_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
    ModifiedBy UNIQUEIDENTIFIER NULL,
    ModifiedOnUtc DATETIME2(7) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_PromoCodes_IsDeleted DEFAULT 0,
    RowVersion ROWVERSION NOT NULL,
    CONSTRAINT PK_PromoCodes PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_PromoCodes_HotelId_Id UNIQUE (HotelId, Id),
    CONSTRAINT FK_PromoCodes_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels(HotelId) ON DELETE CASCADE,
    CONSTRAINT CK_PromoCodes_DiscountType CHECK (DiscountType IN ('Percentage','FixedAmount','FreeNight','PackageDiscount')),
    CONSTRAINT CK_PromoCodes_DiscountValue CHECK (DiscountValue >= 0),
    CONSTRAINT CK_PromoCodes_Dates CHECK (ValidTo >= ValidFrom),
    CONSTRAINT CK_PromoCodes_Status CHECK (Status IN ('Active','Inactive','Expired'))
);
GO
CREATE UNIQUE INDEX UX_PromoCodes_Hotel_Code_NotDeleted ON dbo.PromoCodes(HotelId, PromoCode) WHERE IsDeleted = 0;
GO

CREATE TABLE dbo.PromoCodeRoomTypes
(
    PromoCodeId UNIQUEIDENTIFIER NOT NULL,
    HotelId UNIQUEIDENTIFIER NOT NULL,
    RoomTypeId UNIQUEIDENTIFIER NOT NULL,
    CONSTRAINT PK_PromoCodeRoomTypes PRIMARY KEY CLUSTERED (PromoCodeId, RoomTypeId),
    CONSTRAINT FK_PromoCodeRoomTypes_PromoCodes FOREIGN KEY (HotelId, PromoCodeId) REFERENCES dbo.PromoCodes(HotelId, Id) ON DELETE CASCADE,
    CONSTRAINT FK_PromoCodeRoomTypes_RoomTypes FOREIGN KEY (HotelId, RoomTypeId) REFERENCES dbo.RoomTypes(HotelId, RoomTypeId)
);
GO

CREATE TABLE dbo.PromoCodeRatePlans
(
    PromoCodeId UNIQUEIDENTIFIER NOT NULL,
    HotelId UNIQUEIDENTIFIER NOT NULL,
    RatePlanId UNIQUEIDENTIFIER NOT NULL,
    CONSTRAINT PK_PromoCodeRatePlans PRIMARY KEY CLUSTERED (PromoCodeId, RatePlanId),
    CONSTRAINT FK_PromoCodeRatePlans_PromoCodes FOREIGN KEY (HotelId, PromoCodeId) REFERENCES dbo.PromoCodes(HotelId, Id) ON DELETE CASCADE,
    CONSTRAINT FK_PromoCodeRatePlans_RatePlans FOREIGN KEY (HotelId, RatePlanId) REFERENCES dbo.RatePlans(HotelId, Id)
);
GO

CREATE TABLE dbo.CorporateCustomers
(
    Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_CorporateCustomers_Id DEFAULT NEWSEQUENTIALID(),
    HotelId UNIQUEIDENTIFIER NOT NULL,
    CorporateCode NVARCHAR(30) NOT NULL,
    CompanyName NVARCHAR(200) NOT NULL,
    ContactPersonName NVARCHAR(150) NULL,
    Email NVARCHAR(254) NULL,
    Phone NVARCHAR(30) NULL,
    BillingAddress NVARCHAR(1000) NULL,
    TaxRegistrationNumber NVARCHAR(80) NULL,
    CreditLimit DECIMAL(18,2) NULL,
    PaymentTermsDays INT NULL,
    ContractRatePlanId UNIQUEIDENTIFIER NULL,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_CorporateCustomers_Status DEFAULT 'Active',
    Remarks NVARCHAR(1000) NULL,
    CreatedBy UNIQUEIDENTIFIER NULL,
    CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_CorporateCustomers_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
    ModifiedBy UNIQUEIDENTIFIER NULL,
    ModifiedOnUtc DATETIME2(7) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_CorporateCustomers_IsDeleted DEFAULT 0,
    RowVersion ROWVERSION NOT NULL,
    CONSTRAINT PK_CorporateCustomers PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_CorporateCustomers_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels(HotelId) ON DELETE CASCADE,
    CONSTRAINT FK_CorporateCustomers_RatePlans FOREIGN KEY (HotelId, ContractRatePlanId) REFERENCES dbo.RatePlans(HotelId, Id),
    CONSTRAINT CK_CorporateCustomers_CreditLimit CHECK (CreditLimit IS NULL OR CreditLimit >= 0),
    CONSTRAINT CK_CorporateCustomers_Status CHECK (Status IN ('Active','Inactive','Blocked'))
);
GO
CREATE UNIQUE INDEX UX_CorporateCustomers_Hotel_Code_NotDeleted ON dbo.CorporateCustomers(HotelId, CorporateCode) WHERE IsDeleted = 0;
GO

CREATE TABLE dbo.TravelAgents
(
    Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_TravelAgents_Id DEFAULT NEWSEQUENTIALID(),
    HotelId UNIQUEIDENTIFIER NOT NULL,
    AgentCode NVARCHAR(30) NOT NULL,
    AgentName NVARCHAR(200) NOT NULL,
    AgentType NVARCHAR(30) NOT NULL,
    ContactPersonName NVARCHAR(150) NULL,
    Email NVARCHAR(254) NULL,
    Phone NVARCHAR(30) NULL,
    BillingAddress NVARCHAR(1000) NULL,
    TaxRegistrationNumber NVARCHAR(80) NULL,
    CommissionType NVARCHAR(20) NULL,
    CommissionValue DECIMAL(18,2) NULL,
    PaymentTermsDays INT NULL,
    ExternalAgentCode NVARCHAR(100) NULL,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_TravelAgents_Status DEFAULT 'Active',
    Remarks NVARCHAR(1000) NULL,
    CreatedBy UNIQUEIDENTIFIER NULL,
    CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_TravelAgents_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
    ModifiedBy UNIQUEIDENTIFIER NULL,
    ModifiedOnUtc DATETIME2(7) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_TravelAgents_IsDeleted DEFAULT 0,
    RowVersion ROWVERSION NOT NULL,
    CONSTRAINT PK_TravelAgents PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_TravelAgents_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels(HotelId) ON DELETE CASCADE,
    CONSTRAINT CK_TravelAgents_AgentType CHECK (AgentType IN ('TravelAgent','OTA','CorporateAgent','LocalAgent','ChannelManager')),
    CONSTRAINT CK_TravelAgents_Status CHECK (Status IN ('Active','Inactive','Blocked'))
);
GO
CREATE UNIQUE INDEX UX_TravelAgents_Hotel_Code_NotDeleted ON dbo.TravelAgents(HotelId, AgentCode) WHERE IsDeleted = 0;
GO

CREATE TABLE dbo.NotificationTemplates
(
    Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_NotificationTemplates_Id DEFAULT NEWSEQUENTIALID(),
    HotelId UNIQUEIDENTIFIER NULL,
    TemplateCode NVARCHAR(50) NOT NULL,
    TemplateName NVARCHAR(150) NOT NULL,
    TemplateType NVARCHAR(50) NOT NULL,
    Channel NVARCHAR(20) NOT NULL,
    Subject NVARCHAR(250) NULL,
    Body NVARCHAR(MAX) NOT NULL,
    VariablesJson NVARCHAR(MAX) NULL,
    LanguageCode NVARCHAR(10) NULL,
    IsDefault BIT NOT NULL CONSTRAINT DF_NotificationTemplates_IsDefault DEFAULT 0,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_NotificationTemplates_Status DEFAULT 'Active',
    CreatedBy UNIQUEIDENTIFIER NULL,
    CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_NotificationTemplates_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
    ModifiedBy UNIQUEIDENTIFIER NULL,
    ModifiedOnUtc DATETIME2(7) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_NotificationTemplates_IsDeleted DEFAULT 0,
    RowVersion ROWVERSION NOT NULL,
    CONSTRAINT PK_NotificationTemplates PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_NotificationTemplates_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels(HotelId) ON DELETE CASCADE,
    CONSTRAINT CK_NotificationTemplates_Channel CHECK (Channel IN ('Email','SMS','WhatsApp','Push')),
    CONSTRAINT CK_NotificationTemplates_Status CHECK (Status IN ('Active','Inactive'))
);
GO
CREATE UNIQUE INDEX UX_NotificationTemplates_Global_Code_NotDeleted
ON dbo.NotificationTemplates(TemplateCode, Channel, LanguageCode)
WHERE HotelId IS NULL AND IsDeleted = 0;
GO
CREATE UNIQUE INDEX UX_NotificationTemplates_Hotel_Code_NotDeleted
ON dbo.NotificationTemplates(HotelId, TemplateCode, Channel, LanguageCode)
WHERE HotelId IS NOT NULL AND IsDeleted = 0;
GO

/* ============================================================
   8. Booking, payment, and review entities
   ============================================================ */

CREATE TABLE dbo.Bookings
(
    BookingId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_Bookings_BookingId DEFAULT NEWSEQUENTIALID(),
    HotelId UNIQUEIDENTIFIER NOT NULL,
    UserId UNIQUEIDENTIFIER NOT NULL,
    CheckInDate DATE NOT NULL,
    CheckOutDate DATE NOT NULL,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_Bookings_Status DEFAULT 'Pending',
    BaseAmount DECIMAL(18,2) NOT NULL,
    GstAmount DECIMAL(18,2) NOT NULL,
    TotalAmount DECIMAL(18,2) NOT NULL,
    CreatedAt DATETIME2(7) NOT NULL CONSTRAINT DF_Bookings_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_Bookings PRIMARY KEY CLUSTERED (BookingId),
    CONSTRAINT FK_Bookings_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels(HotelId),
    CONSTRAINT FK_Bookings_Users FOREIGN KEY (UserId) REFERENCES dbo.Users(UserId),
    CONSTRAINT CK_Bookings_Dates CHECK (CheckOutDate > CheckInDate),
    CONSTRAINT CK_Bookings_Amounts CHECK (BaseAmount >= 0 AND GstAmount >= 0 AND TotalAmount >= 0),
    CONSTRAINT CK_Bookings_Status CHECK (Status IN ('Pending','Confirmed','Cancelled','Completed','NoShow'))
);
GO
CREATE INDEX IX_Bookings_HotelId ON dbo.Bookings(HotelId, Status, CheckInDate);
GO
CREATE INDEX IX_Bookings_UserId ON dbo.Bookings(UserId, CreatedAt DESC);
GO

CREATE TABLE dbo.BookingRooms
(
    BookingRoomId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_BookingRooms_BookingRoomId DEFAULT NEWSEQUENTIALID(),
    BookingId UNIQUEIDENTIFIER NOT NULL,
    RoomId UNIQUEIDENTIFIER NOT NULL,
    PricePerNight DECIMAL(18,2) NOT NULL,
    CONSTRAINT PK_BookingRooms PRIMARY KEY CLUSTERED (BookingRoomId),
    CONSTRAINT FK_BookingRooms_Bookings FOREIGN KEY (BookingId) REFERENCES dbo.Bookings(BookingId) ON DELETE CASCADE,
    CONSTRAINT FK_BookingRooms_Rooms FOREIGN KEY (RoomId) REFERENCES dbo.Rooms(RoomId),
    CONSTRAINT CK_BookingRooms_Price CHECK (PricePerNight >= 0)
);
GO
CREATE INDEX IX_BookingRooms_BookingId ON dbo.BookingRooms(BookingId);
GO
CREATE INDEX IX_BookingRooms_RoomId ON dbo.BookingRooms(RoomId);
GO

CREATE TABLE dbo.Payments
(
    PaymentId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_Payments_PaymentId DEFAULT NEWSEQUENTIALID(),
    BookingId UNIQUEIDENTIFIER NOT NULL,
    Provider NVARCHAR(50) NULL,
    TransactionId NVARCHAR(200) NULL,
    Amount DECIMAL(18,2) NOT NULL,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_Payments_Status DEFAULT 'Pending',
    PaidAt DATETIME2(7) NULL,
    CONSTRAINT PK_Payments PRIMARY KEY CLUSTERED (PaymentId),
    CONSTRAINT FK_Payments_Bookings FOREIGN KEY (BookingId) REFERENCES dbo.Bookings(BookingId) ON DELETE CASCADE,
    CONSTRAINT CK_Payments_Amount CHECK (Amount >= 0),
    CONSTRAINT CK_Payments_Status CHECK (Status IN ('Pending','Success','Failed','Refunded'))
);
GO
CREATE UNIQUE INDEX UX_Payments_BookingId ON dbo.Payments(BookingId);
GO

CREATE TABLE dbo.Reviews
(
    ReviewId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_Reviews_ReviewId DEFAULT NEWSEQUENTIALID(),
    BookingId UNIQUEIDENTIFIER NOT NULL,
    HotelId UNIQUEIDENTIFIER NOT NULL,
    UserId UNIQUEIDENTIFIER NOT NULL,
    Rating TINYINT NOT NULL,
    Comment NVARCHAR(2000) NULL,
    CreatedAt DATETIME2(7) NOT NULL CONSTRAINT DF_Reviews_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_Reviews PRIMARY KEY CLUSTERED (ReviewId),
    CONSTRAINT FK_Reviews_Bookings FOREIGN KEY (BookingId) REFERENCES dbo.Bookings(BookingId) ON DELETE CASCADE,
    CONSTRAINT FK_Reviews_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels(HotelId),
    CONSTRAINT FK_Reviews_Users FOREIGN KEY (UserId) REFERENCES dbo.Users(UserId),
    CONSTRAINT CK_Reviews_Rating CHECK (Rating BETWEEN 1 AND 5)
);
GO
CREATE UNIQUE INDEX UX_Reviews_BookingId ON dbo.Reviews(BookingId);
GO
CREATE INDEX IX_Reviews_HotelId ON dbo.Reviews(HotelId, CreatedAt DESC);
GO
CREATE INDEX IX_Reviews_UserId ON dbo.Reviews(UserId);
GO

/* ============================================================
   9. Stored procedures required by repositories
   ============================================================ */

CREATE OR ALTER PROCEDURE dbo.sp_CreateBooking
    @BookingId UNIQUEIDENTIFIER,
    @HotelId UNIQUEIDENTIFIER,
    @RoomTypeId UNIQUEIDENTIFIER,
    @UserId UNIQUEIDENTIFIER,
    @CheckIn DATE,
    @CheckOut DATE,
    @BaseAmount DECIMAL(18,2),
    @GstAmount DECIMAL(18,2),
    @TotalAmount DECIMAL(18,2)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @RoomId UNIQUEIDENTIFIER;
    DECLARE @Nights INT = DATEDIFF(DAY, @CheckIn, @CheckOut);
    DECLARE @UpdatedRows INT;

    IF @Nights <= 0
        THROW 51001, 'Check-out date must be after check-in date.', 1;

    SET TRANSACTION ISOLATION LEVEL SERIALIZABLE;
    BEGIN TRANSACTION;

    SELECT TOP (1) @RoomId = r.RoomId
    FROM dbo.Rooms r
    INNER JOIN dbo.RoomTypes rt ON rt.RoomTypeId = r.RoomTypeId
    WHERE r.RoomTypeId = @RoomTypeId
      AND rt.HotelId = @HotelId
      AND r.IsActive = 1
      AND rt.IsActive = 1
      AND r.IsDeleted = 0
      AND rt.IsDeleted = 0
      AND (
          SELECT COUNT(*)
          FROM dbo.RoomAvailability ra WITH (UPDLOCK, HOLDLOCK)
          WHERE ra.RoomId = r.RoomId
            AND ra.[Date] >= @CheckIn
            AND ra.[Date] < @CheckOut
      ) = @Nights
      AND NOT EXISTS (
          SELECT 1
          FROM dbo.RoomAvailability ra WITH (UPDLOCK, HOLDLOCK)
          WHERE ra.RoomId = r.RoomId
            AND ra.[Date] >= @CheckIn
            AND ra.[Date] < @CheckOut
            AND ra.IsBooked = 1
      )
    ORDER BY r.RoomNumber, r.RoomId;

    IF @RoomId IS NULL
    BEGIN
        ROLLBACK;
        THROW 51000, 'Room is not available for the requested dates.', 1;
    END;

    UPDATE dbo.RoomAvailability
    SET IsBooked = 1
    WHERE RoomId = @RoomId
      AND [Date] >= @CheckIn
      AND [Date] < @CheckOut
      AND IsBooked = 0;

    SET @UpdatedRows = @@ROWCOUNT;

    IF @UpdatedRows <> @Nights
    BEGIN
        ROLLBACK;
        THROW 51002, 'Failed to reserve all requested room dates.', 1;
    END;

    INSERT INTO dbo.Bookings
        (BookingId, HotelId, UserId, CheckInDate, CheckOutDate, Status, BaseAmount, GstAmount, TotalAmount)
    VALUES
        (@BookingId, @HotelId, @UserId, @CheckIn, @CheckOut, 'Pending', @BaseAmount, @GstAmount, @TotalAmount);

    INSERT INTO dbo.BookingRooms
        (BookingRoomId, BookingId, RoomId, PricePerNight)
    VALUES
        (NEWID(), @BookingId, @RoomId, @BaseAmount / @Nights);

    COMMIT;
END;
GO

/* ============================================================
   10. Minimal required reference data
   ============================================================ */

INSERT INTO dbo.Roles (RoleId, RoleName)
SELECT v.RoleId, v.RoleName
FROM (VALUES (1, N'Admin'), (2, N'Owner'), (3, N'Customer')) AS v(RoleId, RoleName)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Roles r WHERE r.RoleId = v.RoleId);
GO

INSERT INTO dbo.Currencies (CurrencyCode, CurrencyName, Symbol, DecimalPlaces, Status)
SELECT v.CurrencyCode, v.CurrencyName, v.Symbol, v.DecimalPlaces, v.Status
FROM (VALUES
    (N'INR', N'Indian Rupee', N'Rs', 2, N'Active'),
    (N'USD', N'US Dollar', N'$', 2, N'Active')
) AS v(CurrencyCode, CurrencyName, Symbol, DecimalPlaces, Status)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Currencies c WHERE c.CurrencyCode = v.CurrencyCode);
GO

INSERT INTO dbo.TimeZones (TimeZoneCode, DisplayName, UtcOffset, Status)
SELECT v.TimeZoneCode, v.DisplayName, v.UtcOffset, v.Status
FROM (VALUES
    (N'Asia/Kolkata', N'India Standard Time', N'+05:30', N'Active'),
    (N'UTC', N'Coordinated Universal Time', N'+00:00', N'Active')
) AS v(TimeZoneCode, DisplayName, UtcOffset, Status)
WHERE NOT EXISTS (SELECT 1 FROM dbo.TimeZones tz WHERE tz.TimeZoneCode = v.TimeZoneCode);
GO

PRINT 'AtithiSuite final schema created successfully.';
GO
