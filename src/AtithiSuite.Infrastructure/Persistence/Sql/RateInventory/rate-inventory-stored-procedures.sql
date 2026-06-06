CREATE OR ALTER PROCEDURE dbo.sp_RateInventory_MealPlans_List
    @Search NVARCHAR(200) = NULL,
    @Status NVARCHAR(30) = NULL,
    @Page INT = 1,
    @Size INT = 20
AS
BEGIN
    SET NOCOUNT ON;
    SET @Page = CASE WHEN ISNULL(@Page, 1) < 1 THEN 1 ELSE @Page END;
    SET @Size = CASE WHEN ISNULL(@Size, 20) < 1 THEN 20 ELSE @Size END;

    SELECT Id, MealPlanCode, MealPlanName, Description, DisplayOrder, Status, CreatedOnUtc, IsDeleted
    FROM dbo.MealPlans
    WHERE ISNULL(IsDeleted, 0) = 0
      AND (@Status IS NULL OR Status = @Status)
      AND (@Search IS NULL OR MealPlanCode LIKE N'%' + @Search + N'%' OR MealPlanName LIKE N'%' + @Search + N'%')
    ORDER BY DisplayOrder, MealPlanName
    OFFSET (@Page - 1) * @Size ROWS FETCH NEXT @Size ROWS ONLY;

    SELECT COUNT(1)
    FROM dbo.MealPlans
    WHERE ISNULL(IsDeleted, 0) = 0
      AND (@Status IS NULL OR Status = @Status)
      AND (@Search IS NULL OR MealPlanCode LIKE N'%' + @Search + N'%' OR MealPlanName LIKE N'%' + @Search + N'%');
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_RateInventory_MealPlans_Get
    @Id INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT Id, MealPlanCode, MealPlanName, Description, DisplayOrder, Status, CreatedOnUtc, IsDeleted
    FROM dbo.MealPlans
    WHERE Id = @Id AND ISNULL(IsDeleted, 0) = 0;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_RateInventory_MealPlans_CodeExists
    @MealPlanCode NVARCHAR(50),
    @ExcludeId INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT CAST(CASE WHEN EXISTS
    (
        SELECT 1 FROM dbo.MealPlans
        WHERE MealPlanCode = @MealPlanCode
          AND ISNULL(IsDeleted, 0) = 0
          AND (@ExcludeId IS NULL OR Id <> @ExcludeId)
    ) THEN 1 ELSE 0 END AS BIT);
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_RateInventory_MealPlans_Create
    @Id INT = 0,
    @MealPlanCode NVARCHAR(50),
    @MealPlanName NVARCHAR(150),
    @Description NVARCHAR(MAX) = NULL,
    @DisplayOrder INT = 0,
    @Status NVARCHAR(30) = N'Active',
    @CreatedOnUtc DATETIME2,
    @IsDeleted BIT = 0
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO dbo.MealPlans (MealPlanCode, MealPlanName, Description, DisplayOrder, Status, CreatedOnUtc, IsDeleted)
    VALUES (@MealPlanCode, @MealPlanName, @Description, @DisplayOrder, @Status, @CreatedOnUtc, ISNULL(@IsDeleted, 0));
    SELECT CONVERT(INT, SCOPE_IDENTITY());
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_RateInventory_MealPlans_Update
    @Id INT,
    @MealPlanCode NVARCHAR(50),
    @MealPlanName NVARCHAR(150),
    @Description NVARCHAR(MAX) = NULL,
    @DisplayOrder INT = 0,
    @Status NVARCHAR(30) = N'Active',
    @CreatedOnUtc DATETIME2 = NULL,
    @IsDeleted BIT = 0
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.MealPlans
    SET MealPlanCode = @MealPlanCode,
        MealPlanName = @MealPlanName,
        Description = @Description,
        DisplayOrder = @DisplayOrder,
        Status = @Status
    WHERE Id = @Id AND ISNULL(IsDeleted, 0) = 0;
    SELECT @@ROWCOUNT;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_RateInventory_MealPlans_Delete
    @Id INT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.MealPlans
    SET IsDeleted = 1,
        Status = N'Inactive'
    WHERE Id = @Id AND ISNULL(IsDeleted, 0) = 0;
    SELECT @@ROWCOUNT;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_RateInventory_MealPlans_Exists
    @Id INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.MealPlans WHERE Id = @Id AND ISNULL(IsDeleted, 0) = 0 AND Status = N'Active') THEN 1 ELSE 0 END AS BIT);
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_RateInventory_MealPlans_Lookup
AS
BEGIN
    SET NOCOUNT ON;
    SELECT CAST(NULL AS UNIQUEIDENTIFIER) AS GuidId, Id AS IntId, CAST(NULL AS UNIQUEIDENTIFIER) AS ParentId, MealPlanCode AS Code, MealPlanName AS Name, Status
    FROM dbo.MealPlans
    WHERE ISNULL(IsDeleted, 0) = 0 AND Status = N'Active'
    ORDER BY DisplayOrder, MealPlanName;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_RateInventory_CancellationPolicies_List
    @Search NVARCHAR(200) = NULL,
    @Status NVARCHAR(30) = NULL,
    @PolicyType NVARCHAR(30) = NULL,
    @Page INT = 1,
    @Size INT = 20
AS
BEGIN
    SET NOCOUNT ON;
    SET @Page = CASE WHEN ISNULL(@Page, 1) < 1 THEN 1 ELSE @Page END;
    SET @Size = CASE WHEN ISNULL(@Size, 20) < 1 THEN 20 ELSE @Size END;

    SELECT Id, PolicyCode, PolicyName, PolicyType, Description, FreeCancellationBeforeHours,
           CancellationChargeType, CancellationChargeValue, NoShowChargeType, NoShowChargeValue,
           RefundAllowed, DisplayOrder, Status
    FROM dbo.CancellationPolicies
    WHERE (@Status IS NULL OR Status = @Status)
      AND (@PolicyType IS NULL OR PolicyType = @PolicyType OR PolicyType = N'Both')
      AND (@Search IS NULL OR PolicyCode LIKE N'%' + @Search + N'%' OR PolicyName LIKE N'%' + @Search + N'%')
    ORDER BY ISNULL(DisplayOrder, 0), PolicyName
    OFFSET (@Page - 1) * @Size ROWS FETCH NEXT @Size ROWS ONLY;

    SELECT COUNT(1)
    FROM dbo.CancellationPolicies
    WHERE (@Status IS NULL OR Status = @Status)
      AND (@PolicyType IS NULL OR PolicyType = @PolicyType OR PolicyType = N'Both')
      AND (@Search IS NULL OR PolicyCode LIKE N'%' + @Search + N'%' OR PolicyName LIKE N'%' + @Search + N'%');
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_RateInventory_CancellationPolicies_Get
    @Id INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT Id, PolicyCode, PolicyName, PolicyType, Description, FreeCancellationBeforeHours,
           CancellationChargeType, CancellationChargeValue, NoShowChargeType, NoShowChargeValue,
           RefundAllowed, DisplayOrder, Status
    FROM dbo.CancellationPolicies
    WHERE Id = @Id;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_RateInventory_CancellationPolicies_CodeExists
    @PolicyCode NVARCHAR(50),
    @ExcludeId INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT CAST(CASE WHEN EXISTS
    (
        SELECT 1 FROM dbo.CancellationPolicies
        WHERE PolicyCode = @PolicyCode
          AND (@ExcludeId IS NULL OR Id <> @ExcludeId)
    ) THEN 1 ELSE 0 END AS BIT);
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_RateInventory_CancellationPolicies_Create
    @Id INT = 0,
    @PolicyCode NVARCHAR(50),
    @PolicyName NVARCHAR(150),
    @PolicyType NVARCHAR(30) = N'Both',
    @Description NVARCHAR(MAX) = NULL,
    @FreeCancellationBeforeHours INT = 0,
    @CancellationChargeType NVARCHAR(30) = N'None',
    @CancellationChargeValue DECIMAL(18,2) = 0,
    @NoShowChargeType NVARCHAR(30) = N'None',
    @NoShowChargeValue DECIMAL(18,2) = 0,
    @RefundAllowed BIT = 1,
    @DisplayOrder INT = 0,
    @Status NVARCHAR(30) = N'Active'
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO dbo.CancellationPolicies
        (PolicyCode, PolicyName, PolicyType, Description, FreeCancellationBeforeHours, CancellationChargeType,
         CancellationChargeValue, NoShowChargeType, NoShowChargeValue, RefundAllowed, DisplayOrder, Status)
    VALUES
        (@PolicyCode, @PolicyName, @PolicyType, @Description, @FreeCancellationBeforeHours, @CancellationChargeType,
         @CancellationChargeValue, @NoShowChargeType, @NoShowChargeValue, @RefundAllowed, @DisplayOrder, @Status);
    SELECT CONVERT(INT, SCOPE_IDENTITY());
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_RateInventory_CancellationPolicies_Update
    @Id INT,
    @PolicyCode NVARCHAR(50),
    @PolicyName NVARCHAR(150),
    @PolicyType NVARCHAR(30) = N'Both',
    @Description NVARCHAR(MAX) = NULL,
    @FreeCancellationBeforeHours INT = 0,
    @CancellationChargeType NVARCHAR(30) = N'None',
    @CancellationChargeValue DECIMAL(18,2) = 0,
    @NoShowChargeType NVARCHAR(30) = N'None',
    @NoShowChargeValue DECIMAL(18,2) = 0,
    @RefundAllowed BIT = 1,
    @DisplayOrder INT = 0,
    @Status NVARCHAR(30) = N'Active'
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.CancellationPolicies
    SET PolicyCode = @PolicyCode,
        PolicyName = @PolicyName,
        PolicyType = @PolicyType,
        Description = @Description,
        FreeCancellationBeforeHours = @FreeCancellationBeforeHours,
        CancellationChargeType = @CancellationChargeType,
        CancellationChargeValue = @CancellationChargeValue,
        NoShowChargeType = @NoShowChargeType,
        NoShowChargeValue = @NoShowChargeValue,
        RefundAllowed = @RefundAllowed,
        DisplayOrder = @DisplayOrder,
        Status = @Status
    WHERE Id = @Id;
    SELECT @@ROWCOUNT;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_RateInventory_CancellationPolicies_Deactivate
    @Id INT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.CancellationPolicies SET Status = N'Inactive' WHERE Id = @Id;
    SELECT @@ROWCOUNT;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_RateInventory_CancellationPolicies_Exists
    @Id INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.CancellationPolicies WHERE Id = @Id AND Status = N'Active') THEN 1 ELSE 0 END AS BIT);
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_RateInventory_CancellationPolicies_Lookup
    @PolicyType NVARCHAR(30) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT CAST(NULL AS UNIQUEIDENTIFIER) AS GuidId, Id AS IntId, CAST(NULL AS UNIQUEIDENTIFIER) AS ParentId, PolicyCode AS Code, PolicyName AS Name, Status
    FROM dbo.CancellationPolicies
    WHERE Status = N'Active'
      AND (@PolicyType IS NULL OR PolicyType = @PolicyType OR PolicyType = N'Both')
    ORDER BY ISNULL(DisplayOrder, 0), PolicyName;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_RateInventory_TaxProfiles_List
    @Search NVARCHAR(200) = NULL,
    @Status NVARCHAR(30) = NULL,
    @Page INT = 1,
    @Size INT = 20
AS
BEGIN
    SET NOCOUNT ON;
    SET @Page = CASE WHEN ISNULL(@Page, 1) < 1 THEN 1 ELSE @Page END;
    SET @Size = CASE WHEN ISNULL(@Size, 20) < 1 THEN 20 ELSE @Size END;

    SELECT Id, TaxProfileCode, TaxProfileName, TaxPercentage, TaxType, EffectiveFrom, EffectiveTo, ApplicableOn, DisplayOrder, Status
    FROM dbo.TaxProfiles
    WHERE (@Status IS NULL OR Status = @Status)
      AND (@Search IS NULL OR TaxProfileCode LIKE N'%' + @Search + N'%' OR TaxProfileName LIKE N'%' + @Search + N'%')
    ORDER BY ISNULL(DisplayOrder, 0), TaxProfileName
    OFFSET (@Page - 1) * @Size ROWS FETCH NEXT @Size ROWS ONLY;

    SELECT COUNT(1)
    FROM dbo.TaxProfiles
    WHERE (@Status IS NULL OR Status = @Status)
      AND (@Search IS NULL OR TaxProfileCode LIKE N'%' + @Search + N'%' OR TaxProfileName LIKE N'%' + @Search + N'%');
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_RateInventory_TaxProfiles_Get
    @Id INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT Id, TaxProfileCode, TaxProfileName, TaxPercentage, TaxType, EffectiveFrom, EffectiveTo, ApplicableOn, DisplayOrder, Status
    FROM dbo.TaxProfiles
    WHERE Id = @Id;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_RateInventory_TaxProfiles_CodeExists
    @TaxProfileCode NVARCHAR(50),
    @ExcludeId INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT CAST(CASE WHEN EXISTS
    (
        SELECT 1 FROM dbo.TaxProfiles
        WHERE TaxProfileCode = @TaxProfileCode
          AND (@ExcludeId IS NULL OR Id <> @ExcludeId)
    ) THEN 1 ELSE 0 END AS BIT);
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_RateInventory_TaxProfiles_Create
    @Id INT = 0,
    @TaxProfileCode NVARCHAR(50),
    @TaxProfileName NVARCHAR(150),
    @TaxType NVARCHAR(30),
    @TaxPercentage DECIMAL(18,2),
    @EffectiveFrom DATE,
    @EffectiveTo DATE = NULL,
    @ApplicableOn NVARCHAR(50) = N'RoomAmount',
    @DisplayOrder INT = 0,
    @Status NVARCHAR(30) = N'Active'
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO dbo.TaxProfiles (TaxProfileCode, TaxProfileName, TaxType, TaxPercentage, EffectiveFrom, EffectiveTo, ApplicableOn, DisplayOrder, Status)
    VALUES (@TaxProfileCode, @TaxProfileName, @TaxType, @TaxPercentage, @EffectiveFrom, @EffectiveTo, @ApplicableOn, @DisplayOrder, @Status);
    SELECT CONVERT(INT, SCOPE_IDENTITY());
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_RateInventory_TaxProfiles_Update
    @Id INT,
    @TaxProfileCode NVARCHAR(50),
    @TaxProfileName NVARCHAR(150),
    @TaxType NVARCHAR(30),
    @TaxPercentage DECIMAL(18,2),
    @EffectiveFrom DATE,
    @EffectiveTo DATE = NULL,
    @ApplicableOn NVARCHAR(50) = N'RoomAmount',
    @DisplayOrder INT = 0,
    @Status NVARCHAR(30) = N'Active'
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.TaxProfiles
    SET TaxProfileCode = @TaxProfileCode,
        TaxProfileName = @TaxProfileName,
        TaxType = @TaxType,
        TaxPercentage = @TaxPercentage,
        EffectiveFrom = @EffectiveFrom,
        EffectiveTo = @EffectiveTo,
        ApplicableOn = @ApplicableOn,
        DisplayOrder = @DisplayOrder,
        Status = @Status
    WHERE Id = @Id;
    SELECT @@ROWCOUNT;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_RateInventory_TaxProfiles_Deactivate
    @Id INT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.TaxProfiles SET Status = N'Inactive' WHERE Id = @Id;
    SELECT @@ROWCOUNT;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_RateInventory_Hotels_List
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
    SELECT h.HotelId AS GuidId, CAST(NULL AS INT) AS IntId, CAST(NULL AS UNIQUEIDENTIFIER) AS ParentId, h.HotelCode AS Code, h.Name, h.Status
    FROM dbo.Hotels h
    WHERE ISNULL(h.IsDeleted, 0) = 0
      AND (@CanViewAll = 1
           OR EXISTS (SELECT 1 FROM claimHotels claim WHERE claim.HotelId = h.HotelId)
           OR (@CurrentUserId IS NOT NULL AND (h.OwnerId = @CurrentUserId OR EXISTS
              (SELECT 1 FROM dbo.HotelStaffAssignments a WHERE a.HotelId = h.HotelId AND a.UserId = @CurrentUserId AND a.CanAccessHotel = 1 AND a.Status = N'Active'))))
    ORDER BY h.Name;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_RateInventory_Hotels_Exists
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
    SELECT CAST(CASE WHEN EXISTS
    (
        SELECT 1
        FROM dbo.Hotels h
        WHERE h.HotelId = @HotelId
          AND ISNULL(h.IsDeleted, 0) = 0
          AND (@CanViewAll = 1
               OR EXISTS (SELECT 1 FROM claimHotels claim WHERE claim.HotelId = h.HotelId)
               OR (@CurrentUserId IS NOT NULL AND (h.OwnerId = @CurrentUserId OR EXISTS
                  (SELECT 1 FROM dbo.HotelStaffAssignments a WHERE a.HotelId = h.HotelId AND a.UserId = @CurrentUserId AND a.CanAccessHotel = 1 AND a.Status = N'Active'))))
    ) THEN 1 ELSE 0 END AS BIT);
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_RateInventory_RoomTypes_List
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
    SELECT rt.RoomTypeId AS GuidId, CAST(NULL AS INT) AS IntId, rt.HotelId AS ParentId, rt.RoomTypeCode AS Code, rt.RoomTypeName AS Name, rt.Status
    FROM dbo.RoomTypes rt
    INNER JOIN dbo.Hotels h ON h.HotelId = rt.HotelId
    WHERE ISNULL(rt.IsDeleted, 0) = 0
      AND (@HotelId IS NULL OR rt.HotelId = @HotelId)
      AND (@CanViewAll = 1
           OR EXISTS (SELECT 1 FROM claimHotels claim WHERE claim.HotelId = rt.HotelId)
           OR (@CurrentUserId IS NOT NULL AND (h.OwnerId = @CurrentUserId OR EXISTS
              (SELECT 1 FROM dbo.HotelStaffAssignments a WHERE a.HotelId = rt.HotelId AND a.UserId = @CurrentUserId AND a.CanAccessHotel = 1 AND a.Status = N'Active'))))
    ORDER BY rt.DisplayOrder, rt.RoomTypeName;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_RateInventory_RoomTypes_BedTypes_List
    @RoomTypeIdsCsv NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    ;WITH roomTypes AS
    (
        SELECT TRY_CONVERT(UNIQUEIDENTIFIER, value) AS RoomTypeId
        FROM STRING_SPLIT(COALESCE(@RoomTypeIdsCsv, N''), N',')
        WHERE TRY_CONVERT(UNIQUEIDENTIFIER, value) IS NOT NULL
    )
    SELECT DISTINCT r.RoomTypeId, bt.Id AS BedTypeId, bt.BedTypeName, bt.DisplayOrder
    FROM dbo.Rooms r
    INNER JOIN roomTypes ids ON ids.RoomTypeId = r.RoomTypeId
    INNER JOIN dbo.BedTypes bt ON bt.Id = r.BedTypeId
    WHERE ISNULL(r.IsDeleted, 0) = 0
      AND ISNULL(bt.IsDeleted, 0) = 0
    ORDER BY r.RoomTypeId, bt.DisplayOrder, bt.BedTypeName;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_RateInventory_RoomTypes_Exists
    @HotelId UNIQUEIDENTIFIER,
    @RoomTypeId UNIQUEIDENTIFIER,
    @CurrentUserId UNIQUEIDENTIFIER = NULL,
    @CanViewAll BIT = 1,
    @HotelAccessIdsCsv NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT CAST(CASE WHEN EXISTS
    (
        SELECT 1
        FROM dbo.RoomTypes rt
        WHERE rt.HotelId = @HotelId
          AND rt.RoomTypeId = @RoomTypeId
          AND ISNULL(rt.IsDeleted, 0) = 0
          AND (@CanViewAll = 1 OR @HotelId IN (SELECT TRY_CONVERT(UNIQUEIDENTIFIER, value) FROM STRING_SPLIT(COALESCE(@HotelAccessIdsCsv, N''), N',')))
    ) THEN 1 ELSE 0 END AS BIT);
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_RateInventory_RatePlans_List
    @HotelId UNIQUEIDENTIFIER = NULL,
    @Search NVARCHAR(200) = NULL,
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
    SET @Size = CASE WHEN ISNULL(@Size, 20) < 1 THEN 20 ELSE @Size END;

    ;WITH claimHotels AS
    (
        SELECT TRY_CONVERT(UNIQUEIDENTIFIER, value) AS HotelId FROM STRING_SPLIT(COALESCE(@HotelAccessIdsCsv, N''), N',') WHERE TRY_CONVERT(UNIQUEIDENTIFIER, value) IS NOT NULL
    ),
    filtered AS
    (
        SELECT rp.*, h.Name AS HotelName, mp.MealPlanName, cp.PolicyName AS CancellationPolicyName, nsp.PolicyName AS NoShowPolicyName
        FROM dbo.RatePlans rp
        INNER JOIN dbo.Hotels h ON h.HotelId = rp.HotelId
        LEFT JOIN dbo.MealPlans mp ON mp.Id = rp.MealPlanId
        LEFT JOIN dbo.CancellationPolicies cp ON cp.Id = rp.CancellationPolicyId
        LEFT JOIN dbo.CancellationPolicies nsp ON nsp.Id = rp.NoShowPolicyId
        WHERE ISNULL(rp.IsDeleted, 0) = 0
          AND (@HotelId IS NULL OR rp.HotelId = @HotelId)
          AND (@Status IS NULL OR rp.Status = @Status)
          AND (@Search IS NULL OR rp.RatePlanCode LIKE N'%' + @Search + N'%' OR rp.RatePlanName LIKE N'%' + @Search + N'%')
          AND (@CanViewAll = 1 OR EXISTS (SELECT 1 FROM claimHotels claim WHERE claim.HotelId = rp.HotelId)
               OR (@CurrentUserId IS NOT NULL AND (h.OwnerId = @CurrentUserId OR EXISTS
                  (SELECT 1 FROM dbo.HotelStaffAssignments a WHERE a.HotelId = rp.HotelId AND a.UserId = @CurrentUserId AND a.CanAccessHotel = 1 AND a.Status = N'Active'))))
    )
    SELECT Id, HotelId, HotelName, RatePlanCode, RatePlanName, MealPlanId, MealPlanName, CancellationPolicyId,
           CancellationPolicyName, NoShowPolicyId, NoShowPolicyName, Description, IsRefundable, PayAtHotelAllowed,
           OnlinePaymentRequired, MinimumStayNights, MaximumStayNights, DisplayOrder, Status, CreatedBy,
           CreatedOnUtc, ModifiedBy, ModifiedOnUtc, IsDeleted, RowVersion
    FROM filtered
    ORDER BY DisplayOrder, RatePlanName
    OFFSET (@Page - 1) * @Size ROWS FETCH NEXT @Size ROWS ONLY;

    ;WITH claimHotels AS
    (
        SELECT TRY_CONVERT(UNIQUEIDENTIFIER, value) AS HotelId FROM STRING_SPLIT(COALESCE(@HotelAccessIdsCsv, N''), N',') WHERE TRY_CONVERT(UNIQUEIDENTIFIER, value) IS NOT NULL
    )
    SELECT COUNT(1)
    FROM dbo.RatePlans rp
    INNER JOIN dbo.Hotels h ON h.HotelId = rp.HotelId
    WHERE ISNULL(rp.IsDeleted, 0) = 0
      AND (@HotelId IS NULL OR rp.HotelId = @HotelId)
      AND (@Status IS NULL OR rp.Status = @Status)
      AND (@Search IS NULL OR rp.RatePlanCode LIKE N'%' + @Search + N'%' OR rp.RatePlanName LIKE N'%' + @Search + N'%')
      AND (@CanViewAll = 1 OR EXISTS (SELECT 1 FROM claimHotels claim WHERE claim.HotelId = rp.HotelId)
           OR (@CurrentUserId IS NOT NULL AND (h.OwnerId = @CurrentUserId OR EXISTS
              (SELECT 1 FROM dbo.HotelStaffAssignments a WHERE a.HotelId = rp.HotelId AND a.UserId = @CurrentUserId AND a.CanAccessHotel = 1 AND a.Status = N'Active'))));
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_RateInventory_RatePlans_Get
    @Id UNIQUEIDENTIFIER,
    @CurrentUserId UNIQUEIDENTIFIER = NULL,
    @CanViewAll BIT = 1,
    @HotelAccessIdsCsv NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    ;WITH claimHotels AS
    (
        SELECT TRY_CONVERT(UNIQUEIDENTIFIER, value) AS HotelId FROM STRING_SPLIT(COALESCE(@HotelAccessIdsCsv, N''), N',') WHERE TRY_CONVERT(UNIQUEIDENTIFIER, value) IS NOT NULL
    )
    SELECT rp.Id, rp.HotelId, h.Name AS HotelName, rp.RatePlanCode, rp.RatePlanName, rp.MealPlanId, mp.MealPlanName,
           rp.CancellationPolicyId, cp.PolicyName AS CancellationPolicyName, rp.NoShowPolicyId, nsp.PolicyName AS NoShowPolicyName,
           rp.Description, rp.IsRefundable, rp.PayAtHotelAllowed, rp.OnlinePaymentRequired, rp.MinimumStayNights,
           rp.MaximumStayNights, rp.DisplayOrder, rp.Status, rp.CreatedBy, rp.CreatedOnUtc, rp.ModifiedBy,
           rp.ModifiedOnUtc, rp.IsDeleted, rp.RowVersion
    FROM dbo.RatePlans rp
    INNER JOIN dbo.Hotels h ON h.HotelId = rp.HotelId
    LEFT JOIN dbo.MealPlans mp ON mp.Id = rp.MealPlanId
    LEFT JOIN dbo.CancellationPolicies cp ON cp.Id = rp.CancellationPolicyId
    LEFT JOIN dbo.CancellationPolicies nsp ON nsp.Id = rp.NoShowPolicyId
    WHERE rp.Id = @Id
      AND ISNULL(rp.IsDeleted, 0) = 0
      AND (@CanViewAll = 1 OR EXISTS (SELECT 1 FROM claimHotels claim WHERE claim.HotelId = rp.HotelId)
           OR (@CurrentUserId IS NOT NULL AND (h.OwnerId = @CurrentUserId OR EXISTS
              (SELECT 1 FROM dbo.HotelStaffAssignments a WHERE a.HotelId = rp.HotelId AND a.UserId = @CurrentUserId AND a.CanAccessHotel = 1 AND a.Status = N'Active'))));
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_RateInventory_RatePlans_CodeExists
    @HotelId UNIQUEIDENTIFIER,
    @RatePlanCode NVARCHAR(50),
    @ExcludeId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT CAST(CASE WHEN EXISTS
    (
        SELECT 1 FROM dbo.RatePlans
        WHERE HotelId = @HotelId AND RatePlanCode = @RatePlanCode AND ISNULL(IsDeleted, 0) = 0 AND (@ExcludeId IS NULL OR Id <> @ExcludeId)
    ) THEN 1 ELSE 0 END AS BIT);
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_RateInventory_RatePlans_Create
    @Id UNIQUEIDENTIFIER,
    @HotelId UNIQUEIDENTIFIER,
    @RatePlanCode NVARCHAR(50),
    @RatePlanName NVARCHAR(150),
    @Description NVARCHAR(MAX) = NULL,
    @MealPlanId INT = NULL,
    @CancellationPolicyId INT = NULL,
    @NoShowPolicyId INT = NULL,
    @IsRefundable BIT = 1,
    @PayAtHotelAllowed BIT = 1,
    @OnlinePaymentRequired BIT = 0,
    @MinimumStayNights INT = NULL,
    @MaximumStayNights INT = NULL,
    @DisplayOrder INT = 0,
    @Status NVARCHAR(30) = N'Active',
    @CreatedBy UNIQUEIDENTIFIER = NULL,
    @CreatedOnUtc DATETIME2,
    @ModifiedBy UNIQUEIDENTIFIER = NULL,
    @ModifiedOnUtc DATETIME2 = NULL,
    @IsDeleted BIT = 0
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO dbo.RatePlans
        (Id, HotelId, RatePlanCode, RatePlanName, Description, MealPlanId, CancellationPolicyId, NoShowPolicyId,
         IsRefundable, PayAtHotelAllowed, OnlinePaymentRequired, MinimumStayNights, MaximumStayNights, DisplayOrder,
         Status, CreatedBy, CreatedOnUtc, ModifiedBy, ModifiedOnUtc, IsDeleted)
    VALUES
        (@Id, @HotelId, @RatePlanCode, @RatePlanName, @Description, @MealPlanId, @CancellationPolicyId, @NoShowPolicyId,
         @IsRefundable, @PayAtHotelAllowed, @OnlinePaymentRequired, @MinimumStayNights, @MaximumStayNights, @DisplayOrder,
         @Status, @CreatedBy, @CreatedOnUtc, @ModifiedBy, @ModifiedOnUtc, ISNULL(@IsDeleted, 0));
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_RateInventory_RatePlans_Update
    @Id UNIQUEIDENTIFIER,
    @HotelId UNIQUEIDENTIFIER,
    @RatePlanCode NVARCHAR(50),
    @RatePlanName NVARCHAR(150),
    @Description NVARCHAR(MAX) = NULL,
    @MealPlanId INT = NULL,
    @CancellationPolicyId INT = NULL,
    @NoShowPolicyId INT = NULL,
    @IsRefundable BIT = 1,
    @PayAtHotelAllowed BIT = 1,
    @OnlinePaymentRequired BIT = 0,
    @MinimumStayNights INT = NULL,
    @MaximumStayNights INT = NULL,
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
    UPDATE dbo.RatePlans
    SET HotelId = @HotelId,
        RatePlanCode = @RatePlanCode,
        RatePlanName = @RatePlanName,
        Description = @Description,
        MealPlanId = @MealPlanId,
        CancellationPolicyId = @CancellationPolicyId,
        NoShowPolicyId = @NoShowPolicyId,
        IsRefundable = @IsRefundable,
        PayAtHotelAllowed = @PayAtHotelAllowed,
        OnlinePaymentRequired = @OnlinePaymentRequired,
        MinimumStayNights = @MinimumStayNights,
        MaximumStayNights = @MaximumStayNights,
        DisplayOrder = @DisplayOrder,
        Status = @Status,
        ModifiedBy = @ModifiedBy,
        ModifiedOnUtc = @ModifiedOnUtc,
        IsDeleted = ISNULL(@IsDeleted, 0)
    WHERE Id = @Id AND ISNULL(IsDeleted, 0) = 0;
    SELECT @@ROWCOUNT;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_RateInventory_RatePlans_Delete
    @Id UNIQUEIDENTIFIER,
    @ModifiedOnUtc DATETIME2,
    @CurrentUserId UNIQUEIDENTIFIER = NULL,
    @CanViewAll BIT = 1,
    @HotelAccessIdsCsv NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE rp
    SET IsDeleted = 1,
        Status = N'Inactive',
        ModifiedBy = @CurrentUserId,
        ModifiedOnUtc = @ModifiedOnUtc
    FROM dbo.RatePlans rp
    INNER JOIN dbo.Hotels h ON h.HotelId = rp.HotelId
    WHERE rp.Id = @Id
      AND ISNULL(rp.IsDeleted, 0) = 0
      AND (@CanViewAll = 1 OR rp.HotelId IN (SELECT TRY_CONVERT(UNIQUEIDENTIFIER, value) FROM STRING_SPLIT(COALESCE(@HotelAccessIdsCsv, N''), N','))
           OR (@CurrentUserId IS NOT NULL AND (h.OwnerId = @CurrentUserId OR EXISTS
              (SELECT 1 FROM dbo.HotelStaffAssignments a WHERE a.HotelId = rp.HotelId AND a.UserId = @CurrentUserId AND a.CanAccessHotel = 1 AND a.Status = N'Active'))));
    SELECT @@ROWCOUNT;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_RateInventory_RatePlans_Exists
    @HotelId UNIQUEIDENTIFIER,
    @RatePlanId UNIQUEIDENTIFIER,
    @CurrentUserId UNIQUEIDENTIFIER = NULL,
    @CanViewAll BIT = 1,
    @HotelAccessIdsCsv NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT CAST(CASE WHEN EXISTS
    (
        SELECT 1 FROM dbo.RatePlans
        WHERE HotelId = @HotelId AND Id = @RatePlanId AND ISNULL(IsDeleted, 0) = 0 AND Status = N'Active'
          AND (@CanViewAll = 1 OR @HotelId IN (SELECT TRY_CONVERT(UNIQUEIDENTIFIER, value) FROM STRING_SPLIT(COALESCE(@HotelAccessIdsCsv, N''), N',')))
    ) THEN 1 ELSE 0 END AS BIT);
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_RateInventory_RatePlans_Lookup
    @HotelId UNIQUEIDENTIFIER = NULL,
    @CurrentUserId UNIQUEIDENTIFIER = NULL,
    @CanViewAll BIT = 1,
    @HotelAccessIdsCsv NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT rp.Id AS GuidId, CAST(NULL AS INT) AS IntId, rp.HotelId AS ParentId, rp.RatePlanCode AS Code, rp.RatePlanName AS Name, rp.Status
    FROM dbo.RatePlans rp
    WHERE ISNULL(rp.IsDeleted, 0) = 0
      AND rp.Status = N'Active'
      AND (@HotelId IS NULL OR rp.HotelId = @HotelId)
      AND (@CanViewAll = 1 OR rp.HotelId IN (SELECT TRY_CONVERT(UNIQUEIDENTIFIER, value) FROM STRING_SPLIT(COALESCE(@HotelAccessIdsCsv, N''), N',')))
    ORDER BY rp.DisplayOrder, rp.RatePlanName;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_RateInventory_RoomRateCalendars_List
    @HotelId UNIQUEIDENTIFIER = NULL,
    @RoomTypeId UNIQUEIDENTIFIER = NULL,
    @RatePlanId UNIQUEIDENTIFIER = NULL,
    @FromDate DATE = NULL,
    @ToDate DATE = NULL,
    @StopSell BIT = NULL,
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
    SET @Size = CASE WHEN ISNULL(@Size, 20) < 1 THEN 20 ELSE @Size END;

    SELECT rrc.Id, rrc.HotelId, h.Name AS HotelName, rrc.RoomTypeId, rt.RoomTypeName, rrc.RatePlanId, rp.RatePlanName,
           rrc.RateDate, rrc.BaseRate, rrc.ExtraAdultRate, rrc.ExtraChildRate, rrc.ExtraBedRate, rrc.MinimumStayNights,
           rrc.MaximumStayNights, rrc.StopSell, rrc.TaxProfileId, rrc.Status, rrc.CreatedBy, rrc.CreatedOnUtc,
           rrc.ModifiedBy, rrc.ModifiedOnUtc, rrc.RowVersion
    FROM dbo.RoomRateCalendars rrc
    INNER JOIN dbo.Hotels h ON h.HotelId = rrc.HotelId
    INNER JOIN dbo.RoomTypes rt ON rt.RoomTypeId = rrc.RoomTypeId
    INNER JOIN dbo.RatePlans rp ON rp.Id = rrc.RatePlanId
    WHERE (@HotelId IS NULL OR rrc.HotelId = @HotelId)
      AND (@RoomTypeId IS NULL OR rrc.RoomTypeId = @RoomTypeId)
      AND (@RatePlanId IS NULL OR rrc.RatePlanId = @RatePlanId)
      AND (@FromDate IS NULL OR rrc.RateDate >= @FromDate)
      AND (@ToDate IS NULL OR rrc.RateDate <= @ToDate)
      AND (@StopSell IS NULL OR rrc.StopSell = @StopSell)
      AND (@Status IS NULL OR rrc.Status = @Status)
      AND (@CanViewAll = 1 OR rrc.HotelId IN (SELECT TRY_CONVERT(UNIQUEIDENTIFIER, value) FROM STRING_SPLIT(COALESCE(@HotelAccessIdsCsv, N''), N',')))
    ORDER BY rrc.RateDate, rt.RoomTypeName, rp.RatePlanName
    OFFSET (@Page - 1) * @Size ROWS FETCH NEXT @Size ROWS ONLY;

    SELECT COUNT(1)
    FROM dbo.RoomRateCalendars rrc
    WHERE (@HotelId IS NULL OR rrc.HotelId = @HotelId)
      AND (@RoomTypeId IS NULL OR rrc.RoomTypeId = @RoomTypeId)
      AND (@RatePlanId IS NULL OR rrc.RatePlanId = @RatePlanId)
      AND (@FromDate IS NULL OR rrc.RateDate >= @FromDate)
      AND (@ToDate IS NULL OR rrc.RateDate <= @ToDate)
      AND (@StopSell IS NULL OR rrc.StopSell = @StopSell)
      AND (@Status IS NULL OR rrc.Status = @Status)
      AND (@CanViewAll = 1 OR rrc.HotelId IN (SELECT TRY_CONVERT(UNIQUEIDENTIFIER, value) FROM STRING_SPLIT(COALESCE(@HotelAccessIdsCsv, N''), N',')));
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_RateInventory_RoomRateCalendars_Get
    @Id UNIQUEIDENTIFIER,
    @CurrentUserId UNIQUEIDENTIFIER = NULL,
    @CanViewAll BIT = 1,
    @HotelAccessIdsCsv NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT rrc.Id, rrc.HotelId, h.Name AS HotelName, rrc.RoomTypeId, rt.RoomTypeName, rrc.RatePlanId, rp.RatePlanName,
           rrc.RateDate, rrc.BaseRate, rrc.ExtraAdultRate, rrc.ExtraChildRate, rrc.ExtraBedRate, rrc.MinimumStayNights,
           rrc.MaximumStayNights, rrc.StopSell, rrc.TaxProfileId, rrc.Status, rrc.CreatedBy, rrc.CreatedOnUtc,
           rrc.ModifiedBy, rrc.ModifiedOnUtc, rrc.RowVersion
    FROM dbo.RoomRateCalendars rrc
    INNER JOIN dbo.Hotels h ON h.HotelId = rrc.HotelId
    INNER JOIN dbo.RoomTypes rt ON rt.RoomTypeId = rrc.RoomTypeId
    INNER JOIN dbo.RatePlans rp ON rp.Id = rrc.RatePlanId
    WHERE rrc.Id = @Id
      AND (@CanViewAll = 1 OR rrc.HotelId IN (SELECT TRY_CONVERT(UNIQUEIDENTIFIER, value) FROM STRING_SPLIT(COALESCE(@HotelAccessIdsCsv, N''), N',')));
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_RateInventory_RoomRateCalendars_GetByKey
    @HotelId UNIQUEIDENTIFIER,
    @RoomTypeId UNIQUEIDENTIFIER,
    @RatePlanId UNIQUEIDENTIFIER,
    @RateDate DATE
AS
BEGIN
    SET NOCOUNT ON;
    SELECT Id, HotelId, RoomTypeId, RatePlanId, RateDate, BaseRate, ExtraAdultRate, ExtraChildRate, ExtraBedRate,
           MinimumStayNights, MaximumStayNights, StopSell, TaxProfileId, Status, CreatedBy, CreatedOnUtc,
           ModifiedBy, ModifiedOnUtc, RowVersion
    FROM dbo.RoomRateCalendars
    WHERE HotelId = @HotelId AND RoomTypeId = @RoomTypeId AND RatePlanId = @RatePlanId AND RateDate = @RateDate;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_RateInventory_RoomRateCalendars_Create
    @Id UNIQUEIDENTIFIER,
    @HotelId UNIQUEIDENTIFIER,
    @RoomTypeId UNIQUEIDENTIFIER,
    @RatePlanId UNIQUEIDENTIFIER,
    @RateDate DATE,
    @BaseRate DECIMAL(18,2),
    @ExtraAdultRate DECIMAL(18,2) = 0,
    @ExtraChildRate DECIMAL(18,2) = 0,
    @ExtraBedRate DECIMAL(18,2) = 0,
    @MinimumStayNights INT = NULL,
    @MaximumStayNights INT = NULL,
    @StopSell BIT = 0,
    @TaxProfileId INT = NULL,
    @Status NVARCHAR(30) = N'Active',
    @CreatedBy UNIQUEIDENTIFIER = NULL,
    @CreatedOnUtc DATETIME2,
    @ModifiedBy UNIQUEIDENTIFIER = NULL,
    @ModifiedOnUtc DATETIME2 = NULL
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO dbo.RoomRateCalendars
        (Id, HotelId, RoomTypeId, RatePlanId, RateDate, BaseRate, ExtraAdultRate, ExtraChildRate, ExtraBedRate,
         MinimumStayNights, MaximumStayNights, StopSell, TaxProfileId, Status, CreatedBy, CreatedOnUtc, ModifiedBy, ModifiedOnUtc)
    VALUES
        (@Id, @HotelId, @RoomTypeId, @RatePlanId, @RateDate, @BaseRate, @ExtraAdultRate, @ExtraChildRate, @ExtraBedRate,
         @MinimumStayNights, @MaximumStayNights, @StopSell, @TaxProfileId, @Status, @CreatedBy, @CreatedOnUtc, @ModifiedBy, @ModifiedOnUtc);
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_RateInventory_RoomRateCalendars_Update
    @Id UNIQUEIDENTIFIER,
    @HotelId UNIQUEIDENTIFIER,
    @RoomTypeId UNIQUEIDENTIFIER,
    @RatePlanId UNIQUEIDENTIFIER,
    @RateDate DATE,
    @BaseRate DECIMAL(18,2),
    @ExtraAdultRate DECIMAL(18,2) = 0,
    @ExtraChildRate DECIMAL(18,2) = 0,
    @ExtraBedRate DECIMAL(18,2) = 0,
    @MinimumStayNights INT = NULL,
    @MaximumStayNights INT = NULL,
    @StopSell BIT = 0,
    @TaxProfileId INT = NULL,
    @Status NVARCHAR(30) = N'Active',
    @CreatedBy UNIQUEIDENTIFIER = NULL,
    @CreatedOnUtc DATETIME2 = NULL,
    @ModifiedBy UNIQUEIDENTIFIER = NULL,
    @ModifiedOnUtc DATETIME2 = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.RoomRateCalendars
    SET HotelId = @HotelId, RoomTypeId = @RoomTypeId, RatePlanId = @RatePlanId, RateDate = @RateDate,
        BaseRate = @BaseRate, ExtraAdultRate = @ExtraAdultRate, ExtraChildRate = @ExtraChildRate,
        ExtraBedRate = @ExtraBedRate, MinimumStayNights = @MinimumStayNights, MaximumStayNights = @MaximumStayNights,
        StopSell = @StopSell, TaxProfileId = @TaxProfileId, Status = @Status, ModifiedBy = @ModifiedBy, ModifiedOnUtc = @ModifiedOnUtc
    WHERE Id = @Id;
    SELECT @@ROWCOUNT;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_RateInventory_RoomRateCalendars_Delete
    @Id UNIQUEIDENTIFIER,
    @CurrentUserId UNIQUEIDENTIFIER = NULL,
    @CanViewAll BIT = 1,
    @HotelAccessIdsCsv NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    DELETE rrc
    FROM dbo.RoomRateCalendars rrc
    WHERE rrc.Id = @Id
      AND (@CanViewAll = 1 OR rrc.HotelId IN (SELECT TRY_CONVERT(UNIQUEIDENTIFIER, value) FROM STRING_SPLIT(COALESCE(@HotelAccessIdsCsv, N''), N',')));
    SELECT @@ROWCOUNT;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_RateInventory_RoomRateCalendars_ListByIds
    @IdsCsv NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    ;WITH ids AS
    (
        SELECT TRY_CONVERT(UNIQUEIDENTIFIER, value) AS Id FROM STRING_SPLIT(COALESCE(@IdsCsv, N''), N',') WHERE TRY_CONVERT(UNIQUEIDENTIFIER, value) IS NOT NULL
    )
    SELECT rrc.Id, rrc.HotelId, h.Name AS HotelName, rrc.RoomTypeId, rt.RoomTypeName, rrc.RatePlanId, rp.RatePlanName,
           rrc.RateDate, rrc.BaseRate, rrc.ExtraAdultRate, rrc.ExtraChildRate, rrc.ExtraBedRate, rrc.MinimumStayNights,
           rrc.MaximumStayNights, rrc.StopSell, rrc.TaxProfileId, rrc.Status, rrc.CreatedBy, rrc.CreatedOnUtc,
           rrc.ModifiedBy, rrc.ModifiedOnUtc, rrc.RowVersion
    FROM dbo.RoomRateCalendars rrc
    INNER JOIN ids ON ids.Id = rrc.Id
    INNER JOIN dbo.Hotels h ON h.HotelId = rrc.HotelId
    INNER JOIN dbo.RoomTypes rt ON rt.RoomTypeId = rrc.RoomTypeId
    INNER JOIN dbo.RatePlans rp ON rp.Id = rrc.RatePlanId
    ORDER BY rrc.RateDate;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_RateInventory_RoomInventories_List
    @HotelId UNIQUEIDENTIFIER = NULL,
    @RoomTypeId UNIQUEIDENTIFIER = NULL,
    @FromDate DATE = NULL,
    @ToDate DATE = NULL,
    @StopSell BIT = NULL,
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
    SET @Size = CASE WHEN ISNULL(@Size, 20) < 1 THEN 20 ELSE @Size END;

    SELECT ri.Id, ri.HotelId, h.Name AS HotelName, ri.RoomTypeId, rt.RoomTypeName, ri.InventoryDate, ri.TotalRooms,
           ri.BookedRooms, ri.BlockedRooms, ri.AvailableRooms, ri.StopSell, ri.Status, ri.Remarks,
           ri.CreatedBy, ri.CreatedOnUtc, ri.ModifiedBy, ri.ModifiedOnUtc, ri.RowVersion
    FROM dbo.RoomInventories ri
    INNER JOIN dbo.Hotels h ON h.HotelId = ri.HotelId
    INNER JOIN dbo.RoomTypes rt ON rt.RoomTypeId = ri.RoomTypeId
    WHERE (@HotelId IS NULL OR ri.HotelId = @HotelId)
      AND (@RoomTypeId IS NULL OR ri.RoomTypeId = @RoomTypeId)
      AND (@FromDate IS NULL OR ri.InventoryDate >= @FromDate)
      AND (@ToDate IS NULL OR ri.InventoryDate <= @ToDate)
      AND (@StopSell IS NULL OR ri.StopSell = @StopSell)
      AND (@Status IS NULL OR ri.Status = @Status)
      AND (@CanViewAll = 1 OR ri.HotelId IN (SELECT TRY_CONVERT(UNIQUEIDENTIFIER, value) FROM STRING_SPLIT(COALESCE(@HotelAccessIdsCsv, N''), N',')))
    ORDER BY ri.InventoryDate, rt.RoomTypeName
    OFFSET (@Page - 1) * @Size ROWS FETCH NEXT @Size ROWS ONLY;

    SELECT COUNT(1)
    FROM dbo.RoomInventories ri
    WHERE (@HotelId IS NULL OR ri.HotelId = @HotelId)
      AND (@RoomTypeId IS NULL OR ri.RoomTypeId = @RoomTypeId)
      AND (@FromDate IS NULL OR ri.InventoryDate >= @FromDate)
      AND (@ToDate IS NULL OR ri.InventoryDate <= @ToDate)
      AND (@StopSell IS NULL OR ri.StopSell = @StopSell)
      AND (@Status IS NULL OR ri.Status = @Status)
      AND (@CanViewAll = 1 OR ri.HotelId IN (SELECT TRY_CONVERT(UNIQUEIDENTIFIER, value) FROM STRING_SPLIT(COALESCE(@HotelAccessIdsCsv, N''), N',')));
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_RateInventory_RoomInventories_Get
    @Id UNIQUEIDENTIFIER,
    @CurrentUserId UNIQUEIDENTIFIER = NULL,
    @CanViewAll BIT = 1,
    @HotelAccessIdsCsv NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT ri.Id, ri.HotelId, h.Name AS HotelName, ri.RoomTypeId, rt.RoomTypeName, ri.InventoryDate, ri.TotalRooms,
           ri.BookedRooms, ri.BlockedRooms, ri.AvailableRooms, ri.StopSell, ri.Status, ri.Remarks,
           ri.CreatedBy, ri.CreatedOnUtc, ri.ModifiedBy, ri.ModifiedOnUtc, ri.RowVersion
    FROM dbo.RoomInventories ri
    INNER JOIN dbo.Hotels h ON h.HotelId = ri.HotelId
    INNER JOIN dbo.RoomTypes rt ON rt.RoomTypeId = ri.RoomTypeId
    WHERE ri.Id = @Id
      AND (@CanViewAll = 1 OR ri.HotelId IN (SELECT TRY_CONVERT(UNIQUEIDENTIFIER, value) FROM STRING_SPLIT(COALESCE(@HotelAccessIdsCsv, N''), N',')));
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_RateInventory_RoomInventories_GetByKey
    @HotelId UNIQUEIDENTIFIER,
    @RoomTypeId UNIQUEIDENTIFIER,
    @InventoryDate DATE
AS
BEGIN
    SET NOCOUNT ON;
    SELECT Id, HotelId, RoomTypeId, InventoryDate, TotalRooms, BookedRooms, BlockedRooms, AvailableRooms, StopSell,
           Status, Remarks, CreatedBy, CreatedOnUtc, ModifiedBy, ModifiedOnUtc, RowVersion
    FROM dbo.RoomInventories
    WHERE HotelId = @HotelId AND RoomTypeId = @RoomTypeId AND InventoryDate = @InventoryDate;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_RateInventory_RoomInventories_Create
    @Id UNIQUEIDENTIFIER,
    @HotelId UNIQUEIDENTIFIER,
    @RoomTypeId UNIQUEIDENTIFIER,
    @InventoryDate DATE,
    @TotalRooms INT,
    @BookedRooms INT = 0,
    @BlockedRooms INT = 0,
    @StopSell BIT = 0,
    @Status NVARCHAR(30) = N'Active',
    @Remarks NVARCHAR(MAX) = NULL,
    @CreatedBy UNIQUEIDENTIFIER = NULL,
    @CreatedOnUtc DATETIME2,
    @ModifiedBy UNIQUEIDENTIFIER = NULL,
    @ModifiedOnUtc DATETIME2 = NULL
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO dbo.RoomInventories
        (Id, HotelId, RoomTypeId, InventoryDate, TotalRooms, BookedRooms, BlockedRooms, StopSell, Status, Remarks, CreatedBy, CreatedOnUtc, ModifiedBy, ModifiedOnUtc)
    VALUES
        (@Id, @HotelId, @RoomTypeId, @InventoryDate, @TotalRooms, @BookedRooms, @BlockedRooms, @StopSell, @Status, @Remarks, @CreatedBy, @CreatedOnUtc, @ModifiedBy, @ModifiedOnUtc);
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_RateInventory_RoomInventories_Update
    @Id UNIQUEIDENTIFIER,
    @HotelId UNIQUEIDENTIFIER,
    @RoomTypeId UNIQUEIDENTIFIER,
    @InventoryDate DATE,
    @TotalRooms INT,
    @BookedRooms INT = 0,
    @BlockedRooms INT = 0,
    @StopSell BIT = 0,
    @Status NVARCHAR(30) = N'Active',
    @Remarks NVARCHAR(MAX) = NULL,
    @CreatedBy UNIQUEIDENTIFIER = NULL,
    @CreatedOnUtc DATETIME2 = NULL,
    @ModifiedBy UNIQUEIDENTIFIER = NULL,
    @ModifiedOnUtc DATETIME2 = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.RoomInventories
    SET HotelId = @HotelId, RoomTypeId = @RoomTypeId, InventoryDate = @InventoryDate, TotalRooms = @TotalRooms,
        BookedRooms = @BookedRooms, BlockedRooms = @BlockedRooms, StopSell = @StopSell, Status = @Status,
        Remarks = @Remarks, ModifiedBy = @ModifiedBy, ModifiedOnUtc = @ModifiedOnUtc
    WHERE Id = @Id;
    SELECT @@ROWCOUNT;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_RateInventory_RoomInventories_Delete
    @Id UNIQUEIDENTIFIER,
    @CurrentUserId UNIQUEIDENTIFIER = NULL,
    @CanViewAll BIT = 1,
    @HotelAccessIdsCsv NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    DELETE ri
    FROM dbo.RoomInventories ri
    WHERE ri.Id = @Id
      AND (@CanViewAll = 1 OR ri.HotelId IN (SELECT TRY_CONVERT(UNIQUEIDENTIFIER, value) FROM STRING_SPLIT(COALESCE(@HotelAccessIdsCsv, N''), N',')));
    SELECT @@ROWCOUNT;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_RateInventory_RoomInventories_ListByIds
    @IdsCsv NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    ;WITH ids AS
    (
        SELECT TRY_CONVERT(UNIQUEIDENTIFIER, value) AS Id FROM STRING_SPLIT(COALESCE(@IdsCsv, N''), N',') WHERE TRY_CONVERT(UNIQUEIDENTIFIER, value) IS NOT NULL
    )
    SELECT ri.Id, ri.HotelId, h.Name AS HotelName, ri.RoomTypeId, rt.RoomTypeName, ri.InventoryDate, ri.TotalRooms,
           ri.BookedRooms, ri.BlockedRooms, ri.AvailableRooms, ri.StopSell, ri.Status, ri.Remarks,
           ri.CreatedBy, ri.CreatedOnUtc, ri.ModifiedBy, ri.ModifiedOnUtc, ri.RowVersion
    FROM dbo.RoomInventories ri
    INNER JOIN ids ON ids.Id = ri.Id
    INNER JOIN dbo.Hotels h ON h.HotelId = ri.HotelId
    INNER JOIN dbo.RoomTypes rt ON rt.RoomTypeId = ri.RoomTypeId
    ORDER BY ri.InventoryDate;
END;
GO
