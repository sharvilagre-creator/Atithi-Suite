SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

/* Multilingual localization additive migration for AtithiSuite_V1.
   All localization data access should go through stored procedures wherever possible. */

IF OBJECT_ID(N'dbo.Languages', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Languages
    (
        LanguageCode NVARCHAR(10) NOT NULL,
        LanguageName NVARCHAR(100) NOT NULL,
        NativeName NVARCHAR(100) NOT NULL,
        IsDefault BIT NOT NULL CONSTRAINT DF_Languages_IsDefault DEFAULT 0,
        IsActive BIT NOT NULL CONSTRAINT DF_Languages_IsActive DEFAULT 1,
        DisplayOrder INT NOT NULL CONSTRAINT DF_Languages_DisplayOrder DEFAULT 0,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_Languages_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_Languages PRIMARY KEY CLUSTERED (LanguageCode)
    );
END
GO

MERGE dbo.Languages AS target
USING (VALUES
    (N'en-IN', N'English India', N'English', CAST(1 AS BIT), CAST(1 AS BIT), 1),
    (N'mr-IN', N'Marathi India', N'मराठी', CAST(0 AS BIT), CAST(1 AS BIT), 2)
) AS source (LanguageCode, LanguageName, NativeName, IsDefault, IsActive, DisplayOrder)
ON target.LanguageCode = source.LanguageCode
WHEN MATCHED THEN UPDATE SET
    LanguageName = source.LanguageName,
    NativeName = source.NativeName,
    IsDefault = source.IsDefault,
    IsActive = source.IsActive,
    DisplayOrder = source.DisplayOrder
WHEN NOT MATCHED THEN INSERT
    (LanguageCode, LanguageName, NativeName, IsDefault, IsActive, DisplayOrder)
VALUES
    (source.LanguageCode, source.LanguageName, source.NativeName, source.IsDefault, source.IsActive, source.DisplayOrder);
GO

IF OBJECT_ID(N'dbo.UserLanguagePreferences', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.UserLanguagePreferences
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_UserLanguagePreferences_Id DEFAULT NEWSEQUENTIALID(),
        UserId UNIQUEIDENTIFIER NOT NULL,
        LanguageCode NVARCHAR(10) NOT NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_UserLanguagePreferences_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedOnUtc DATETIME2(7) NULL,
        CONSTRAINT PK_UserLanguagePreferences PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_UserLanguagePreferences_Users FOREIGN KEY (UserId) REFERENCES dbo.Users (UserId),
        CONSTRAINT FK_UserLanguagePreferences_Languages FOREIGN KEY (LanguageCode) REFERENCES dbo.Languages (LanguageCode)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_UserLanguagePreferences_User' AND object_id = OBJECT_ID(N'dbo.UserLanguagePreferences'))
    CREATE UNIQUE INDEX UX_UserLanguagePreferences_User ON dbo.UserLanguagePreferences (UserId);
GO

IF OBJECT_ID(N'dbo.CustomerLanguagePreferences', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CustomerLanguagePreferences
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_CustomerLanguagePreferences_Id DEFAULT NEWSEQUENTIALID(),
        CustomerAccountId UNIQUEIDENTIFIER NOT NULL,
        LanguageCode NVARCHAR(10) NOT NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_CustomerLanguagePreferences_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedOnUtc DATETIME2(7) NULL,
        CONSTRAINT PK_CustomerLanguagePreferences PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_CustomerLanguagePreferences_CustomerAccounts FOREIGN KEY (CustomerAccountId) REFERENCES dbo.CustomerAccounts (CustomerAccountId),
        CONSTRAINT FK_CustomerLanguagePreferences_Languages FOREIGN KEY (LanguageCode) REFERENCES dbo.Languages (LanguageCode)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_CustomerLanguagePreferences_Customer' AND object_id = OBJECT_ID(N'dbo.CustomerLanguagePreferences'))
    CREATE UNIQUE INDEX UX_CustomerLanguagePreferences_Customer ON dbo.CustomerLanguagePreferences (CustomerAccountId);
GO

IF OBJECT_ID(N'dbo.MenuTranslations', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.MenuTranslations
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_MenuTranslations_Id DEFAULT NEWSEQUENTIALID(),
        MenuId UNIQUEIDENTIFIER NOT NULL,
        LanguageCode NVARCHAR(10) NOT NULL,
        MenuName NVARCHAR(150) NOT NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_MenuTranslations_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedOnUtc DATETIME2(7) NULL,
        CONSTRAINT PK_MenuTranslations PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_MenuTranslations_Menus FOREIGN KEY (MenuId) REFERENCES dbo.Menus (MenuId),
        CONSTRAINT FK_MenuTranslations_Languages FOREIGN KEY (LanguageCode) REFERENCES dbo.Languages (LanguageCode)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_MenuTranslations_Menu_Language' AND object_id = OBJECT_ID(N'dbo.MenuTranslations'))
    CREATE UNIQUE INDEX UX_MenuTranslations_Menu_Language ON dbo.MenuTranslations (MenuId, LanguageCode);
GO

IF OBJECT_ID(N'dbo.RoomTypeTranslations', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.RoomTypeTranslations
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_RoomTypeTranslations_Id DEFAULT NEWSEQUENTIALID(),
        RoomTypeId UNIQUEIDENTIFIER NOT NULL,
        LanguageCode NVARCHAR(10) NOT NULL,
        RoomTypeName NVARCHAR(150) NOT NULL,
        Description NVARCHAR(2000) NULL,
        SeoTitle NVARCHAR(250) NULL,
        SeoDescription NVARCHAR(500) NULL,
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_RoomTypeTranslations_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        CONSTRAINT PK_RoomTypeTranslations PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_RoomTypeTranslations_RoomTypes FOREIGN KEY (RoomTypeId) REFERENCES dbo.RoomTypes (RoomTypeId),
        CONSTRAINT FK_RoomTypeTranslations_Languages FOREIGN KEY (LanguageCode) REFERENCES dbo.Languages (LanguageCode)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_RoomTypeTranslations_RoomType_Language' AND object_id = OBJECT_ID(N'dbo.RoomTypeTranslations'))
    CREATE UNIQUE INDEX UX_RoomTypeTranslations_RoomType_Language ON dbo.RoomTypeTranslations (RoomTypeId, LanguageCode);
GO

IF OBJECT_ID(N'dbo.AmenityTranslations', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AmenityTranslations
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_AmenityTranslations_Id DEFAULT NEWSEQUENTIALID(),
        AmenityId INT NOT NULL,
        LanguageCode NVARCHAR(10) NOT NULL,
        AmenityName NVARCHAR(150) NOT NULL,
        Description NVARCHAR(1000) NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_AmenityTranslations_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedOnUtc DATETIME2(7) NULL,
        CONSTRAINT PK_AmenityTranslations PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_AmenityTranslations_Amenities FOREIGN KEY (AmenityId) REFERENCES dbo.Amenities (Id),
        CONSTRAINT FK_AmenityTranslations_Languages FOREIGN KEY (LanguageCode) REFERENCES dbo.Languages (LanguageCode)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_AmenityTranslations_Amenity_Language' AND object_id = OBJECT_ID(N'dbo.AmenityTranslations'))
    CREATE UNIQUE INDEX UX_AmenityTranslations_Amenity_Language ON dbo.AmenityTranslations (AmenityId, LanguageCode);
GO

IF OBJECT_ID(N'dbo.MealPlanTranslations', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.MealPlanTranslations
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_MealPlanTranslations_Id DEFAULT NEWSEQUENTIALID(),
        MealPlanId INT NOT NULL,
        LanguageCode NVARCHAR(10) NOT NULL,
        MealPlanName NVARCHAR(150) NOT NULL,
        Description NVARCHAR(1000) NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_MealPlanTranslations_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedOnUtc DATETIME2(7) NULL,
        CONSTRAINT PK_MealPlanTranslations PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_MealPlanTranslations_MealPlans FOREIGN KEY (MealPlanId) REFERENCES dbo.MealPlans (Id),
        CONSTRAINT FK_MealPlanTranslations_Languages FOREIGN KEY (LanguageCode) REFERENCES dbo.Languages (LanguageCode)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_MealPlanTranslations_MealPlan_Language' AND object_id = OBJECT_ID(N'dbo.MealPlanTranslations'))
    CREATE UNIQUE INDEX UX_MealPlanTranslations_MealPlan_Language ON dbo.MealPlanTranslations (MealPlanId, LanguageCode);
GO

IF OBJECT_ID(N'dbo.RatePlanTranslations', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.RatePlanTranslations
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_RatePlanTranslations_Id DEFAULT NEWSEQUENTIALID(),
        RatePlanId UNIQUEIDENTIFIER NOT NULL,
        LanguageCode NVARCHAR(10) NOT NULL,
        RatePlanName NVARCHAR(150) NOT NULL,
        Description NVARCHAR(2000) NULL,
        TermsText NVARCHAR(MAX) NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_RatePlanTranslations_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedOnUtc DATETIME2(7) NULL,
        CONSTRAINT PK_RatePlanTranslations PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_RatePlanTranslations_RatePlans FOREIGN KEY (RatePlanId) REFERENCES dbo.RatePlans (Id),
        CONSTRAINT FK_RatePlanTranslations_Languages FOREIGN KEY (LanguageCode) REFERENCES dbo.Languages (LanguageCode)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_RatePlanTranslations_RatePlan_Language' AND object_id = OBJECT_ID(N'dbo.RatePlanTranslations'))
    CREATE UNIQUE INDEX UX_RatePlanTranslations_RatePlan_Language ON dbo.RatePlanTranslations (RatePlanId, LanguageCode);
GO

IF OBJECT_ID(N'dbo.CancellationPolicyTranslations', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CancellationPolicyTranslations
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_CancellationPolicyTranslations_Id DEFAULT NEWSEQUENTIALID(),
        PolicyId INT NOT NULL,
        LanguageCode NVARCHAR(10) NOT NULL,
        PolicyName NVARCHAR(150) NOT NULL,
        Description NVARCHAR(2000) NULL,
        TermsText NVARCHAR(MAX) NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_CancellationPolicyTranslations_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedOnUtc DATETIME2(7) NULL,
        CONSTRAINT PK_CancellationPolicyTranslations PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_CancellationPolicyTranslations_CancellationPolicies FOREIGN KEY (PolicyId) REFERENCES dbo.CancellationPolicies (Id),
        CONSTRAINT FK_CancellationPolicyTranslations_Languages FOREIGN KEY (LanguageCode) REFERENCES dbo.Languages (LanguageCode)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_CancellationPolicyTranslations_Policy_Language' AND object_id = OBJECT_ID(N'dbo.CancellationPolicyTranslations'))
    CREATE UNIQUE INDEX UX_CancellationPolicyTranslations_Policy_Language ON dbo.CancellationPolicyTranslations (PolicyId, LanguageCode);
GO

IF OBJECT_ID(N'dbo.ChargeTypeTranslations', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ChargeTypeTranslations
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_ChargeTypeTranslations_Id DEFAULT NEWSEQUENTIALID(),
        ChargeTypeId INT NOT NULL,
        LanguageCode NVARCHAR(10) NOT NULL,
        ChargeTypeName NVARCHAR(150) NOT NULL,
        Description NVARCHAR(1000) NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_ChargeTypeTranslations_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedOnUtc DATETIME2(7) NULL,
        CONSTRAINT PK_ChargeTypeTranslations PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_ChargeTypeTranslations_ChargeTypes FOREIGN KEY (ChargeTypeId) REFERENCES dbo.ChargeTypes (Id),
        CONSTRAINT FK_ChargeTypeTranslations_Languages FOREIGN KEY (LanguageCode) REFERENCES dbo.Languages (LanguageCode)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_ChargeTypeTranslations_ChargeType_Language' AND object_id = OBJECT_ID(N'dbo.ChargeTypeTranslations'))
    CREATE UNIQUE INDEX UX_ChargeTypeTranslations_ChargeType_Language ON dbo.ChargeTypeTranslations (ChargeTypeId, LanguageCode);
GO

IF OBJECT_ID(N'dbo.HotelContentTranslations', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.HotelContentTranslations
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_HotelContentTranslations_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NOT NULL,
        LanguageCode NVARCHAR(10) NOT NULL,
        DisplayName NVARCHAR(200) NULL,
        ShortDescription NVARCHAR(1000) NULL,
        LongDescription NVARCHAR(MAX) NULL,
        TermsAndConditions NVARCHAR(MAX) NULL,
        PrivacyPolicyText NVARCHAR(MAX) NULL,
        HouseRulesText NVARCHAR(MAX) NULL,
        SeoTitle NVARCHAR(250) NULL,
        SeoDescription NVARCHAR(500) NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_HotelContentTranslations_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedOnUtc DATETIME2(7) NULL,
        CONSTRAINT PK_HotelContentTranslations PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_HotelContentTranslations_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT FK_HotelContentTranslations_Languages FOREIGN KEY (LanguageCode) REFERENCES dbo.Languages (LanguageCode)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_HotelContentTranslations_Hotel_Language' AND object_id = OBJECT_ID(N'dbo.HotelContentTranslations'))
    CREATE UNIQUE INDEX UX_HotelContentTranslations_Hotel_Language ON dbo.HotelContentTranslations (HotelId, LanguageCode);
GO

IF OBJECT_ID(N'dbo.EntityTranslations', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.EntityTranslations
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_EntityTranslations_Id DEFAULT NEWSEQUENTIALID(),
        EntityType NVARCHAR(100) NOT NULL,
        EntityId NVARCHAR(100) NOT NULL,
        FieldName NVARCHAR(100) NOT NULL,
        LanguageCode NVARCHAR(10) NOT NULL,
        TranslatedValue NVARCHAR(MAX) NOT NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_EntityTranslations_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedOnUtc DATETIME2(7) NULL,
        CONSTRAINT PK_EntityTranslations PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_EntityTranslations_Languages FOREIGN KEY (LanguageCode) REFERENCES dbo.Languages (LanguageCode)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_EntityTranslations' AND object_id = OBJECT_ID(N'dbo.EntityTranslations'))
    CREATE UNIQUE INDEX UX_EntityTranslations ON dbo.EntityTranslations (EntityType, EntityId, FieldName, LanguageCode);
GO

IF OBJECT_ID(N'dbo.MissingTranslationLogs', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.MissingTranslationLogs
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_MissingTranslationLogs_Id DEFAULT NEWSEQUENTIALID(),
        LanguageCode NVARCHAR(10) NOT NULL,
        ResourceType NVARCHAR(50) NOT NULL,
        ResourceKey NVARCHAR(300) NOT NULL,
        ModuleName NVARCHAR(100) NULL,
        RequestedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_MissingTranslationLogs_RequestedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_MissingTranslationLogs PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_MissingTranslationLogs_Languages FOREIGN KEY (LanguageCode) REFERENCES dbo.Languages (LanguageCode)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_MissingTranslationLogs_Language_Key' AND object_id = OBJECT_ID(N'dbo.MissingTranslationLogs'))
    CREATE INDEX IX_MissingTranslationLogs_Language_Key ON dbo.MissingTranslationLogs (LanguageCode, ResourceType, ResourceKey);
GO

IF OBJECT_ID(N'dbo.Invoices', N'U') IS NOT NULL AND COL_LENGTH(N'dbo.Invoices', N'LanguageCode') IS NULL
    ALTER TABLE dbo.Invoices ADD LanguageCode NVARCHAR(10) NULL;
GO

IF OBJECT_ID(N'dbo.Invoices', N'U') IS NOT NULL
   AND COL_LENGTH(N'dbo.Invoices', N'LanguageCode') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Invoices_Languages')
    ALTER TABLE dbo.Invoices WITH NOCHECK ADD CONSTRAINT FK_Invoices_Languages FOREIGN KEY (LanguageCode) REFERENCES dbo.Languages (LanguageCode);
GO

IF OBJECT_ID(N'dbo.PaymentReceipts', N'U') IS NOT NULL AND COL_LENGTH(N'dbo.PaymentReceipts', N'LanguageCode') IS NULL
    ALTER TABLE dbo.PaymentReceipts ADD LanguageCode NVARCHAR(10) NULL;
GO

IF OBJECT_ID(N'dbo.PaymentReceipts', N'U') IS NOT NULL
   AND COL_LENGTH(N'dbo.PaymentReceipts', N'LanguageCode') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_PaymentReceipts_Languages')
    ALTER TABLE dbo.PaymentReceipts WITH NOCHECK ADD CONSTRAINT FK_PaymentReceipts_Languages FOREIGN KEY (LanguageCode) REFERENCES dbo.Languages (LanguageCode);
GO

IF OBJECT_ID(N'dbo.NotificationTemplates', N'U') IS NOT NULL AND COL_LENGTH(N'dbo.NotificationTemplates', N'LanguageCode') IS NULL
    ALTER TABLE dbo.NotificationTemplates ADD LanguageCode NVARCHAR(10) NOT NULL CONSTRAINT DF_NotificationTemplates_LanguageCode_Localization DEFAULT N'en-IN';
GO

IF OBJECT_ID(N'dbo.NotificationTemplates', N'U') IS NOT NULL AND COL_LENGTH(N'dbo.NotificationTemplates', N'LanguageCode') IS NOT NULL
BEGIN
    UPDATE dbo.NotificationTemplates
    SET LanguageCode = CASE WHEN LanguageCode IN (N'en', N'en-US', N'') OR LanguageCode IS NULL THEN N'en-IN' ELSE LanguageCode END;
END
GO

IF OBJECT_ID(N'dbo.NotificationTemplates', N'U') IS NOT NULL
   AND COL_LENGTH(N'dbo.NotificationTemplates', N'LanguageCode') IS NOT NULL
   AND EXISTS
   (
       SELECT 1
       FROM sys.columns
       WHERE object_id = OBJECT_ID(N'dbo.NotificationTemplates')
         AND name = N'LanguageCode'
         AND max_length <> 20
   )
BEGIN
    IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_NotificationTemplates_Global_Code_Channel_Language' AND object_id = OBJECT_ID(N'dbo.NotificationTemplates'))
        DROP INDEX UX_NotificationTemplates_Global_Code_Channel_Language ON dbo.NotificationTemplates;

    IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_NotificationTemplates_Hotel_Code_Channel_Language' AND object_id = OBJECT_ID(N'dbo.NotificationTemplates'))
        DROP INDEX UX_NotificationTemplates_Hotel_Code_Channel_Language ON dbo.NotificationTemplates;

    ALTER TABLE dbo.NotificationTemplates ALTER COLUMN LanguageCode NVARCHAR(10) NOT NULL;
END
GO

IF OBJECT_ID(N'dbo.NotificationTemplates', N'U') IS NOT NULL
   AND COL_LENGTH(N'dbo.NotificationTemplates', N'LanguageCode') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_NotificationTemplates_Languages')
    ALTER TABLE dbo.NotificationTemplates WITH NOCHECK ADD CONSTRAINT FK_NotificationTemplates_Languages FOREIGN KEY (LanguageCode) REFERENCES dbo.Languages (LanguageCode);
GO

IF OBJECT_ID(N'dbo.NotificationTemplates', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_NotificationTemplates_Global_Code_Channel_Language' AND object_id = OBJECT_ID(N'dbo.NotificationTemplates'))
   AND NOT EXISTS
   (
       SELECT 1
       FROM dbo.NotificationTemplates
       WHERE HotelId IS NULL AND COALESCE(Status, N'Active') = N'Active' AND COALESCE(IsDeleted, 0) = 0
       GROUP BY TemplateCode, Channel, LanguageCode
       HAVING COUNT(1) > 1
   )
BEGIN
    CREATE UNIQUE INDEX UX_NotificationTemplates_Global_Code_Channel_Language
    ON dbo.NotificationTemplates (TemplateCode, Channel, LanguageCode)
    WHERE HotelId IS NULL AND Status = N'Active' AND IsDeleted = 0;
END
GO

IF OBJECT_ID(N'dbo.NotificationTemplates', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_NotificationTemplates_Hotel_Code_Channel_Language' AND object_id = OBJECT_ID(N'dbo.NotificationTemplates'))
   AND NOT EXISTS
   (
       SELECT 1
       FROM dbo.NotificationTemplates
       WHERE HotelId IS NOT NULL AND COALESCE(Status, N'Active') = N'Active' AND COALESCE(IsDeleted, 0) = 0
       GROUP BY HotelId, TemplateCode, Channel, LanguageCode
       HAVING COUNT(1) > 1
   )
BEGIN
    CREATE UNIQUE INDEX UX_NotificationTemplates_Hotel_Code_Channel_Language
    ON dbo.NotificationTemplates (HotelId, TemplateCode, Channel, LanguageCode)
    WHERE HotelId IS NOT NULL AND Status = N'Active' AND IsDeleted = 0;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_Localization_Languages_List
    @IncludeInactive BIT = 0
AS
BEGIN
    SET NOCOUNT ON;

    SELECT LanguageCode, LanguageName, NativeName, IsDefault, IsActive, DisplayOrder
    FROM dbo.Languages
    WHERE @IncludeInactive = 1 OR IsActive = 1
    ORDER BY DisplayOrder, LanguageName;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_Localization_UserLanguagePreference_Get
    @UserId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (1) p.UserId, p.LanguageCode, l.LanguageName, l.NativeName
    FROM dbo.UserLanguagePreferences p
    INNER JOIN dbo.Languages l ON l.LanguageCode = p.LanguageCode
    WHERE p.UserId = @UserId AND l.IsActive = 1;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_Localization_UserLanguagePreference_Save
    @UserId UNIQUEIDENTIFIER,
    @LanguageCode NVARCHAR(10)
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.Languages WHERE LanguageCode = @LanguageCode AND IsActive = 1)
        THROW 53000, 'Unsupported or inactive language code.', 1;

    MERGE dbo.UserLanguagePreferences AS target
    USING (SELECT @UserId AS UserId, @LanguageCode AS LanguageCode) AS source
    ON target.UserId = source.UserId
    WHEN MATCHED THEN UPDATE SET LanguageCode = source.LanguageCode, ModifiedOnUtc = SYSUTCDATETIME()
    WHEN NOT MATCHED THEN INSERT (UserId, LanguageCode) VALUES (source.UserId, source.LanguageCode);

    EXEC dbo.sp_Localization_UserLanguagePreference_Get @UserId = @UserId;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_Localization_CustomerLanguagePreference_Get
    @CustomerAccountId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (1) p.CustomerAccountId, p.LanguageCode, l.LanguageName, l.NativeName
    FROM dbo.CustomerLanguagePreferences p
    INNER JOIN dbo.Languages l ON l.LanguageCode = p.LanguageCode
    WHERE p.CustomerAccountId = @CustomerAccountId AND l.IsActive = 1;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_Localization_CustomerLanguagePreference_Save
    @CustomerAccountId UNIQUEIDENTIFIER,
    @LanguageCode NVARCHAR(10)
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.Languages WHERE LanguageCode = @LanguageCode AND IsActive = 1)
        THROW 53000, 'Unsupported or inactive language code.', 1;

    MERGE dbo.CustomerLanguagePreferences AS target
    USING (SELECT @CustomerAccountId AS CustomerAccountId, @LanguageCode AS LanguageCode) AS source
    ON target.CustomerAccountId = source.CustomerAccountId
    WHEN MATCHED THEN UPDATE SET LanguageCode = source.LanguageCode, ModifiedOnUtc = SYSUTCDATETIME()
    WHEN NOT MATCHED THEN INSERT (CustomerAccountId, LanguageCode) VALUES (source.CustomerAccountId, source.LanguageCode);

    EXEC dbo.sp_Localization_CustomerLanguagePreference_Get @CustomerAccountId = @CustomerAccountId;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_Localization_MissingTranslationLog_Insert
    @LanguageCode NVARCHAR(10),
    @ResourceType NVARCHAR(50),
    @ResourceKey NVARCHAR(300),
    @ModuleName NVARCHAR(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS
    (
        SELECT 1
        FROM dbo.MissingTranslationLogs
        WHERE LanguageCode = @LanguageCode
          AND ResourceType = @ResourceType
          AND ResourceKey = @ResourceKey
          AND COALESCE(ModuleName, N'') = COALESCE(@ModuleName, N'')
          AND RequestedOnUtc >= DATEADD(HOUR, -1, SYSUTCDATETIME())
    )
        RETURN;

    INSERT INTO dbo.MissingTranslationLogs (LanguageCode, ResourceType, ResourceKey, ModuleName)
    VALUES (@LanguageCode, @ResourceType, @ResourceKey, @ModuleName);
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_Localization_MissingTranslationLog_List
    @LanguageCode NVARCHAR(10) = NULL,
    @ResourceType NVARCHAR(50) = NULL,
    @ModuleName NVARCHAR(100) = NULL,
    @FromUtc DATETIME2(7) = NULL,
    @ToUtc DATETIME2(7) = NULL,
    @Page INT = 1,
    @PageSize INT = 50
AS
BEGIN
    SET NOCOUNT ON;
    SET @Page = CASE WHEN @Page < 1 THEN 1 ELSE @Page END;
    SET @PageSize = CASE WHEN @PageSize < 1 THEN 50 WHEN @PageSize > 200 THEN 200 ELSE @PageSize END;

    WITH Rows AS
    (
        SELECT Id, LanguageCode, ResourceType, ResourceKey, ModuleName, RequestedOnUtc, COUNT(1) OVER() AS TotalCount
        FROM dbo.MissingTranslationLogs
        WHERE (@LanguageCode IS NULL OR LanguageCode = @LanguageCode)
          AND (@ResourceType IS NULL OR ResourceType = @ResourceType)
          AND (@ModuleName IS NULL OR ModuleName = @ModuleName)
          AND (@FromUtc IS NULL OR RequestedOnUtc >= @FromUtc)
          AND (@ToUtc IS NULL OR RequestedOnUtc <= @ToUtc)
    )
    SELECT *
    FROM Rows
    ORDER BY RequestedOnUtc DESC
    OFFSET (@Page - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_Localization_EntityTranslation_Get
    @EntityType NVARCHAR(100),
    @EntityId NVARCHAR(100),
    @FieldName NVARCHAR(100),
    @LanguageCode NVARCHAR(10)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (1) EntityType, EntityId, FieldName, LanguageCode, TranslatedValue
    FROM dbo.EntityTranslations
    WHERE EntityType = @EntityType
      AND EntityId = @EntityId
      AND FieldName = @FieldName
      AND LanguageCode = @LanguageCode;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_Localization_EntityTranslation_Save
    @EntityType NVARCHAR(100),
    @EntityId NVARCHAR(100),
    @FieldName NVARCHAR(100),
    @LanguageCode NVARCHAR(10),
    @TranslatedValue NVARCHAR(MAX)
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.Languages WHERE LanguageCode = @LanguageCode AND IsActive = 1)
        THROW 53000, 'Unsupported or inactive language code.', 1;

    MERGE dbo.EntityTranslations AS target
    USING
    (
        SELECT @EntityType AS EntityType,
               @EntityId AS EntityId,
               @FieldName AS FieldName,
               @LanguageCode AS LanguageCode,
               @TranslatedValue AS TranslatedValue
    ) AS source
    ON target.EntityType = source.EntityType
       AND target.EntityId = source.EntityId
       AND target.FieldName = source.FieldName
       AND target.LanguageCode = source.LanguageCode
    WHEN MATCHED THEN UPDATE SET TranslatedValue = source.TranslatedValue, ModifiedOnUtc = SYSUTCDATETIME()
    WHEN NOT MATCHED THEN INSERT (EntityType, EntityId, FieldName, LanguageCode, TranslatedValue)
        VALUES (source.EntityType, source.EntityId, source.FieldName, source.LanguageCode, source.TranslatedValue);

    EXEC dbo.sp_Localization_EntityTranslation_Get
        @EntityType = @EntityType,
        @EntityId = @EntityId,
        @FieldName = @FieldName,
        @LanguageCode = @LanguageCode;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_Localization_MenuTranslations_List
    @LanguageCode NVARCHAR(10)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        m.MenuId,
        m.MenuCode AS MenuKey,
        m.MenuName AS DefaultName,
        COALESCE(mt.MenuName, m.MenuName) AS TranslatedName,
        CASE WHEN mt.MenuName IS NULL THEN N'en-IN' ELSE @LanguageCode END AS LanguageCode,
        CAST(CASE WHEN mt.MenuName IS NULL THEN 1 ELSE 0 END AS BIT) AS TranslationFallbackUsed
    FROM dbo.Menus m
    LEFT JOIN dbo.MenuTranslations mt ON mt.MenuId = m.MenuId AND mt.LanguageCode = @LanguageCode
    WHERE m.Status = N'Active'
    ORDER BY m.DisplayOrder, m.MenuName;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_Localization_MenuTranslation_Save
    @MenuId UNIQUEIDENTIFIER,
    @LanguageCode NVARCHAR(10),
    @MenuName NVARCHAR(150)
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.Languages WHERE LanguageCode = @LanguageCode AND IsActive = 1)
        THROW 53000, 'Unsupported or inactive language code.', 1;

    MERGE dbo.MenuTranslations AS target
    USING (SELECT @MenuId AS MenuId, @LanguageCode AS LanguageCode, @MenuName AS MenuName) AS source
    ON target.MenuId = source.MenuId AND target.LanguageCode = source.LanguageCode
    WHEN MATCHED THEN UPDATE SET MenuName = source.MenuName, ModifiedOnUtc = SYSUTCDATETIME()
    WHEN NOT MATCHED THEN INSERT (MenuId, LanguageCode, MenuName) VALUES (source.MenuId, source.LanguageCode, source.MenuName);

    EXEC dbo.sp_Localization_MenuTranslations_List @LanguageCode = @LanguageCode;
END
GO
