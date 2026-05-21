SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

CREATE OR ALTER PROCEDURE dbo.sp_PropertySetup_Buildings_List
    @HotelId UNIQUEIDENTIFIER = NULL,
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
    SET @PageSize = CASE WHEN @PageSize < 1 THEN 100 WHEN @PageSize > 1000 THEN 1000 ELSE @PageSize END;

    WITH LocalizedRows AS
    (
        SELECT
            b.Id,
            b.HotelId,
            h.HotelCode,
            COALESCE(NULLIF(hct.DisplayName, N''), h.HotelName) AS HotelName,
            b.BuildingCode,
            COALESCE(NULLIF(nameTranslation.TranslatedValue, N''), b.BuildingName) AS BuildingName,
            COALESCE(NULLIF(descriptionTranslation.TranslatedValue, N''), b.Description) AS Description,
            b.DisplayOrder,
            b.Status,
            CAST(
                CASE
                    WHEN @LanguageCode = N'en-IN' THEN 0
                    WHEN nameTranslation.Id IS NULL AND descriptionTranslation.Id IS NULL THEN 1
                    ELSE 0
                END AS BIT
            ) AS TranslationFallbackUsed
        FROM dbo.Buildings b
        INNER JOIN dbo.Hotels h
            ON h.HotelId = b.HotelId
        LEFT JOIN dbo.HotelContentTranslations hct
            ON hct.HotelId = b.HotelId
           AND hct.LanguageCode = @LanguageCode
        LEFT JOIN dbo.EntityTranslations nameTranslation
            ON nameTranslation.EntityType = N'Buildings'
           AND nameTranslation.EntityId = CONVERT(NVARCHAR(100), b.Id)
           AND nameTranslation.FieldName = N'BuildingName'
           AND nameTranslation.LanguageCode = @LanguageCode
        LEFT JOIN dbo.EntityTranslations descriptionTranslation
            ON descriptionTranslation.EntityType = N'Buildings'
           AND descriptionTranslation.EntityId = CONVERT(NVARCHAR(100), b.Id)
           AND descriptionTranslation.FieldName = N'Description'
           AND descriptionTranslation.LanguageCode = @LanguageCode
        WHERE ISNULL(b.IsDeleted, 0) = 0
          AND ISNULL(h.IsDeleted, 0) = 0
          AND (@HotelId IS NULL OR b.HotelId = @HotelId)
          AND (@Status IS NULL OR b.Status = @Status)
          AND
          (
              @Search IS NULL
              OR h.HotelCode LIKE N'%' + @Search + N'%'
              OR h.HotelName LIKE N'%' + @Search + N'%'
              OR hct.DisplayName LIKE N'%' + @Search + N'%'
              OR b.BuildingCode LIKE N'%' + @Search + N'%'
              OR b.BuildingName LIKE N'%' + @Search + N'%'
              OR b.Description LIKE N'%' + @Search + N'%'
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
        HotelId,
        HotelCode,
        HotelName,
        BuildingCode,
        BuildingName,
        Description,
        DisplayOrder,
        Status,
        TranslationFallbackUsed,
        TotalCount
    FROM NumberedRows
    ORDER BY
        CASE WHEN @Sort IN (N'buildingname:desc', N'name:desc') THEN BuildingName END DESC,
        CASE WHEN @Sort IN (N'buildingname:asc', N'name:asc') THEN BuildingName END ASC,
        CASE WHEN @Sort IN (N'buildingcode:desc', N'code:desc') THEN BuildingCode END DESC,
        CASE WHEN @Sort IN (N'buildingcode:asc', N'code:asc') THEN BuildingCode END ASC,
        CASE WHEN @Sort = N'displayorder:desc' THEN DisplayOrder END DESC,
        HotelName ASC,
        DisplayOrder ASC,
        BuildingName ASC
    OFFSET (@Page - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_PropertySetup_Buildings_Create
    @HotelId UNIQUEIDENTIFIER,
    @BuildingCode NVARCHAR(30),
    @BuildingName NVARCHAR(100),
    @Description NVARCHAR(500) = NULL,
    @DisplayOrder INT = 0,
    @Status NVARCHAR(20) = N'Active',
    @ActorUserId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SET @BuildingCode = UPPER(LTRIM(RTRIM(@BuildingCode)));
    SET @BuildingName = LTRIM(RTRIM(@BuildingName));
    SET @Description = NULLIF(LTRIM(RTRIM(@Description)), N'');
    SET @Status = CASE WHEN @Status = N'Inactive' THEN N'Inactive' ELSE N'Active' END;
    SET @DisplayOrder = CASE WHEN @DisplayOrder < 0 THEN 0 ELSE @DisplayOrder END;

    IF NOT EXISTS (SELECT 1 FROM dbo.Hotels WHERE HotelId = @HotelId AND ISNULL(IsDeleted, 0) = 0)
        THROW 51101, 'Hotel is invalid.', 1;

    IF EXISTS
    (
        SELECT 1
        FROM dbo.Buildings
        WHERE HotelId = @HotelId
          AND BuildingCode = @BuildingCode
          AND ISNULL(IsDeleted, 0) = 0
    )
        THROW 51102, 'Building code already exists for this hotel.', 1;

    INSERT INTO dbo.Buildings
    (
        HotelId,
        BuildingCode,
        BuildingName,
        Description,
        DisplayOrder,
        Status,
        CreatedBy,
        CreatedOnUtc,
        IsDeleted
    )
    VALUES
    (
        @HotelId,
        @BuildingCode,
        @BuildingName,
        @Description,
        @DisplayOrder,
        @Status,
        @ActorUserId,
        SYSUTCDATETIME(),
        0
    );

    DECLARE @Id BIGINT = CONVERT(BIGINT, SCOPE_IDENTITY());

    SELECT
        b.Id,
        b.HotelId,
        h.HotelCode,
        h.HotelName,
        b.BuildingCode,
        b.BuildingName,
        b.Description,
        b.DisplayOrder,
        b.Status,
        CAST(0 AS BIT) AS TranslationFallbackUsed,
        CAST(1 AS INT) AS TotalCount
    FROM dbo.Buildings b
    INNER JOIN dbo.Hotels h
        ON h.HotelId = b.HotelId
    WHERE b.Id = @Id;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_PropertySetup_Buildings_Update
    @Id BIGINT,
    @HotelId UNIQUEIDENTIFIER,
    @LanguageCode NVARCHAR(10) = N'en-IN',
    @BuildingCode NVARCHAR(30),
    @BuildingName NVARCHAR(100),
    @Description NVARCHAR(500) = NULL,
    @DisplayOrder INT = 0,
    @Status NVARCHAR(20) = N'Active',
    @ActorUserId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SET @LanguageCode = CASE WHEN @LanguageCode = N'mr-IN' THEN N'mr-IN' ELSE N'en-IN' END;
    SET @BuildingCode = UPPER(LTRIM(RTRIM(@BuildingCode)));
    SET @BuildingName = LTRIM(RTRIM(@BuildingName));
    SET @Description = NULLIF(LTRIM(RTRIM(@Description)), N'');
    SET @Status = CASE WHEN @Status = N'Inactive' THEN N'Inactive' ELSE N'Active' END;
    SET @DisplayOrder = CASE WHEN @DisplayOrder < 0 THEN 0 ELSE @DisplayOrder END;

    IF NOT EXISTS
    (
        SELECT 1
        FROM dbo.Buildings
        WHERE Id = @Id
          AND HotelId = @HotelId
          AND ISNULL(IsDeleted, 0) = 0
    )
    BEGIN
        SELECT CAST(0 AS INT) AS RowsAffected;
        RETURN;
    END;

    IF EXISTS
    (
        SELECT 1
        FROM dbo.Buildings
        WHERE Id <> @Id
          AND HotelId = @HotelId
          AND BuildingCode = @BuildingCode
          AND ISNULL(IsDeleted, 0) = 0
    )
        THROW 51102, 'Building code already exists for this hotel.', 1;

    IF @LanguageCode = N'mr-IN'
    BEGIN
        UPDATE dbo.Buildings
        SET
            BuildingCode = @BuildingCode,
            DisplayOrder = @DisplayOrder,
            Status = @Status,
            ModifiedBy = @ActorUserId,
            ModifiedOnUtc = SYSUTCDATETIME()
        WHERE Id = @Id
          AND HotelId = @HotelId
          AND ISNULL(IsDeleted, 0) = 0;

        MERGE dbo.EntityTranslations AS target
        USING
        (
            VALUES
                (N'BuildingName', @BuildingName),
                (N'Description', @Description)
        ) AS source(FieldName, TranslatedValue)
        ON target.EntityType = N'Buildings'
           AND target.EntityId = CONVERT(NVARCHAR(100), @Id)
           AND target.FieldName = source.FieldName
           AND target.LanguageCode = @LanguageCode
        WHEN MATCHED AND source.TranslatedValue IS NOT NULL THEN
            UPDATE SET TranslatedValue = source.TranslatedValue, ModifiedOnUtc = SYSUTCDATETIME()
        WHEN MATCHED AND source.TranslatedValue IS NULL THEN
            DELETE
        WHEN NOT MATCHED BY TARGET AND source.TranslatedValue IS NOT NULL THEN
            INSERT (EntityType, EntityId, FieldName, LanguageCode, TranslatedValue)
            VALUES (N'Buildings', CONVERT(NVARCHAR(100), @Id), source.FieldName, @LanguageCode, source.TranslatedValue);
    END
    ELSE
    BEGIN
        UPDATE dbo.Buildings
        SET
            BuildingCode = @BuildingCode,
            BuildingName = @BuildingName,
            Description = @Description,
            DisplayOrder = @DisplayOrder,
            Status = @Status,
            ModifiedBy = @ActorUserId,
            ModifiedOnUtc = SYSUTCDATETIME()
        WHERE Id = @Id
          AND HotelId = @HotelId
          AND ISNULL(IsDeleted, 0) = 0;
    END;

    SELECT CAST(1 AS INT) AS RowsAffected;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_PropertySetup_Buildings_Delete
    @Id BIGINT,
    @HotelId UNIQUEIDENTIFIER,
    @ActorUserId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.Buildings
    SET
        IsDeleted = 1,
        Status = N'Inactive',
        DeletedBy = @ActorUserId,
        DeletedOnUtc = SYSUTCDATETIME(),
        ModifiedBy = @ActorUserId,
        ModifiedOnUtc = SYSUTCDATETIME()
    WHERE Id = @Id
      AND HotelId = @HotelId
      AND ISNULL(IsDeleted, 0) = 0;

    SELECT CAST(@@ROWCOUNT AS INT) AS RowsAffected;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_PropertySetup_Floors_List
    @HotelId UNIQUEIDENTIFIER,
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
    SET @PageSize = CASE WHEN @PageSize < 1 THEN 100 WHEN @PageSize > 1000 THEN 1000 ELSE @PageSize END;

    WITH LocalizedRows AS
    (
        SELECT
            f.Id,
            f.HotelId,
            f.BuildingId,
            COALESCE(NULLIF(buildingTranslation.TranslatedValue, N''), b.BuildingName) AS BuildingName,
            f.FloorCode,
            COALESCE(NULLIF(nameTranslation.TranslatedValue, N''), f.FloorName) AS FloorName,
            f.FloorNumber,
            COALESCE(NULLIF(descriptionTranslation.TranslatedValue, N''), f.Description) AS Description,
            f.DisplayOrder,
            f.Status,
            CAST(
                CASE
                    WHEN @LanguageCode = N'en-IN' THEN 0
                    WHEN nameTranslation.Id IS NULL AND descriptionTranslation.Id IS NULL THEN 1
                    ELSE 0
                END AS BIT
            ) AS TranslationFallbackUsed
        FROM dbo.Floors f
        INNER JOIN dbo.Buildings b
            ON b.Id = f.BuildingId
        LEFT JOIN dbo.EntityTranslations buildingTranslation
            ON buildingTranslation.EntityType = N'Buildings'
           AND buildingTranslation.EntityId = CONVERT(NVARCHAR(100), b.Id)
           AND buildingTranslation.FieldName = N'BuildingName'
           AND buildingTranslation.LanguageCode = @LanguageCode
        LEFT JOIN dbo.EntityTranslations nameTranslation
            ON nameTranslation.EntityType = N'Floors'
           AND nameTranslation.EntityId = CONVERT(NVARCHAR(100), f.Id)
           AND nameTranslation.FieldName = N'FloorName'
           AND nameTranslation.LanguageCode = @LanguageCode
        LEFT JOIN dbo.EntityTranslations descriptionTranslation
            ON descriptionTranslation.EntityType = N'Floors'
           AND descriptionTranslation.EntityId = CONVERT(NVARCHAR(100), f.Id)
           AND descriptionTranslation.FieldName = N'Description'
           AND descriptionTranslation.LanguageCode = @LanguageCode
        WHERE f.HotelId = @HotelId
          AND ISNULL(f.IsDeleted, 0) = 0
          AND ISNULL(b.IsDeleted, 0) = 0
          AND (@Status IS NULL OR f.Status = @Status)
          AND
          (
              @Search IS NULL
              OR b.BuildingName LIKE N'%' + @Search + N'%'
              OR buildingTranslation.TranslatedValue LIKE N'%' + @Search + N'%'
              OR f.FloorCode LIKE N'%' + @Search + N'%'
              OR f.FloorName LIKE N'%' + @Search + N'%'
              OR f.Description LIKE N'%' + @Search + N'%'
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
        HotelId,
        BuildingId,
        BuildingName,
        FloorCode,
        FloorName,
        FloorNumber,
        Description,
        DisplayOrder,
        Status,
        TranslationFallbackUsed,
        TotalCount
    FROM NumberedRows
    ORDER BY
        CASE WHEN @Sort IN (N'floorname:desc', N'name:desc') THEN FloorName END DESC,
        CASE WHEN @Sort IN (N'floorname:asc', N'name:asc') THEN FloorName END ASC,
        CASE WHEN @Sort IN (N'floorcode:desc', N'code:desc') THEN FloorCode END DESC,
        CASE WHEN @Sort IN (N'floorcode:asc', N'code:asc') THEN FloorCode END ASC,
        CASE WHEN @Sort = N'displayorder:desc' THEN DisplayOrder END DESC,
        DisplayOrder ASC,
        FloorNumber ASC,
        FloorName ASC
    OFFSET (@Page - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_PropertySetup_Floors_Create
    @HotelId UNIQUEIDENTIFIER,
    @BuildingId BIGINT,
    @FloorCode NVARCHAR(30),
    @FloorName NVARCHAR(100),
    @FloorNumber INT = NULL,
    @Description NVARCHAR(500) = NULL,
    @DisplayOrder INT = 0,
    @Status NVARCHAR(20) = N'Active',
    @ActorUserId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SET @FloorCode = UPPER(LTRIM(RTRIM(@FloorCode)));
    SET @FloorName = LTRIM(RTRIM(@FloorName));
    SET @Description = NULLIF(LTRIM(RTRIM(@Description)), N'');
    SET @Status = CASE WHEN @Status = N'Inactive' THEN N'Inactive' ELSE N'Active' END;
    SET @DisplayOrder = CASE WHEN @DisplayOrder < 0 THEN 0 ELSE @DisplayOrder END;

    IF NOT EXISTS (SELECT 1 FROM dbo.Buildings WHERE Id = @BuildingId AND HotelId = @HotelId AND ISNULL(IsDeleted, 0) = 0)
        THROW 51111, 'Building is invalid.', 1;

    IF EXISTS
    (
        SELECT 1
        FROM dbo.Floors
        WHERE HotelId = @HotelId
          AND FloorCode = @FloorCode
          AND ISNULL(IsDeleted, 0) = 0
    )
        THROW 51112, 'Floor code already exists for this hotel.', 1;

    INSERT INTO dbo.Floors
    (
        HotelId,
        BuildingId,
        FloorCode,
        FloorName,
        FloorNumber,
        Description,
        DisplayOrder,
        Status,
        CreatedBy,
        CreatedOnUtc,
        IsDeleted
    )
    VALUES
    (
        @HotelId,
        @BuildingId,
        @FloorCode,
        @FloorName,
        @FloorNumber,
        @Description,
        @DisplayOrder,
        @Status,
        @ActorUserId,
        SYSUTCDATETIME(),
        0
    );

    DECLARE @Id BIGINT = CONVERT(BIGINT, SCOPE_IDENTITY());

    SELECT
        f.Id,
        f.HotelId,
        f.BuildingId,
        b.BuildingName,
        f.FloorCode,
        f.FloorName,
        f.FloorNumber,
        f.Description,
        f.DisplayOrder,
        f.Status,
        CAST(0 AS BIT) AS TranslationFallbackUsed,
        CAST(1 AS INT) AS TotalCount
    FROM dbo.Floors f
    INNER JOIN dbo.Buildings b
        ON b.Id = f.BuildingId
    WHERE f.Id = @Id;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_PropertySetup_Floors_Update
    @Id BIGINT,
    @HotelId UNIQUEIDENTIFIER,
    @BuildingId BIGINT,
    @LanguageCode NVARCHAR(10) = N'en-IN',
    @FloorCode NVARCHAR(30),
    @FloorName NVARCHAR(100),
    @FloorNumber INT = NULL,
    @Description NVARCHAR(500) = NULL,
    @DisplayOrder INT = 0,
    @Status NVARCHAR(20) = N'Active',
    @ActorUserId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SET @LanguageCode = CASE WHEN @LanguageCode = N'mr-IN' THEN N'mr-IN' ELSE N'en-IN' END;
    SET @FloorCode = UPPER(LTRIM(RTRIM(@FloorCode)));
    SET @FloorName = LTRIM(RTRIM(@FloorName));
    SET @Description = NULLIF(LTRIM(RTRIM(@Description)), N'');
    SET @Status = CASE WHEN @Status = N'Inactive' THEN N'Inactive' ELSE N'Active' END;
    SET @DisplayOrder = CASE WHEN @DisplayOrder < 0 THEN 0 ELSE @DisplayOrder END;

    IF NOT EXISTS (SELECT 1 FROM dbo.Buildings WHERE Id = @BuildingId AND HotelId = @HotelId AND ISNULL(IsDeleted, 0) = 0)
        THROW 51111, 'Building is invalid.', 1;

    IF NOT EXISTS
    (
        SELECT 1
        FROM dbo.Floors
        WHERE Id = @Id
          AND HotelId = @HotelId
          AND ISNULL(IsDeleted, 0) = 0
    )
    BEGIN
        SELECT CAST(0 AS INT) AS RowsAffected;
        RETURN;
    END;

    IF EXISTS
    (
        SELECT 1
        FROM dbo.Floors
        WHERE Id <> @Id
          AND HotelId = @HotelId
          AND FloorCode = @FloorCode
          AND ISNULL(IsDeleted, 0) = 0
    )
        THROW 51112, 'Floor code already exists for this hotel.', 1;

    IF @LanguageCode = N'mr-IN'
    BEGIN
        UPDATE dbo.Floors
        SET
            BuildingId = @BuildingId,
            FloorCode = @FloorCode,
            FloorNumber = @FloorNumber,
            DisplayOrder = @DisplayOrder,
            Status = @Status,
            ModifiedBy = @ActorUserId,
            ModifiedOnUtc = SYSUTCDATETIME()
        WHERE Id = @Id
          AND HotelId = @HotelId
          AND ISNULL(IsDeleted, 0) = 0;

        MERGE dbo.EntityTranslations AS target
        USING
        (
            VALUES
                (N'FloorName', @FloorName),
                (N'Description', @Description)
        ) AS source(FieldName, TranslatedValue)
        ON target.EntityType = N'Floors'
           AND target.EntityId = CONVERT(NVARCHAR(100), @Id)
           AND target.FieldName = source.FieldName
           AND target.LanguageCode = @LanguageCode
        WHEN MATCHED AND source.TranslatedValue IS NOT NULL THEN
            UPDATE SET TranslatedValue = source.TranslatedValue, ModifiedOnUtc = SYSUTCDATETIME()
        WHEN MATCHED AND source.TranslatedValue IS NULL THEN
            DELETE
        WHEN NOT MATCHED BY TARGET AND source.TranslatedValue IS NOT NULL THEN
            INSERT (EntityType, EntityId, FieldName, LanguageCode, TranslatedValue)
            VALUES (N'Floors', CONVERT(NVARCHAR(100), @Id), source.FieldName, @LanguageCode, source.TranslatedValue);
    END
    ELSE
    BEGIN
        UPDATE dbo.Floors
        SET
            BuildingId = @BuildingId,
            FloorCode = @FloorCode,
            FloorName = @FloorName,
            FloorNumber = @FloorNumber,
            Description = @Description,
            DisplayOrder = @DisplayOrder,
            Status = @Status,
            ModifiedBy = @ActorUserId,
            ModifiedOnUtc = SYSUTCDATETIME()
        WHERE Id = @Id
          AND HotelId = @HotelId
          AND ISNULL(IsDeleted, 0) = 0;
    END;

    SELECT CAST(1 AS INT) AS RowsAffected;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_PropertySetup_Floors_Delete
    @Id BIGINT,
    @HotelId UNIQUEIDENTIFIER,
    @ActorUserId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.Floors
    SET
        IsDeleted = 1,
        Status = N'Inactive',
        DeletedBy = @ActorUserId,
        DeletedOnUtc = SYSUTCDATETIME(),
        ModifiedBy = @ActorUserId,
        ModifiedOnUtc = SYSUTCDATETIME()
    WHERE Id = @Id
      AND HotelId = @HotelId
      AND ISNULL(IsDeleted, 0) = 0;

    SELECT CAST(@@ROWCOUNT AS INT) AS RowsAffected;
END
GO

MERGE dbo.EntityTranslations AS target
USING
(
    SELECT N'Buildings' AS EntityType, CONVERT(NVARCHAR(100), Id) AS EntityId, N'BuildingName' AS FieldName, N'mr-IN' AS LanguageCode,
           CASE BuildingCode
               WHEN N'MAIN' THEN N'मुख्य टॉवर'
               WHEN N'ANNEX' THEN N'अनेक्स ब्लॉक'
           END AS TranslatedValue
    FROM dbo.Buildings
    WHERE BuildingCode IN (N'MAIN', N'ANNEX')
    UNION ALL
    SELECT N'Buildings', CONVERT(NVARCHAR(100), Id), N'Description', N'mr-IN',
           CASE BuildingCode
               WHEN N'MAIN' THEN N'मुख्य पाहुणे खोल्यांचा टॉवर'
               WHEN N'ANNEX' THEN N'अतिरिक्त खोल्या आणि दीर्घ मुक्काम युनिट्स'
           END
    FROM dbo.Buildings
    WHERE BuildingCode IN (N'MAIN', N'ANNEX')
    UNION ALL
    SELECT N'Floors', CONVERT(NVARCHAR(100), Id), N'FloorName', N'mr-IN',
           CASE FloorCode
               WHEN N'MAIN-01' THEN N'पहिला मजला'
               WHEN N'MAIN-02' THEN N'दुसरा मजला'
               WHEN N'MAIN BUILDING' THEN N'G - तळमजला'
               WHEN N'ANNEX-01' THEN N'अनेक्स पहिला मजला'
           END
    FROM dbo.Floors
    WHERE FloorCode IN (N'MAIN-01', N'MAIN-02', N'MAIN BUILDING', N'ANNEX-01')
    UNION ALL
    SELECT N'Floors', CONVERT(NVARCHAR(100), Id), N'Description', N'mr-IN',
           CASE FloorCode
               WHEN N'MAIN-01' THEN N'डिलक्स खोल्या आणि रिसेप्शन प्रवेश'
               WHEN N'MAIN-02' THEN N'सुइट खोल्या'
               WHEN N'ANNEX-01' THEN N'स्टँडर्ड खोल्या'
           END
    FROM dbo.Floors
    WHERE FloorCode IN (N'MAIN-01', N'MAIN-02', N'ANNEX-01')
) AS source
ON target.EntityType = source.EntityType
   AND target.EntityId = source.EntityId
   AND target.FieldName = source.FieldName
   AND target.LanguageCode = source.LanguageCode
WHEN MATCHED AND source.TranslatedValue IS NOT NULL THEN
    UPDATE SET TranslatedValue = source.TranslatedValue, ModifiedOnUtc = SYSUTCDATETIME()
WHEN NOT MATCHED BY TARGET AND source.TranslatedValue IS NOT NULL THEN
    INSERT (EntityType, EntityId, FieldName, LanguageCode, TranslatedValue)
    VALUES (source.EntityType, source.EntityId, source.FieldName, source.LanguageCode, source.TranslatedValue);
GO
