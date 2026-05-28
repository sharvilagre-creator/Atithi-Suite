SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

CREATE OR ALTER PROCEDURE dbo.sp_BookingPlanner_Get
    @HotelId UNIQUEIDENTIFIER,
    @FromDate DATE,
    @ToDate DATE,
    @View NVARCHAR(20) = N'week',
    @RoomTypeId UNIQUEIDENTIFIER = NULL,
    @FloorId BIGINT = NULL,
    @BookingStatus NVARCHAR(30) = NULL,
    @PaymentStatus NVARCHAR(30) = NULL,
    @BookingSourceId INT = NULL,
    @Search NVARCHAR(200) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @SearchPattern NVARCHAR(210) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + LTRIM(RTRIM(@Search)) + N'%' END;

    CREATE TABLE #PlannerRooms
    (
        RoomId UNIQUEIDENTIFIER NOT NULL,
        RoomNumber NVARCHAR(50) NOT NULL,
        RoomTypeId UNIQUEIDENTIFIER NOT NULL,
        RoomTypeName NVARCHAR(150) NOT NULL,
        BedTypeCode NVARCHAR(30) NULL,
        BuildingId BIGINT NULL,
        BuildingName NVARCHAR(150) NULL,
        FloorId BIGINT NULL,
        FloorName NVARCHAR(150) NULL,
        OccupancyStatus NVARCHAR(30) NOT NULL,
        HousekeepingStatus NVARCHAR(30) NOT NULL,
        MaintenanceStatus NVARCHAR(30) NOT NULL,
        OperationalStatus NVARCHAR(30) NOT NULL,
        IsAvailableForBooking BIT NOT NULL,
        CanAssign BIT NOT NULL
    );

    CREATE TABLE #PlannerBookings
    (
        BookingId UNIQUEIDENTIFIER NOT NULL,
        BookingRoomLineId UNIQUEIDENTIFIER NULL,
        RoomAssignmentId UNIQUEIDENTIFIER NULL,
        BookingNumber NVARCHAR(50) NOT NULL,
        GuestName NVARCHAR(220) NOT NULL,
        MobileNumber NVARCHAR(50) NULL,
        RoomId UNIQUEIDENTIFIER NULL,
        RoomNumber NVARCHAR(50) NULL,
        RoomTypeId UNIQUEIDENTIFIER NULL,
        RoomTypeName NVARCHAR(150) NOT NULL,
        CheckInDate DATE NOT NULL,
        CheckoutDate DATE NOT NULL,
        Nights INT NOT NULL,
        BookingStatus NVARCHAR(30) NOT NULL,
        PaymentStatus NVARCHAR(30) NOT NULL,
        GrandTotalAmount DECIMAL(18,2) NOT NULL,
        PaidAmount DECIMAL(18,2) NOT NULL,
        BalanceAmount DECIMAL(18,2) NOT NULL,
        BookingSourceId INT NULL,
        BookingSourceName NVARCHAR(150) NULL,
        BookingType NVARCHAR(30) NULL,
        SpecialRequest NVARCHAR(1000) NULL,
        ExpectedArrivalTime TIME NULL,
        AssignmentStatus NVARCHAR(30) NOT NULL,
        BookingRowVersion VARBINARY(8) NULL,
        CanDrag BIT NOT NULL,
        CanResize BIT NOT NULL,
        CanSplit BIT NOT NULL,
        CanMerge BIT NOT NULL
    );

    INSERT INTO #PlannerRooms
    SELECT
        r.RoomId,
        r.RoomNumber,
        r.RoomTypeId,
        ISNULL(rt.RoomTypeName, N'Room') AS RoomTypeName,
        NULLIF(LTRIM(RTRIM(bt.BedTypeCode)), N'') AS BedTypeCode,
        r.BuildingId,
        bld.BuildingName,
        r.FloorId,
        f.FloorName,
        ISNULL(r.OccupancyStatus, N'Vacant') AS OccupancyStatus,
        ISNULL(r.HousekeepingStatus, N'Clean') AS HousekeepingStatus,
        ISNULL(r.MaintenanceStatus, N'None') AS MaintenanceStatus,
        ISNULL(r.OperationalStatus, N'Active') AS OperationalStatus,
        ISNULL(r.IsAvailableForBooking, 0) AS IsAvailableForBooking,
        CASE
            WHEN ISNULL(r.OperationalStatus, N'Active') = N'Active'
             AND ISNULL(r.OccupancyStatus, N'Vacant') = N'Vacant'
             AND ISNULL(r.HousekeepingStatus, N'Clean') IN (N'Clean', N'Inspected')
             AND ISNULL(r.MaintenanceStatus, N'None') = N'None'
             AND ISNULL(r.IsAvailableForBooking, 0) = 1
            THEN CAST(1 AS BIT) ELSE CAST(0 AS BIT)
        END AS CanAssign
    FROM dbo.Rooms r
    INNER JOIN dbo.RoomTypes rt ON rt.RoomTypeId = r.RoomTypeId
    LEFT JOIN dbo.BedTypes bt ON bt.Id = r.BedTypeId AND ISNULL(bt.IsDeleted, 0) = 0
    LEFT JOIN dbo.Buildings bld ON bld.Id = r.BuildingId
    LEFT JOIN dbo.Floors f ON f.Id = r.FloorId
    WHERE r.HotelId = @HotelId
      AND ISNULL(r.IsDeleted, 0) = 0
      AND (@RoomTypeId IS NULL OR r.RoomTypeId = @RoomTypeId)
      AND (@FloorId IS NULL OR r.FloorId = @FloorId);

    ;WITH FilteredBookings AS
    (
        SELECT b.*
        FROM dbo.Bookings b
        LEFT JOIN dbo.Customers c ON c.CustomerId = b.CustomerId
        OUTER APPLY
        (
            SELECT TOP (1) g.FirstName, g.LastName, g.MobileNumber, g.Phone
            FROM dbo.BookingGuests bg
            INNER JOIN dbo.Guests g ON g.GuestId = bg.GuestId
            WHERE bg.BookingId = b.BookingId
              AND (ISNULL(bg.IsPrimaryGuest, 0) = 1 OR ISNULL(bg.IsPrimary, 0) = 1)
            ORDER BY ISNULL(bg.IsPrimaryGuest, bg.IsPrimary) DESC
        ) pg
        WHERE b.HotelId = @HotelId
          AND ISNULL(b.IsDeleted, 0) = 0
          AND b.CheckInDate <= @ToDate
          AND b.CheckoutDate > @FromDate
          AND (@BookingStatus IS NULL OR b.BookingStatus = @BookingStatus)
          AND (@PaymentStatus IS NULL OR b.PaymentStatus = @PaymentStatus)
          AND (@BookingSourceId IS NULL OR b.BookingSourceId = @BookingSourceId)
          AND (@RoomTypeId IS NULL OR EXISTS
          (
              SELECT 1
              FROM dbo.BookingRoomLines brl
              WHERE brl.BookingId = b.BookingId
                AND brl.RoomTypeId = @RoomTypeId
                AND ISNULL(brl.LineStatus, N'Active') <> N'Cancelled'
          ))
          AND (@SearchPattern IS NULL OR
          (
              b.BookingNumber LIKE @SearchPattern
              OR c.FirstName LIKE @SearchPattern
              OR c.LastName LIKE @SearchPattern
              OR c.CompanyName LIKE @SearchPattern
              OR c.MobileNumber LIKE @SearchPattern
              OR c.Phone LIKE @SearchPattern
              OR pg.FirstName LIKE @SearchPattern
              OR pg.LastName LIKE @SearchPattern
              OR pg.MobileNumber LIKE @SearchPattern
              OR pg.Phone LIKE @SearchPattern
          ))
    ),
    AssignmentRows AS
    (
        SELECT DISTINCT
            bra.BookingId,
            bra.BookingRoomLineId,
            bra.Id AS RoomAssignmentId,
            bra.RoomId,
            COALESCE(bra.AssignedFromDate, b.CheckInDate) AS AssignedFromDate,
            COALESCE(bra.AssignedToDate, b.CheckoutDate) AS AssignedToDate,
            bra.AssignmentStatus
        FROM dbo.BookingRoomAssignments bra
        INNER JOIN FilteredBookings b ON b.BookingId = bra.BookingId
        WHERE bra.AssignmentStatus IN (N'Active', N'Assigned', N'CheckedIn')
        UNION
        SELECT DISTINCT
            brl.BookingId,
            COALESCE(brl.Id, brl.BookingRoomLineId) AS BookingRoomLineId,
            NULL AS RoomAssignmentId,
            brl.RoomId,
            b.CheckInDate AS AssignedFromDate,
            b.CheckoutDate AS AssignedToDate,
            N'Assigned' AS AssignmentStatus
        FROM dbo.BookingRoomLines brl
        INNER JOIN FilteredBookings b ON b.BookingId = brl.BookingId
        WHERE brl.RoomId IS NOT NULL
          AND ISNULL(brl.LineStatus, N'Active') <> N'Cancelled'
          AND NOT EXISTS
          (
              SELECT 1
              FROM dbo.BookingRoomAssignments existingAssignment
              WHERE existingAssignment.BookingId = brl.BookingId
                AND existingAssignment.BookingRoomLineId = COALESCE(brl.Id, brl.BookingRoomLineId)
                AND existingAssignment.AssignmentStatus IN (N'Active', N'Assigned', N'CheckedIn')
          )
    )
    INSERT INTO #PlannerBookings
    SELECT DISTINCT
        b.BookingId,
        ar.BookingRoomLineId,
        ar.RoomAssignmentId,
        ISNULL(b.BookingNumber, N'') AS BookingNumber,
        LTRIM(RTRIM(COALESCE(NULLIF(CONCAT(pg.FirstName, N' ', pg.LastName), N' '), NULLIF(CONCAT(c.FirstName, N' ', c.LastName), N' '), c.CompanyName, N''))) AS GuestName,
        COALESCE(pg.MobileNumber, pg.Phone, c.MobileNumber, c.Phone) AS MobileNumber,
        r.RoomId,
        r.RoomNumber,
        COALESCE(r.RoomTypeId, brl.RoomTypeId) AS RoomTypeId,
        ISNULL(rt.RoomTypeName, ISNULL(brl.RoomTypeNameSnapshot, N'Room')) AS RoomTypeName,
        ar.AssignedFromDate AS CheckInDate,
        ar.AssignedToDate AS CheckoutDate,
        DATEDIFF(DAY, ar.AssignedFromDate, ar.AssignedToDate) AS Nights,
        b.BookingStatus,
        b.PaymentStatus,
        COALESCE(b.GrandTotalAmount, b.TotalAmount, 0) AS GrandTotalAmount,
        COALESCE(b.PaidAmount, b.AmountPaid, 0) AS PaidAmount,
        ISNULL(b.BalanceAmount, 0) AS BalanceAmount,
        b.BookingSourceId,
        bs.BookingSourceName,
        b.BookingType,
        b.SpecialRequest,
        b.ExpectedArrivalTime,
        ISNULL(ar.AssignmentStatus, N'Assigned') AS AssignmentStatus,
        b.RowVersion AS BookingRowVersion,
        CASE WHEN ar.RoomAssignmentId IS NOT NULL AND b.BookingStatus IN (N'Confirmed', N'Hold', N'PendingPayment', N'CheckedIn') THEN CAST(1 AS BIT) ELSE CAST(0 AS BIT) END AS CanDrag,
        CASE WHEN b.BookingStatus IN (N'Draft', N'Hold', N'PendingPayment', N'Confirmed', N'CheckedIn') THEN CAST(1 AS BIT) ELSE CAST(0 AS BIT) END AS CanResize,
        CASE WHEN ar.RoomAssignmentId IS NOT NULL AND b.BookingStatus IN (N'Confirmed', N'CheckedIn') THEN CAST(1 AS BIT) ELSE CAST(0 AS BIT) END AS CanSplit,
        CASE WHEN ar.RoomAssignmentId IS NOT NULL AND b.BookingStatus IN (N'Confirmed', N'CheckedIn') THEN CAST(1 AS BIT) ELSE CAST(0 AS BIT) END AS CanMerge
    FROM FilteredBookings b
    INNER JOIN AssignmentRows ar ON ar.BookingId = b.BookingId
    INNER JOIN dbo.Rooms r ON r.RoomId = ar.RoomId
    LEFT JOIN dbo.BookingRoomLines brl ON brl.BookingId = b.BookingId AND COALESCE(brl.Id, brl.BookingRoomLineId) = ar.BookingRoomLineId
    LEFT JOIN dbo.RoomTypes rt ON rt.RoomTypeId = COALESCE(r.RoomTypeId, brl.RoomTypeId)
    LEFT JOIN dbo.BookingSources bs ON bs.Id = b.BookingSourceId
    LEFT JOIN dbo.Customers c ON c.CustomerId = b.CustomerId
    OUTER APPLY
    (
        SELECT TOP (1) g.FirstName, g.LastName, g.MobileNumber, g.Phone
        FROM dbo.BookingGuests bg
        INNER JOIN dbo.Guests g ON g.GuestId = bg.GuestId
        WHERE bg.BookingId = b.BookingId
          AND (ISNULL(bg.IsPrimaryGuest, 0) = 1 OR ISNULL(bg.IsPrimary, 0) = 1)
        ORDER BY ISNULL(bg.IsPrimaryGuest, bg.IsPrimary) DESC
    ) pg
    WHERE (@FloorId IS NULL OR r.FloorId = @FloorId);

    ;WITH FilteredBookings AS
    (
        SELECT b.*
        FROM dbo.Bookings b
        LEFT JOIN dbo.Customers c ON c.CustomerId = b.CustomerId
        WHERE b.HotelId = @HotelId
          AND ISNULL(b.IsDeleted, 0) = 0
          AND b.CheckInDate <= @ToDate
          AND b.CheckoutDate > @FromDate
          AND (@BookingStatus IS NULL OR b.BookingStatus = @BookingStatus)
          AND (@PaymentStatus IS NULL OR b.PaymentStatus = @PaymentStatus)
          AND (@BookingSourceId IS NULL OR b.BookingSourceId = @BookingSourceId)
          AND NOT EXISTS (SELECT 1 FROM #PlannerBookings pb WHERE pb.BookingId = b.BookingId)
          AND (@SearchPattern IS NULL OR
          (
              b.BookingNumber LIKE @SearchPattern
              OR c.FirstName LIKE @SearchPattern
              OR c.LastName LIKE @SearchPattern
              OR c.CompanyName LIKE @SearchPattern
              OR c.MobileNumber LIKE @SearchPattern
              OR c.Phone LIKE @SearchPattern
          ))
    )
    INSERT INTO #PlannerBookings
    SELECT
        b.BookingId,
        NULL AS BookingRoomLineId,
        NULL AS RoomAssignmentId,
        ISNULL(b.BookingNumber, N'') AS BookingNumber,
        LTRIM(RTRIM(COALESCE(NULLIF(CONCAT(pg.FirstName, N' ', pg.LastName), N' '), NULLIF(CONCAT(c.FirstName, N' ', c.LastName), N' '), c.CompanyName, N''))) AS GuestName,
        COALESCE(pg.MobileNumber, pg.Phone, c.MobileNumber, c.Phone) AS MobileNumber,
        NULL AS RoomId,
        NULL AS RoomNumber,
        firstLine.RoomTypeId,
        ISNULL(firstLine.RoomTypeName, N'Unassigned') AS RoomTypeName,
        b.CheckInDate,
        b.CheckoutDate,
        DATEDIFF(DAY, b.CheckInDate, b.CheckoutDate) AS Nights,
        b.BookingStatus,
        b.PaymentStatus,
        COALESCE(b.GrandTotalAmount, b.TotalAmount, 0) AS GrandTotalAmount,
        COALESCE(b.PaidAmount, b.AmountPaid, 0) AS PaidAmount,
        ISNULL(b.BalanceAmount, 0) AS BalanceAmount,
        b.BookingSourceId,
        bs.BookingSourceName,
        b.BookingType,
        b.SpecialRequest,
        b.ExpectedArrivalTime,
        N'Unassigned' AS AssignmentStatus,
        b.RowVersion AS BookingRowVersion,
        CAST(0 AS BIT) AS CanDrag,
        CASE WHEN b.BookingStatus IN (N'Draft', N'Hold', N'PendingPayment', N'Confirmed', N'CheckedIn') THEN CAST(1 AS BIT) ELSE CAST(0 AS BIT) END AS CanResize,
        CAST(0 AS BIT) AS CanSplit,
        CAST(0 AS BIT) AS CanMerge
    FROM FilteredBookings b
    LEFT JOIN dbo.Customers c ON c.CustomerId = b.CustomerId
    LEFT JOIN dbo.BookingSources bs ON bs.Id = b.BookingSourceId
    OUTER APPLY
    (
        SELECT TOP (1)
            brl.RoomTypeId,
            ISNULL(rt.RoomTypeName, brl.RoomTypeNameSnapshot) AS RoomTypeName
        FROM dbo.BookingRoomLines brl
        LEFT JOIN dbo.RoomTypes rt ON rt.RoomTypeId = brl.RoomTypeId
        WHERE brl.BookingId = b.BookingId
          AND ISNULL(brl.LineStatus, N'Active') <> N'Cancelled'
          AND (@RoomTypeId IS NULL OR brl.RoomTypeId = @RoomTypeId)
        ORDER BY brl.LineNumber
    ) firstLine
    OUTER APPLY
    (
        SELECT TOP (1) g.FirstName, g.LastName, g.MobileNumber, g.Phone
        FROM dbo.BookingGuests bg
        INNER JOIN dbo.Guests g ON g.GuestId = bg.GuestId
        WHERE bg.BookingId = b.BookingId
          AND (ISNULL(bg.IsPrimaryGuest, 0) = 1 OR ISNULL(bg.IsPrimary, 0) = 1)
        ORDER BY ISNULL(bg.IsPrimaryGuest, bg.IsPrimary) DESC
    ) pg
    WHERE @FloorId IS NULL
      AND (@RoomTypeId IS NULL OR firstLine.RoomTypeId = @RoomTypeId);

    CREATE TABLE #PlannerBlocks
    (
        Id UNIQUEIDENTIFIER NOT NULL,
        RoomId UNIQUEIDENTIFIER NOT NULL,
        RoomNumber NVARCHAR(50) NOT NULL,
        BlockType NVARCHAR(30) NOT NULL,
        Reason NVARCHAR(250) NOT NULL,
        Description NVARCHAR(1000) NULL,
        FromDate DATE NOT NULL,
        ToDate DATE NOT NULL,
        BlockStatus NVARCHAR(30) NOT NULL
    );

    INSERT INTO #PlannerBlocks
    SELECT
        rb.Id,
        rb.RoomId,
        r.RoomNumber,
        rb.BlockType,
        rb.Reason,
        rb.Description,
        rb.FromDate,
        rb.ToDate,
        rb.BlockStatus
    FROM dbo.RoomMaintenanceBlocks rb
    INNER JOIN #PlannerRooms r ON r.RoomId = rb.RoomId
    WHERE rb.HotelId = @HotelId
      AND rb.BlockStatus = N'Active'
      AND rb.FromDate <= @ToDate
      AND rb.ToDate > @FromDate;

    CREATE TABLE #BookingDistinct
    (
        BookingId UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
        CheckInDate DATE NOT NULL,
        CheckoutDate DATE NOT NULL,
        Nights INT NOT NULL,
        BookingStatus NVARCHAR(30) NOT NULL,
        GrandTotalAmount DECIMAL(18,2) NOT NULL
    );

    INSERT INTO #BookingDistinct
    SELECT
        BookingId,
        MIN(CheckInDate) AS CheckInDate,
        MIN(CheckoutDate) AS CheckoutDate,
        MAX(NULLIF(Nights, 0)) AS Nights,
        MIN(BookingStatus) AS BookingStatus,
        MAX(GrandTotalAmount) AS GrandTotalAmount
    FROM #PlannerBookings
    GROUP BY BookingId;

    CREATE TABLE #DailySummaries
    (
        BusinessDate DATE NOT NULL,
        TotalBookings INT NOT NULL,
        Arrivals INT NOT NULL,
        Departures INT NOT NULL,
        InHouse INT NOT NULL,
        AvailableRooms INT NOT NULL,
        OccupancyPercentage DECIMAL(9,2) NOT NULL,
        Revenue DECIMAL(18,2) NOT NULL
    );

    ;WITH Dates AS
    (
        SELECT @FromDate AS BusinessDate
        UNION ALL
        SELECT DATEADD(DAY, 1, BusinessDate)
        FROM Dates
        WHERE BusinessDate < @ToDate
    )
    INSERT INTO #DailySummaries
    SELECT
        d.BusinessDate,
        ISNULL(activity.TotalBookings, 0) AS TotalBookings,
        ISNULL(activity.Arrivals, 0) AS Arrivals,
        ISNULL(activity.Departures, 0) AS Departures,
        ISNULL(activity.InHouse, 0) AS InHouse,
        CASE WHEN ISNULL(roomCounts.AssignableRooms, 0) - ISNULL(occupied.OccupiedRooms, 0) - ISNULL(blocks.BlockedRooms, 0) < 0
             THEN 0
             ELSE ISNULL(roomCounts.AssignableRooms, 0) - ISNULL(occupied.OccupiedRooms, 0) - ISNULL(blocks.BlockedRooms, 0)
        END AS AvailableRooms,
        CASE WHEN ISNULL(roomCounts.TotalRooms, 0) = 0 THEN 0
             ELSE CAST(ISNULL(occupied.OccupiedRooms, 0) * 100.0 / roomCounts.TotalRooms AS DECIMAL(9,2))
        END AS OccupancyPercentage,
        ISNULL(revenue.Revenue, 0) AS Revenue
    FROM Dates d
    OUTER APPLY
    (
        SELECT COUNT(1) AS TotalRooms, SUM(CASE WHEN CanAssign = 1 THEN 1 ELSE 0 END) AS AssignableRooms
        FROM #PlannerRooms
    ) roomCounts
    OUTER APPLY
    (
        SELECT
            (SELECT COUNT(DISTINCT bd.BookingId)
             FROM #BookingDistinct bd
             WHERE bd.CheckInDate <= d.BusinessDate AND bd.CheckoutDate >= d.BusinessDate) AS TotalBookings,
            (SELECT COUNT(DISTINCT bd.BookingId)
             FROM #BookingDistinct bd
             WHERE bd.CheckInDate = d.BusinessDate
               AND bd.BookingStatus IN (N'Confirmed', N'Hold', N'PendingPayment')) AS Arrivals,
            (SELECT COUNT(DISTINCT bd.BookingId)
             FROM #BookingDistinct bd
             WHERE bd.CheckoutDate = d.BusinessDate
               AND bd.BookingStatus = N'CheckedIn') AS Departures,
            (SELECT COUNT(DISTINCT bd.BookingId)
             FROM #BookingDistinct bd
             WHERE bd.CheckInDate <= d.BusinessDate
               AND bd.CheckoutDate > d.BusinessDate
               AND bd.BookingStatus = N'CheckedIn') AS InHouse
    ) activity
    OUTER APPLY
    (
        SELECT COUNT(DISTINCT pb.RoomId) AS OccupiedRooms
        FROM #PlannerBookings pb
        WHERE pb.RoomId IS NOT NULL
          AND pb.CheckInDate <= d.BusinessDate
          AND pb.CheckoutDate > d.BusinessDate
          AND pb.BookingStatus IN (N'Confirmed', N'CheckedIn')
    ) occupied
    OUTER APPLY
    (
        SELECT COUNT(DISTINCT b.RoomId) AS BlockedRooms
        FROM #PlannerBlocks b
        WHERE b.FromDate <= d.BusinessDate AND b.ToDate > d.BusinessDate
    ) blocks
    OUTER APPLY
    (
        SELECT SUM(CASE WHEN bd.Nights > 0 THEN bd.GrandTotalAmount / bd.Nights ELSE bd.GrandTotalAmount END) AS Revenue
        FROM #BookingDistinct bd
        WHERE bd.CheckInDate <= d.BusinessDate
          AND bd.CheckoutDate > d.BusinessDate
          AND bd.BookingStatus IN (N'Confirmed', N'CheckedIn', N'CheckedOut')
    ) revenue
    OPTION (MAXRECURSION 100);

    SELECT * FROM #PlannerRooms ORDER BY RoomNumber;
    SELECT * FROM #PlannerBookings ORDER BY CheckInDate, RoomNumber, BookingNumber;
    SELECT * FROM #PlannerBlocks WHERE BlockType IN (N'OwnerBlocked') ORDER BY FromDate, RoomNumber;
    SELECT * FROM #PlannerBlocks WHERE BlockType <> N'OwnerBlocked' ORDER BY FromDate, RoomNumber;
    SELECT * FROM #DailySummaries ORDER BY BusinessDate;
    SELECT
        ISNULL(SUM(Arrivals), 0) AS Arrivals,
        ISNULL(SUM(Departures), 0) AS Departures,
        ISNULL(MAX(InHouse), 0) AS InHouse,
        ISNULL(MIN(AvailableRooms), 0) AS AvailableRooms,
        ISNULL((SELECT COUNT(DISTINCT RoomId) FROM #PlannerBlocks WHERE BlockType = N'OwnerBlocked'), 0) AS BlockedRooms,
        ISNULL((SELECT COUNT(DISTINCT RoomId) FROM #PlannerBlocks WHERE BlockType <> N'OwnerBlocked'), 0) AS MaintenanceRooms,
        ISNULL(MAX(OccupancyPercentage), 0) AS OccupancyPercentage,
        ISNULL(SUM(Revenue), 0) AS Revenue
    FROM #DailySummaries;
END
GO
