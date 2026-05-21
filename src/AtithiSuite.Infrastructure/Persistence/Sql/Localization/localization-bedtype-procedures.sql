CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_BedTypes_List
    @LanguageCode NVARCHAR(10) = N'en-IN',
    @Search NVARCHAR(200) = NULL,
    @Status NVARCHAR(30) = NULL,
    @Sort NVARCHAR(100) = NULL,
    @Page INT = 1,
    @PageSize INT = 100
AS
BEGIN
    SET NOCOUNT ON;

    SET @LanguageCode = CASE WHEN @LanguageCode = N'mr-IN' THEN N'mr-IN' ELSE N'en-IN' END;
    SET @Search = NULLIF(LTRIM(RTRIM(@Search)), N'');
    SET @Status = NULLIF(LTRIM(RTRIM(@Status)), N'');
    SET @Sort = LOWER(NULLIF(LTRIM(RTRIM(@Sort)), N''));
    SET @Page = CASE WHEN @Page < 1 THEN 1 ELSE @Page END;
    SET @PageSize = CASE WHEN @PageSize < 1 THEN 100 WHEN @PageSize > 100 THEN 100 ELSE @PageSize END;

    WITH LocalizedRows AS
    (
        SELECT
            bt.Id,
            bt.BedTypeCode,
            COALESCE(NULLIF(nameTranslation.TranslatedValue, N''), bt.BedTypeName) AS BedTypeName,
            COALESCE(NULLIF(descriptionTranslation.TranslatedValue, N''), bt.Description) AS Description,
            bt.DisplayOrder,
            bt.Status,
            CAST(
                CASE
                    WHEN @LanguageCode = N'en-IN' THEN 0
                    WHEN nameTranslation.Id IS NULL AND descriptionTranslation.Id IS NULL THEN 1
                    ELSE 0
                END AS BIT
            ) AS TranslationFallbackUsed
        FROM dbo.BedTypes bt
        LEFT JOIN dbo.EntityTranslations nameTranslation
            ON nameTranslation.EntityType = N'BedTypes'
           AND nameTranslation.EntityId = CONVERT(NVARCHAR(100), bt.Id)
           AND nameTranslation.FieldName = N'BedTypeName'
           AND nameTranslation.LanguageCode = @LanguageCode
        LEFT JOIN dbo.EntityTranslations descriptionTranslation
            ON descriptionTranslation.EntityType = N'BedTypes'
           AND descriptionTranslation.EntityId = CONVERT(NVARCHAR(100), bt.Id)
           AND descriptionTranslation.FieldName = N'Description'
           AND descriptionTranslation.LanguageCode = @LanguageCode
        WHERE ISNULL(bt.IsDeleted, 0) = 0
          AND (@Status IS NULL OR bt.Status = @Status)
          AND
          (
              @Search IS NULL
              OR bt.BedTypeCode LIKE N'%' + @Search + N'%'
              OR bt.BedTypeName LIKE N'%' + @Search + N'%'
              OR bt.Description LIKE N'%' + @Search + N'%'
              OR nameTranslation.TranslatedValue LIKE N'%' + @Search + N'%'
              OR descriptionTranslation.TranslatedValue LIKE N'%' + @Search + N'%'
          )
    ),
    NumberedRows AS
    (
        SELECT *, COUNT(1) OVER() AS TotalCount
        FROM LocalizedRows
    )
    SELECT
        Id,
        BedTypeCode,
        BedTypeName,
        Description,
        DisplayOrder,
        Status,
        TranslationFallbackUsed,
        TotalCount
    FROM NumberedRows
    ORDER BY
        CASE WHEN @Sort IN (N'bedtypename:desc', N'name:desc') THEN BedTypeName END DESC,
        CASE WHEN @Sort IN (N'bedtypename:asc', N'name:asc') THEN BedTypeName END ASC,
        CASE WHEN @Sort IN (N'bedtypecode:desc', N'code:desc') THEN BedTypeCode END DESC,
        CASE WHEN @Sort IN (N'bedtypecode:asc', N'code:asc') THEN BedTypeCode END ASC,
        CASE WHEN @Sort = N'displayorder:desc' THEN DisplayOrder END DESC,
        DisplayOrder ASC,
        BedTypeName ASC
    OFFSET (@Page - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_BedTypes_Create
    @BedTypeCode NVARCHAR(30),
    @BedTypeName NVARCHAR(100),
    @Description NVARCHAR(500) = NULL,
    @DisplayOrder INT = 0,
    @Status NVARCHAR(20) = N'Active'
AS
BEGIN
    SET NOCOUNT ON;

    SET @BedTypeCode = UPPER(LTRIM(RTRIM(@BedTypeCode)));
    SET @BedTypeName = LTRIM(RTRIM(@BedTypeName));
    SET @Description = NULLIF(LTRIM(RTRIM(@Description)), N'');
    SET @Status = CASE WHEN @Status = N'Inactive' THEN N'Inactive' ELSE N'Active' END;

    IF EXISTS (SELECT 1 FROM dbo.BedTypes WHERE BedTypeCode = @BedTypeCode AND ISNULL(IsDeleted, 0) = 0)
        THROW 51001, 'Bed type code already exists.', 1;

    INSERT INTO dbo.BedTypes
    (
        BedTypeCode,
        BedTypeName,
        Description,
        DisplayOrder,
        Status,
        CreatedOnUtc,
        IsDeleted
    )
    VALUES
    (
        @BedTypeCode,
        @BedTypeName,
        @Description,
        @DisplayOrder,
        @Status,
        SYSUTCDATETIME(),
        0
    );

    DECLARE @Id BIGINT = CONVERT(BIGINT, SCOPE_IDENTITY());

    SELECT
        Id,
        BedTypeCode,
        BedTypeName,
        Description,
        DisplayOrder,
        Status,
        CAST(0 AS BIT) AS TranslationFallbackUsed,
        CAST(1 AS INT) AS TotalCount
    FROM dbo.BedTypes
    WHERE Id = @Id;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_BedTypes_Update
    @Id BIGINT,
    @LanguageCode NVARCHAR(10) = N'en-IN',
    @BedTypeCode NVARCHAR(30),
    @BedTypeName NVARCHAR(100),
    @Description NVARCHAR(500) = NULL,
    @DisplayOrder INT = 0,
    @Status NVARCHAR(20) = N'Active'
AS
BEGIN
    SET NOCOUNT ON;

    SET @LanguageCode = CASE WHEN @LanguageCode = N'mr-IN' THEN N'mr-IN' ELSE N'en-IN' END;
    SET @BedTypeCode = UPPER(LTRIM(RTRIM(@BedTypeCode)));
    SET @BedTypeName = LTRIM(RTRIM(@BedTypeName));
    SET @Description = NULLIF(LTRIM(RTRIM(@Description)), N'');
    SET @Status = CASE WHEN @Status = N'Inactive' THEN N'Inactive' ELSE N'Active' END;

    IF NOT EXISTS (SELECT 1 FROM dbo.BedTypes WHERE Id = @Id AND ISNULL(IsDeleted, 0) = 0)
    BEGIN
        SELECT CAST(0 AS INT) AS RowsAffected;
        RETURN;
    END;

    IF EXISTS (SELECT 1 FROM dbo.BedTypes WHERE Id <> @Id AND BedTypeCode = @BedTypeCode AND ISNULL(IsDeleted, 0) = 0)
        THROW 51001, 'Bed type code already exists.', 1;

    IF @LanguageCode = N'mr-IN'
    BEGIN
        UPDATE dbo.BedTypes
        SET
            BedTypeCode = @BedTypeCode,
            DisplayOrder = @DisplayOrder,
            Status = @Status,
            ModifiedOnUtc = SYSUTCDATETIME()
        WHERE Id = @Id
          AND ISNULL(IsDeleted, 0) = 0;

        MERGE dbo.EntityTranslations AS target
        USING
        (
            VALUES
                (N'BedTypeName', @BedTypeName),
                (N'Description', @Description)
        ) AS source(FieldName, TranslatedValue)
        ON target.EntityType = N'BedTypes'
           AND target.EntityId = CONVERT(NVARCHAR(100), @Id)
           AND target.FieldName = source.FieldName
           AND target.LanguageCode = @LanguageCode
        WHEN MATCHED AND source.TranslatedValue IS NOT NULL THEN
            UPDATE SET
                TranslatedValue = source.TranslatedValue,
                ModifiedOnUtc = SYSUTCDATETIME()
        WHEN MATCHED AND source.TranslatedValue IS NULL THEN
            DELETE
        WHEN NOT MATCHED BY TARGET AND source.TranslatedValue IS NOT NULL THEN
            INSERT (EntityType, EntityId, FieldName, LanguageCode, TranslatedValue)
            VALUES (N'BedTypes', CONVERT(NVARCHAR(100), @Id), source.FieldName, @LanguageCode, source.TranslatedValue);
    END
    ELSE
    BEGIN
        UPDATE dbo.BedTypes
        SET
            BedTypeCode = @BedTypeCode,
            BedTypeName = @BedTypeName,
            Description = @Description,
            DisplayOrder = @DisplayOrder,
            Status = @Status,
            ModifiedOnUtc = SYSUTCDATETIME()
        WHERE Id = @Id
          AND ISNULL(IsDeleted, 0) = 0;
    END;

    SELECT CAST(1 AS INT) AS RowsAffected;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_BedTypes_Delete
    @Id BIGINT
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.BedTypes WHERE Id = @Id AND ISNULL(IsDeleted, 0) = 0)
    BEGIN
        SELECT CAST(0 AS INT) AS RowsAffected;
        RETURN;
    END;

    UPDATE dbo.BedTypes
    SET
        IsDeleted = 1,
        Status = N'Inactive',
        DeletedOnUtc = SYSUTCDATETIME()
    WHERE Id = @Id
      AND ISNULL(IsDeleted, 0) = 0;

    SELECT CAST(1 AS INT) AS RowsAffected;
END
GO

IF OBJECT_ID(N'dbo.EntityTranslations', N'U') IS NULL
    THROW 51000, 'dbo.EntityTranslations must exist before seeding bed type translations.', 1;
GO

;WITH SeedTranslations AS
(
    SELECT
        CONVERT(NVARCHAR(100), bt.Id) AS EntityId,
        N'mr-IN' AS LanguageCode,
        seed.FieldName,
        seed.TranslatedValue
    FROM dbo.BedTypes bt
    CROSS APPLY
    (
        VALUES
        (
            N'BedTypeName',
            CASE
                WHEN UPPER(bt.BedTypeCode) = N'SINGLE' THEN N'सिंगल बेड'
                WHEN UPPER(bt.BedTypeCode) = N'TWIN' THEN N'ट्विन बेड'
                WHEN UPPER(bt.BedTypeCode) = N'QUEEN' THEN N'क्वीन बेड'
                WHEN UPPER(bt.BedTypeCode) = N'KING' THEN N'किंग बेड'
                WHEN UPPER(bt.BedTypeCode) = N'KING_SOFA' THEN N'सोफा असलेला किंग बेड'
            END
        ),
        (
            N'Description',
            CASE
                WHEN UPPER(bt.BedTypeCode) = N'SINGLE' THEN N'एक सिंगल बेड'
                WHEN UPPER(bt.BedTypeCode) = N'TWIN' THEN N'दोन सिंगल बेड'
                WHEN UPPER(bt.BedTypeCode) = N'QUEEN' THEN N'एक क्वीन बेड'
                WHEN UPPER(bt.BedTypeCode) = N'KING' THEN N'एक किंग बेड'
                WHEN UPPER(bt.BedTypeCode) = N'KING_SOFA' THEN N'सोफा सीटिंगसह एक किंग बेड'
            END
        )
    ) seed(FieldName, TranslatedValue)
    WHERE ISNULL(bt.IsDeleted, 0) = 0
      AND seed.TranslatedValue IS NOT NULL
)
MERGE dbo.EntityTranslations AS target
USING SeedTranslations AS source
ON target.EntityType = N'BedTypes'
   AND target.EntityId = source.EntityId
   AND target.FieldName = source.FieldName
   AND target.LanguageCode = source.LanguageCode
WHEN MATCHED THEN
    UPDATE SET
        TranslatedValue = source.TranslatedValue,
        ModifiedOnUtc = SYSUTCDATETIME()
WHEN NOT MATCHED THEN
    INSERT (EntityType, EntityId, FieldName, LanguageCode, TranslatedValue)
    VALUES (N'BedTypes', source.EntityId, source.FieldName, source.LanguageCode, source.TranslatedValue);
GO
