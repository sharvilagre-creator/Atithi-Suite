/*
    Public customer website demo seed for the Sai Dwarka Ashirwad booking flow.
    This script is idempotent and only inserts missing public-facing hotel,
    room, rate, inventory, media, and amenity rows required by:

      GET  /api/v1/public/hotels
      POST /api/v1/public/availability/search

    Target database: AtithiSuite_V1
*/

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_WARNINGS ON;
SET ANSI_PADDING ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET ARITHABORT ON;
SET NUMERIC_ROUNDABORT OFF;
SET NOCOUNT ON;

DECLARE @OwnerId uniqueidentifier = '22222222-2222-2222-2222-222222222222';
DECLARE @CreatedBy uniqueidentifier = @OwnerId;
DECLARE @HotelId uniqueidentifier = 'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb';
DECLARE @RatePlanId uniqueidentifier = 'bbbbbbbb-1000-0000-0000-000000000001';
DECLARE @StartDate date = CONVERT(date, SYSUTCDATETIME());
DECLARE @EndDate date = DATEADD(day, 365, @StartDate);

IF NOT EXISTS (SELECT 1 FROM dbo.Hotels WHERE HotelId = @HotelId)
BEGIN
    INSERT INTO dbo.Hotels
    (
        HotelId, OwnerId, HotelCode, HotelName, LegalName, PropertyTypeId, Description,
        StarRating, EstablishedYear, DefaultCurrencyCode, TimeZoneId, DefaultLanguageCode,
        Status, IsDefaultHotel, DisplayOrder, Remarks, IsActive, CreatedOnUtc, CreatedBy,
        IsDeleted
    )
    VALUES
    (
        @HotelId, @OwnerId, N'SDA-MUM', N'Sai Dwarka Ashirwad',
        N'Sai Dwarka Ashirwad Hospitality', NULL,
        N'Premium Juhu Beach Mumbai stay with ocean-side dining, warm service, and guest-friendly online booking.',
        5, 1962, N'INR', NULL, N'en-IN', N'Active', 0, 2,
        N'Public customer website seed', 1, SYSUTCDATETIME(), @CreatedBy, 0
    );
END;

IF NOT EXISTS (SELECT 1 FROM dbo.HotelAddresses WHERE Id = 'bbbbbbbb-0000-0000-0000-000000000001')
BEGIN
    INSERT INTO dbo.HotelAddresses
    (
        Id, HotelId, AddressType, AddressLine1, AddressLine2, Landmark, City, State, Country,
        PostalCode, Latitude, Longitude, MapUrl, IsPrimary, Status, CreatedBy, CreatedOnUtc, IsDeleted
    )
    VALUES
    (
        'bbbbbbbb-0000-0000-0000-000000000001', @HotelId, N'Physical',
        N'39 Juhu Beach', N'Juhu', N'Juhu Beach', N'Mumbai', N'Maharashtra', N'India',
        N'400049', 19.088300, 72.826600, NULL, 1, N'Active', @CreatedBy, SYSUTCDATETIME(), 0
    );
END;

IF NOT EXISTS (SELECT 1 FROM dbo.HotelOperationalSettings WHERE HotelId = @HotelId)
BEGIN
    INSERT INTO dbo.HotelOperationalSettings
    (
        Id, HotelId, DefaultCheckInTime, DefaultCheckoutTime, EarlyCheckInAllowed, LateCheckoutAllowed,
        MinimumBookingNights, MaximumBookingNights, AdvanceBookingDays, SameDayBookingAllowed,
        AutoRoomAssignment, OverbookingAllowed, HousekeepingRequiredBeforeCheckIn,
        DefaultRoomStatusOnCheckout, Status, CreatedBy, CreatedOnUtc
    )
    VALUES
    (
        'bbbbbbbb-0000-0000-0000-000000000002', @HotelId, '14:00', '11:00',
        1, 1, 1, 30, 365, 0, 0, 0, 1, N'Dirty', N'Active', @CreatedBy, SYSUTCDATETIME()
    );
END;

IF NOT EXISTS (SELECT 1 FROM dbo.HotelBillingSettings WHERE HotelId = @HotelId)
BEGIN
    INSERT INTO dbo.HotelBillingSettings
    (
        Id, HotelId, DefaultPaymentMethodId, TaxApplicable, DefaultTaxProfileId,
        AdvancePaymentRequired, DefaultAdvancePercentage, AllowPayAtHotel, AllowOnlinePayment,
        AllowPartialPayment, InvoiceFooterText, ReceiptFooterText, Status, CreatedBy, CreatedOnUtc
    )
    VALUES
    (
        'bbbbbbbb-0000-0000-0000-000000000003', @HotelId, NULL, 0, NULL,
        0, 0, 1, 1, 1, N'Thank you for staying with Sai Dwarka Ashirwad.',
        N'Thank you.', N'Active', @CreatedBy, SYSUTCDATETIME()
    );
END;

INSERT INTO dbo.HotelNumberSequences
(
    HotelId, SequenceType, Prefix, Suffix, StartingNumber, CurrentNumber,
    NumberLength, ResetFrequency, LastResetDate, FormatPreview, Status, CreatedBy, CreatedOnUtc
)
SELECT
    @HotelId, v.SequenceType, v.Prefix, NULL, 1, 100, 6,
    v.ResetFrequency, v.LastResetDate, v.FormatPreview, N'Active', @CreatedBy, SYSUTCDATETIME()
FROM
(
    VALUES
        (N'Booking', N'BK-',  N'Yearly', CONVERT(date, '2026-01-01'), N'BK-2026-000100'),
        (N'Guest',   N'GST-', N'Never',  CONVERT(date, NULL),         N'GST-000100'),
        (N'Invoice', N'INV-', N'Yearly', CONVERT(date, '2026-01-01'), N'INV-2026-000100'),
        (N'Receipt', N'RCT-', N'Yearly', CONVERT(date, '2026-01-01'), N'RCT-2026-000100')
) AS v(SequenceType, Prefix, ResetFrequency, LastResetDate, FormatPreview)
WHERE NOT EXISTS
(
    SELECT 1
    FROM dbo.HotelNumberSequences existing
    WHERE existing.HotelId = @HotelId
      AND existing.SequenceType = v.SequenceType
);

DECLARE @RoomTypes TABLE
(
    RoomTypeId uniqueidentifier NOT NULL PRIMARY KEY,
    Code nvarchar(30) NOT NULL,
    Name nvarchar(100) NOT NULL,
    Description nvarchar(1000) NOT NULL,
    MaxAdults tinyint NOT NULL,
    MaxChildren tinyint NOT NULL,
    MaxOccupancy int NOT NULL,
    BaseRate decimal(18, 2) NOT NULL,
    AvailableRooms int NOT NULL,
    DisplayOrder int NOT NULL,
    ImageUrl nvarchar(1000) NOT NULL
);

INSERT INTO @RoomTypes
VALUES
('bbbbbbbb-0000-0000-0000-000000000101', N'DLX', N'Deluxe Room', N'260 sq. ft. city and garden-facing comfort designed for unhurried business and leisure stays.', 2, 1, 2, 9800, 4, 1, N'https://images.unsplash.com/photo-1590490359683-658d3d23f972?auto=format&fit=crop&w=1200&q=82'),
('bbbbbbbb-0000-0000-0000-000000000102', N'PRM', N'Premier Room', N'Elegant 330 sq. ft. rooms with upgraded lounge seating and partial sea or pool views.', 3, 1, 3, 12800, 4, 2, N'https://images.unsplash.com/photo-1590490360182-c33d57733427?auto=format&fit=crop&w=1200&q=82'),
('bbbbbbbb-0000-0000-0000-000000000103', N'OVS', N'Ocean View Suite', N'A generous 580 sq. ft. suite with separate living area, balcony, and uninterrupted sea mood.', 3, 1, 3, 22000, 2, 3, N'https://images.unsplash.com/photo-1582719478250-c89cae4dc85b?auto=format&fit=crop&w=1200&q=82'),
('bbbbbbbb-0000-0000-0000-000000000104', N'PRS', N'Presidential Suite', N'A 920 sq. ft. signature suite with dining space, butler-style service cues, and premium privacy.', 4, 2, 4, 42000, 1, 4, N'https://images.unsplash.com/photo-1578683010236-d716f9a3f461?auto=format&fit=crop&w=1200&q=82');

INSERT INTO dbo.RoomTypes
(
    RoomTypeId, HotelId, Name, MaxAdults, MaxChildren, BasePrice, IsActive,
    RoomTypeCode, RoomTypeName, Description, BaseOccupancy, MaxOccupancy, BaseRate,
    DisplayOrder, Status, CreatedBy, CreatedOnUtc, IsDeleted
)
SELECT
    rt.RoomTypeId, @HotelId, rt.Name, rt.MaxAdults, rt.MaxChildren, rt.BaseRate, 1,
    rt.Code, rt.Name, rt.Description, 2, rt.MaxOccupancy, rt.BaseRate,
    rt.DisplayOrder, N'Active', @CreatedBy, SYSUTCDATETIME(), 0
FROM @RoomTypes rt
WHERE NOT EXISTS (SELECT 1 FROM dbo.RoomTypes existing WHERE existing.RoomTypeId = rt.RoomTypeId);

IF NOT EXISTS (SELECT 1 FROM dbo.RatePlans WHERE Id = @RatePlanId)
BEGIN
    INSERT INTO dbo.RatePlans
    (
        Id, HotelId, RatePlanCode, RatePlanName, Description, MealPlanId,
        CancellationPolicyId, NoShowPolicyId, IsRefundable, PayAtHotelAllowed,
        OnlinePaymentRequired, MinimumStayNights, MaximumStayNights, DisplayOrder,
        Status, CreatedBy, CreatedOnUtc, IsDeleted
    )
    VALUES
    (
        @RatePlanId, @HotelId, N'PUBLIC-FLEX', N'Flexible Web Rate',
        N'Public website flexible rate with pay-at-hotel support.', NULL, NULL, NULL,
        1, 1, 0, 1, 30, 1, N'Active', @CreatedBy, SYSUTCDATETIME(), 0
    );
END;

DECLARE @RoomRows TABLE
(
    RoomId uniqueidentifier NOT NULL PRIMARY KEY,
    RoomTypeId uniqueidentifier NOT NULL,
    RoomNumber nvarchar(20) NOT NULL,
    DisplayName nvarchar(100) NOT NULL,
    BedTypeCode nvarchar(30) NOT NULL,
    AreaSqFt decimal(18, 2) NOT NULL,
    DisplayOrder int NOT NULL,
    ImageUrl nvarchar(1000) NOT NULL
);

INSERT INTO @RoomRows
SELECT
    CASE rt.Code
        WHEN N'DLX' THEN 'bbbbbbbb-0000-0000-0000-000000000201'
        WHEN N'PRM' THEN 'bbbbbbbb-0000-0000-0000-000000000202'
        WHEN N'OVS' THEN 'bbbbbbbb-0000-0000-0000-000000000203'
        ELSE 'bbbbbbbb-0000-0000-0000-000000000204'
    END,
    rt.RoomTypeId,
    CASE rt.Code WHEN N'DLX' THEN N'501' WHEN N'PRM' THEN N'601' WHEN N'OVS' THEN N'701' ELSE N'801' END,
    rt.Name,
    CASE rt.Code WHEN N'PRM' THEN N'KING_SOFA' ELSE N'KING' END,
    CASE rt.Code WHEN N'DLX' THEN 260 WHEN N'PRM' THEN 330 WHEN N'OVS' THEN 580 ELSE 920 END,
    rt.DisplayOrder,
    rt.ImageUrl
FROM @RoomTypes rt;

INSERT INTO dbo.Rooms
(
    RoomId, RoomTypeId, RoomNumber, Floor, IsActive, HotelId, BuildingId, FloorId,
    RoomName, RoomDisplayName, RoomDescription, BedTypeId, RoomViewTypeId,
    AreaSqFt, SmokingAllowed, ExtraBedAllowed, MaxExtraBeds, OccupancyStatus,
    HousekeepingStatus, MaintenanceStatus, OperationalStatus, IsAvailableForBooking,
    IsFeatured, DisplayOrder, Remarks, CreatedBy, CreatedOnUtc, IsDeleted
)
SELECT
    r.RoomId, r.RoomTypeId, r.RoomNumber, NULL, 1, @HotelId, NULL, NULL,
    r.DisplayName, r.DisplayName, rt.Description, bt.Id, NULL,
    r.AreaSqFt, 0, 1, 1, N'Vacant', N'Clean', N'None', N'Active', 1,
    1, r.DisplayOrder, N'Public customer website seed room', @CreatedBy, SYSUTCDATETIME(), 0
FROM @RoomRows r
INNER JOIN @RoomTypes rt ON rt.RoomTypeId = r.RoomTypeId
INNER JOIN dbo.BedTypes bt ON bt.BedTypeCode = r.BedTypeCode AND ISNULL(bt.IsDeleted, 0) = 0
WHERE NOT EXISTS (SELECT 1 FROM dbo.Rooms existing WHERE existing.RoomId = r.RoomId);

UPDATE room
SET
    BedTypeId = bt.Id,
    ModifiedBy = @CreatedBy,
    ModifiedOnUtc = SYSUTCDATETIME()
FROM dbo.Rooms room
INNER JOIN @RoomRows seededRoom ON seededRoom.RoomId = room.RoomId
INNER JOIN dbo.BedTypes bt ON bt.BedTypeCode = seededRoom.BedTypeCode AND ISNULL(bt.IsDeleted, 0) = 0
WHERE room.HotelId = @HotelId
  AND room.BedTypeId IS NULL
  AND ISNULL(room.IsDeleted, 0) = 0;

IF NOT EXISTS (SELECT 1 FROM dbo.HotelMediaAssets WHERE Id = 'bbbbbbbb-0000-0000-0000-000000000301')
BEGIN
    INSERT INTO dbo.HotelMediaAssets
    (
        Id, HotelId, AssetType, FileName, FileUrl, ContentType, AltText,
        DisplayOrder, IsPrimary, Status, CreatedBy, CreatedOnUtc, IsDeleted
    )
    VALUES
    (
        'bbbbbbbb-0000-0000-0000-000000000301', @HotelId, N'Image', N'sai-dwarka-ashirwad.jpg',
        N'https://images.unsplash.com/photo-1566073771259-6a8506099945?auto=format&fit=crop&w=2400&q=88',
        N'image/jpeg', N'Sai Dwarka Ashirwad beachfront hotel', 1, 1, N'Active',
        @CreatedBy, SYSUTCDATETIME(), 0
    );
END;

INSERT INTO dbo.RoomMediaAssets
(
    Id, RoomId, HotelId, AssetType, FileName, FileUrl, ContentType, AltText,
    DisplayOrder, IsPrimary, Status, CreatedBy, CreatedOnUtc, IsDeleted
)
SELECT
    CASE r.RoomNumber
        WHEN N'501' THEN 'bbbbbbbb-0000-0000-0000-000000000401'
        WHEN N'601' THEN 'bbbbbbbb-0000-0000-0000-000000000402'
        WHEN N'701' THEN 'bbbbbbbb-0000-0000-0000-000000000403'
        ELSE 'bbbbbbbb-0000-0000-0000-000000000404'
    END,
    r.RoomId, @HotelId, N'Image', CONCAT(r.RoomNumber, N'.jpg'), r.ImageUrl, N'image/jpeg',
    r.DisplayName, 1, 1, N'Active', @CreatedBy, SYSUTCDATETIME(), 0
FROM @RoomRows r
WHERE NOT EXISTS (
    SELECT 1
    FROM dbo.RoomMediaAssets existing
    WHERE existing.RoomId = r.RoomId AND existing.IsPrimary = 1 AND ISNULL(existing.IsDeleted, 0) = 0
);

IF NOT EXISTS (SELECT 1 FROM dbo.Amenities WHERE AmenityCode = N'PUBLIC_WIFI')
    INSERT INTO dbo.Amenities (AmenityCode, AmenityName, AmenityCategoryId, AmenityLevel, Icon, Description, IsChargeable, DefaultChargeAmount, DisplayOrder, Status, CreatedBy, CreatedOnUtc, IsDeleted)
    VALUES (N'PUBLIC_WIFI', N'Wi-Fi', NULL, N'Both', N'wifi', N'High-speed connectivity across rooms and public spaces.', 0, NULL, 10, N'Active', @CreatedBy, SYSUTCDATETIME(), 0);

IF NOT EXISTS (SELECT 1 FROM dbo.Amenities WHERE AmenityCode = N'PUBLIC_BREAKFAST')
    INSERT INTO dbo.Amenities (AmenityCode, AmenityName, AmenityCategoryId, AmenityLevel, Icon, Description, IsChargeable, DefaultChargeAmount, DisplayOrder, Status, CreatedBy, CreatedOnUtc, IsDeleted)
    VALUES (N'PUBLIC_BREAKFAST', N'Breakfast included', NULL, N'RoomType', N'coffee', N'Breakfast included on eligible rates.', 0, NULL, 20, N'Active', @CreatedBy, SYSUTCDATETIME(), 0);

IF NOT EXISTS (SELECT 1 FROM dbo.Amenities WHERE AmenityCode = N'PUBLIC_BEACH')
    INSERT INTO dbo.Amenities (AmenityCode, AmenityName, AmenityCategoryId, AmenityLevel, Icon, Description, IsChargeable, DefaultChargeAmount, DisplayOrder, Status, CreatedBy, CreatedOnUtc, IsDeleted)
    VALUES (N'PUBLIC_BEACH', N'Beach access', NULL, N'Hotel', N'waves', N'Direct access to Juhu Beach.', 0, NULL, 30, N'Active', @CreatedBy, SYSUTCDATETIME(), 0);

DECLARE @WifiAmenityId int = (SELECT TOP (1) Id FROM dbo.Amenities WHERE AmenityCode = N'PUBLIC_WIFI');
DECLARE @BreakfastAmenityId int = (SELECT TOP (1) Id FROM dbo.Amenities WHERE AmenityCode = N'PUBLIC_BREAKFAST');
DECLARE @BeachAmenityId int = (SELECT TOP (1) Id FROM dbo.Amenities WHERE AmenityCode = N'PUBLIC_BEACH');

INSERT INTO dbo.HotelAmenities
(
    Id, HotelId, AmenityId, IsAvailable, IsFree, ChargeAmount, Description,
    DisplayOrder, Status, CreatedBy, CreatedOnUtc, IsDeleted
)
SELECT NEWID(), @HotelId, v.AmenityId, 1, 1, NULL, NULL, v.DisplayOrder, N'Active', @CreatedBy, SYSUTCDATETIME(), 0
FROM (VALUES (@WifiAmenityId, 1), (@BeachAmenityId, 2)) v(AmenityId, DisplayOrder)
WHERE v.AmenityId IS NOT NULL
  AND NOT EXISTS (
        SELECT 1 FROM dbo.HotelAmenities existing
        WHERE existing.HotelId = @HotelId AND existing.AmenityId = v.AmenityId AND ISNULL(existing.IsDeleted, 0) = 0
  );

INSERT INTO dbo.RoomTypeAmenities
(
    Id, RoomTypeId, AmenityId, IsAvailable, IsFree, ChargeAmount, Description,
    DisplayOrder, Status, CreatedBy, CreatedOnUtc, IsDeleted
)
SELECT NEWID(), rt.RoomTypeId, v.AmenityId, 1, 1, NULL, NULL, v.DisplayOrder, N'Active', @CreatedBy, SYSUTCDATETIME(), 0
FROM @RoomTypes rt
CROSS JOIN (VALUES (@WifiAmenityId, 1), (@BreakfastAmenityId, 2)) v(AmenityId, DisplayOrder)
WHERE v.AmenityId IS NOT NULL
  AND NOT EXISTS (
        SELECT 1 FROM dbo.RoomTypeAmenities existing
        WHERE existing.RoomTypeId = rt.RoomTypeId AND existing.AmenityId = v.AmenityId AND ISNULL(existing.IsDeleted, 0) = 0
  );

;WITH Dates AS
(
    SELECT @StartDate AS StayDate
    UNION ALL
    SELECT DATEADD(day, 1, StayDate)
    FROM Dates
    WHERE StayDate < @EndDate
)
INSERT INTO dbo.RoomInventories
(
    Id, HotelId, RoomTypeId, InventoryDate, TotalRooms, BookedRooms, BlockedRooms,
    StopSell, Status, CreatedBy, CreatedOnUtc, Remarks
)
SELECT
    NEWID(), @HotelId, rt.RoomTypeId, d.StayDate, rt.AvailableRooms, 0, 0,
    0, N'Active', @CreatedBy, SYSUTCDATETIME(), N'Public web seed'
FROM @RoomTypes rt
CROSS JOIN Dates d
WHERE NOT EXISTS (
    SELECT 1
    FROM dbo.RoomInventories existing
    WHERE existing.HotelId = @HotelId
      AND existing.RoomTypeId = rt.RoomTypeId
      AND existing.InventoryDate = d.StayDate
)
OPTION (MAXRECURSION 0);

;WITH Dates AS
(
    SELECT @StartDate AS StayDate
    UNION ALL
    SELECT DATEADD(day, 1, StayDate)
    FROM Dates
    WHERE StayDate < @EndDate
)
INSERT INTO dbo.RoomRateCalendars
(
    Id, HotelId, RoomTypeId, RatePlanId, RateDate, BaseRate, ExtraAdultRate,
    ExtraChildRate, ExtraBedRate, MinimumStayNights, MaximumStayNights, StopSell,
    TaxProfileId, Status, CreatedBy, CreatedOnUtc
)
SELECT
    NEWID(), @HotelId, rt.RoomTypeId, @RatePlanId, d.StayDate, rt.BaseRate,
    1500, 900, 1200, 1, 30, 0, NULL, N'Active', @CreatedBy, SYSUTCDATETIME()
FROM @RoomTypes rt
CROSS JOIN Dates d
WHERE NOT EXISTS (
    SELECT 1
    FROM dbo.RoomRateCalendars existing
    WHERE existing.HotelId = @HotelId
      AND existing.RoomTypeId = rt.RoomTypeId
      AND existing.RatePlanId = @RatePlanId
      AND existing.RateDate = d.StayDate
)
OPTION (MAXRECURSION 0);

SELECT
    h.HotelId,
    h.HotelName,
    a.City,
    COUNT(DISTINCT rt.RoomTypeId) AS RoomTypes,
    COUNT(DISTINCT ri.InventoryDate) AS InventoryDates
FROM dbo.Hotels h
LEFT JOIN dbo.HotelAddresses a ON a.HotelId = h.HotelId AND a.IsPrimary = 1 AND ISNULL(a.IsDeleted, 0) = 0
LEFT JOIN dbo.RoomTypes rt ON rt.HotelId = h.HotelId AND ISNULL(rt.IsDeleted, 0) = 0
LEFT JOIN dbo.RoomInventories ri ON ri.HotelId = h.HotelId AND ri.InventoryDate >= @StartDate AND ri.InventoryDate <= @EndDate
WHERE h.HotelId = @HotelId
GROUP BY h.HotelId, h.HotelName, a.City;
