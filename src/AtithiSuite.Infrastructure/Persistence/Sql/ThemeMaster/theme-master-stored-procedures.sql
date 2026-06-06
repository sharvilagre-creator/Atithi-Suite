CREATE OR ALTER PROCEDURE dbo.sp_ThemeMaster_Themes_List
    @Search NVARCHAR(100) = NULL,
    @Status NVARCHAR(30) = NULL,
    @Sort NVARCHAR(50) = NULL,
    @Page INT = 1,
    @Size INT = 20
AS
BEGIN
    SET NOCOUNT ON;

    SET @Page = CASE WHEN ISNULL(@Page, 1) < 1 THEN 1 ELSE @Page END;
    SET @Size = CASE WHEN ISNULL(@Size, 20) < 1 THEN 20 WHEN @Size > 100 THEN 100 ELSE @Size END;

    DECLARE @Offset INT = (@Page - 1) * @Size;
    DECLARE @SearchPattern NVARCHAR(110) = NULL;
    IF NULLIF(LTRIM(RTRIM(@Search)), N'') IS NOT NULL
    BEGIN
        SET @SearchPattern = N'%' + LOWER(LTRIM(RTRIM(@Search))) + N'%';
    END;

    ;WITH filtered AS
    (
        SELECT
            Id,
            ThemeName,
            NormalizedThemeName,
            Status,
            CreatedBy,
            CreatedOnUtc,
            ModifiedBy,
            ModifiedOnUtc,
            IsDeleted
        FROM dbo.Themes
        WHERE ISNULL(IsDeleted, 0) = 0
          AND (@Status IS NULL OR Status = @Status)
          AND (
              @SearchPattern IS NULL
              OR LOWER(ThemeName) LIKE @SearchPattern
              OR LOWER(CONVERT(NVARCHAR(36), Id)) LIKE @SearchPattern
          )
    )
    SELECT *
    FROM filtered
    ORDER BY
        CASE WHEN LOWER(ISNULL(@Sort, N'')) IN (N'id') THEN CONVERT(NVARCHAR(36), Id) END ASC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) IN (N'name', N'themename') THEN ThemeName END ASC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) IN (N'status') THEN Status END ASC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) IN (N'status') THEN ThemeName END ASC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) IN (N'modified', N'modifiedonutc') THEN COALESCE(ModifiedOnUtc, CreatedOnUtc) END DESC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) NOT IN (N'id', N'name', N'themename', N'status', N'modified', N'modifiedonutc') THEN ThemeName END ASC
    OFFSET @Offset ROWS FETCH NEXT @Size ROWS ONLY;

    SELECT COUNT(1)
    FROM dbo.Themes
    WHERE ISNULL(IsDeleted, 0) = 0
      AND (@Status IS NULL OR Status = @Status)
      AND (
          @SearchPattern IS NULL
          OR LOWER(ThemeName) LIKE @SearchPattern
          OR LOWER(CONVERT(NVARCHAR(36), Id)) LIKE @SearchPattern
      );
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_ThemeMaster_Themes_Get
    @Id UNIQUEIDENTIFIER,
    @ActiveOnly BIT = 0
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        Id,
        ThemeName,
        NormalizedThemeName,
        Status,
        CreatedBy,
        CreatedOnUtc,
        ModifiedBy,
        ModifiedOnUtc,
        IsDeleted
    FROM dbo.Themes
    WHERE Id = @Id
      AND ISNULL(IsDeleted, 0) = 0
      AND (@ActiveOnly = 0 OR Status = N'Active');

    SELECT
        Id,
        ThemeId,
        SettingKey,
        SettingType,
        SettingValue,
        DisplayOrder,
        GroupName
    FROM dbo.ThemeSettings
    WHERE ThemeId = @Id
    ORDER BY DisplayOrder, SettingKey;

    SELECT
        Id,
        ThemeId,
        AssetKey,
        FileName,
        OriginalFileName,
        ContentType,
        PublicUrl,
        SizeBytes,
        CreatedOnUtc
    FROM dbo.ThemeVisualAssets
    WHERE ThemeId = @Id
    ORDER BY AssetKey, CreatedOnUtc DESC;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_ThemeMaster_Themes_Exists
    @Id UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    SELECT CONVERT(BIT, CASE WHEN EXISTS
    (
        SELECT 1
        FROM dbo.Themes
        WHERE Id = @Id
          AND ISNULL(IsDeleted, 0) = 0
    )
    THEN 1 ELSE 0 END);
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_ThemeMaster_Themes_DuplicateNameExists
    @CurrentId UNIQUEIDENTIFIER = NULL,
    @NormalizedThemeName NVARCHAR(120)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT CONVERT(BIT, CASE WHEN EXISTS
    (
        SELECT 1
        FROM dbo.Themes
        WHERE ISNULL(IsDeleted, 0) = 0
          AND NormalizedThemeName = @NormalizedThemeName
          AND (@CurrentId IS NULL OR Id <> @CurrentId)
    )
    THEN 1 ELSE 0 END);
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_ThemeMaster_Themes_Create
    @Id UNIQUEIDENTIFIER,
    @ThemeName NVARCHAR(120),
    @NormalizedThemeName NVARCHAR(120),
    @Status NVARCHAR(30),
    @CreatedBy UNIQUEIDENTIFIER = NULL,
    @CreatedOnUtc DATETIME2,
    @ModifiedBy UNIQUEIDENTIFIER = NULL,
    @ModifiedOnUtc DATETIME2 = NULL,
    @IsDeleted BIT = 0
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO dbo.Themes
    (
        Id,
        ThemeName,
        NormalizedThemeName,
        Status,
        CreatedBy,
        CreatedOnUtc,
        ModifiedBy,
        ModifiedOnUtc,
        IsDeleted
    )
    VALUES
    (
        @Id,
        @ThemeName,
        @NormalizedThemeName,
        @Status,
        @CreatedBy,
        @CreatedOnUtc,
        @ModifiedBy,
        @ModifiedOnUtc,
        @IsDeleted
    );
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_ThemeMaster_Themes_Update
    @Id UNIQUEIDENTIFIER,
    @ThemeName NVARCHAR(120),
    @NormalizedThemeName NVARCHAR(120),
    @Status NVARCHAR(30),
    @CreatedBy UNIQUEIDENTIFIER = NULL,
    @CreatedOnUtc DATETIME2,
    @ModifiedBy UNIQUEIDENTIFIER = NULL,
    @ModifiedOnUtc DATETIME2 = NULL,
    @IsDeleted BIT = 0
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.Themes
    SET ThemeName = @ThemeName,
        NormalizedThemeName = @NormalizedThemeName,
        Status = @Status,
        ModifiedBy = @ModifiedBy,
        ModifiedOnUtc = @ModifiedOnUtc,
        IsDeleted = @IsDeleted
    WHERE Id = @Id
      AND ISNULL(IsDeleted, 0) = 0;

    SELECT @@ROWCOUNT;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_ThemeMaster_Themes_Delete
    @Id UNIQUEIDENTIFIER,
    @ModifiedOnUtc DATETIME2
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.Themes
    SET IsDeleted = 1,
        Status = N'Inactive',
        ModifiedOnUtc = @ModifiedOnUtc
    WHERE Id = @Id
      AND ISNULL(IsDeleted, 0) = 0;

    SELECT @@ROWCOUNT;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_ThemeMaster_Themes_ChangeStatus
    @Id UNIQUEIDENTIFIER,
    @Status NVARCHAR(30),
    @ModifiedOnUtc DATETIME2
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.Themes
    SET Status = @Status,
        ModifiedOnUtc = @ModifiedOnUtc
    WHERE Id = @Id
      AND ISNULL(IsDeleted, 0) = 0;

    SELECT @@ROWCOUNT;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_ThemeMaster_Settings_DeleteForTheme
    @ThemeId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    DELETE FROM dbo.ThemeSettings
    WHERE ThemeId = @ThemeId;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_ThemeMaster_Settings_Upsert
    @Id UNIQUEIDENTIFIER,
    @ThemeId UNIQUEIDENTIFIER,
    @SettingKey NVARCHAR(150),
    @SettingType NVARCHAR(50),
    @SettingValue NVARCHAR(MAX) = NULL,
    @DisplayOrder INT,
    @GroupName NVARCHAR(120)
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.ThemeSettings
    SET SettingType = @SettingType,
        SettingValue = @SettingValue,
        DisplayOrder = @DisplayOrder,
        GroupName = @GroupName
    WHERE ThemeId = @ThemeId
      AND SettingKey = @SettingKey;

    IF @@ROWCOUNT = 0
    BEGIN
        INSERT INTO dbo.ThemeSettings
        (
            Id,
            ThemeId,
            SettingKey,
            SettingType,
            SettingValue,
            DisplayOrder,
            GroupName
        )
        VALUES
        (
            @Id,
            @ThemeId,
            @SettingKey,
            @SettingType,
            @SettingValue,
            @DisplayOrder,
            @GroupName
        );
    END;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_ThemeMaster_CurrentTheme_Get
    @Id INT = 1
AS
BEGIN
    SET NOCOUNT ON;

    SELECT ThemeId
    FROM dbo.CurrentThemeSelections
    WHERE Id = @Id;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_ThemeMaster_CurrentTheme_IsSelected
    @Id INT = 1,
    @ThemeId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    SELECT CONVERT(BIT, CASE WHEN EXISTS
    (
        SELECT 1
        FROM dbo.CurrentThemeSelections
        WHERE Id = @Id
          AND ThemeId = @ThemeId
    )
    THEN 1 ELSE 0 END);
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_ThemeMaster_CurrentTheme_Upsert
    @Id INT = 1,
    @ThemeId UNIQUEIDENTIFIER,
    @SelectedBy UNIQUEIDENTIFIER = NULL,
    @SelectedOnUtc DATETIME2
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.CurrentThemeSelections
    SET ThemeId = @ThemeId,
        SelectedBy = @SelectedBy,
        SelectedOnUtc = @SelectedOnUtc
    WHERE Id = @Id;

    IF @@ROWCOUNT = 0
    BEGIN
        INSERT INTO dbo.CurrentThemeSelections
        (
            Id,
            ThemeId,
            SelectedBy,
            SelectedOnUtc
        )
        VALUES
        (
            @Id,
            @ThemeId,
            @SelectedBy,
            @SelectedOnUtc
        );
    END;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_ThemeMaster_ThemeAssets_Create
    @Id UNIQUEIDENTIFIER,
    @ThemeId UNIQUEIDENTIFIER,
    @AssetKey NVARCHAR(150),
    @FileName NVARCHAR(260),
    @OriginalFileName NVARCHAR(260),
    @ContentType NVARCHAR(120),
    @PublicUrl NVARCHAR(500),
    @SizeBytes BIGINT,
    @CreatedOnUtc DATETIME2
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO dbo.ThemeVisualAssets
    (
        Id,
        ThemeId,
        AssetKey,
        FileName,
        OriginalFileName,
        ContentType,
        PublicUrl,
        SizeBytes,
        CreatedOnUtc
    )
    VALUES
    (
        @Id,
        @ThemeId,
        @AssetKey,
        @FileName,
        @OriginalFileName,
        @ContentType,
        @PublicUrl,
        @SizeBytes,
        @CreatedOnUtc
    );
END;
GO
