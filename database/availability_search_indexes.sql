-- Availability Search supporting indexes.
-- Apply through the project's database migration process when targeting SQL Server.

IF NOT EXISTS (
    SELECT 1
    FROM sys.indexes
    WHERE name = 'IX_RoomInventories_AvailabilitySearch'
      AND object_id = OBJECT_ID('dbo.RoomInventories')
)
BEGIN
    CREATE INDEX IX_RoomInventories_AvailabilitySearch
    ON dbo.RoomInventories (HotelId, RoomTypeId, InventoryDate, Status, StopSell)
    INCLUDE (TotalRooms, BookedRooms, BlockedRooms);
END;

IF NOT EXISTS (
    SELECT 1
    FROM sys.indexes
    WHERE name = 'IX_RoomRateCalendars_AvailabilitySearch'
      AND object_id = OBJECT_ID('dbo.RoomRateCalendars')
)
BEGIN
    CREATE INDEX IX_RoomRateCalendars_AvailabilitySearch
    ON dbo.RoomRateCalendars (HotelId, RoomTypeId, RatePlanId, RateDate, Status, StopSell)
    INCLUDE (BaseRate, TaxProfileId, MinimumStayNights, MaximumStayNights);
END;

IF NOT EXISTS (
    SELECT 1
    FROM sys.indexes
    WHERE name = 'IX_PromoCodes_AvailabilitySearch'
      AND object_id = OBJECT_ID('dbo.PromoCodes')
)
BEGIN
    CREATE INDEX IX_PromoCodes_AvailabilitySearch
    ON dbo.PromoCodes (HotelId, PromoCode, Status, IsDeleted, ValidFrom, ValidTo)
    INCLUDE (DiscountType, DiscountValue, MinimumBookingAmount, MaximumDiscountAmount, UsageLimit, UsedCount, IsPublic);
END;
