CREATE OR ALTER PROCEDURE dbo.sp_Booking_Bookings_Get
    @BookingId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    CREATE TABLE #BookingIds (BookingId UNIQUEIDENTIFIER NOT NULL PRIMARY KEY);
    INSERT INTO #BookingIds (BookingId)
    SELECT BookingId
    FROM dbo.Bookings
    WHERE BookingId = @BookingId;

    SELECT BookingId, HotelId, UserId, CheckInDate, CheckOutDate, BookingStatus, BaseAmount, GstAmount, TotalAmount, CreatedAt
    FROM dbo.Bookings
    WHERE BookingId IN (SELECT BookingId FROM #BookingIds);

    EXEC dbo.sp_Booking_Bookings_ReadGraphRemainder;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_Booking_Bookings_ListByCustomer
    @CustomerId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    CREATE TABLE #BookingIds (BookingId UNIQUEIDENTIFIER NOT NULL PRIMARY KEY);
    INSERT INTO #BookingIds (BookingId)
    SELECT BookingId
    FROM dbo.Bookings
    WHERE UserId = @CustomerId;

    SELECT BookingId, HotelId, UserId, CheckInDate, CheckOutDate, BookingStatus, BaseAmount, GstAmount, TotalAmount, CreatedAt
    FROM dbo.Bookings
    WHERE BookingId IN (SELECT BookingId FROM #BookingIds)
    ORDER BY CreatedAt DESC;

    EXEC dbo.sp_Booking_Bookings_ReadGraphRemainder;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_Booking_Bookings_ListByHotel
    @HotelId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    CREATE TABLE #BookingIds (BookingId UNIQUEIDENTIFIER NOT NULL PRIMARY KEY);
    INSERT INTO #BookingIds (BookingId)
    SELECT BookingId
    FROM dbo.Bookings
    WHERE HotelId = @HotelId;

    SELECT BookingId, HotelId, UserId, CheckInDate, CheckOutDate, BookingStatus, BaseAmount, GstAmount, TotalAmount, CreatedAt
    FROM dbo.Bookings
    WHERE BookingId IN (SELECT BookingId FROM #BookingIds)
    ORDER BY CreatedAt DESC;

    EXEC dbo.sp_Booking_Bookings_ReadGraphRemainder;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_Booking_Bookings_ReadGraphRemainder
AS
BEGIN
    SET NOCOUNT ON;

    SELECT DISTINCT
        h.HotelId,
        h.OwnerId,
        h.HotelCode,
        h.HotelName AS [Name],
        h.LegalName,
        h.PropertyTypeId,
        h.[Description],
        h.StarRating,
        h.EstablishedYear,
        h.DefaultCurrencyCode,
        h.TimeZoneId,
        h.DefaultLanguageCode,
        h.[Status],
        h.IsDefaultHotel,
        h.DisplayOrder,
        h.Remarks,
        h.IsActive,
        h.CreatedOnUtc AS CreatedAt,
        h.CreatedBy,
        h.ModifiedBy,
        h.ModifiedOnUtc,
        h.IsDeleted,
        h.DeletedBy,
        h.DeletedOnUtc
    FROM dbo.Hotels h
    INNER JOIN dbo.Bookings b ON b.HotelId = h.HotelId
    INNER JOIN #BookingIds ids ON ids.BookingId = b.BookingId;

    SELECT a.*
    FROM dbo.HotelAddresses a
    INNER JOIN dbo.Bookings b ON b.HotelId = a.HotelId
    INNER JOIN #BookingIds ids ON ids.BookingId = b.BookingId
    WHERE ISNULL(a.IsDeleted, 0) = 0;

    SELECT DISTINCT
        u.UserId,
        u.FirstName,
        u.LastName,
        u.Email,
        u.PasswordHash,
        u.Phone,
        u.IsActive,
        u.CreatedOnUtc AS CreatedAt
    FROM dbo.Users u
    INNER JOIN dbo.Bookings b ON b.UserId = u.UserId
    INNER JOIN #BookingIds ids ON ids.BookingId = b.BookingId;

    SELECT br.BookingRoomId, br.BookingId, br.RoomId, br.PricePerNight
    FROM dbo.BookingRooms br
    INNER JOIN #BookingIds ids ON ids.BookingId = br.BookingId;

    SELECT DISTINCT r.*
    FROM dbo.Rooms r
    INNER JOIN dbo.BookingRooms br ON br.RoomId = r.RoomId
    INNER JOIN #BookingIds ids ON ids.BookingId = br.BookingId;

    SELECT DISTINCT rt.*
    FROM dbo.RoomTypes rt
    INNER JOIN dbo.Rooms r ON r.RoomTypeId = rt.RoomTypeId
    INNER JOIN dbo.BookingRooms br ON br.RoomId = r.RoomId
    INNER JOIN #BookingIds ids ON ids.BookingId = br.BookingId;

    SELECT p.PaymentId, p.BookingId, p.Provider, p.TransactionId, p.Amount, p.Status, p.PaidAt
    FROM dbo.Payments p
    INNER JOIN #BookingIds ids ON ids.BookingId = p.BookingId;

    SELECT r.ReviewId, r.BookingId, r.HotelId, r.UserId, r.Rating, r.Comment, r.CreatedAt
    FROM dbo.Reviews r
    INNER JOIN #BookingIds ids ON ids.BookingId = r.BookingId;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_Booking_Bookings_UpdateStatus
    @BookingId UNIQUEIDENTIFIER,
    @Status NVARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.Bookings
    SET BookingStatus = @Status
    WHERE BookingId = @BookingId;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_Booking_Bookings_UpdateStatusReleaseInventory
    @BookingId UNIQUEIDENTIFIER,
    @Status NVARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRANSACTION;

    UPDATE dbo.Bookings
    SET BookingStatus = @Status
    WHERE BookingId = @BookingId;

    ;WITH ReleaseLines AS
    (
        SELECT
            b.HotelId,
            brl.RoomTypeId,
            b.CheckInDate,
            b.CheckOutDate,
            SUM(CASE WHEN brl.NumberOfRooms > 0 THEN brl.NumberOfRooms ELSE 1 END) AS NumberOfRooms
        FROM dbo.Bookings b
        INNER JOIN dbo.BookingRoomLines brl ON brl.BookingId = b.BookingId
        WHERE b.BookingId = @BookingId
          AND ISNULL(brl.LineStatus, N'Active') <> N'Cancelled'
        GROUP BY b.HotelId, brl.RoomTypeId, b.CheckInDate, b.CheckOutDate
    )
    UPDATE ri
    SET BookedRooms = CASE
            WHEN ri.BookedRooms >= rl.NumberOfRooms THEN ri.BookedRooms - rl.NumberOfRooms
            ELSE 0
        END,
        ModifiedOnUtc = SYSUTCDATETIME()
    FROM dbo.RoomInventories ri WITH (UPDLOCK, HOLDLOCK)
    INNER JOIN ReleaseLines rl
        ON rl.HotelId = ri.HotelId
       AND rl.RoomTypeId = ri.RoomTypeId
       AND ri.InventoryDate >= rl.CheckInDate
       AND ri.InventoryDate < rl.CheckOutDate;

    COMMIT TRANSACTION;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_Booking_Bookings_ExpirePending
    @OlderThanUtc DATETIME2(7)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    CREATE TABLE #ExpiredBookings
    (
        BookingId UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
        CheckInDate DATE NOT NULL,
        CheckOutDate DATE NOT NULL
    );

    BEGIN TRANSACTION;

    INSERT INTO #ExpiredBookings (BookingId, CheckInDate, CheckOutDate)
    SELECT BookingId, CheckInDate, CheckOutDate
    FROM dbo.Bookings WITH (UPDLOCK, HOLDLOCK)
    WHERE BookingStatus = N'PendingPayment'
      AND CreatedAt < @OlderThanUtc;

    UPDATE b
    SET BookingStatus = N'Cancelled'
    FROM dbo.Bookings b
    INNER JOIN #ExpiredBookings expired ON expired.BookingId = b.BookingId;

    ;WITH ReleaseLines AS
    (
        SELECT
            b.HotelId,
            brl.RoomTypeId,
            expired.CheckInDate,
            expired.CheckOutDate,
            SUM(CASE WHEN brl.NumberOfRooms > 0 THEN brl.NumberOfRooms ELSE 1 END) AS NumberOfRooms
        FROM #ExpiredBookings expired
        INNER JOIN dbo.Bookings b ON b.BookingId = expired.BookingId
        INNER JOIN dbo.BookingRoomLines brl ON brl.BookingId = b.BookingId
        WHERE ISNULL(brl.LineStatus, N'Active') <> N'Cancelled'
        GROUP BY b.HotelId, brl.RoomTypeId, expired.CheckInDate, expired.CheckOutDate
    )
    UPDATE ri
    SET BookedRooms = CASE
            WHEN ri.BookedRooms >= rl.NumberOfRooms THEN ri.BookedRooms - rl.NumberOfRooms
            ELSE 0
        END,
        ModifiedOnUtc = SYSUTCDATETIME()
    FROM dbo.RoomInventories ri WITH (UPDLOCK, HOLDLOCK)
    INNER JOIN ReleaseLines rl
        ON rl.HotelId = ri.HotelId
       AND rl.RoomTypeId = ri.RoomTypeId
       AND ri.InventoryDate >= rl.CheckInDate
       AND ri.InventoryDate < rl.CheckOutDate;

    DECLARE @ExpiredCount INT = (SELECT COUNT(1) FROM #ExpiredBookings);

    COMMIT TRANSACTION;

    SELECT @ExpiredCount;
END;
GO
