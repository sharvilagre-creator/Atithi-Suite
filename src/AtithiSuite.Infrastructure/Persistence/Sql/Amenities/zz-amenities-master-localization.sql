CREATE OR ALTER PROCEDURE dbo.sp_Amenities_AmenityCategories_List
    @Search NVARCHAR(100) = NULL,
    @Sort NVARCHAR(50) = NULL,
    @LanguageCode NVARCHAR(10) = N'en-IN'
AS
BEGIN
    SET NOCOUNT ON;

    SET @LanguageCode = CASE WHEN @LanguageCode = N'mr-IN' THEN N'mr-IN' ELSE N'en-IN' END;

    DECLARE @SearchPattern NVARCHAR(110) = NULL;
    IF NULLIF(LTRIM(RTRIM(@Search)), N'') IS NOT NULL
        SET @SearchPattern = N'%' + LOWER(LTRIM(RTRIM(@Search))) + N'%';

    WITH LocalizedRows AS
    (
        SELECT
            c.Id,
            c.CategoryCode,
            COALESCE(NULLIF(nameTranslation.TranslatedValue, N''), c.CategoryName) AS CategoryName,
            COALESCE(NULLIF(descriptionTranslation.TranslatedValue, N''), c.Description) AS Description,
            c.DisplayOrder,
            c.Status,
            c.CreatedBy,
            c.CreatedOnUtc,
            c.ModifiedBy,
            c.ModifiedOnUtc,
            c.IsDeleted
        FROM dbo.AmenityCategories c
        LEFT JOIN dbo.EntityTranslations nameTranslation
            ON nameTranslation.EntityType = N'AmenityCategories'
           AND nameTranslation.EntityId = CONVERT(NVARCHAR(100), c.Id)
           AND nameTranslation.FieldName = N'CategoryName'
           AND nameTranslation.LanguageCode = @LanguageCode
        LEFT JOIN dbo.EntityTranslations descriptionTranslation
            ON descriptionTranslation.EntityType = N'AmenityCategories'
           AND descriptionTranslation.EntityId = CONVERT(NVARCHAR(100), c.Id)
           AND descriptionTranslation.FieldName = N'Description'
           AND descriptionTranslation.LanguageCode = @LanguageCode
        WHERE ISNULL(c.IsDeleted, 0) = 0
    )
    SELECT
        Id,
        CategoryCode,
        CategoryName,
        Description,
        DisplayOrder,
        Status,
        CreatedBy,
        CreatedOnUtc,
        ModifiedBy,
        ModifiedOnUtc,
        IsDeleted
    FROM LocalizedRows
    WHERE
    (
        @SearchPattern IS NULL
        OR LOWER(CategoryCode) LIKE @SearchPattern
        OR LOWER(CategoryName) LIKE @SearchPattern
        OR LOWER(Status) LIKE @SearchPattern
        OR (Description IS NOT NULL AND LOWER(Description) LIKE @SearchPattern)
    )
    ORDER BY
        CASE WHEN LOWER(ISNULL(@Sort, N'')) IN (N'categorycode', N'code') THEN CategoryCode END ASC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) IN (N'categoryname', N'name') THEN CategoryName END ASC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) = N'status' THEN Status END ASC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) NOT LIKE N'%:desc' THEN DisplayOrder END ASC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) LIKE N'%:desc' THEN DisplayOrder END DESC,
        CategoryName;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_Amenities_AmenityCategories_Get
    @Id INT,
    @LanguageCode NVARCHAR(10) = N'en-IN'
AS
BEGIN
    SET NOCOUNT ON;

    SET @LanguageCode = CASE WHEN @LanguageCode = N'mr-IN' THEN N'mr-IN' ELSE N'en-IN' END;

    SELECT
        c.Id,
        c.CategoryCode,
        COALESCE(NULLIF(nameTranslation.TranslatedValue, N''), c.CategoryName) AS CategoryName,
        COALESCE(NULLIF(descriptionTranslation.TranslatedValue, N''), c.Description) AS Description,
        c.DisplayOrder,
        c.Status,
        c.CreatedBy,
        c.CreatedOnUtc,
        c.ModifiedBy,
        c.ModifiedOnUtc,
        c.IsDeleted
    FROM dbo.AmenityCategories c
    LEFT JOIN dbo.EntityTranslations nameTranslation
        ON nameTranslation.EntityType = N'AmenityCategories'
       AND nameTranslation.EntityId = CONVERT(NVARCHAR(100), c.Id)
       AND nameTranslation.FieldName = N'CategoryName'
       AND nameTranslation.LanguageCode = @LanguageCode
    LEFT JOIN dbo.EntityTranslations descriptionTranslation
        ON descriptionTranslation.EntityType = N'AmenityCategories'
       AND descriptionTranslation.EntityId = CONVERT(NVARCHAR(100), c.Id)
       AND descriptionTranslation.FieldName = N'Description'
       AND descriptionTranslation.LanguageCode = @LanguageCode
    WHERE c.Id = @Id
      AND ISNULL(c.IsDeleted, 0) = 0;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_Amenities_AmenityCategories_Update
    @Id INT,
    @LanguageCode NVARCHAR(10) = N'en-IN',
    @CategoryCode NVARCHAR(50),
    @CategoryName NVARCHAR(150),
    @Description NVARCHAR(MAX) = NULL,
    @DisplayOrder INT = 0,
    @Status NVARCHAR(30) = N'Active',
    @CreatedBy UNIQUEIDENTIFIER = NULL,
    @CreatedOnUtc DATETIME2 = NULL,
    @ModifiedBy UNIQUEIDENTIFIER = NULL,
    @ModifiedOnUtc DATETIME2 = NULL,
    @IsDeleted BIT = 0
AS
BEGIN
    SET NOCOUNT ON;

    SET @LanguageCode = CASE WHEN @LanguageCode = N'mr-IN' THEN N'mr-IN' ELSE N'en-IN' END;

    UPDATE dbo.AmenityCategories
    SET CategoryCode = @CategoryCode,
        CategoryName = CASE WHEN @LanguageCode = N'en-IN' THEN @CategoryName ELSE CategoryName END,
        Description = CASE WHEN @LanguageCode = N'en-IN' THEN @Description ELSE Description END,
        DisplayOrder = @DisplayOrder,
        Status = @Status,
        ModifiedBy = @ModifiedBy,
        ModifiedOnUtc = @ModifiedOnUtc,
        IsDeleted = ISNULL(@IsDeleted, 0)
    WHERE Id = @Id
      AND ISNULL(IsDeleted, 0) = 0;

    DECLARE @Affected INT = @@ROWCOUNT;

    IF @Affected > 0 AND @LanguageCode <> N'en-IN'
    BEGIN
        MERGE dbo.EntityTranslations AS target
        USING
        (
            SELECT N'AmenityCategories' AS EntityType, CONVERT(NVARCHAR(100), @Id) AS EntityId, N'CategoryName' AS FieldName, @CategoryName AS TranslatedValue
            UNION ALL
            SELECT N'AmenityCategories', CONVERT(NVARCHAR(100), @Id), N'Description', NULLIF(@Description, N'')
        ) AS source
        ON target.EntityType = source.EntityType
           AND target.EntityId = source.EntityId
           AND target.FieldName = source.FieldName
           AND target.LanguageCode = @LanguageCode
        WHEN MATCHED AND source.TranslatedValue IS NOT NULL THEN
            UPDATE SET TranslatedValue = source.TranslatedValue, ModifiedOnUtc = SYSUTCDATETIME()
        WHEN NOT MATCHED BY TARGET AND source.TranslatedValue IS NOT NULL THEN
            INSERT (EntityType, EntityId, FieldName, LanguageCode, TranslatedValue)
            VALUES (source.EntityType, source.EntityId, source.FieldName, @LanguageCode, source.TranslatedValue);
    END;

    SELECT @Affected;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_Amenities_Amenities_List
    @CategoryId INT = NULL,
    @Level NVARCHAR(30) = NULL,
    @Status NVARCHAR(30) = NULL,
    @Search NVARCHAR(100) = NULL,
    @Sort NVARCHAR(50) = NULL,
    @LanguageCode NVARCHAR(10) = N'en-IN'
AS
BEGIN
    SET NOCOUNT ON;

    SET @LanguageCode = CASE WHEN @LanguageCode = N'mr-IN' THEN N'mr-IN' ELSE N'en-IN' END;

    DECLARE @SearchPattern NVARCHAR(110) = NULL;
    IF NULLIF(LTRIM(RTRIM(@Search)), N'') IS NOT NULL
        SET @SearchPattern = N'%' + LOWER(LTRIM(RTRIM(@Search))) + N'%';

    WITH LocalizedRows AS
    (
        SELECT
            a.Id AS AmenityId,
            a.AmenityCode,
            COALESCE(NULLIF(t.AmenityName, N''), a.AmenityName) AS [Name],
            a.AmenityCategoryId,
            COALESCE(NULLIF(categoryNameTranslation.TranslatedValue, N''), c.CategoryName) AS AmenityCategoryName,
            a.AmenityLevel,
            a.Icon,
            COALESCE(NULLIF(t.Description, N''), a.Description) AS Description,
            a.IsChargeable,
            a.DefaultChargeAmount,
            a.DisplayOrder,
            a.Status,
            a.CreatedBy,
            a.CreatedOnUtc,
            a.ModifiedBy,
            a.ModifiedOnUtc,
            a.IsDeleted
        FROM dbo.Amenities a
        LEFT JOIN dbo.AmenityTranslations t ON t.AmenityId = a.Id AND t.LanguageCode = @LanguageCode
        LEFT JOIN dbo.AmenityCategories c ON c.Id = a.AmenityCategoryId
        LEFT JOIN dbo.EntityTranslations categoryNameTranslation
            ON categoryNameTranslation.EntityType = N'AmenityCategories'
           AND categoryNameTranslation.EntityId = CONVERT(NVARCHAR(100), c.Id)
           AND categoryNameTranslation.FieldName = N'CategoryName'
           AND categoryNameTranslation.LanguageCode = @LanguageCode
        WHERE ISNULL(a.IsDeleted, 0) = 0
          AND (@CategoryId IS NULL OR a.AmenityCategoryId = @CategoryId)
          AND (@Level IS NULL OR a.AmenityLevel = @Level OR a.AmenityLevel = N'Both')
          AND (@Status IS NULL OR a.Status = @Status)
    )
    SELECT *
    FROM LocalizedRows
    WHERE
    (
        @SearchPattern IS NULL
        OR LOWER(AmenityCode) LIKE @SearchPattern
        OR LOWER([Name]) LIKE @SearchPattern
        OR LOWER(AmenityLevel) LIKE @SearchPattern
        OR LOWER(Status) LIKE @SearchPattern
        OR (Description IS NOT NULL AND LOWER(Description) LIKE @SearchPattern)
        OR (AmenityCategoryName IS NOT NULL AND LOWER(AmenityCategoryName) LIKE @SearchPattern)
    )
    ORDER BY
        CASE WHEN LOWER(ISNULL(@Sort, N'')) IN (N'amenitycode', N'code') THEN AmenityCode END ASC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) = N'name' THEN [Name] END ASC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) IN (N'category', N'categoryname', N'amenitycategoryname') THEN AmenityCategoryName END ASC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) IN (N'level', N'amenitylevel') THEN AmenityLevel END ASC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) = N'status' THEN Status END ASC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) NOT LIKE N'%:desc' THEN DisplayOrder END ASC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) LIKE N'%:desc' THEN DisplayOrder END DESC,
        [Name];
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_Amenities_Amenities_Get
    @AmenityId INT,
    @LanguageCode NVARCHAR(10) = N'en-IN'
AS
BEGIN
    SET NOCOUNT ON;

    SET @LanguageCode = CASE WHEN @LanguageCode = N'mr-IN' THEN N'mr-IN' ELSE N'en-IN' END;

    SELECT
        a.Id AS AmenityId,
        a.AmenityCode,
        COALESCE(NULLIF(t.AmenityName, N''), a.AmenityName) AS [Name],
        a.AmenityCategoryId,
        COALESCE(NULLIF(categoryNameTranslation.TranslatedValue, N''), c.CategoryName) AS AmenityCategoryName,
        a.AmenityLevel,
        a.Icon,
        COALESCE(NULLIF(t.Description, N''), a.Description) AS Description,
        a.IsChargeable,
        a.DefaultChargeAmount,
        a.DisplayOrder,
        a.Status,
        a.CreatedBy,
        a.CreatedOnUtc,
        a.ModifiedBy,
        a.ModifiedOnUtc,
        a.IsDeleted
    FROM dbo.Amenities a
    LEFT JOIN dbo.AmenityTranslations t ON t.AmenityId = a.Id AND t.LanguageCode = @LanguageCode
    LEFT JOIN dbo.AmenityCategories c ON c.Id = a.AmenityCategoryId
    LEFT JOIN dbo.EntityTranslations categoryNameTranslation
        ON categoryNameTranslation.EntityType = N'AmenityCategories'
       AND categoryNameTranslation.EntityId = CONVERT(NVARCHAR(100), c.Id)
       AND categoryNameTranslation.FieldName = N'CategoryName'
       AND categoryNameTranslation.LanguageCode = @LanguageCode
    WHERE a.Id = @AmenityId
      AND ISNULL(a.IsDeleted, 0) = 0;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_Amenities_Amenities_Update
    @AmenityId INT,
    @LanguageCode NVARCHAR(10) = N'en-IN',
    @AmenityCode NVARCHAR(50),
    @Name NVARCHAR(150),
    @AmenityCategoryId INT = NULL,
    @AmenityLevel NVARCHAR(30) = N'Both',
    @Icon NVARCHAR(200) = NULL,
    @Description NVARCHAR(MAX) = NULL,
    @IsChargeable BIT = 0,
    @DefaultChargeAmount DECIMAL(18, 2) = NULL,
    @DisplayOrder INT = 0,
    @Status NVARCHAR(30) = N'Active',
    @CreatedBy UNIQUEIDENTIFIER = NULL,
    @CreatedOnUtc DATETIME2 = NULL,
    @ModifiedBy UNIQUEIDENTIFIER = NULL,
    @ModifiedOnUtc DATETIME2 = NULL,
    @IsDeleted BIT = 0
AS
BEGIN
    SET NOCOUNT ON;

    SET @LanguageCode = CASE WHEN @LanguageCode = N'mr-IN' THEN N'mr-IN' ELSE N'en-IN' END;

    UPDATE dbo.Amenities
    SET AmenityCode = @AmenityCode,
        AmenityName = CASE WHEN @LanguageCode = N'en-IN' THEN @Name ELSE AmenityName END,
        AmenityCategoryId = @AmenityCategoryId,
        AmenityLevel = @AmenityLevel,
        Icon = @Icon,
        Description = CASE WHEN @LanguageCode = N'en-IN' THEN @Description ELSE Description END,
        IsChargeable = @IsChargeable,
        DefaultChargeAmount = CASE WHEN @IsChargeable = 1 THEN @DefaultChargeAmount ELSE NULL END,
        DisplayOrder = @DisplayOrder,
        Status = @Status,
        ModifiedBy = @ModifiedBy,
        ModifiedOnUtc = @ModifiedOnUtc,
        IsDeleted = ISNULL(@IsDeleted, 0)
    WHERE Id = @AmenityId
      AND ISNULL(IsDeleted, 0) = 0;

    DECLARE @Affected INT = @@ROWCOUNT;

    IF @Affected > 0 AND @LanguageCode <> N'en-IN'
    BEGIN
        MERGE dbo.AmenityTranslations AS target
        USING (SELECT @AmenityId AS AmenityId, @LanguageCode AS LanguageCode) AS source
        ON target.AmenityId = source.AmenityId AND target.LanguageCode = source.LanguageCode
        WHEN MATCHED THEN UPDATE SET AmenityName = @Name, Description = @Description, ModifiedOnUtc = SYSUTCDATETIME()
        WHEN NOT MATCHED THEN INSERT (AmenityId, LanguageCode, AmenityName, Description)
            VALUES (@AmenityId, @LanguageCode, @Name, @Description);
    END;

    SELECT @Affected;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_Amenities_HotelAssignments_List
    @HotelId UNIQUEIDENTIFIER,
    @Search NVARCHAR(100) = NULL,
    @Sort NVARCHAR(50) = NULL,
    @LanguageCode NVARCHAR(10) = N'en-IN'
AS
BEGIN
    SET NOCOUNT ON;

    SET @LanguageCode = CASE WHEN @LanguageCode = N'mr-IN' THEN N'mr-IN' ELSE N'en-IN' END;

    DECLARE @SearchPattern NVARCHAR(110) = NULL;
    IF NULLIF(LTRIM(RTRIM(@Search)), N'') IS NOT NULL
        SET @SearchPattern = N'%' + LOWER(LTRIM(RTRIM(@Search))) + N'%';

    WITH LocalizedRows AS
    (
        SELECT
            ha.Id,
            ha.AmenityId,
            a.AmenityCode,
            COALESCE(NULLIF(t.AmenityName, N''), a.AmenityName) AS [Name],
            a.AmenityCategoryId,
            COALESCE(NULLIF(categoryNameTranslation.TranslatedValue, N''), c.CategoryName) AS AmenityCategoryName,
            a.AmenityLevel,
            a.Icon,
            ha.IsAvailable,
            ha.IsFree,
            ha.ChargeAmount,
            ha.Description,
            ha.DisplayOrder,
            ha.Status
        FROM dbo.HotelAmenities ha
        INNER JOIN dbo.Amenities a ON a.Id = ha.AmenityId
        LEFT JOIN dbo.AmenityTranslations t ON t.AmenityId = a.Id AND t.LanguageCode = @LanguageCode
        LEFT JOIN dbo.AmenityCategories c ON c.Id = a.AmenityCategoryId
        LEFT JOIN dbo.EntityTranslations categoryNameTranslation
            ON categoryNameTranslation.EntityType = N'AmenityCategories'
           AND categoryNameTranslation.EntityId = CONVERT(NVARCHAR(100), c.Id)
           AND categoryNameTranslation.FieldName = N'CategoryName'
           AND categoryNameTranslation.LanguageCode = @LanguageCode
        WHERE ha.HotelId = @HotelId
          AND ISNULL(ha.IsDeleted, 0) = 0
          AND ISNULL(a.IsDeleted, 0) = 0
    )
    SELECT *
    FROM LocalizedRows
    WHERE
    (
        @SearchPattern IS NULL
        OR LOWER(AmenityCode) LIKE @SearchPattern
        OR LOWER([Name]) LIKE @SearchPattern
        OR LOWER(Status) LIKE @SearchPattern
        OR (Description IS NOT NULL AND LOWER(Description) LIKE @SearchPattern)
        OR (AmenityCategoryName IS NOT NULL AND LOWER(AmenityCategoryName) LIKE @SearchPattern)
    )
    ORDER BY
        CASE WHEN LOWER(ISNULL(@Sort, N'')) IN (N'code', N'amenitycode') THEN AmenityCode END ASC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) = N'name' THEN [Name] END ASC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) = N'status' THEN Status END ASC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) = N'chargeamount' THEN ChargeAmount END ASC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) NOT LIKE N'%:desc' THEN DisplayOrder END ASC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) LIKE N'%:desc' THEN DisplayOrder END DESC,
        [Name];
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_Amenities_RoomTypeAssignments_List
    @RoomTypeId UNIQUEIDENTIFIER,
    @Search NVARCHAR(100) = NULL,
    @Sort NVARCHAR(50) = NULL,
    @LanguageCode NVARCHAR(10) = N'en-IN'
AS
BEGIN
    SET NOCOUNT ON;

    SET @LanguageCode = CASE WHEN @LanguageCode = N'mr-IN' THEN N'mr-IN' ELSE N'en-IN' END;

    DECLARE @SearchPattern NVARCHAR(110) = NULL;
    IF NULLIF(LTRIM(RTRIM(@Search)), N'') IS NOT NULL
        SET @SearchPattern = N'%' + LOWER(LTRIM(RTRIM(@Search))) + N'%';

    WITH LocalizedRows AS
    (
        SELECT
            rta.Id,
            rta.AmenityId,
            a.AmenityCode,
            COALESCE(NULLIF(t.AmenityName, N''), a.AmenityName) AS [Name],
            a.AmenityCategoryId,
            COALESCE(NULLIF(categoryNameTranslation.TranslatedValue, N''), c.CategoryName) AS AmenityCategoryName,
            a.AmenityLevel,
            a.Icon,
            rta.IsAvailable,
            rta.IsFree,
            rta.ChargeAmount,
            rta.Description,
            rta.DisplayOrder,
            rta.Status
        FROM dbo.RoomTypeAmenities rta
        INNER JOIN dbo.Amenities a ON a.Id = rta.AmenityId
        LEFT JOIN dbo.AmenityTranslations t ON t.AmenityId = a.Id AND t.LanguageCode = @LanguageCode
        LEFT JOIN dbo.AmenityCategories c ON c.Id = a.AmenityCategoryId
        LEFT JOIN dbo.EntityTranslations categoryNameTranslation
            ON categoryNameTranslation.EntityType = N'AmenityCategories'
           AND categoryNameTranslation.EntityId = CONVERT(NVARCHAR(100), c.Id)
           AND categoryNameTranslation.FieldName = N'CategoryName'
           AND categoryNameTranslation.LanguageCode = @LanguageCode
        WHERE rta.RoomTypeId = @RoomTypeId
          AND ISNULL(rta.IsDeleted, 0) = 0
          AND ISNULL(a.IsDeleted, 0) = 0
    )
    SELECT *
    FROM LocalizedRows
    WHERE
    (
        @SearchPattern IS NULL
        OR LOWER(AmenityCode) LIKE @SearchPattern
        OR LOWER([Name]) LIKE @SearchPattern
        OR LOWER(Status) LIKE @SearchPattern
        OR (Description IS NOT NULL AND LOWER(Description) LIKE @SearchPattern)
        OR (AmenityCategoryName IS NOT NULL AND LOWER(AmenityCategoryName) LIKE @SearchPattern)
    )
    ORDER BY
        CASE WHEN LOWER(ISNULL(@Sort, N'')) IN (N'code', N'amenitycode') THEN AmenityCode END ASC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) = N'name' THEN [Name] END ASC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) = N'status' THEN Status END ASC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) = N'chargeamount' THEN ChargeAmount END ASC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) NOT LIKE N'%:desc' THEN DisplayOrder END ASC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) LIKE N'%:desc' THEN DisplayOrder END DESC,
        [Name];
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_RoomAmenities_List
    @RoomId UNIQUEIDENTIFIER,
    @LanguageCode NVARCHAR(10) = N'en-IN',
    @Search NVARCHAR(200) = NULL,
    @Sort NVARCHAR(100) = NULL,
    @Page INT = 1,
    @PageSize INT = 100
AS
BEGIN
    SET NOCOUNT ON;
    SET @LanguageCode = CASE WHEN @LanguageCode = N'mr-IN' THEN N'mr-IN' ELSE N'en-IN' END;
    SET @Search = NULLIF(LTRIM(RTRIM(@Search)), N'');
    SET @Sort = LOWER(NULLIF(LTRIM(RTRIM(@Sort)), N''));
    SET @Page = CASE WHEN @Page < 1 THEN 1 ELSE @Page END;
    SET @PageSize = CASE WHEN @PageSize < 1 THEN 100 WHEN @PageSize > 100 THEN 100 ELSE @PageSize END;

    WITH Rows AS
    (
        SELECT
            ra.Id,
            ra.RoomId,
            ra.AmenityId,
            a.AmenityCode,
            COALESCE(NULLIF(t.AmenityName, N''), a.AmenityName) AS [Name],
            a.AmenityCategoryId,
            COALESCE(NULLIF(categoryNameTranslation.TranslatedValue, N''), ac.CategoryName) AS AmenityCategoryName,
            a.AmenityLevel,
            a.Icon,
            ra.IsAvailable,
            ra.IsFree,
            ra.ChargeAmount,
            ra.[Description],
            ra.[Status],
            ra.CreatedBy,
            ra.CreatedOnUtc,
            ra.ModifiedBy,
            ra.ModifiedOnUtc,
            ra.IsDeleted,
            COUNT(1) OVER() AS TotalCount
        FROM dbo.RoomAmenities ra
        INNER JOIN dbo.Amenities a ON a.Id = ra.AmenityId
        LEFT JOIN dbo.AmenityTranslations t ON t.AmenityId = a.Id AND t.LanguageCode = @LanguageCode
        LEFT JOIN dbo.AmenityCategories ac ON ac.Id = a.AmenityCategoryId
        LEFT JOIN dbo.EntityTranslations categoryNameTranslation
            ON categoryNameTranslation.EntityType = N'AmenityCategories'
           AND categoryNameTranslation.EntityId = CONVERT(NVARCHAR(100), ac.Id)
           AND categoryNameTranslation.FieldName = N'CategoryName'
           AND categoryNameTranslation.LanguageCode = @LanguageCode
        WHERE ra.RoomId = @RoomId
          AND ISNULL(ra.IsDeleted, 0) = 0
          AND ISNULL(a.IsDeleted, 0) = 0
          AND
          (
              @Search IS NULL
              OR a.AmenityCode LIKE N'%' + @Search + N'%'
              OR COALESCE(NULLIF(t.AmenityName, N''), a.AmenityName) LIKE N'%' + @Search + N'%'
              OR ra.[Description] LIKE N'%' + @Search + N'%'
              OR ra.[Status] LIKE N'%' + @Search + N'%'
              OR COALESCE(NULLIF(categoryNameTranslation.TranslatedValue, N''), ac.CategoryName) LIKE N'%' + @Search + N'%'
          )
    )
    SELECT *
    FROM Rows
    ORDER BY
        CASE WHEN @Sort IN (N'code:desc', N'amenitycode:desc') THEN AmenityCode END DESC,
        CASE WHEN @Sort IN (N'code:asc', N'amenitycode:asc') THEN AmenityCode END ASC,
        CASE WHEN @Sort = N'status:desc' THEN [Status] END DESC,
        CASE WHEN @Sort = N'status:asc' THEN [Status] END ASC,
        CASE WHEN @Sort = N'chargeamount:desc' THEN ChargeAmount END DESC,
        CASE WHEN @Sort = N'chargeamount:asc' THEN ChargeAmount END ASC,
        CASE WHEN @Sort IN (N'name:desc', N'amenityname:desc') THEN [Name] END DESC,
        [Name],
        AmenityCode
    OFFSET (@Page - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
END;
GO

MERGE dbo.EntityTranslations AS target
USING
(
    SELECT N'AmenityCategories' AS EntityType, CONVERT(NVARCHAR(100), c.Id) AS EntityId, v.FieldName, N'mr-IN' AS LanguageCode, v.TranslatedValue
    FROM dbo.AmenityCategories c
    CROSS APPLY
    (
        VALUES
        (
            N'CategoryName',
            CASE UPPER(c.CategoryCode)
                WHEN N'GENERAL' THEN N'सामान्य'
                WHEN N'INTERNET' THEN N'इंटरनेट'
                WHEN N'FOOD' THEN N'खाद्य आणि पेय'
                WHEN N'WELLNESS' THEN N'वेलनेस'
                WHEN N'ROOM' THEN N'खोली सुविधा'
                WHEN N'BATHROOM' THEN N'बाथरूम'
                WHEN N'PARKING' THEN N'पार्किंग'
                WHEN N'TRANSPORT' THEN N'वाहतूक'
                WHEN N'ENTERTAINMENT' THEN N'मनोरंजन'
            END
        ),
        (
            N'Description',
            CASE UPPER(c.CategoryCode)
                WHEN N'GENERAL' THEN N'सामान्य मालमत्ता सुविधा'
                WHEN N'INTERNET' THEN N'कनेक्टिव्हिटी सुविधा'
                WHEN N'FOOD' THEN N'डायनिंग आणि पेय सेवा'
                WHEN N'WELLNESS' THEN N'आरोग्य, मनोरंजन आणि स्पा सुविधा'
                WHEN N'ROOM' THEN N'खोली-स्तर सुविधा'
                WHEN N'BATHROOM' THEN N'बाथरूम सुविधा'
                WHEN N'PARKING' THEN N'पार्किंग आणि वाहन सेवा'
                WHEN N'TRANSPORT' THEN N'वाहतूक आणि पिकअप सेवा'
                WHEN N'ENTERTAINMENT' THEN N'खोलीतील मनोरंजन सुविधा'
            END
        )
    ) v(FieldName, TranslatedValue)
    WHERE v.TranslatedValue IS NOT NULL
) AS source
ON target.EntityType = source.EntityType
   AND target.EntityId = source.EntityId
   AND target.FieldName = source.FieldName
   AND target.LanguageCode = source.LanguageCode
WHEN MATCHED THEN UPDATE SET TranslatedValue = source.TranslatedValue, ModifiedOnUtc = SYSUTCDATETIME()
WHEN NOT MATCHED THEN
    INSERT (EntityType, EntityId, FieldName, LanguageCode, TranslatedValue)
    VALUES (source.EntityType, source.EntityId, source.FieldName, source.LanguageCode, source.TranslatedValue);
GO

MERGE dbo.AmenityTranslations AS target
USING
(
    SELECT
        a.Id AS AmenityId,
        N'mr-IN' AS LanguageCode,
        CASE UPPER(a.AmenityCode)
            WHEN N'WIFI' THEN N'मोफत वाय-फाय'
            WHEN N'PARKING' THEN N'मोफत पार्किंग'
            WHEN N'POOL' THEN N'स्विमिंग पूल'
            WHEN N'POOL CHILD' THEN N'मुलांचा पूल'
            WHEN N'GYM' THEN N'जिम'
            WHEN N'SPA' THEN N'स्पा'
            WHEN N'RESTAURANT' THEN N'रेस्टॉरंट'
            WHEN N'AIRPORT_PICKUP' THEN N'विमानतळ पिकअप'
            WHEN N'AC' THEN N'एअर कंडिशनिंग'
            WHEN N'TV' THEN N'टेलिव्हिजन'
            WHEN N'MINIBAR' THEN N'मिनी बार'
            WHEN N'PUBLIC_WIFI' THEN N'वाय-फाय'
            WHEN N'BATHTUB' THEN N'बाथटब'
            WHEN N'BALCONY' THEN N'बाल्कनी'
            WHEN N'SEA_VIEW' THEN N'समुद्र दृश्य'
            WHEN N'PUBLIC_BREAKFAST' THEN N'नाश्ता समाविष्ट'
            WHEN N'PUBLIC_BEACH' THEN N'बीच प्रवेश'
        END AS AmenityName,
        CASE UPPER(a.AmenityCode)
            WHEN N'WIFI' THEN N'खोल्या आणि सार्वजनिक भागात मोफत वाय-फाय.'
            WHEN N'PARKING' THEN N'हॉटेल अतिथींसाठी मोफत पार्किंग.'
            WHEN N'POOL' THEN N'अतिथींसाठी स्विमिंग पूल सुविधा.'
            WHEN N'POOL CHILD' THEN N'मुलांसाठी सुरक्षित पूल सुविधा.'
            WHEN N'GYM' THEN N'व्यायामासाठी फिटनेस सुविधा.'
            WHEN N'SPA' THEN N'आराम आणि वेलनेससाठी स्पा सेवा.'
            WHEN N'RESTAURANT' THEN N'हॉटेलमधील भोजन सेवा.'
            WHEN N'AIRPORT_PICKUP' THEN N'विमानतळावरून पिकअप सेवा.'
            WHEN N'AC' THEN N'एअर कंडिशन्ड खोली सुविधा.'
            WHEN N'TV' THEN N'खोलीतील टेलिव्हिजन.'
            WHEN N'MINIBAR' THEN N'खोलीतील मिनी बार.'
            WHEN N'PUBLIC_WIFI' THEN N'खोल्या आणि सार्वजनिक भागात जलद कनेक्टिव्हिटी.'
            WHEN N'BATHTUB' THEN N'बाथटब सुविधा.'
            WHEN N'BALCONY' THEN N'खाजगी बाल्कनी सुविधा.'
            WHEN N'SEA_VIEW' THEN N'खोलीतून समुद्र दृश्य.'
            WHEN N'PUBLIC_BREAKFAST' THEN N'दरात नाश्ता समाविष्ट.'
            WHEN N'PUBLIC_BEACH' THEN N'बीचवर सहज प्रवेश.'
        END AS Description
    FROM dbo.Amenities a
    WHERE ISNULL(a.IsDeleted, 0) = 0
) AS source
ON target.AmenityId = source.AmenityId AND target.LanguageCode = source.LanguageCode
WHEN MATCHED AND source.AmenityName IS NOT NULL THEN
    UPDATE SET AmenityName = source.AmenityName, Description = source.Description, ModifiedOnUtc = SYSUTCDATETIME()
WHEN NOT MATCHED BY TARGET AND source.AmenityName IS NOT NULL THEN
    INSERT (AmenityId, LanguageCode, AmenityName, Description)
    VALUES (source.AmenityId, source.LanguageCode, source.AmenityName, source.Description);
GO
