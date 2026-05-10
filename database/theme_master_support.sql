/*
    Theme Master support script.
    Safe to rerun: creates tables, indexes, and a default theme only when missing.
*/

IF OBJECT_ID('dbo.Themes', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Themes
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_Themes PRIMARY KEY,
        ThemeName NVARCHAR(80) NOT NULL,
        NormalizedThemeName NVARCHAR(80) NOT NULL,
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_Themes_Status DEFAULT('Active'),
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2 NOT NULL CONSTRAINT DF_Themes_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2 NULL,
        IsDeleted BIT NOT NULL CONSTRAINT DF_Themes_IsDeleted DEFAULT(0),
        RowVersion ROWVERSION NOT NULL
    );
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_Themes_NormalizedThemeName_Active' AND object_id = OBJECT_ID('dbo.Themes'))
BEGIN
    CREATE UNIQUE INDEX UX_Themes_NormalizedThemeName_Active
        ON dbo.Themes(NormalizedThemeName)
        WHERE IsDeleted = 0;
END;

IF OBJECT_ID('dbo.ThemeSettings', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.ThemeSettings
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_ThemeSettings PRIMARY KEY,
        ThemeId UNIQUEIDENTIFIER NOT NULL,
        SettingKey NVARCHAR(120) NOT NULL,
        SettingType NVARCHAR(40) NOT NULL,
        SettingValue NVARCHAR(MAX) NULL,
        DisplayOrder INT NOT NULL,
        GroupName NVARCHAR(80) NOT NULL,
        CONSTRAINT FK_ThemeSettings_Themes FOREIGN KEY (ThemeId) REFERENCES dbo.Themes(Id)
    );
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_ThemeSettings_ThemeId_SettingKey' AND object_id = OBJECT_ID('dbo.ThemeSettings'))
BEGIN
    CREATE INDEX IX_ThemeSettings_ThemeId_SettingKey ON dbo.ThemeSettings(ThemeId, SettingKey);
END;

IF OBJECT_ID('dbo.ThemeVisualAssets', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.ThemeVisualAssets
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_ThemeVisualAssets PRIMARY KEY,
        ThemeId UNIQUEIDENTIFIER NOT NULL,
        AssetKey NVARCHAR(120) NOT NULL,
        FileName NVARCHAR(260) NOT NULL,
        OriginalFileName NVARCHAR(260) NOT NULL,
        ContentType NVARCHAR(100) NOT NULL,
        PublicUrl NVARCHAR(600) NOT NULL,
        SizeBytes BIGINT NOT NULL,
        CreatedOnUtc DATETIME2 NOT NULL CONSTRAINT DF_ThemeVisualAssets_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT FK_ThemeVisualAssets_Themes FOREIGN KEY (ThemeId) REFERENCES dbo.Themes(Id)
    );
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_ThemeVisualAssets_ThemeId_AssetKey' AND object_id = OBJECT_ID('dbo.ThemeVisualAssets'))
BEGIN
    CREATE INDEX IX_ThemeVisualAssets_ThemeId_AssetKey ON dbo.ThemeVisualAssets(ThemeId, AssetKey, CreatedOnUtc DESC);
END;

IF OBJECT_ID('dbo.CurrentThemeSelections', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.CurrentThemeSelections
    (
        Id INT NOT NULL CONSTRAINT PK_CurrentThemeSelections PRIMARY KEY,
        ThemeId UNIQUEIDENTIFIER NOT NULL,
        SelectedBy UNIQUEIDENTIFIER NULL,
        SelectedOnUtc DATETIME2 NOT NULL,
        CONSTRAINT FK_CurrentThemeSelections_Themes FOREIGN KEY (ThemeId) REFERENCES dbo.Themes(Id)
    );
END;

DECLARE @DefaultThemeId UNIQUEIDENTIFIER = '11111111-1111-1111-1111-111111111115';

IF NOT EXISTS (SELECT 1 FROM dbo.Themes WHERE Id = @DefaultThemeId)
BEGIN
    INSERT INTO dbo.Themes (Id, ThemeName, NormalizedThemeName, Status, CreatedOnUtc, IsDeleted)
    VALUES (@DefaultThemeId, 'Default', 'DEFAULT', 'Active', SYSUTCDATETIME(), 0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.CurrentThemeSelections WHERE Id = 1)
BEGIN
    INSERT INTO dbo.CurrentThemeSelections (Id, ThemeId, SelectedBy, SelectedOnUtc)
    VALUES (1, @DefaultThemeId, NULL, SYSUTCDATETIME());
END;

/*
Rollback guidance:
- Hide Theme Master menu and disable API endpoints first.
- Keep dbo.Themes and related tables while any audit or uploaded asset metadata references them.
- Do not delete uploaded files until ThemeVisualAssets references are reviewed.
*/
