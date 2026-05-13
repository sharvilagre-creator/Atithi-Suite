SELECT
    (SELECT COUNT(*) FROM Users WHERE IsActive = 1)                       AS TotalUsers,
    (SELECT COUNT(*) FROM Hotels WHERE IsActive = 1)                      AS TotalActiveHotels,
    (SELECT COUNT(*) FROM Bookings)                                        AS TotalBookings,
    (SELECT ISNULL(SUM(TotalAmount), 0) FROM Bookings WHERE BookingStatus = 'Confirmed') AS TotalRevenue;
