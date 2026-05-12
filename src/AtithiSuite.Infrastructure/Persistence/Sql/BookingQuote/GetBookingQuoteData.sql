-- Booking Quote read model support
-- EF Core composes this data today. Keep these access paths indexed in the database.

SELECT *
FROM RoomRateCalendar
WHERE HotelId = @HotelId
  AND RoomTypeId = @RoomTypeId
  AND RatePlanId = @RatePlanId
  AND RateDate >= @CheckInDate
  AND RateDate < @CheckoutDate
  AND Status = 'Active'
  AND StopSell = 0;

SELECT *
FROM PromoCodes
WHERE HotelId = @HotelId
  AND UPPER(Code) = UPPER(@PromoCode)
  AND IsDeleted = 0;
