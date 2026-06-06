IF OBJECT_ID(N'dbo.PromoCodes', N'U') IS NOT NULL
   AND COL_LENGTH(N'dbo.PromoCodes', N'Code') IS NULL
   AND COL_LENGTH(N'dbo.PromoCodes', N'PromoCode') IS NOT NULL
BEGIN
    ALTER TABLE dbo.PromoCodes ADD Code AS PromoCode;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_BillingPromotions_Hotels_List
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

CREATE OR ALTER PROCEDURE dbo.sp_BillingPromotions_PromoCodes_Get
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
        pc.Id,
        pc.HotelId,
        h.Name AS HotelName,
        pc.Code,
        pc.PromoName,
        pc.Description,
        pc.DiscountType,
        pc.DiscountValue,
        pc.MinimumBookingAmount,
        pc.MaximumDiscountAmount,
        pc.ValidFrom,
        pc.ValidTo,
        pc.UsageLimit,
        pc.PerCustomerLimit,
        pc.UsedCount,
        pc.IsPublic,
        pc.Status,
        pc.CreatedBy,
        pc.CreatedOnUtc,
        pc.ModifiedBy,
        pc.ModifiedOnUtc,
        pc.IsDeleted,
        pc.RowVersion
    FROM dbo.PromoCodes pc
    INNER JOIN dbo.Hotels h ON h.HotelId = pc.HotelId
    WHERE pc.Id = @Id
      AND ISNULL(pc.IsDeleted, 0) = 0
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

    SELECT PromoCodeId, RoomTypeId AS AssignmentId
    FROM dbo.PromoCodeRoomTypes
    WHERE PromoCodeId = @Id;

    SELECT PromoCodeId, RatePlanId AS AssignmentId
    FROM dbo.PromoCodeRatePlans
    WHERE PromoCodeId = @Id;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_BillingPromotions_PromoCodes_CodeExists
    @HotelId UNIQUEIDENTIFIER,
    @Code NVARCHAR(80),
    @ExcludeId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT CONVERT(BIT, CASE WHEN EXISTS
    (
        SELECT 1
        FROM dbo.PromoCodes
        WHERE HotelId = @HotelId
          AND ISNULL(IsDeleted, 0) = 0
          AND Code = @Code
          AND (@ExcludeId IS NULL OR Id <> @ExcludeId)
    )
    THEN 1 ELSE 0 END);
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_BillingPromotions_RoomTypes_CountValid
    @HotelId UNIQUEIDENTIFIER,
    @RoomTypeIdsCsv NVARCHAR(MAX),
    @CurrentUserId UNIQUEIDENTIFIER = NULL,
    @CanViewAll BIT = 1,
    @HotelAccessIdsCsv NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    ;WITH requested AS
    (
        SELECT DISTINCT TRY_CONVERT(UNIQUEIDENTIFIER, value) AS RoomTypeId
        FROM STRING_SPLIT(COALESCE(@RoomTypeIdsCsv, N''), N',')
        WHERE TRY_CONVERT(UNIQUEIDENTIFIER, value) IS NOT NULL
    ),
    claimHotels AS
    (
        SELECT TRY_CONVERT(UNIQUEIDENTIFIER, value) AS HotelId
        FROM STRING_SPLIT(COALESCE(@HotelAccessIdsCsv, N''), N',')
        WHERE TRY_CONVERT(UNIQUEIDENTIFIER, value) IS NOT NULL
    )
    SELECT COUNT(DISTINCT rt.RoomTypeId)
    FROM dbo.RoomTypes rt
    INNER JOIN requested req ON req.RoomTypeId = rt.RoomTypeId
    INNER JOIN dbo.Hotels h ON h.HotelId = rt.HotelId
    WHERE rt.HotelId = @HotelId
      AND ISNULL(rt.IsDeleted, 0) = 0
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

CREATE OR ALTER PROCEDURE dbo.sp_BillingPromotions_RatePlans_CountValid
    @HotelId UNIQUEIDENTIFIER,
    @RatePlanIdsCsv NVARCHAR(MAX),
    @CurrentUserId UNIQUEIDENTIFIER = NULL,
    @CanViewAll BIT = 1,
    @HotelAccessIdsCsv NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    ;WITH requested AS
    (
        SELECT DISTINCT TRY_CONVERT(UNIQUEIDENTIFIER, value) AS RatePlanId
        FROM STRING_SPLIT(COALESCE(@RatePlanIdsCsv, N''), N',')
        WHERE TRY_CONVERT(UNIQUEIDENTIFIER, value) IS NOT NULL
    ),
    claimHotels AS
    (
        SELECT TRY_CONVERT(UNIQUEIDENTIFIER, value) AS HotelId
        FROM STRING_SPLIT(COALESCE(@HotelAccessIdsCsv, N''), N',')
        WHERE TRY_CONVERT(UNIQUEIDENTIFIER, value) IS NOT NULL
    )
    SELECT COUNT(DISTINCT rp.Id)
    FROM dbo.RatePlans rp
    INNER JOIN requested req ON req.RatePlanId = rp.Id
    INNER JOIN dbo.Hotels h ON h.HotelId = rp.HotelId
    WHERE rp.HotelId = @HotelId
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
      );
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_BillingPromotions_PromoCodes_Create
    @Id UNIQUEIDENTIFIER,
    @HotelId UNIQUEIDENTIFIER,
    @Code NVARCHAR(80),
    @PromoName NVARCHAR(150),
    @Description NVARCHAR(MAX) = NULL,
    @DiscountType NVARCHAR(40),
    @DiscountValue DECIMAL(18, 2),
    @MinimumBookingAmount DECIMAL(18, 2) = NULL,
    @MaximumDiscountAmount DECIMAL(18, 2) = NULL,
    @ValidFrom DATETIME2,
    @ValidTo DATETIME2,
    @UsageLimit INT = NULL,
    @PerCustomerLimit INT = NULL,
    @UsedCount INT = 0,
    @IsPublic BIT = 1,
    @Status NVARCHAR(30),
    @CreatedBy UNIQUEIDENTIFIER = NULL,
    @CreatedOnUtc DATETIME2,
    @ModifiedBy UNIQUEIDENTIFIER = NULL,
    @ModifiedOnUtc DATETIME2 = NULL,
    @IsDeleted BIT = 0
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO dbo.PromoCodes
    (
        Id,
        HotelId,
        PromoCode,
        PromoName,
        Description,
        DiscountType,
        DiscountValue,
        MinimumBookingAmount,
        MaximumDiscountAmount,
        ValidFrom,
        ValidTo,
        UsageLimit,
        PerCustomerLimit,
        UsedCount,
        IsPublic,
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
        @HotelId,
        @Code,
        @PromoName,
        @Description,
        @DiscountType,
        @DiscountValue,
        @MinimumBookingAmount,
        @MaximumDiscountAmount,
        @ValidFrom,
        @ValidTo,
        @UsageLimit,
        @PerCustomerLimit,
        @UsedCount,
        @IsPublic,
        @Status,
        @CreatedBy,
        @CreatedOnUtc,
        @ModifiedBy,
        @ModifiedOnUtc,
        @IsDeleted
    );
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_BillingPromotions_PromoCodes_Update
    @Id UNIQUEIDENTIFIER,
    @HotelId UNIQUEIDENTIFIER,
    @Code NVARCHAR(80),
    @PromoName NVARCHAR(150),
    @Description NVARCHAR(MAX) = NULL,
    @DiscountType NVARCHAR(40),
    @DiscountValue DECIMAL(18, 2),
    @MinimumBookingAmount DECIMAL(18, 2) = NULL,
    @MaximumDiscountAmount DECIMAL(18, 2) = NULL,
    @ValidFrom DATETIME2,
    @ValidTo DATETIME2,
    @UsageLimit INT = NULL,
    @PerCustomerLimit INT = NULL,
    @UsedCount INT = 0,
    @IsPublic BIT = 1,
    @Status NVARCHAR(30),
    @CreatedBy UNIQUEIDENTIFIER = NULL,
    @CreatedOnUtc DATETIME2,
    @ModifiedBy UNIQUEIDENTIFIER = NULL,
    @ModifiedOnUtc DATETIME2 = NULL,
    @IsDeleted BIT = 0
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.PromoCodes
    SET PromoCode = @Code,
        PromoName = @PromoName,
        Description = @Description,
        DiscountType = @DiscountType,
        DiscountValue = @DiscountValue,
        MinimumBookingAmount = @MinimumBookingAmount,
        MaximumDiscountAmount = @MaximumDiscountAmount,
        ValidFrom = @ValidFrom,
        ValidTo = @ValidTo,
        UsageLimit = @UsageLimit,
        PerCustomerLimit = @PerCustomerLimit,
        UsedCount = @UsedCount,
        IsPublic = @IsPublic,
        Status = @Status,
        ModifiedBy = @ModifiedBy,
        ModifiedOnUtc = @ModifiedOnUtc,
        IsDeleted = @IsDeleted
    WHERE Id = @Id
      AND HotelId = @HotelId
      AND ISNULL(IsDeleted, 0) = 0;

    SELECT @@ROWCOUNT;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_BillingPromotions_PromoCodes_Delete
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
    UPDATE pc
    SET IsDeleted = 1,
        Status = N'Inactive',
        ModifiedOnUtc = @ModifiedOnUtc
    FROM dbo.PromoCodes pc
    INNER JOIN dbo.Hotels h ON h.HotelId = pc.HotelId
    WHERE pc.Id = @Id
      AND ISNULL(pc.IsDeleted, 0) = 0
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

CREATE OR ALTER PROCEDURE dbo.sp_BillingPromotions_PromoCodes_ClearAssignments
    @PromoCodeId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    DELETE FROM dbo.PromoCodeRoomTypes
    WHERE PromoCodeId = @PromoCodeId;

    DELETE FROM dbo.PromoCodeRatePlans
    WHERE PromoCodeId = @PromoCodeId;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_BillingPromotions_PromoCodes_AddRoomType
    @PromoCodeId UNIQUEIDENTIFIER,
    @HotelId UNIQUEIDENTIFIER,
    @RoomTypeId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO dbo.PromoCodeRoomTypes
    (
        PromoCodeId,
        HotelId,
        RoomTypeId
    )
    VALUES
    (
        @PromoCodeId,
        @HotelId,
        @RoomTypeId
    );
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_BillingPromotions_PromoCodes_AddRatePlan
    @PromoCodeId UNIQUEIDENTIFIER,
    @HotelId UNIQUEIDENTIFIER,
    @RatePlanId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO dbo.PromoCodeRatePlans
    (
        PromoCodeId,
        HotelId,
        RatePlanId
    )
    VALUES
    (
        @PromoCodeId,
        @HotelId,
        @RatePlanId
    );
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_BillingPromotions_Hotels_Exists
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

CREATE OR ALTER PROCEDURE dbo.sp_BillingPromotions_RoomTypes_List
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
    ),
    accessibleHotels AS
    (
        SELECT h.HotelId, h.Name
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
    )
    SELECT
        rt.RoomTypeId AS Id,
        rt.HotelId,
        rt.RoomTypeCode AS Code,
        rt.RoomTypeName AS Name,
        rt.Status
    FROM dbo.RoomTypes rt
    INNER JOIN accessibleHotels h ON h.HotelId = rt.HotelId
    WHERE ISNULL(rt.IsDeleted, 0) = 0
    ORDER BY h.Name, rt.RoomTypeName;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_BillingPromotions_RatePlans_List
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
    ),
    accessibleHotels AS
    (
        SELECT h.HotelId, h.Name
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
    )
    SELECT
        rp.Id,
        rp.HotelId,
        rp.RatePlanCode AS Code,
        rp.RatePlanName AS Name,
        rp.Status
    FROM dbo.RatePlans rp
    INNER JOIN accessibleHotels h ON h.HotelId = rp.HotelId
    WHERE ISNULL(rp.IsDeleted, 0) = 0
    ORDER BY h.Name, rp.RatePlanName;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_BillingPromotions_PaymentMethods_List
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
            PaymentMethodCode,
            PaymentMethodName,
            RequiresReferenceNumber,
            IsOnline,
            DisplayOrder,
            Status,
            CreatedOnUtc,
            IsDeleted
        FROM dbo.PaymentMethods
        WHERE ISNULL(IsDeleted, 0) = 0
          AND (@Status IS NULL OR Status = @Status)
          AND
          (
              @SearchPattern IS NULL
              OR LOWER(PaymentMethodCode) LIKE @SearchPattern
              OR LOWER(PaymentMethodName) LIKE @SearchPattern
          )
    )
    SELECT *
    FROM filtered
    ORDER BY
        CASE WHEN LOWER(ISNULL(@Sort, N'')) IN (N'code:desc', N'paymentmethodcode:desc') THEN PaymentMethodCode END DESC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) IN (N'name:asc', N'paymentmethodname:asc') THEN PaymentMethodName END ASC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) IN (N'name:desc', N'paymentmethodname:desc') THEN PaymentMethodName END DESC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) NOT IN (N'code:desc', N'paymentmethodcode:desc', N'name:asc', N'paymentmethodname:asc', N'name:desc', N'paymentmethodname:desc') THEN DisplayOrder END ASC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) NOT IN (N'code:desc', N'paymentmethodcode:desc', N'name:asc', N'paymentmethodname:asc', N'name:desc', N'paymentmethodname:desc') THEN PaymentMethodName END ASC
    OFFSET @Offset ROWS FETCH NEXT @Size ROWS ONLY;

    SELECT COUNT(1)
    FROM dbo.PaymentMethods
    WHERE ISNULL(IsDeleted, 0) = 0
      AND (@Status IS NULL OR Status = @Status)
      AND
      (
          @SearchPattern IS NULL
          OR LOWER(PaymentMethodCode) LIKE @SearchPattern
          OR LOWER(PaymentMethodName) LIKE @SearchPattern
      );
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_BillingPromotions_PaymentMethods_Get
    @Id INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        Id,
        PaymentMethodCode,
        PaymentMethodName,
        RequiresReferenceNumber,
        IsOnline,
        DisplayOrder,
        Status,
        CreatedOnUtc,
        IsDeleted
    FROM dbo.PaymentMethods
    WHERE Id = @Id
      AND ISNULL(IsDeleted, 0) = 0;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_BillingPromotions_PaymentMethods_CodeExists
    @PaymentMethodCode NVARCHAR(50),
    @ExcludeId INT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT CONVERT(BIT, CASE WHEN EXISTS
    (
        SELECT 1
        FROM dbo.PaymentMethods
        WHERE ISNULL(IsDeleted, 0) = 0
          AND PaymentMethodCode = @PaymentMethodCode
          AND (@ExcludeId IS NULL OR Id <> @ExcludeId)
    )
    THEN 1 ELSE 0 END);
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_BillingPromotions_PaymentMethods_Create
    @Id INT = 0,
    @PaymentMethodCode NVARCHAR(50),
    @PaymentMethodName NVARCHAR(150),
    @RequiresReferenceNumber BIT,
    @IsOnline BIT,
    @DisplayOrder INT,
    @Status NVARCHAR(30),
    @CreatedOnUtc DATETIME2,
    @IsDeleted BIT = 0
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO dbo.PaymentMethods
    (
        PaymentMethodCode,
        PaymentMethodName,
        RequiresReferenceNumber,
        IsOnline,
        DisplayOrder,
        Status,
        CreatedOnUtc,
        IsDeleted
    )
    VALUES
    (
        @PaymentMethodCode,
        @PaymentMethodName,
        @RequiresReferenceNumber,
        @IsOnline,
        @DisplayOrder,
        @Status,
        @CreatedOnUtc,
        @IsDeleted
    );

    SELECT CONVERT(INT, SCOPE_IDENTITY());
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_BillingPromotions_PaymentMethods_Update
    @Id INT,
    @PaymentMethodCode NVARCHAR(50),
    @PaymentMethodName NVARCHAR(150),
    @RequiresReferenceNumber BIT,
    @IsOnline BIT,
    @DisplayOrder INT,
    @Status NVARCHAR(30),
    @CreatedOnUtc DATETIME2,
    @IsDeleted BIT = 0
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.PaymentMethods
    SET PaymentMethodCode = @PaymentMethodCode,
        PaymentMethodName = @PaymentMethodName,
        RequiresReferenceNumber = @RequiresReferenceNumber,
        IsOnline = @IsOnline,
        DisplayOrder = @DisplayOrder,
        Status = @Status,
        IsDeleted = @IsDeleted
    WHERE Id = @Id
      AND ISNULL(IsDeleted, 0) = 0;

    SELECT @@ROWCOUNT;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_BillingPromotions_PaymentMethods_Delete
    @Id INT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.PaymentMethods
    SET IsDeleted = 1,
        Status = N'Inactive'
    WHERE Id = @Id
      AND ISNULL(IsDeleted, 0) = 0;

    SELECT @@ROWCOUNT;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_BillingPromotions_PromoCodes_List
    @HotelId UNIQUEIDENTIFIER = NULL,
    @Search NVARCHAR(100) = NULL,
    @DiscountType NVARCHAR(40) = NULL,
    @Status NVARCHAR(30) = NULL,
    @Sort NVARCHAR(50) = NULL,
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
    IF NULLIF(LTRIM(RTRIM(@Search)), N'') IS NOT NULL
    BEGIN
        SET @SearchPattern = N'%' + LOWER(LTRIM(RTRIM(@Search))) + N'%';
    END;

    CREATE TABLE #FilteredPromoCodes
    (
        Id UNIQUEIDENTIFIER NOT NULL,
        HotelId UNIQUEIDENTIFIER NOT NULL,
        HotelName NVARCHAR(250) NOT NULL,
        Code NVARCHAR(80) NOT NULL,
        PromoName NVARCHAR(150) NOT NULL,
        Description NVARCHAR(MAX) NULL,
        DiscountType NVARCHAR(40) NOT NULL,
        DiscountValue DECIMAL(18, 2) NOT NULL,
        MinimumBookingAmount DECIMAL(18, 2) NULL,
        MaximumDiscountAmount DECIMAL(18, 2) NULL,
        ValidFrom DATETIME2 NOT NULL,
        ValidTo DATETIME2 NOT NULL,
        UsageLimit INT NULL,
        PerCustomerLimit INT NULL,
        UsedCount INT NOT NULL,
        IsPublic BIT NOT NULL,
        Status NVARCHAR(30) NOT NULL,
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2 NOT NULL,
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2 NULL,
        IsDeleted BIT NOT NULL,
        RowVersion VARBINARY(MAX) NULL
    );

    ;WITH claimHotels AS
    (
        SELECT TRY_CONVERT(UNIQUEIDENTIFIER, value) AS HotelId
        FROM STRING_SPLIT(COALESCE(@HotelAccessIdsCsv, N''), N',')
        WHERE TRY_CONVERT(UNIQUEIDENTIFIER, value) IS NOT NULL
    ),
    accessibleHotels AS
    (
        SELECT h.HotelId, h.Name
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
    )
    INSERT INTO #FilteredPromoCodes
    (
        Id,
        HotelId,
        HotelName,
        Code,
        PromoName,
        Description,
        DiscountType,
        DiscountValue,
        MinimumBookingAmount,
        MaximumDiscountAmount,
        ValidFrom,
        ValidTo,
        UsageLimit,
        PerCustomerLimit,
        UsedCount,
        IsPublic,
        Status,
        CreatedBy,
        CreatedOnUtc,
        ModifiedBy,
        ModifiedOnUtc,
        IsDeleted,
        RowVersion
    )
    SELECT
        pc.Id,
        pc.HotelId,
        h.Name AS HotelName,
        pc.Code,
        pc.PromoName,
        pc.Description,
        pc.DiscountType,
        pc.DiscountValue,
        pc.MinimumBookingAmount,
        pc.MaximumDiscountAmount,
        pc.ValidFrom,
        pc.ValidTo,
        pc.UsageLimit,
        pc.PerCustomerLimit,
        pc.UsedCount,
        pc.IsPublic,
        pc.Status,
        pc.CreatedBy,
        pc.CreatedOnUtc,
        pc.ModifiedBy,
        pc.ModifiedOnUtc,
        pc.IsDeleted,
        pc.RowVersion
    FROM dbo.PromoCodes pc
    INNER JOIN accessibleHotels h ON h.HotelId = pc.HotelId
    WHERE ISNULL(pc.IsDeleted, 0) = 0
      AND (@HotelId IS NULL OR pc.HotelId = @HotelId)
      AND (@DiscountType IS NULL OR pc.DiscountType = @DiscountType)
      AND (@Status IS NULL OR pc.Status = @Status)
      AND
      (
          @SearchPattern IS NULL
          OR LOWER(pc.Code) LIKE @SearchPattern
          OR LOWER(pc.PromoName) LIKE @SearchPattern
          OR LOWER(COALESCE(pc.Description, N'')) LIKE @SearchPattern
          OR LOWER(h.Name) LIKE @SearchPattern
      );

    SELECT *
    FROM #FilteredPromoCodes
    ORDER BY
        CASE WHEN LOWER(ISNULL(@Sort, N'')) IN (N'code:desc', N'promocode:desc') THEN Code END DESC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) IN (N'name:asc', N'promoname:asc') THEN PromoName END ASC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) IN (N'name:desc', N'promoname:desc') THEN PromoName END DESC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) IN (N'validto:desc') THEN ValidTo END DESC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) NOT IN (N'code:desc', N'promocode:desc', N'name:asc', N'promoname:asc', N'name:desc', N'promoname:desc', N'validto:desc') THEN HotelName END ASC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) NOT IN (N'code:desc', N'promocode:desc', N'name:asc', N'promoname:asc', N'name:desc', N'promoname:desc', N'validto:desc') THEN ValidFrom END ASC,
        CASE WHEN LOWER(ISNULL(@Sort, N'')) NOT IN (N'code:desc', N'promocode:desc', N'name:asc', N'promoname:asc', N'name:desc', N'promoname:desc', N'validto:desc') THEN Code END ASC
    OFFSET @Offset ROWS FETCH NEXT @Size ROWS ONLY;

    ;WITH pageIds AS
    (
        SELECT Id
        FROM #FilteredPromoCodes
        ORDER BY
            CASE WHEN LOWER(ISNULL(@Sort, N'')) IN (N'code:desc', N'promocode:desc') THEN Code END DESC,
            CASE WHEN LOWER(ISNULL(@Sort, N'')) IN (N'name:asc', N'promoname:asc') THEN PromoName END ASC,
            CASE WHEN LOWER(ISNULL(@Sort, N'')) IN (N'name:desc', N'promoname:desc') THEN PromoName END DESC,
            CASE WHEN LOWER(ISNULL(@Sort, N'')) IN (N'validto:desc') THEN ValidTo END DESC,
            CASE WHEN LOWER(ISNULL(@Sort, N'')) NOT IN (N'code:desc', N'promocode:desc', N'name:asc', N'promoname:asc', N'name:desc', N'promoname:desc', N'validto:desc') THEN HotelName END ASC,
            CASE WHEN LOWER(ISNULL(@Sort, N'')) NOT IN (N'code:desc', N'promocode:desc', N'name:asc', N'promoname:asc', N'name:desc', N'promoname:desc', N'validto:desc') THEN ValidFrom END ASC,
            CASE WHEN LOWER(ISNULL(@Sort, N'')) NOT IN (N'code:desc', N'promocode:desc', N'name:asc', N'promoname:asc', N'name:desc', N'promoname:desc', N'validto:desc') THEN Code END ASC
        OFFSET @Offset ROWS FETCH NEXT @Size ROWS ONLY
    )
    SELECT prt.PromoCodeId, prt.RoomTypeId AS AssignmentId
    FROM dbo.PromoCodeRoomTypes prt
    INNER JOIN pageIds p ON p.Id = prt.PromoCodeId;

    ;WITH pageIds AS
    (
        SELECT Id
        FROM #FilteredPromoCodes
        ORDER BY
            CASE WHEN LOWER(ISNULL(@Sort, N'')) IN (N'code:desc', N'promocode:desc') THEN Code END DESC,
            CASE WHEN LOWER(ISNULL(@Sort, N'')) IN (N'name:asc', N'promoname:asc') THEN PromoName END ASC,
            CASE WHEN LOWER(ISNULL(@Sort, N'')) IN (N'name:desc', N'promoname:desc') THEN PromoName END DESC,
            CASE WHEN LOWER(ISNULL(@Sort, N'')) IN (N'validto:desc') THEN ValidTo END DESC,
            CASE WHEN LOWER(ISNULL(@Sort, N'')) NOT IN (N'code:desc', N'promocode:desc', N'name:asc', N'promoname:asc', N'name:desc', N'promoname:desc', N'validto:desc') THEN HotelName END ASC,
            CASE WHEN LOWER(ISNULL(@Sort, N'')) NOT IN (N'code:desc', N'promocode:desc', N'name:asc', N'promoname:asc', N'name:desc', N'promoname:desc', N'validto:desc') THEN ValidFrom END ASC,
            CASE WHEN LOWER(ISNULL(@Sort, N'')) NOT IN (N'code:desc', N'promocode:desc', N'name:asc', N'promoname:asc', N'name:desc', N'promoname:desc', N'validto:desc') THEN Code END ASC
        OFFSET @Offset ROWS FETCH NEXT @Size ROWS ONLY
    )
    SELECT prp.PromoCodeId, prp.RatePlanId AS AssignmentId
    FROM dbo.PromoCodeRatePlans prp
    INNER JOIN pageIds p ON p.Id = prp.PromoCodeId;

    SELECT COUNT(1)
    FROM #FilteredPromoCodes;
END;
GO
