SELECT
    h.HotelId,
    h.HotelName AS Name,
    COUNT(DISTINCT b.BookingId)                                                     AS TotalBookings,
    ISNULL(SUM(CASE WHEN b.Status = 'Confirmed' THEN b.TotalAmount END), 0)         AS TotalRevenue,
    ISNULL(AVG(CAST(CASE WHEN ra.IsBooked = 0 THEN 1.0 ELSE 0.0 END AS FLOAT)), 0) AS OccupancyLast30Days
FROM Hotels h
LEFT JOIN Bookings b ON b.HotelId = h.HotelId
LEFT JOIN RoomTypes rt ON rt.HotelId = h.HotelId
LEFT JOIN Rooms r      ON r.RoomTypeId = rt.RoomTypeId
LEFT JOIN RoomAvailability ra
       ON ra.RoomId = r.RoomId AND ra.[Date] >= @Since
WHERE h.OwnerId = @OwnerId
GROUP BY h.HotelId, h.HotelName;
