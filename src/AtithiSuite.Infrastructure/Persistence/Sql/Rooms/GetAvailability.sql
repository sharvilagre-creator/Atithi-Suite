SELECT
    FORMAT([Date], 'yyyy-MM-dd') AS [Date],
    CASE
        WHEN IsBooked = 1 THEN 'booked'
        ELSE 'available'
    END AS Status
FROM RoomAvailability
WHERE RoomId = @RoomId
  AND [Date] >= @Start
  AND [Date] <  @End
ORDER BY [Date];
