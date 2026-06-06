CREATE OR ALTER PROCEDURE dbo.sp_Availability_Search_DataGet
    @HotelId UNIQUEIDENTIFIER,
    @CheckInDate DATE,
    @CheckoutDate DATE,
    @RoomTypeId UNIQUEIDENTIFIER = NULL,
    @RatePlanId UNIQUEIDENTIFIER = NULL,
    @PromoCode NVARCHAR(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @NormalizedPromo NVARCHAR(100) = UPPER(LTRIM(RTRIM(COALESCE(@PromoCode, N''))));
    DECLARE @PromoId UNIQUEIDENTIFIER = NULL;

    SELECT TOP (1) @PromoId = Id
    FROM dbo.PromoCodes
    WHERE HotelId = @HotelId
      AND UPPER(PromoCode) = @NormalizedPromo
      AND ISNULL(IsDeleted, 0) = 0;

    SELECT TOP (1)
        HotelId,
        OwnerId,
        HotelCode,
        HotelName AS [Name],
        LegalName,
        PropertyTypeId,
        [Description],
        StarRating,
        EstablishedYear,
        DefaultCurrencyCode,
        TimeZoneId,
        DefaultLanguageCode,
        [Status],
        IsDefaultHotel,
        DisplayOrder,
        Remarks,
        IsActive,
        CreatedOnUtc AS CreatedAt,
        CreatedBy,
        ModifiedBy,
        ModifiedOnUtc,
        IsDeleted,
        DeletedBy,
        DeletedOnUtc
    FROM dbo.Hotels
    WHERE HotelId = @HotelId;

    SELECT TOP (1) *
    FROM dbo.HotelOperationalSettings
    WHERE HotelId = @HotelId;

    SELECT TOP (1) *
    FROM dbo.HotelBookingPolicySettings
    WHERE HotelId = @HotelId;

    SELECT *
    FROM dbo.RoomTypes
    WHERE HotelId = @HotelId
      AND (@RoomTypeId IS NULL OR RoomTypeId = @RoomTypeId);

    SELECT *
    FROM dbo.RatePlans
    WHERE HotelId = @HotelId
      AND (@RatePlanId IS NULL OR Id = @RatePlanId);

    SELECT *
    FROM dbo.RoomInventories
    WHERE HotelId = @HotelId
      AND InventoryDate >= @CheckInDate
      AND InventoryDate < @CheckoutDate
      AND (@RoomTypeId IS NULL OR RoomTypeId = @RoomTypeId);

    SELECT *
    FROM dbo.RoomRateCalendars
    WHERE HotelId = @HotelId
      AND RateDate >= @CheckInDate
      AND RateDate < @CheckoutDate
      AND (@RoomTypeId IS NULL OR RoomTypeId = @RoomTypeId)
      AND (@RatePlanId IS NULL OR RatePlanId = @RatePlanId);

    SELECT *
    FROM dbo.TaxProfiles;

    SELECT
        Id,
        HotelId,
        PromoCode AS Code,
        PromoName,
        [Description],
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
        [Status],
        CreatedBy,
        CreatedOnUtc,
        ModifiedBy,
        ModifiedOnUtc,
        IsDeleted
    FROM dbo.PromoCodes
    WHERE Id = @PromoId;

    SELECT PromoCodeId, HotelId, RoomTypeId
    FROM dbo.PromoCodeRoomTypes
    WHERE PromoCodeId = @PromoId;

    SELECT PromoCodeId, HotelId, RatePlanId
    FROM dbo.PromoCodeRatePlans
    WHERE PromoCodeId = @PromoId;

    SELECT *
    FROM dbo.CancellationPolicies;
END;
GO
