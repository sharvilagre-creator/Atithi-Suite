SELECT
    h.HotelId,
    h.HotelName AS Name,
    ha.City,
    h.StarRating,
    rt.RoomTypeId,
    rt.Name          AS RoomTypeName,
    rt.BasePrice,
    COUNT(r.RoomId)  AS AvailableCount
FROM Hotels h
INNER JOIN HotelAddresses ha ON ha.HotelId  = h.HotelId AND ha.IsPrimary = 1 AND ha.IsDeleted = 0
INNER JOIN RoomTypes rt      ON rt.HotelId  = h.HotelId AND rt.IsActive = 1
INNER JOIN Rooms r           ON r.RoomTypeId = rt.RoomTypeId AND r.IsActive = 1
WHERE h.IsActive = 1
  AND LOWER(ha.City) = LOWER(@City)
  AND rt.MaxAdults >= @Adults
  AND NOT EXISTS (
      SELECT 1 FROM RoomAvailability ra
      WHERE ra.RoomId   = r.RoomId
        AND ra.[Date]  >= @CheckIn
        AND ra.[Date]  <  @CheckOut
        AND ra.IsBooked = 1
  )
GROUP BY h.HotelId, h.HotelName, ha.City, h.StarRating,
         rt.RoomTypeId, rt.Name, rt.BasePrice
HAVING COUNT(r.RoomId) >= @RoomCount;
