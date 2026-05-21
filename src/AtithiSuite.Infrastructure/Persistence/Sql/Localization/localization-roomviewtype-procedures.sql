CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_RoomViewTypes_List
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
            rvt.Id,
            rvt.ViewTypeCode,
            COALESCE(NULLIF(nameTranslation.TranslatedValue, N''), rvt.ViewTypeName) AS ViewTypeName,
            COALESCE(NULLIF(descriptionTranslation.TranslatedValue, N''), rvt.Description) AS Description,
            rvt.DisplayOrder,
            rvt.Status,
            CAST(
                CASE
                    WHEN @LanguageCode = N'en-IN' THEN 0
                    WHEN nameTranslation.Id IS NULL AND descriptionTranslation.Id IS NULL THEN 1
                    ELSE 0
                END AS BIT
            ) AS TranslationFallbackUsed
        FROM dbo.RoomViewTypes rvt
        LEFT JOIN dbo.EntityTranslations nameTranslation
            ON nameTranslation.EntityType = N'RoomViewTypes'
           AND nameTranslation.EntityId = CONVERT(NVARCHAR(100), rvt.Id)
           AND nameTranslation.FieldName = N'ViewTypeName'
           AND nameTranslation.LanguageCode = @LanguageCode
        LEFT JOIN dbo.EntityTranslations descriptionTranslation
            ON descriptionTranslation.EntityType = N'RoomViewTypes'
           AND descriptionTranslation.EntityId = CONVERT(NVARCHAR(100), rvt.Id)
           AND descriptionTranslation.FieldName = N'Description'
           AND descriptionTranslation.LanguageCode = @LanguageCode
        WHERE ISNULL(rvt.IsDeleted, 0) = 0
          AND (@Status IS NULL OR rvt.Status = @Status)
          AND
          (
              @Search IS NULL
              OR rvt.ViewTypeCode LIKE N'%' + @Search + N'%'
              OR rvt.ViewTypeName LIKE N'%' + @Search + N'%'
              OR rvt.Description LIKE N'%' + @Search + N'%'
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
        ViewTypeCode,
        ViewTypeName,
        Description,
        DisplayOrder,
        Status,
        TranslationFallbackUsed,
        TotalCount
    FROM NumberedRows
    ORDER BY
        CASE WHEN @Sort IN (N'viewtypename:desc', N'name:desc') THEN ViewTypeName END DESC,
        CASE WHEN @Sort IN (N'viewtypename:asc', N'name:asc') THEN ViewTypeName END ASC,
        CASE WHEN @Sort IN (N'viewtypecode:desc', N'code:desc') THEN ViewTypeCode END DESC,
        CASE WHEN @Sort IN (N'viewtypecode:asc', N'code:asc') THEN ViewTypeCode END ASC,
        CASE WHEN @Sort = N'displayorder:desc' THEN DisplayOrder END DESC,
        DisplayOrder ASC,
        ViewTypeName ASC
    OFFSET (@Page - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_RoomViewTypes_Create
    @ViewTypeCode NVARCHAR(30),
    @ViewTypeName NVARCHAR(100),
    @Description NVARCHAR(500) = NULL,
    @DisplayOrder INT = 0,
    @Status NVARCHAR(20) = N'Active'
AS
BEGIN
    SET NOCOUNT ON;

    SET @ViewTypeCode = UPPER(LTRIM(RTRIM(@ViewTypeCode)));
    SET @ViewTypeName = LTRIM(RTRIM(@ViewTypeName));
    SET @Description = NULLIF(LTRIM(RTRIM(@Description)), N'');
    SET @Status = CASE WHEN @Status = N'Inactive' THEN N'Inactive' ELSE N'Active' END;

    IF EXISTS (SELECT 1 FROM dbo.RoomViewTypes WHERE ViewTypeCode = @ViewTypeCode AND ISNULL(IsDeleted, 0) = 0)
        THROW 51002, 'Room view type code already exists.', 1;

    INSERT INTO dbo.RoomViewTypes
    (
        ViewTypeCode,
        ViewTypeName,
        Description,
        DisplayOrder,
        Status,
        CreatedOnUtc,
        IsDeleted
    )
    VALUES
    (
        @ViewTypeCode,
        @ViewTypeName,
        @Description,
        @DisplayOrder,
        @Status,
        SYSUTCDATETIME(),
        0
    );

    DECLARE @Id BIGINT = CONVERT(BIGINT, SCOPE_IDENTITY());

    SELECT
        Id,
        ViewTypeCode,
        ViewTypeName,
        Description,
        DisplayOrder,
        Status,
        CAST(0 AS BIT) AS TranslationFallbackUsed,
        CAST(1 AS INT) AS TotalCount
    FROM dbo.RoomViewTypes
    WHERE Id = @Id;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_RoomViewTypes_Update
    @Id BIGINT,
    @LanguageCode NVARCHAR(10) = N'en-IN',
    @ViewTypeCode NVARCHAR(30),
    @ViewTypeName NVARCHAR(100),
    @Description NVARCHAR(500) = NULL,
    @DisplayOrder INT = 0,
    @Status NVARCHAR(20) = N'Active'
AS
BEGIN
    SET NOCOUNT ON;

    SET @LanguageCode = CASE WHEN @LanguageCode = N'mr-IN' THEN N'mr-IN' ELSE N'en-IN' END;
    SET @ViewTypeCode = UPPER(LTRIM(RTRIM(@ViewTypeCode)));
    SET @ViewTypeName = LTRIM(RTRIM(@ViewTypeName));
    SET @Description = NULLIF(LTRIM(RTRIM(@Description)), N'');
    SET @Status = CASE WHEN @Status = N'Inactive' THEN N'Inactive' ELSE N'Active' END;

    IF NOT EXISTS (SELECT 1 FROM dbo.RoomViewTypes WHERE Id = @Id AND ISNULL(IsDeleted, 0) = 0)
    BEGIN
        SELECT CAST(0 AS INT) AS RowsAffected;
        RETURN;
    END;

    IF EXISTS (SELECT 1 FROM dbo.RoomViewTypes WHERE Id <> @Id AND ViewTypeCode = @ViewTypeCode AND ISNULL(IsDeleted, 0) = 0)
        THROW 51002, 'Room view type code already exists.', 1;

    IF @LanguageCode = N'mr-IN'
    BEGIN
        UPDATE dbo.RoomViewTypes
        SET
            ViewTypeCode = @ViewTypeCode,
            DisplayOrder = @DisplayOrder,
            Status = @Status,
            ModifiedOnUtc = SYSUTCDATETIME()
        WHERE Id = @Id
          AND ISNULL(IsDeleted, 0) = 0;

        MERGE dbo.EntityTranslations AS target
        USING
        (
            VALUES
                (N'ViewTypeName', @ViewTypeName),
                (N'Description', @Description)
        ) AS source(FieldName, TranslatedValue)
        ON target.EntityType = N'RoomViewTypes'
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
            VALUES (N'RoomViewTypes', CONVERT(NVARCHAR(100), @Id), source.FieldName, @LanguageCode, source.TranslatedValue);
    END
    ELSE
    BEGIN
        UPDATE dbo.RoomViewTypes
        SET
            ViewTypeCode = @ViewTypeCode,
            ViewTypeName = @ViewTypeName,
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

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_RoomViewTypes_Delete
    @Id BIGINT
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.RoomViewTypes WHERE Id = @Id AND ISNULL(IsDeleted, 0) = 0)
    BEGIN
        SELECT CAST(0 AS INT) AS RowsAffected;
        RETURN;
    END;

    UPDATE dbo.RoomViewTypes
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
    THROW 51000, 'dbo.EntityTranslations must exist before seeding room view type translations.', 1;
GO

;WITH SeedTranslations AS
(
    SELECT
        CONVERT(NVARCHAR(100), rvt.Id) AS EntityId,
        N'mr-IN' AS LanguageCode,
        seed.FieldName,
        seed.TranslatedValue
    FROM dbo.RoomViewTypes rvt
    CROSS APPLY
    (
        VALUES
        (
            N'ViewTypeName',
            CASE
                WHEN UPPER(rvt.ViewTypeCode) = N'CITY' THEN N'सिटी व्ह्यू'
                WHEN UPPER(rvt.ViewTypeCode) = N'GARDEN' THEN N'गार्डन व्ह्यू'
                WHEN UPPER(rvt.ViewTypeCode) = N'POOL' THEN N'पूल व्ह्यू'
                WHEN UPPER(rvt.ViewTypeCode) = N'SEA' THEN N'सी व्ह्यू'
            END
        ),
        (
            N'Description',
            CASE
                WHEN UPPER(rvt.ViewTypeCode) = N'CITY' THEN N'खोलीतून शहराचे दृश्य दिसते'
                WHEN UPPER(rvt.ViewTypeCode) = N'GARDEN' THEN N'खोलीतून बागेचे दृश्य दिसते'
                WHEN UPPER(rvt.ViewTypeCode) = N'POOL' THEN N'खोलीतून पूल क्षेत्राचे दृश्य दिसते'
                WHEN UPPER(rvt.ViewTypeCode) = N'SEA' THEN N'खोलीतून समुद्र किंवा वॉटरफ्रंटचे दृश्य दिसते'
            END
        )
    ) seed(FieldName, TranslatedValue)
    WHERE ISNULL(rvt.IsDeleted, 0) = 0
      AND seed.TranslatedValue IS NOT NULL
)
MERGE dbo.EntityTranslations AS target
USING SeedTranslations AS source
ON target.EntityType = N'RoomViewTypes'
   AND target.EntityId = source.EntityId
   AND target.FieldName = source.FieldName
   AND target.LanguageCode = source.LanguageCode
WHEN MATCHED THEN
    UPDATE SET
        TranslatedValue = source.TranslatedValue,
        ModifiedOnUtc = SYSUTCDATETIME()
WHEN NOT MATCHED THEN
    INSERT (EntityType, EntityId, FieldName, LanguageCode, TranslatedValue)
    VALUES (N'RoomViewTypes', source.EntityId, source.FieldName, source.LanguageCode, source.TranslatedValue);
GO
