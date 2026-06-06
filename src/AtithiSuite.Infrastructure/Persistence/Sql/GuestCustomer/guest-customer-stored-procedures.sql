CREATE OR ALTER PROCEDURE dbo.sp_GuestCustomer_Hotels_List
    @CurrentUserId UNIQUEIDENTIFIER = NULL,
    @CanViewAll BIT = 1,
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
    SELECT
        h.HotelId,
        h.OwnerId,
        h.HotelCode,
        h.Name,
        h.LegalName,
        h.PropertyTypeId,
        h.Description,
        h.StarRating,
        h.EstablishedYear,
        h.DefaultCurrencyCode,
        h.TimeZoneId,
        h.DefaultLanguageCode,
        h.Status,
        h.IsDefaultHotel,
        h.DisplayOrder,
        h.Remarks,
        h.IsActive,
        h.CreatedAt,
        h.CreatedBy,
        h.ModifiedBy,
        h.ModifiedOnUtc,
        h.IsDeleted,
        h.DeletedBy,
        h.DeletedOnUtc,
        h.RowVersion
    FROM dbo.Hotels h
    WHERE ISNULL(h.IsDeleted, 0) = 0
      AND
      (
          @CanViewAll = 1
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
    ORDER BY h.Name;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_GuestCustomer_Hotels_Exists
    @HotelId UNIQUEIDENTIFIER,
    @CurrentUserId UNIQUEIDENTIFIER = NULL,
    @CanViewAll BIT = 1,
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
              @CanViewAll = 1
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

CREATE OR ALTER PROCEDURE dbo.sp_GuestCustomer_RatePlans_List
    @HotelId UNIQUEIDENTIFIER = NULL,
    @CurrentUserId UNIQUEIDENTIFIER = NULL,
    @CanViewAll BIT = 1,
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
    SELECT
        rp.Id,
        rp.HotelId,
        rp.RatePlanCode AS Code,
        rp.RatePlanName AS Name,
        rp.Status
    FROM dbo.RatePlans rp
    INNER JOIN dbo.Hotels h ON h.HotelId = rp.HotelId
    WHERE ISNULL(rp.IsDeleted, 0) = 0
      AND ISNULL(h.IsDeleted, 0) = 0
      AND (@HotelId IS NULL OR rp.HotelId = @HotelId)
      AND
      (
          @CanViewAll = 1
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
    ORDER BY h.Name, rp.DisplayOrder, rp.RatePlanName;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_GuestCustomer_RatePlans_Exists
    @HotelId UNIQUEIDENTIFIER,
    @RatePlanId UNIQUEIDENTIFIER,
    @CurrentUserId UNIQUEIDENTIFIER = NULL,
    @CanViewAll BIT = 1,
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
        FROM dbo.RatePlans rp
        INNER JOIN dbo.Hotels h ON h.HotelId = rp.HotelId
        WHERE rp.Id = @RatePlanId
          AND rp.HotelId = @HotelId
          AND ISNULL(rp.IsDeleted, 0) = 0
          AND ISNULL(h.IsDeleted, 0) = 0
          AND
          (
              @CanViewAll = 1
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

CREATE OR ALTER PROCEDURE dbo.sp_GuestCustomer_SimpleMasters_List
    @MasterType NVARCHAR(40),
    @Search NVARCHAR(100) = NULL,
    @Status NVARCHAR(30) = NULL,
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

    CREATE TABLE #SimpleMasters
    (
        MasterType NVARCHAR(40) NOT NULL,
        Id INT NOT NULL,
        Code NVARCHAR(80) NOT NULL,
        Name NVARCHAR(200) NOT NULL,
        Description NVARCHAR(MAX) NULL,
        Country NVARCHAR(100) NULL,
        IsMandatory BIT NOT NULL,
        DisplayOrder INT NOT NULL,
        Status NVARCHAR(30) NOT NULL,
        CreatedOnUtc DATETIME2 NOT NULL,
        IsDeleted BIT NOT NULL
    );

    IF @MasterType = N'CustomerType'
    BEGIN
        INSERT INTO #SimpleMasters
        SELECT
            @MasterType,
            Id,
            CustomerTypeCode,
            CustomerTypeName,
            Description,
            NULL,
            CONVERT(BIT, 0),
            DisplayOrder,
            Status,
            CreatedOnUtc,
            IsDeleted
        FROM dbo.CustomerTypes
        WHERE ISNULL(IsDeleted, 0) = 0;
    END;
    ELSE IF @MasterType = N'GuestType'
    BEGIN
        INSERT INTO #SimpleMasters
        SELECT
            @MasterType,
            Id,
            GuestTypeCode,
            GuestTypeName,
            Description,
            NULL,
            CONVERT(BIT, 0),
            DisplayOrder,
            Status,
            CreatedOnUtc,
            IsDeleted
        FROM dbo.GuestTypes
        WHERE ISNULL(IsDeleted, 0) = 0;
    END;
    ELSE IF @MasterType = N'GuestCategory'
    BEGIN
        INSERT INTO #SimpleMasters
        SELECT
            @MasterType,
            Id,
            GuestCategoryCode,
            GuestCategoryName,
            Description,
            NULL,
            CONVERT(BIT, 0),
            DisplayOrder,
            Status,
            CreatedOnUtc,
            IsDeleted
        FROM dbo.GuestCategories
        WHERE ISNULL(IsDeleted, 0) = 0;
    END;
    ELSE IF @MasterType = N'DocumentType'
    BEGIN
        INSERT INTO #SimpleMasters
        SELECT
            @MasterType,
            Id,
            DocumentTypeCode,
            DocumentTypeName,
            NULL,
            Country,
            IsMandatory,
            DisplayOrder,
            Status,
            CreatedOnUtc,
            IsDeleted
        FROM dbo.DocumentTypes
        WHERE ISNULL(IsDeleted, 0) = 0;
    END;

    SELECT
        MasterType,
        Id,
        Code,
        Name,
        Description,
        Country,
        IsMandatory,
        DisplayOrder,
        Status,
        CreatedOnUtc,
        IsDeleted
    FROM #SimpleMasters
    WHERE (@Status IS NULL OR Status = @Status)
      AND
      (
          @SearchPattern IS NULL
          OR LOWER(Code) LIKE @SearchPattern
          OR LOWER(Name) LIKE @SearchPattern
          OR (Description IS NOT NULL AND LOWER(Description) LIKE @SearchPattern)
          OR (Country IS NOT NULL AND LOWER(Country) LIKE @SearchPattern)
      )
    ORDER BY DisplayOrder, Code
    OFFSET @Offset ROWS FETCH NEXT @Size ROWS ONLY;

    SELECT COUNT(1)
    FROM #SimpleMasters
    WHERE (@Status IS NULL OR Status = @Status)
      AND
      (
          @SearchPattern IS NULL
          OR LOWER(Code) LIKE @SearchPattern
          OR LOWER(Name) LIKE @SearchPattern
          OR (Description IS NOT NULL AND LOWER(Description) LIKE @SearchPattern)
          OR (Country IS NOT NULL AND LOWER(Country) LIKE @SearchPattern)
      );
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_GuestCustomer_SimpleMasters_Get
    @MasterType NVARCHAR(40),
    @Id INT
AS
BEGIN
    SET NOCOUNT ON;

    IF @MasterType = N'CustomerType'
    BEGIN
        SELECT
            @MasterType AS MasterType,
            Id,
            CustomerTypeCode AS Code,
            CustomerTypeName AS Name,
            Description,
            CAST(NULL AS NVARCHAR(100)) AS Country,
            CONVERT(BIT, 0) AS IsMandatory,
            DisplayOrder,
            Status,
            CreatedOnUtc,
            IsDeleted
        FROM dbo.CustomerTypes
        WHERE Id = @Id AND ISNULL(IsDeleted, 0) = 0;
    END;
    ELSE IF @MasterType = N'GuestType'
    BEGIN
        SELECT
            @MasterType AS MasterType,
            Id,
            GuestTypeCode AS Code,
            GuestTypeName AS Name,
            Description,
            CAST(NULL AS NVARCHAR(100)) AS Country,
            CONVERT(BIT, 0) AS IsMandatory,
            DisplayOrder,
            Status,
            CreatedOnUtc,
            IsDeleted
        FROM dbo.GuestTypes
        WHERE Id = @Id AND ISNULL(IsDeleted, 0) = 0;
    END;
    ELSE IF @MasterType = N'GuestCategory'
    BEGIN
        SELECT
            @MasterType AS MasterType,
            Id,
            GuestCategoryCode AS Code,
            GuestCategoryName AS Name,
            Description,
            CAST(NULL AS NVARCHAR(100)) AS Country,
            CONVERT(BIT, 0) AS IsMandatory,
            DisplayOrder,
            Status,
            CreatedOnUtc,
            IsDeleted
        FROM dbo.GuestCategories
        WHERE Id = @Id AND ISNULL(IsDeleted, 0) = 0;
    END;
    ELSE IF @MasterType = N'DocumentType'
    BEGIN
        SELECT
            @MasterType AS MasterType,
            Id,
            DocumentTypeCode AS Code,
            DocumentTypeName AS Name,
            CAST(NULL AS NVARCHAR(MAX)) AS Description,
            Country,
            IsMandatory,
            DisplayOrder,
            Status,
            CreatedOnUtc,
            IsDeleted
        FROM dbo.DocumentTypes
        WHERE Id = @Id AND ISNULL(IsDeleted, 0) = 0;
    END;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_GuestCustomer_SimpleMasters_CodeExists
    @MasterType NVARCHAR(40),
    @Code NVARCHAR(80),
    @ExcludeId INT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Exists BIT = 0;

    IF @MasterType = N'CustomerType'
    BEGIN
        SELECT @Exists = CONVERT(BIT, CASE WHEN EXISTS
        (
            SELECT 1 FROM dbo.CustomerTypes
            WHERE CustomerTypeCode = @Code
              AND ISNULL(IsDeleted, 0) = 0
              AND (@ExcludeId IS NULL OR Id <> @ExcludeId)
        ) THEN 1 ELSE 0 END);
    END;
    ELSE IF @MasterType = N'GuestType'
    BEGIN
        SELECT @Exists = CONVERT(BIT, CASE WHEN EXISTS
        (
            SELECT 1 FROM dbo.GuestTypes
            WHERE GuestTypeCode = @Code
              AND ISNULL(IsDeleted, 0) = 0
              AND (@ExcludeId IS NULL OR Id <> @ExcludeId)
        ) THEN 1 ELSE 0 END);
    END;
    ELSE IF @MasterType = N'GuestCategory'
    BEGIN
        SELECT @Exists = CONVERT(BIT, CASE WHEN EXISTS
        (
            SELECT 1 FROM dbo.GuestCategories
            WHERE GuestCategoryCode = @Code
              AND ISNULL(IsDeleted, 0) = 0
              AND (@ExcludeId IS NULL OR Id <> @ExcludeId)
        ) THEN 1 ELSE 0 END);
    END;
    ELSE IF @MasterType = N'DocumentType'
    BEGIN
        SELECT @Exists = CONVERT(BIT, CASE WHEN EXISTS
        (
            SELECT 1 FROM dbo.DocumentTypes
            WHERE DocumentTypeCode = @Code
              AND ISNULL(IsDeleted, 0) = 0
              AND (@ExcludeId IS NULL OR Id <> @ExcludeId)
        ) THEN 1 ELSE 0 END);
    END;

    SELECT @Exists;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_GuestCustomer_SimpleMasters_Create
    @MasterType NVARCHAR(40),
    @Id INT = NULL,
    @Code NVARCHAR(80),
    @Name NVARCHAR(200),
    @Description NVARCHAR(MAX) = NULL,
    @Country NVARCHAR(100) = NULL,
    @IsMandatory BIT = 0,
    @DisplayOrder INT = 0,
    @Status NVARCHAR(30) = N'Active',
    @CreatedOnUtc DATETIME2 = NULL,
    @IsDeleted BIT = 0
AS
BEGIN
    SET NOCOUNT ON;

    SET @CreatedOnUtc = COALESCE(@CreatedOnUtc, SYSUTCDATETIME());

    IF @MasterType = N'CustomerType'
    BEGIN
        INSERT INTO dbo.CustomerTypes (CustomerTypeCode, CustomerTypeName, Description, DisplayOrder, Status, CreatedOnUtc, IsDeleted)
        VALUES (@Code, @Name, @Description, @DisplayOrder, @Status, @CreatedOnUtc, 0);
        SELECT CONVERT(INT, SCOPE_IDENTITY());
        RETURN;
    END;

    IF @MasterType = N'GuestType'
    BEGIN
        INSERT INTO dbo.GuestTypes (GuestTypeCode, GuestTypeName, Description, DisplayOrder, Status, CreatedOnUtc, IsDeleted)
        VALUES (@Code, @Name, @Description, @DisplayOrder, @Status, @CreatedOnUtc, 0);
        SELECT CONVERT(INT, SCOPE_IDENTITY());
        RETURN;
    END;

    IF @MasterType = N'GuestCategory'
    BEGIN
        INSERT INTO dbo.GuestCategories (GuestCategoryCode, GuestCategoryName, Description, DisplayOrder, Status, CreatedOnUtc, IsDeleted)
        VALUES (@Code, @Name, @Description, @DisplayOrder, @Status, @CreatedOnUtc, 0);
        SELECT CONVERT(INT, SCOPE_IDENTITY());
        RETURN;
    END;

    IF @MasterType = N'DocumentType'
    BEGIN
        INSERT INTO dbo.DocumentTypes (DocumentTypeCode, DocumentTypeName, Country, IsMandatory, DisplayOrder, Status, CreatedOnUtc, IsDeleted)
        VALUES (@Code, @Name, @Country, @IsMandatory, @DisplayOrder, @Status, @CreatedOnUtc, 0);
        SELECT CONVERT(INT, SCOPE_IDENTITY());
        RETURN;
    END;

    SELECT 0;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_GuestCustomer_SimpleMasters_Update
    @MasterType NVARCHAR(40),
    @Id INT,
    @Code NVARCHAR(80),
    @Name NVARCHAR(200),
    @Description NVARCHAR(MAX) = NULL,
    @Country NVARCHAR(100) = NULL,
    @IsMandatory BIT = 0,
    @DisplayOrder INT = 0,
    @Status NVARCHAR(30) = N'Active',
    @CreatedOnUtc DATETIME2 = NULL,
    @IsDeleted BIT = 0
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Affected INT = 0;

    IF @MasterType = N'CustomerType'
    BEGIN
        UPDATE dbo.CustomerTypes
        SET CustomerTypeCode = @Code,
            CustomerTypeName = @Name,
            Description = @Description,
            DisplayOrder = @DisplayOrder,
            Status = @Status
        WHERE Id = @Id
          AND ISNULL(IsDeleted, 0) = 0;
        SET @Affected = @@ROWCOUNT;
    END;
    ELSE IF @MasterType = N'GuestType'
    BEGIN
        UPDATE dbo.GuestTypes
        SET GuestTypeCode = @Code,
            GuestTypeName = @Name,
            Description = @Description,
            DisplayOrder = @DisplayOrder,
            Status = @Status
        WHERE Id = @Id
          AND ISNULL(IsDeleted, 0) = 0;
        SET @Affected = @@ROWCOUNT;
    END;
    ELSE IF @MasterType = N'GuestCategory'
    BEGIN
        UPDATE dbo.GuestCategories
        SET GuestCategoryCode = @Code,
            GuestCategoryName = @Name,
            Description = @Description,
            DisplayOrder = @DisplayOrder,
            Status = @Status
        WHERE Id = @Id
          AND ISNULL(IsDeleted, 0) = 0;
        SET @Affected = @@ROWCOUNT;
    END;
    ELSE IF @MasterType = N'DocumentType'
    BEGIN
        UPDATE dbo.DocumentTypes
        SET DocumentTypeCode = @Code,
            DocumentTypeName = @Name,
            Country = @Country,
            IsMandatory = @IsMandatory,
            DisplayOrder = @DisplayOrder,
            Status = @Status
        WHERE Id = @Id
          AND ISNULL(IsDeleted, 0) = 0;
        SET @Affected = @@ROWCOUNT;
    END;

    SELECT @Affected;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_GuestCustomer_SimpleMasters_Delete
    @MasterType NVARCHAR(40),
    @Id INT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Affected INT = 0;

    IF @MasterType = N'CustomerType'
    BEGIN
        UPDATE dbo.CustomerTypes
        SET IsDeleted = 1,
            Status = N'Inactive'
        WHERE Id = @Id
          AND ISNULL(IsDeleted, 0) = 0;
        SET @Affected = @@ROWCOUNT;
    END;
    ELSE IF @MasterType = N'GuestType'
    BEGIN
        UPDATE dbo.GuestTypes
        SET IsDeleted = 1,
            Status = N'Inactive'
        WHERE Id = @Id
          AND ISNULL(IsDeleted, 0) = 0;
        SET @Affected = @@ROWCOUNT;
    END;
    ELSE IF @MasterType = N'GuestCategory'
    BEGIN
        UPDATE dbo.GuestCategories
        SET IsDeleted = 1,
            Status = N'Inactive'
        WHERE Id = @Id
          AND ISNULL(IsDeleted, 0) = 0;
        SET @Affected = @@ROWCOUNT;
    END;
    ELSE IF @MasterType = N'DocumentType'
    BEGIN
        UPDATE dbo.DocumentTypes
        SET IsDeleted = 1,
            Status = N'Inactive'
        WHERE Id = @Id
          AND ISNULL(IsDeleted, 0) = 0;
        SET @Affected = @@ROWCOUNT;
    END;

    SELECT @Affected;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_GuestCustomer_CorporateCustomers_List
    @HotelId UNIQUEIDENTIFIER = NULL,
    @ContractRatePlanId UNIQUEIDENTIFIER = NULL,
    @CompanyName NVARCHAR(200) = NULL,
    @CorporateCode NVARCHAR(80) = NULL,
    @Search NVARCHAR(100) = NULL,
    @Status NVARCHAR(30) = NULL,
    @Page INT = 1,
    @Size INT = 20,
    @CurrentUserId UNIQUEIDENTIFIER = NULL,
    @CanViewAll BIT = 1,
    @HotelAccessIdsCsv NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SET @Page = CASE WHEN ISNULL(@Page, 1) < 1 THEN 1 ELSE @Page END;
    SET @Size = CASE WHEN ISNULL(@Size, 20) < 1 THEN 20 WHEN @Size > 100 THEN 100 ELSE @Size END;

    DECLARE @Offset INT = (@Page - 1) * @Size;
    DECLARE @SearchPattern NVARCHAR(110) = NULL;
    DECLARE @CompanyPattern NVARCHAR(210) = NULL;
    DECLARE @CodePattern NVARCHAR(90) = NULL;

    IF NULLIF(LTRIM(RTRIM(@Search)), N'') IS NOT NULL
        SET @SearchPattern = N'%' + LOWER(LTRIM(RTRIM(@Search))) + N'%';
    IF NULLIF(LTRIM(RTRIM(@CompanyName)), N'') IS NOT NULL
        SET @CompanyPattern = N'%' + LOWER(LTRIM(RTRIM(@CompanyName))) + N'%';
    IF NULLIF(LTRIM(RTRIM(@CorporateCode)), N'') IS NOT NULL
        SET @CodePattern = N'%' + LOWER(LTRIM(RTRIM(@CorporateCode))) + N'%';

    ;WITH claimHotels AS
    (
        SELECT TRY_CONVERT(UNIQUEIDENTIFIER, value) AS HotelId
        FROM STRING_SPLIT(COALESCE(@HotelAccessIdsCsv, N''), N',')
        WHERE TRY_CONVERT(UNIQUEIDENTIFIER, value) IS NOT NULL
    )
    SELECT
        cc.Id,
        cc.HotelId,
        h.Name AS HotelName,
        cc.CorporateCode,
        cc.CompanyName,
        cc.ContactPersonName,
        cc.Email,
        cc.Phone,
        cc.BillingAddress,
        cc.TaxRegistrationNumber,
        cc.CreditLimit,
        cc.PaymentTermsDays,
        cc.ContractRatePlanId,
        rp.RatePlanName AS ContractRatePlanName,
        cc.Status,
        cc.CreatedBy,
        cc.CreatedOnUtc,
        cc.ModifiedBy,
        cc.ModifiedOnUtc,
        cc.IsDeleted,
        cc.Remarks,
        cc.RowVersion
    INTO #FilteredCorporateCustomers
    FROM dbo.CorporateCustomers cc
    INNER JOIN dbo.Hotels h ON h.HotelId = cc.HotelId
    LEFT JOIN dbo.RatePlans rp ON rp.Id = cc.ContractRatePlanId
    WHERE ISNULL(cc.IsDeleted, 0) = 0
      AND ISNULL(h.IsDeleted, 0) = 0
      AND (@HotelId IS NULL OR cc.HotelId = @HotelId)
      AND (@ContractRatePlanId IS NULL OR cc.ContractRatePlanId = @ContractRatePlanId)
      AND (@Status IS NULL OR cc.Status = @Status)
      AND (@CompanyPattern IS NULL OR LOWER(cc.CompanyName) LIKE @CompanyPattern)
      AND (@CodePattern IS NULL OR LOWER(cc.CorporateCode) LIKE @CodePattern)
      AND
      (
          @SearchPattern IS NULL
          OR LOWER(cc.CorporateCode) LIKE @SearchPattern
          OR LOWER(cc.CompanyName) LIKE @SearchPattern
          OR (cc.ContactPersonName IS NOT NULL AND LOWER(cc.ContactPersonName) LIKE @SearchPattern)
          OR (cc.Email IS NOT NULL AND LOWER(cc.Email) LIKE @SearchPattern)
          OR (cc.Phone IS NOT NULL AND LOWER(cc.Phone) LIKE @SearchPattern)
      )
      AND
      (
          @CanViewAll = 1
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
      );

    SELECT *
    FROM #FilteredCorporateCustomers
    ORDER BY HotelName, CompanyName, CorporateCode
    OFFSET @Offset ROWS FETCH NEXT @Size ROWS ONLY;

    SELECT COUNT(1)
    FROM #FilteredCorporateCustomers;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_GuestCustomer_CorporateCustomers_Get
    @Id UNIQUEIDENTIFIER,
    @CurrentUserId UNIQUEIDENTIFIER = NULL,
    @CanViewAll BIT = 1,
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
    SELECT
        cc.Id,
        cc.HotelId,
        h.Name AS HotelName,
        cc.CorporateCode,
        cc.CompanyName,
        cc.ContactPersonName,
        cc.Email,
        cc.Phone,
        cc.BillingAddress,
        cc.TaxRegistrationNumber,
        cc.CreditLimit,
        cc.PaymentTermsDays,
        cc.ContractRatePlanId,
        rp.RatePlanName AS ContractRatePlanName,
        cc.Status,
        cc.CreatedBy,
        cc.CreatedOnUtc,
        cc.ModifiedBy,
        cc.ModifiedOnUtc,
        cc.IsDeleted,
        cc.Remarks,
        cc.RowVersion
    FROM dbo.CorporateCustomers cc
    INNER JOIN dbo.Hotels h ON h.HotelId = cc.HotelId
    LEFT JOIN dbo.RatePlans rp ON rp.Id = cc.ContractRatePlanId
    WHERE cc.Id = @Id
      AND ISNULL(cc.IsDeleted, 0) = 0
      AND ISNULL(h.IsDeleted, 0) = 0
      AND
      (
          @CanViewAll = 1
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
      );
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_GuestCustomer_CorporateCustomers_CodeExists
    @HotelId UNIQUEIDENTIFIER,
    @CorporateCode NVARCHAR(80),
    @ExcludeId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT CONVERT(BIT, CASE WHEN EXISTS
    (
        SELECT 1
        FROM dbo.CorporateCustomers
        WHERE HotelId = @HotelId
          AND CorporateCode = @CorporateCode
          AND ISNULL(IsDeleted, 0) = 0
          AND (@ExcludeId IS NULL OR Id <> @ExcludeId)
    )
    THEN 1 ELSE 0 END);
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_GuestCustomer_CorporateCustomers_Create
    @Id UNIQUEIDENTIFIER,
    @HotelId UNIQUEIDENTIFIER,
    @CorporateCode NVARCHAR(80),
    @CompanyName NVARCHAR(200),
    @ContactPersonName NVARCHAR(150) = NULL,
    @Email NVARCHAR(254) = NULL,
    @Phone NVARCHAR(50) = NULL,
    @BillingAddress NVARCHAR(MAX) = NULL,
    @TaxRegistrationNumber NVARCHAR(80) = NULL,
    @CreditLimit DECIMAL(18, 2) = NULL,
    @PaymentTermsDays INT = NULL,
    @ContractRatePlanId UNIQUEIDENTIFIER = NULL,
    @Status NVARCHAR(30) = N'Active',
    @CreatedBy UNIQUEIDENTIFIER = NULL,
    @CreatedOnUtc DATETIME2 = NULL,
    @ModifiedBy UNIQUEIDENTIFIER = NULL,
    @ModifiedOnUtc DATETIME2 = NULL,
    @IsDeleted BIT = 0,
    @Remarks NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO dbo.CorporateCustomers
    (
        Id,
        HotelId,
        CorporateCode,
        CompanyName,
        ContactPersonName,
        Email,
        Phone,
        BillingAddress,
        TaxRegistrationNumber,
        CreditLimit,
        PaymentTermsDays,
        ContractRatePlanId,
        Status,
        CreatedBy,
        CreatedOnUtc,
        ModifiedBy,
        ModifiedOnUtc,
        IsDeleted,
        Remarks
    )
    VALUES
    (
        @Id,
        @HotelId,
        @CorporateCode,
        @CompanyName,
        @ContactPersonName,
        @Email,
        @Phone,
        @BillingAddress,
        @TaxRegistrationNumber,
        @CreditLimit,
        @PaymentTermsDays,
        @ContractRatePlanId,
        @Status,
        @CreatedBy,
        COALESCE(@CreatedOnUtc, SYSUTCDATETIME()),
        @ModifiedBy,
        @ModifiedOnUtc,
        ISNULL(@IsDeleted, 0),
        @Remarks
    );
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_GuestCustomer_CorporateCustomers_Update
    @Id UNIQUEIDENTIFIER,
    @HotelId UNIQUEIDENTIFIER,
    @CorporateCode NVARCHAR(80),
    @CompanyName NVARCHAR(200),
    @ContactPersonName NVARCHAR(150) = NULL,
    @Email NVARCHAR(254) = NULL,
    @Phone NVARCHAR(50) = NULL,
    @BillingAddress NVARCHAR(MAX) = NULL,
    @TaxRegistrationNumber NVARCHAR(80) = NULL,
    @CreditLimit DECIMAL(18, 2) = NULL,
    @PaymentTermsDays INT = NULL,
    @ContractRatePlanId UNIQUEIDENTIFIER = NULL,
    @Status NVARCHAR(30) = N'Active',
    @CreatedBy UNIQUEIDENTIFIER = NULL,
    @CreatedOnUtc DATETIME2 = NULL,
    @ModifiedBy UNIQUEIDENTIFIER = NULL,
    @ModifiedOnUtc DATETIME2 = NULL,
    @IsDeleted BIT = 0,
    @Remarks NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.CorporateCustomers
    SET HotelId = @HotelId,
        CorporateCode = @CorporateCode,
        CompanyName = @CompanyName,
        ContactPersonName = @ContactPersonName,
        Email = @Email,
        Phone = @Phone,
        BillingAddress = @BillingAddress,
        TaxRegistrationNumber = @TaxRegistrationNumber,
        CreditLimit = @CreditLimit,
        PaymentTermsDays = @PaymentTermsDays,
        ContractRatePlanId = @ContractRatePlanId,
        Status = @Status,
        ModifiedBy = @ModifiedBy,
        ModifiedOnUtc = @ModifiedOnUtc,
        IsDeleted = ISNULL(@IsDeleted, 0),
        Remarks = @Remarks
    WHERE Id = @Id
      AND ISNULL(IsDeleted, 0) = 0;

    SELECT @@ROWCOUNT;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_GuestCustomer_CorporateCustomers_Delete
    @Id UNIQUEIDENTIFIER,
    @ModifiedOnUtc DATETIME2,
    @CurrentUserId UNIQUEIDENTIFIER = NULL,
    @CanViewAll BIT = 1,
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
    UPDATE cc
    SET cc.IsDeleted = 1,
        cc.Status = N'Inactive',
        cc.ModifiedOnUtc = @ModifiedOnUtc
    FROM dbo.CorporateCustomers cc
    INNER JOIN dbo.Hotels h ON h.HotelId = cc.HotelId
    WHERE cc.Id = @Id
      AND ISNULL(cc.IsDeleted, 0) = 0
      AND ISNULL(h.IsDeleted, 0) = 0
      AND
      (
          @CanViewAll = 1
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
      );

    SELECT @@ROWCOUNT;
END;
GO
