CREATE OR ALTER PROCEDURE dbo.sp_BookingQuote_Quote_DataGet
    @HotelId UNIQUEIDENTIFIER,
    @RoomTypeId UNIQUEIDENTIFIER,
    @RatePlanId UNIQUEIDENTIFIER,
    @CheckInDate DATE,
    @CheckoutDate DATE,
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

    SELECT TOP (1) *
    FROM dbo.HotelBillingSettings
    WHERE HotelId = @HotelId;

    SELECT TOP (1) *
    FROM dbo.RoomTypes
    WHERE HotelId = @HotelId
      AND RoomTypeId = @RoomTypeId;

    SELECT TOP (1) *
    FROM dbo.RatePlans
    WHERE HotelId = @HotelId
      AND Id = @RatePlanId;

    SELECT *
    FROM dbo.RoomRateCalendars
    WHERE HotelId = @HotelId
      AND RoomTypeId = @RoomTypeId
      AND RatePlanId = @RatePlanId
      AND RateDate >= @CheckInDate
      AND RateDate < @CheckoutDate;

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
