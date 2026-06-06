CREATE OR ALTER PROCEDURE dbo.sp_Amenities_Amenities_ListActive
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        Id AS AmenityId,
        AmenityName
    FROM dbo.Amenities
    WHERE ISNULL(IsDeleted, 0) = 0
      AND Status = N'Active'
    ORDER BY DisplayOrder, AmenityName;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_Amenities_AmenityCategories_List
    @Search NVARCHAR(100) = NULL,
    @Sort NVARCHAR(50) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @SearchPattern NVARCHAR(110) = NULL;
    IF NULLIF(LTRIM(RTRIM(@Search)), N'') IS NOT NULL
        SET @SearchPattern = N'%' + LOWER(LTRIM(RTRIM(@Search))) + N'%';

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
    FROM dbo.AmenityCategories
    WHERE ISNULL(IsDeleted, 0) = 0
      AND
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
    @Id INT
AS
BEGIN
    SET NOCOUNT ON;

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
    FROM dbo.AmenityCategories
    WHERE Id = @Id
      AND ISNULL(IsDeleted, 0) = 0;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_Amenities_AmenityCategories_CodeExists
    @CategoryCode NVARCHAR(50),
    @ExcludeId INT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT CONVERT(BIT, CASE WHEN EXISTS
    (
        SELECT 1
        FROM dbo.AmenityCategories
        WHERE CategoryCode = @CategoryCode
          AND ISNULL(IsDeleted, 0) = 0
          AND (@ExcludeId IS NULL OR Id <> @ExcludeId)
    )
    THEN 1 ELSE 0 END);
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_Amenities_AmenityCategories_ActiveExists
    @Id INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT CONVERT(BIT, CASE WHEN EXISTS
    (
        SELECT 1
        FROM dbo.AmenityCategories
        WHERE Id = @Id
          AND ISNULL(IsDeleted, 0) = 0
          AND Status = N'Active'
    )
    THEN 1 ELSE 0 END);
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_Amenities_AmenityCategories_Create
    @Id INT = NULL,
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

    INSERT INTO dbo.AmenityCategories
    (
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
    )
    VALUES
    (
        @CategoryCode,
        @CategoryName,
        @Description,
        @DisplayOrder,
        @Status,
        @CreatedBy,
        COALESCE(@CreatedOnUtc, SYSUTCDATETIME()),
        @ModifiedBy,
        @ModifiedOnUtc,
        ISNULL(@IsDeleted, 0)
    );

    SELECT CONVERT(INT, SCOPE_IDENTITY());
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_Amenities_AmenityCategories_Update
    @Id INT,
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

    UPDATE dbo.AmenityCategories
    SET CategoryCode = @CategoryCode,
        CategoryName = @CategoryName,
        Description = @Description,
        DisplayOrder = @DisplayOrder,
        Status = @Status,
        ModifiedBy = @ModifiedBy,
        ModifiedOnUtc = @ModifiedOnUtc,
        IsDeleted = ISNULL(@IsDeleted, 0)
    WHERE Id = @Id
      AND ISNULL(IsDeleted, 0) = 0;

    SELECT @@ROWCOUNT;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_Amenities_Amenities_List
    @CategoryId INT = NULL,
    @Level NVARCHAR(30) = NULL,
    @Status NVARCHAR(30) = NULL,
    @Search NVARCHAR(100) = NULL,
    @Sort NVARCHAR(50) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @SearchPattern NVARCHAR(110) = NULL;
    IF NULLIF(LTRIM(RTRIM(@Search)), N'') IS NOT NULL
        SET @SearchPattern = N'%' + LOWER(LTRIM(RTRIM(@Search))) + N'%';

    SELECT
        a.Id AS AmenityId,
        a.AmenityCode,
        a.AmenityName AS [Name],
        a.AmenityCategoryId,
        c.CategoryName AS AmenityCategoryName,
        a.AmenityLevel,
        a.Icon,
        a.Description,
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
    LEFT JOIN dbo.AmenityCategories c ON c.Id = a.AmenityCategoryId
    WHERE ISNULL(a.IsDeleted, 0) = 0
      AND (@CategoryId IS NULL OR a.AmenityCategoryId = @CategoryId)
      AND (@Level IS NULL OR a.AmenityLevel = @Level OR a.AmenityLevel = N'Both')
      AND (@Status IS NULL OR a.Status = @Status)
      AND
      (
          @SearchPattern IS NULL
          OR LOWER(a.AmenityCode) LIKE @SearchPattern
          OR LOWER(a.AmenityName) LIKE @SearchPattern
          OR LOWER(a.AmenityLevel) LIKE @SearchPattern
          OR LOWER(a.Status) LIKE @SearchPattern
          OR (a.Description IS NOT NULL AND LOWER(a.Description) LIKE @SearchPattern)
          OR (c.CategoryName IS NOT NULL AND LOWER(c.CategoryName) LIKE @SearchPattern)
      )
    ORDER BY
        CASE WHEN LOWER(ISNULL(@Sort, N'')) IN (N'amenitycode', N'code') THEN a.AmenityCode END ASC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) = N'name' THEN a.AmenityName END ASC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) IN (N'category', N'categoryname', N'amenitycategoryname') THEN c.CategoryName END ASC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) IN (N'level', N'amenitylevel') THEN a.AmenityLevel END ASC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) = N'status' THEN a.Status END ASC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) NOT LIKE N'%:desc' THEN a.DisplayOrder END ASC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) LIKE N'%:desc' THEN a.DisplayOrder END DESC,
        a.AmenityName;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_Amenities_Amenities_Get
    @AmenityId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        a.Id AS AmenityId,
        a.AmenityCode,
        a.AmenityName AS [Name],
        a.AmenityCategoryId,
        c.CategoryName AS AmenityCategoryName,
        a.AmenityLevel,
        a.Icon,
        a.Description,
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
    LEFT JOIN dbo.AmenityCategories c ON c.Id = a.AmenityCategoryId
    WHERE a.Id = @AmenityId
      AND ISNULL(a.IsDeleted, 0) = 0;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_Amenities_Amenities_CodeExists
    @AmenityCode NVARCHAR(50),
    @ExcludeId INT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT CONVERT(BIT, CASE WHEN EXISTS
    (
        SELECT 1
        FROM dbo.Amenities
        WHERE AmenityCode = @AmenityCode
          AND ISNULL(IsDeleted, 0) = 0
          AND (@ExcludeId IS NULL OR Id <> @ExcludeId)
    )
    THEN 1 ELSE 0 END);
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_Amenities_Amenities_Create
    @AmenityId INT = NULL,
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

    INSERT INTO dbo.Amenities
    (
        AmenityCode,
        AmenityName,
        AmenityCategoryId,
        AmenityLevel,
        Icon,
        Description,
        IsChargeable,
        DefaultChargeAmount,
        DisplayOrder,
        Status,
        CreatedBy,
        CreatedOnUtc,
        ModifiedBy,
        ModifiedOnUtc,
        IsDeleted
    )
    VALUES
    (
        @AmenityCode,
        @Name,
        @AmenityCategoryId,
        @AmenityLevel,
        @Icon,
        @Description,
        @IsChargeable,
        CASE WHEN @IsChargeable = 1 THEN @DefaultChargeAmount ELSE NULL END,
        @DisplayOrder,
        @Status,
        @CreatedBy,
        COALESCE(@CreatedOnUtc, SYSUTCDATETIME()),
        @ModifiedBy,
        @ModifiedOnUtc,
        ISNULL(@IsDeleted, 0)
    );

    SELECT CONVERT(INT, SCOPE_IDENTITY());
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_Amenities_Amenities_Update
    @AmenityId INT,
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

    UPDATE dbo.Amenities
    SET AmenityCode = @AmenityCode,
        AmenityName = @Name,
        AmenityCategoryId = @AmenityCategoryId,
        AmenityLevel = @AmenityLevel,
        Icon = @Icon,
        Description = @Description,
        IsChargeable = @IsChargeable,
        DefaultChargeAmount = CASE WHEN @IsChargeable = 1 THEN @DefaultChargeAmount ELSE NULL END,
        DisplayOrder = @DisplayOrder,
        Status = @Status,
        ModifiedBy = @ModifiedBy,
        ModifiedOnUtc = @ModifiedOnUtc,
        IsDeleted = ISNULL(@IsDeleted, 0)
    WHERE Id = @AmenityId
      AND ISNULL(IsDeleted, 0) = 0;

    SELECT @@ROWCOUNT;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_Amenities_Amenities_DeleteWithAssignments
    @AmenityId INT,
    @ModifiedOnUtc DATETIME2,
    @ModifiedBy UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRANSACTION;

    UPDATE dbo.Amenities
    SET IsDeleted = 1,
        Status = N'Inactive',
        ModifiedBy = @ModifiedBy,
        ModifiedOnUtc = @ModifiedOnUtc
    WHERE Id = @AmenityId
      AND ISNULL(IsDeleted, 0) = 0;

    DECLARE @Affected INT = @@ROWCOUNT;

    UPDATE dbo.HotelAmenities
    SET IsDeleted = 1,
        Status = N'Inactive',
        ModifiedBy = @ModifiedBy,
        ModifiedOnUtc = @ModifiedOnUtc
    WHERE AmenityId = @AmenityId
      AND ISNULL(IsDeleted, 0) = 0;

    UPDATE dbo.RoomTypeAmenities
    SET IsDeleted = 1,
        Status = N'Inactive',
        ModifiedBy = @ModifiedBy,
        ModifiedOnUtc = @ModifiedOnUtc
    WHERE AmenityId = @AmenityId
      AND ISNULL(IsDeleted, 0) = 0;

    UPDATE dbo.RoomAmenities
    SET IsDeleted = 1,
        Status = N'Inactive',
        ModifiedBy = @ModifiedBy,
        ModifiedOnUtc = @ModifiedOnUtc
    WHERE AmenityId = @AmenityId
      AND ISNULL(IsDeleted, 0) = 0;

    COMMIT TRANSACTION;

    SELECT @Affected;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_Amenities_Assignments_ActiveAmenities_List
    @AmenityIdsCsv NVARCHAR(MAX)
AS
BEGIN
    SET NOCOUNT ON;

    ;WITH requested AS
    (
        SELECT DISTINCT TRY_CONVERT(INT, value) AS AmenityId
        FROM STRING_SPLIT(COALESCE(@AmenityIdsCsv, N''), N',')
        WHERE TRY_CONVERT(INT, value) IS NOT NULL
    )
    SELECT
        a.Id AS AmenityId,
        a.AmenityLevel,
        a.DefaultChargeAmount
    FROM dbo.Amenities a
    INNER JOIN requested r ON r.AmenityId = a.Id
    WHERE ISNULL(a.IsDeleted, 0) = 0
      AND a.Status = N'Active';
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_Amenities_Hotels_Exists
    @HotelId UNIQUEIDENTIFIER,
    @CurrentUserId UNIQUEIDENTIFIER = NULL,
    @CanManageAll BIT = 0,
    @HotelAccessIdsCsv NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    ;WITH claimHotels AS
    (
        SELECT TRY_CONVERT(UNIQUEIDENTIFIER, value) AS HotelId
        FROM STRING_SPLIT(COALESCE(@HotelAccessIdsCsv, N''), N',')
        WHERE TRY_CONVERT(UNIQUEIDENTIFIER, value) IS NOT NULL
    )
    SELECT CONVERT(BIT, CASE WHEN EXISTS
    (
        SELECT 1
        FROM dbo.Hotels h
        WHERE h.HotelId = @HotelId
          AND ISNULL(h.IsDeleted, 0) = 0
          AND
          (
              @CanManageAll = 1
              OR EXISTS (SELECT 1 FROM claimHotels claim WHERE claim.HotelId = h.HotelId)
              OR
              (
                  @CurrentUserId IS NOT NULL
                  AND
                  (
                      h.OwnerId = @CurrentUserId
                      OR EXISTS
                      (
                          SELECT 1
                          FROM dbo.HotelStaffAssignments assignment
                          WHERE assignment.HotelId = h.HotelId
                            AND assignment.UserId = @CurrentUserId
                            AND assignment.CanAccessHotel = 1
                            AND assignment.Status = N'Active'
                      )
                  )
              )
          )
    )
    THEN 1 ELSE 0 END);
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_Amenities_RoomTypes_Exists
    @RoomTypeId UNIQUEIDENTIFIER,
    @CurrentUserId UNIQUEIDENTIFIER = NULL,
    @CanManageAll BIT = 0,
    @HotelAccessIdsCsv NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    ;WITH claimHotels AS
    (
        SELECT TRY_CONVERT(UNIQUEIDENTIFIER, value) AS HotelId
        FROM STRING_SPLIT(COALESCE(@HotelAccessIdsCsv, N''), N',')
        WHERE TRY_CONVERT(UNIQUEIDENTIFIER, value) IS NOT NULL
    )
    SELECT CONVERT(BIT, CASE WHEN EXISTS
    (
        SELECT 1
        FROM dbo.RoomTypes rt
        INNER JOIN dbo.Hotels h ON h.HotelId = rt.HotelId
        WHERE rt.RoomTypeId = @RoomTypeId
          AND ISNULL(rt.IsDeleted, 0) = 0
          AND ISNULL(h.IsDeleted, 0) = 0
          AND
          (
              @CanManageAll = 1
              OR EXISTS (SELECT 1 FROM claimHotels claim WHERE claim.HotelId = rt.HotelId)
              OR
              (
                  @CurrentUserId IS NOT NULL
                  AND
                  (
                      h.OwnerId = @CurrentUserId
                      OR EXISTS
                      (
                          SELECT 1
                          FROM dbo.HotelStaffAssignments assignment
                          WHERE assignment.HotelId = rt.HotelId
                            AND assignment.UserId = @CurrentUserId
                            AND assignment.CanAccessHotel = 1
                            AND assignment.Status = N'Active'
                      )
                  )
              )
          )
    )
    THEN 1 ELSE 0 END);
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_Amenities_HotelAssignments_List
    @HotelId UNIQUEIDENTIFIER,
    @Search NVARCHAR(100) = NULL,
    @Sort NVARCHAR(50) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @SearchPattern NVARCHAR(110) = NULL;
    IF NULLIF(LTRIM(RTRIM(@Search)), N'') IS NOT NULL
        SET @SearchPattern = N'%' + LOWER(LTRIM(RTRIM(@Search))) + N'%';

    SELECT
        ha.Id,
        ha.AmenityId,
        a.AmenityCode,
        a.AmenityName AS [Name],
        a.AmenityCategoryId,
        c.CategoryName AS AmenityCategoryName,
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
    LEFT JOIN dbo.AmenityCategories c ON c.Id = a.AmenityCategoryId
    WHERE ha.HotelId = @HotelId
      AND ISNULL(ha.IsDeleted, 0) = 0
      AND ISNULL(a.IsDeleted, 0) = 0
      AND
      (
          @SearchPattern IS NULL
          OR LOWER(a.AmenityCode) LIKE @SearchPattern
          OR LOWER(a.AmenityName) LIKE @SearchPattern
          OR LOWER(ha.Status) LIKE @SearchPattern
          OR (ha.Description IS NOT NULL AND LOWER(ha.Description) LIKE @SearchPattern)
          OR (c.CategoryName IS NOT NULL AND LOWER(c.CategoryName) LIKE @SearchPattern)
      )
    ORDER BY
        CASE WHEN LOWER(ISNULL(@Sort, N'')) IN (N'code', N'amenitycode') THEN a.AmenityCode END ASC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) = N'name' THEN a.AmenityName END ASC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) = N'status' THEN ha.Status END ASC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) = N'chargeamount' THEN ha.ChargeAmount END ASC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) NOT LIKE N'%:desc' THEN ha.DisplayOrder END ASC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) LIKE N'%:desc' THEN ha.DisplayOrder END DESC,
        a.AmenityName;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_Amenities_HotelAssignments_Replace
    @HotelId UNIQUEIDENTIFIER,
    @AssignmentsJson NVARCHAR(MAX),
    @ModifiedOnUtc DATETIME2,
    @ActorUserId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRANSACTION;

    UPDATE dbo.HotelAmenities
    SET IsDeleted = 1,
        Status = N'Inactive',
        ModifiedBy = @ActorUserId,
        ModifiedOnUtc = @ModifiedOnUtc
    WHERE HotelId = @HotelId
      AND ISNULL(IsDeleted, 0) = 0;

    INSERT INTO dbo.HotelAmenities
    (
        Id,
        HotelId,
        AmenityId,
        IsAvailable,
        IsFree,
        ChargeAmount,
        Description,
        DisplayOrder,
        Status,
        CreatedBy,
        CreatedOnUtc,
        IsDeleted
    )
    SELECT
        NEWID(),
        @HotelId,
        parsed.AmenityId,
        parsed.IsAvailable,
        parsed.IsFree,
        CASE WHEN parsed.IsFree = 1 THEN NULL ELSE parsed.ChargeAmount END,
        parsed.Description,
        parsed.DisplayOrder,
        parsed.Status,
        @ActorUserId,
        @ModifiedOnUtc,
        0
    FROM OPENJSON(COALESCE(@AssignmentsJson, N'[]'))
    WITH
    (
        AmenityId INT '$.amenityId',
        IsAvailable BIT '$.isAvailable',
        IsFree BIT '$.isFree',
        ChargeAmount DECIMAL(18, 2) '$.chargeAmount',
        Description NVARCHAR(MAX) '$.description',
        DisplayOrder INT '$.displayOrder',
        Status NVARCHAR(30) '$.status'
    ) parsed;

    COMMIT TRANSACTION;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_Amenities_RoomTypeAssignments_List
    @RoomTypeId UNIQUEIDENTIFIER,
    @Search NVARCHAR(100) = NULL,
    @Sort NVARCHAR(50) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @SearchPattern NVARCHAR(110) = NULL;
    IF NULLIF(LTRIM(RTRIM(@Search)), N'') IS NOT NULL
        SET @SearchPattern = N'%' + LOWER(LTRIM(RTRIM(@Search))) + N'%';

    SELECT
        rta.Id,
        rta.AmenityId,
        a.AmenityCode,
        a.AmenityName AS [Name],
        a.AmenityCategoryId,
        c.CategoryName AS AmenityCategoryName,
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
    LEFT JOIN dbo.AmenityCategories c ON c.Id = a.AmenityCategoryId
    WHERE rta.RoomTypeId = @RoomTypeId
      AND ISNULL(rta.IsDeleted, 0) = 0
      AND ISNULL(a.IsDeleted, 0) = 0
      AND
      (
          @SearchPattern IS NULL
          OR LOWER(a.AmenityCode) LIKE @SearchPattern
          OR LOWER(a.AmenityName) LIKE @SearchPattern
          OR LOWER(rta.Status) LIKE @SearchPattern
          OR (rta.Description IS NOT NULL AND LOWER(rta.Description) LIKE @SearchPattern)
          OR (c.CategoryName IS NOT NULL AND LOWER(c.CategoryName) LIKE @SearchPattern)
      )
    ORDER BY
        CASE WHEN LOWER(ISNULL(@Sort, N'')) IN (N'code', N'amenitycode') THEN a.AmenityCode END ASC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) = N'name' THEN a.AmenityName END ASC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) = N'status' THEN rta.Status END ASC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) = N'chargeamount' THEN rta.ChargeAmount END ASC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) NOT LIKE N'%:desc' THEN rta.DisplayOrder END ASC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) LIKE N'%:desc' THEN rta.DisplayOrder END DESC,
        a.AmenityName;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_Amenities_RoomTypeAssignments_Replace
    @RoomTypeId UNIQUEIDENTIFIER,
    @AssignmentsJson NVARCHAR(MAX),
    @ModifiedOnUtc DATETIME2,
    @ActorUserId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRANSACTION;

    UPDATE dbo.RoomTypeAmenities
    SET IsDeleted = 1,
        Status = N'Inactive',
        ModifiedBy = @ActorUserId,
        ModifiedOnUtc = @ModifiedOnUtc
    WHERE RoomTypeId = @RoomTypeId
      AND ISNULL(IsDeleted, 0) = 0;

    INSERT INTO dbo.RoomTypeAmenities
    (
        Id,
        RoomTypeId,
        AmenityId,
        IsAvailable,
        IsFree,
        ChargeAmount,
        Description,
        DisplayOrder,
        Status,
        CreatedBy,
        CreatedOnUtc,
        IsDeleted
    )
    SELECT
        NEWID(),
        @RoomTypeId,
        parsed.AmenityId,
        parsed.IsAvailable,
        parsed.IsFree,
        CASE WHEN parsed.IsFree = 1 THEN NULL ELSE parsed.ChargeAmount END,
        parsed.Description,
        parsed.DisplayOrder,
        parsed.Status,
        @ActorUserId,
        @ModifiedOnUtc,
        0
    FROM OPENJSON(COALESCE(@AssignmentsJson, N'[]'))
    WITH
    (
        AmenityId INT '$.amenityId',
        IsAvailable BIT '$.isAvailable',
        IsFree BIT '$.isFree',
        ChargeAmount DECIMAL(18, 2) '$.chargeAmount',
        Description NVARCHAR(MAX) '$.description',
        DisplayOrder INT '$.displayOrder',
        Status NVARCHAR(30) '$.status'
    ) parsed;

    COMMIT TRANSACTION;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_Amenities_HotelTargets_List
    @Search NVARCHAR(100) = NULL,
    @CurrentUserId UNIQUEIDENTIFIER = NULL,
    @CanManageAll BIT = 0,
    @HotelAccessIdsCsv NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @SearchPattern NVARCHAR(110) = NULL;
    IF NULLIF(LTRIM(RTRIM(@Search)), N'') IS NOT NULL
        SET @SearchPattern = N'%' + LOWER(LTRIM(RTRIM(@Search))) + N'%';

    ;WITH claimHotels AS
    (
        SELECT TRY_CONVERT(UNIQUEIDENTIFIER, value) AS HotelId
        FROM STRING_SPLIT(COALESCE(@HotelAccessIdsCsv, N''), N',')
        WHERE TRY_CONVERT(UNIQUEIDENTIFIER, value) IS NOT NULL
    )
    SELECT
        h.HotelId AS Id,
        h.Name AS Label,
        h.Status,
        h.HotelCode AS ParentLabel
    FROM dbo.Hotels h
    WHERE ISNULL(h.IsDeleted, 0) = 0
      AND h.IsActive = 1
      AND
      (
          @SearchPattern IS NULL
          OR LOWER(h.Name) LIKE @SearchPattern
          OR LOWER(h.HotelCode) LIKE @SearchPattern
      )
      AND
      (
          @CanManageAll = 1
          OR EXISTS (SELECT 1 FROM claimHotels claim WHERE claim.HotelId = h.HotelId)
          OR
          (
              @CurrentUserId IS NOT NULL
              AND
              (
                  h.OwnerId = @CurrentUserId
                  OR EXISTS
                  (
                      SELECT 1
                      FROM dbo.HotelStaffAssignments assignment
                      WHERE assignment.HotelId = h.HotelId
                        AND assignment.UserId = @CurrentUserId
                        AND assignment.CanAccessHotel = 1
                        AND assignment.Status = N'Active'
                  )
              )
          )
      )
    ORDER BY h.DisplayOrder, h.Name;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_Amenities_RoomTypeTargets_List
    @HotelId UNIQUEIDENTIFIER = NULL,
    @Search NVARCHAR(100) = NULL,
    @CurrentUserId UNIQUEIDENTIFIER = NULL,
    @CanManageAll BIT = 0,
    @HotelAccessIdsCsv NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @SearchPattern NVARCHAR(110) = NULL;
    IF NULLIF(LTRIM(RTRIM(@Search)), N'') IS NOT NULL
        SET @SearchPattern = N'%' + LOWER(LTRIM(RTRIM(@Search))) + N'%';

    ;WITH claimHotels AS
    (
        SELECT TRY_CONVERT(UNIQUEIDENTIFIER, value) AS HotelId
        FROM STRING_SPLIT(COALESCE(@HotelAccessIdsCsv, N''), N',')
        WHERE TRY_CONVERT(UNIQUEIDENTIFIER, value) IS NOT NULL
    )
    SELECT
        rt.RoomTypeId AS Id,
        COALESCE(NULLIF(rt.Name, N''), rt.RoomTypeName) AS Label,
        CASE WHEN rt.IsActive = 1 THEN N'Active' ELSE N'Inactive' END AS Status,
        h.Name AS ParentLabel
    FROM dbo.RoomTypes rt
    INNER JOIN dbo.Hotels h ON h.HotelId = rt.HotelId
    WHERE ISNULL(rt.IsDeleted, 0) = 0
      AND rt.IsActive = 1
      AND ISNULL(h.IsDeleted, 0) = 0
      AND h.IsActive = 1
      AND (@HotelId IS NULL OR rt.HotelId = @HotelId)
      AND
      (
          @SearchPattern IS NULL
          OR LOWER(COALESCE(NULLIF(rt.Name, N''), rt.RoomTypeName)) LIKE @SearchPattern
          OR LOWER(h.Name) LIKE @SearchPattern
      )
      AND
      (
          @CanManageAll = 1
          OR EXISTS (SELECT 1 FROM claimHotels claim WHERE claim.HotelId = rt.HotelId)
          OR
          (
              @CurrentUserId IS NOT NULL
              AND
              (
                  h.OwnerId = @CurrentUserId
                  OR EXISTS
                  (
                      SELECT 1
                      FROM dbo.HotelStaffAssignments assignment
                      WHERE assignment.HotelId = rt.HotelId
                        AND assignment.UserId = @CurrentUserId
                        AND assignment.CanAccessHotel = 1
                        AND assignment.Status = N'Active'
                  )
              )
          )
      )
    ORDER BY h.Name, COALESCE(NULLIF(rt.Name, N''), rt.RoomTypeName);
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_Amenities_RoomTargets_List
    @HotelId UNIQUEIDENTIFIER = NULL,
    @RoomTypeId UNIQUEIDENTIFIER = NULL,
    @Search NVARCHAR(100) = NULL,
    @CurrentUserId UNIQUEIDENTIFIER = NULL,
    @CanManageAll BIT = 0,
    @HotelAccessIdsCsv NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @SearchPattern NVARCHAR(110) = NULL;
    IF NULLIF(LTRIM(RTRIM(@Search)), N'') IS NOT NULL
        SET @SearchPattern = N'%' + LOWER(LTRIM(RTRIM(@Search))) + N'%';

    ;WITH claimHotels AS
    (
        SELECT TRY_CONVERT(UNIQUEIDENTIFIER, value) AS HotelId
        FROM STRING_SPLIT(COALESCE(@HotelAccessIdsCsv, N''), N',')
        WHERE TRY_CONVERT(UNIQUEIDENTIFIER, value) IS NOT NULL
    )
    SELECT
        r.RoomId AS Id,
        r.RoomNumber AS Label,
        CASE WHEN r.IsActive = 1 THEN N'Active' ELSE N'Inactive' END AS Status,
        h.Name + N' / ' + COALESCE(NULLIF(rt.Name, N''), rt.RoomTypeName) AS ParentLabel
    FROM dbo.Rooms r
    INNER JOIN dbo.RoomTypes rt ON rt.RoomTypeId = r.RoomTypeId
    INNER JOIN dbo.Hotels h ON h.HotelId = rt.HotelId
    WHERE ISNULL(r.IsDeleted, 0) = 0
      AND r.IsActive = 1
      AND ISNULL(rt.IsDeleted, 0) = 0
      AND rt.IsActive = 1
      AND ISNULL(h.IsDeleted, 0) = 0
      AND h.IsActive = 1
      AND (@HotelId IS NULL OR rt.HotelId = @HotelId)
      AND (@RoomTypeId IS NULL OR r.RoomTypeId = @RoomTypeId)
      AND
      (
          @SearchPattern IS NULL
          OR LOWER(r.RoomNumber) LIKE @SearchPattern
          OR LOWER(COALESCE(NULLIF(rt.Name, N''), rt.RoomTypeName)) LIKE @SearchPattern
          OR LOWER(h.Name) LIKE @SearchPattern
      )
      AND
      (
          @CanManageAll = 1
          OR EXISTS (SELECT 1 FROM claimHotels claim WHERE claim.HotelId = rt.HotelId)
          OR
          (
              @CurrentUserId IS NOT NULL
              AND
              (
                  h.OwnerId = @CurrentUserId
                  OR EXISTS
                  (
                      SELECT 1
                      FROM dbo.HotelStaffAssignments assignment
                      WHERE assignment.HotelId = rt.HotelId
                        AND assignment.UserId = @CurrentUserId
                        AND assignment.CanAccessHotel = 1
                        AND assignment.Status = N'Active'
                  )
              )
          )
      )
    ORDER BY h.Name, COALESCE(NULLIF(rt.Name, N''), rt.RoomTypeName), r.RoomNumber;
END;
GO
