SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

IF OBJECT_ID(N'dbo.ReportDefinitions', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ReportDefinitions
    (
        Id INT IDENTITY(1,1) NOT NULL,
        ReportCode NVARCHAR(50) NOT NULL,
        ReportName NVARCHAR(150) NOT NULL,
        ReportCategory NVARCHAR(50) NOT NULL,
        Description NVARCHAR(500) NULL,
        RoutePath NVARCHAR(250) NULL,
        ApiEndpoint NVARCHAR(250) NULL,
        SupportsExportExcel BIT NOT NULL CONSTRAINT DF_ReportDefinitions_SupportsExportExcel DEFAULT 1,
        SupportsExportPdf BIT NOT NULL CONSTRAINT DF_ReportDefinitions_SupportsExportPdf DEFAULT 1,
        DisplayOrder INT NOT NULL CONSTRAINT DF_ReportDefinitions_DisplayOrder DEFAULT 0,
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_ReportDefinitions_Status DEFAULT 'Active',
        CONSTRAINT PK_ReportDefinitions PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT UQ_ReportDefinitions_Code UNIQUE (ReportCode),
        CONSTRAINT CK_ReportDefinitions_Category CHECK
        (
            ReportCategory IN ('Reservation','Occupancy','Revenue','Payment','Invoice','Tax','Guest','Housekeeping','Maintenance','Audit')
        ),
        CONSTRAINT CK_ReportDefinitions_Status CHECK (Status IN ('Active','Inactive'))
    );
END
GO

IF OBJECT_ID(N'dbo.ReportExportHistories', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ReportExportHistories
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_ReportExportHistories_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NULL,
        ReportDefinitionId INT NOT NULL,
        LanguageCode NVARCHAR(10) NOT NULL CONSTRAINT DF_ReportExportHistories_LanguageCode DEFAULT 'en-IN',
        ExportFormat NVARCHAR(20) NOT NULL,
        FilterJson NVARCHAR(MAX) NULL,
        FileName NVARCHAR(255) NULL,
        FileUrl NVARCHAR(1000) NULL,
        ExportStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_ReportExportHistories_ExportStatus DEFAULT 'Completed',
        RequestedBy UNIQUEIDENTIFIER NULL,
        RequestedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_ReportExportHistories_RequestedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_ReportExportHistories PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_ReportExportHistories_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT FK_ReportExportHistories_ReportDefinitions FOREIGN KEY (ReportDefinitionId) REFERENCES dbo.ReportDefinitions (Id),
        CONSTRAINT FK_ReportExportHistories_RequestedBy FOREIGN KEY (RequestedBy) REFERENCES dbo.Users (UserId),
        CONSTRAINT CK_ReportExportHistories_Format CHECK (ExportFormat IN ('Excel','Pdf','Csv')),
        CONSTRAINT CK_ReportExportHistories_Status CHECK (ExportStatus IN ('Pending','Processing','Completed','Failed'))
    );
END
GO

IF OBJECT_ID(N'dbo.ReportExportHistories', N'U') IS NOT NULL AND COL_LENGTH(N'dbo.ReportExportHistories', N'LanguageCode') IS NULL
    ALTER TABLE dbo.ReportExportHistories ADD LanguageCode NVARCHAR(10) NOT NULL CONSTRAINT DF_ReportExportHistories_LanguageCode_Compat DEFAULT 'en-IN';
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ReportExportHistories_Hotel_Report' AND object_id = OBJECT_ID(N'dbo.ReportExportHistories'))
    CREATE INDEX IX_ReportExportHistories_Hotel_Report ON dbo.ReportExportHistories (HotelId, ReportDefinitionId, RequestedOnUtc);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ReportExportHistories_Cleanup' AND object_id = OBJECT_ID(N'dbo.ReportExportHistories'))
    CREATE INDEX IX_ReportExportHistories_Cleanup ON dbo.ReportExportHistories (ExportStatus, RequestedOnUtc);
GO

IF OBJECT_ID(N'dbo.DailyHotelStatistics', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.DailyHotelStatistics
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_DailyHotelStatistics_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NOT NULL,
        BusinessDate DATE NOT NULL,
        TotalRooms INT NOT NULL CONSTRAINT DF_DailyHotelStatistics_TotalRooms DEFAULT 0,
        AvailableRooms INT NOT NULL CONSTRAINT DF_DailyHotelStatistics_AvailableRooms DEFAULT 0,
        BookedRooms INT NOT NULL CONSTRAINT DF_DailyHotelStatistics_BookedRooms DEFAULT 0,
        OccupiedRooms INT NOT NULL CONSTRAINT DF_DailyHotelStatistics_OccupiedRooms DEFAULT 0,
        BlockedRooms INT NOT NULL CONSTRAINT DF_DailyHotelStatistics_BlockedRooms DEFAULT 0,
        Arrivals INT NOT NULL CONSTRAINT DF_DailyHotelStatistics_Arrivals DEFAULT 0,
        Departures INT NOT NULL CONSTRAINT DF_DailyHotelStatistics_Departures DEFAULT 0,
        InHouseGuests INT NOT NULL CONSTRAINT DF_DailyHotelStatistics_InHouse DEFAULT 0,
        NewBookings INT NOT NULL CONSTRAINT DF_DailyHotelStatistics_NewBookings DEFAULT 0,
        CancelledBookings INT NOT NULL CONSTRAINT DF_DailyHotelStatistics_Cancelled DEFAULT 0,
        NoShowBookings INT NOT NULL CONSTRAINT DF_DailyHotelStatistics_NoShow DEFAULT 0,
        RoomRevenue DECIMAL(18,2) NOT NULL CONSTRAINT DF_DailyHotelStatistics_RoomRevenue DEFAULT 0,
        ExtraRevenue DECIMAL(18,2) NOT NULL CONSTRAINT DF_DailyHotelStatistics_ExtraRevenue DEFAULT 0,
        TaxAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_DailyHotelStatistics_Tax DEFAULT 0,
        TotalRevenue DECIMAL(18,2) NOT NULL CONSTRAINT DF_DailyHotelStatistics_TotalRevenue DEFAULT 0,
        PaidAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_DailyHotelStatistics_Paid DEFAULT 0,
        BalanceAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_DailyHotelStatistics_Balance DEFAULT 0,
        OccupancyPercentage DECIMAL(7,2) NOT NULL CONSTRAINT DF_DailyHotelStatistics_Occ DEFAULT 0,
        AverageDailyRate DECIMAL(18,2) NOT NULL CONSTRAINT DF_DailyHotelStatistics_ADR DEFAULT 0,
        RevPar DECIMAL(18,2) NOT NULL CONSTRAINT DF_DailyHotelStatistics_RevPar DEFAULT 0,
        CalculatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_DailyHotelStatistics_Calculated DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_DailyHotelStatistics PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_DailyHotelStatistics_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT UQ_DailyHotelStatistics_Hotel_Date UNIQUE (HotelId, BusinessDate)
    );
END
GO

MERGE dbo.ReportDefinitions AS target
USING
(
    VALUES
    ('booking-report', 'Booking Report', 'Reservation', 'All bookings in the selected period.', '/admin/reports/booking-report', '/api/v1/reports/booking-report', 1),
    ('arrival-report', 'Arrival Report', 'Reservation', 'Guests expected to arrive.', '/admin/reports/arrival-report', '/api/v1/reports/arrival-report', 2),
    ('departure-report', 'Departure Report', 'Reservation', 'Guests expected to depart.', '/admin/reports/departure-report', '/api/v1/reports/departure-report', 3),
    ('in-house-guest-report', 'In-house Guest Report', 'Reservation', 'Guests currently staying.', '/admin/reports/in-house-guest-report', '/api/v1/reports/in-house-guest-report', 4),
    ('cancellation-report', 'Cancellation Report', 'Reservation', 'Cancelled bookings and refund exposure.', '/admin/reports/cancellation-report', '/api/v1/reports/cancellation-report', 5),
    ('no-show-report', 'No-show Report', 'Reservation', 'Bookings marked no-show.', '/admin/reports/no-show-report', '/api/v1/reports/no-show-report', 6),
    ('daily-occupancy-report', 'Daily Occupancy Report', 'Occupancy', 'Daily room inventory and occupancy.', '/admin/reports/daily-occupancy-report', '/api/v1/reports/daily-occupancy-report', 7),
    ('payment-collection-report', 'Payment Collection Report', 'Payment', 'Successful collections and refunds.', '/admin/reports/payment-collection-report', '/api/v1/reports/payment-collection-report', 8),
    ('balance-due-report', 'Balance Due Report', 'Payment', 'Bookings with pending balance.', '/admin/reports/balance-due-report', '/api/v1/reports/balance-due-report', 9),
    ('invoice-report', 'Invoice Report', 'Invoice', 'Issued invoice register.', '/admin/reports/invoice-report', '/api/v1/reports/invoice-report', 10),
    ('tax-report', 'Tax Report', 'Tax', 'Invoice tax breakdown register.', '/admin/reports/tax-report', '/api/v1/reports/tax-report', 11),
    ('housekeeping-task-report', 'Housekeeping Task Report', 'Housekeeping', 'Cleaning task activity.', '/admin/reports/housekeeping-task-report', '/api/v1/reports/housekeeping-task-report', 12),
    ('maintenance-request-report', 'Maintenance Request Report', 'Maintenance', 'Maintenance request activity.', '/admin/reports/maintenance-request-report', '/api/v1/reports/maintenance-request-report', 13)
) AS source (ReportCode, ReportName, ReportCategory, Description, RoutePath, ApiEndpoint, DisplayOrder)
ON target.ReportCode = source.ReportCode
WHEN MATCHED THEN
    UPDATE SET ReportName = source.ReportName,
               ReportCategory = source.ReportCategory,
               Description = source.Description,
               RoutePath = source.RoutePath,
               ApiEndpoint = source.ApiEndpoint,
               DisplayOrder = source.DisplayOrder,
               Status = 'Active'
WHEN NOT MATCHED THEN
    INSERT (ReportCode, ReportName, ReportCategory, Description, RoutePath, ApiEndpoint, DisplayOrder, Status)
    VALUES (source.ReportCode, source.ReportName, source.ReportCategory, source.Description, source.RoutePath, source.ApiEndpoint, source.DisplayOrder, 'Active');
GO

IF OBJECT_ID(N'dbo.Bookings', N'U') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Bookings_Report_CheckIn' AND object_id = OBJECT_ID(N'dbo.Bookings'))
    CREATE INDEX IX_Bookings_Report_CheckIn ON dbo.Bookings (HotelId, CheckInDate, BookingStatus, PaymentStatus, IsDeleted);
GO
IF OBJECT_ID(N'dbo.Bookings', N'U') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Bookings_Report_Checkout' AND object_id = OBJECT_ID(N'dbo.Bookings'))
    CREATE INDEX IX_Bookings_Report_Checkout ON dbo.Bookings (HotelId, CheckoutDate, BookingStatus, PaymentStatus, IsDeleted);
GO
IF OBJECT_ID(N'dbo.BookingPayments', N'U') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BookingPayments_Report_HotelDate' AND object_id = OBJECT_ID(N'dbo.BookingPayments'))
    CREATE INDEX IX_BookingPayments_Report_HotelDate ON dbo.BookingPayments (HotelId, PaidOnUtc, PaymentStatus, PaymentType, PaymentDirection);
GO
IF OBJECT_ID(N'dbo.Invoices', N'U') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Invoices_Report_HotelDate' AND object_id = OBJECT_ID(N'dbo.Invoices'))
    CREATE INDEX IX_Invoices_Report_HotelDate ON dbo.Invoices (HotelId, InvoiceDateUtc, InvoiceStatus);
GO
IF OBJECT_ID(N'dbo.RoomInventories', N'U') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_RoomInventories_Report_Date' AND object_id = OBJECT_ID(N'dbo.RoomInventories'))
    CREATE INDEX IX_RoomInventories_Report_Date ON dbo.RoomInventories (HotelId, InventoryDate, RoomTypeId, Status);
GO

CREATE OR ALTER PROCEDURE dbo.sp_Dashboard_OwnerHotels
    @OwnerId UNIQUEIDENTIFIER,
    @Since DATETIME2(7)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        h.HotelId,
        h.HotelName AS [Name],
        COUNT(DISTINCT b.BookingId) AS TotalBookings,
        ISNULL(SUM(CASE WHEN b.BookingStatus = N'Confirmed' THEN b.TotalAmount END), 0) AS TotalRevenue,
        ISNULL(inventory.OccupancyLast30Days, 0) AS OccupancyLast30Days
    FROM dbo.Hotels h
    LEFT JOIN dbo.Bookings b
        ON b.HotelId = h.HotelId
    LEFT JOIN
    (
        SELECT
            HotelId,
            CAST(CASE WHEN SUM(TotalRooms - BlockedRooms) = 0 THEN 0
                      ELSE SUM(BookedRooms) * 1.0 / NULLIF(SUM(TotalRooms - BlockedRooms), 0)
                 END AS FLOAT) AS OccupancyLast30Days
        FROM dbo.RoomInventories
        WHERE InventoryDate >= CAST(@Since AS DATE)
          AND Status = N'Active'
        GROUP BY HotelId
    ) inventory
        ON inventory.HotelId = h.HotelId
    WHERE h.OwnerId = @OwnerId
    GROUP BY h.HotelId, h.HotelName, inventory.OccupancyLast30Days;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_Dashboard_AdminStats
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        (SELECT COUNT(*) FROM dbo.Users WHERE IsActive = 1) AS TotalUsers,
        (SELECT COUNT(*) FROM dbo.Hotels WHERE IsActive = 1) AS TotalActiveHotels,
        (SELECT COUNT(*) FROM dbo.Bookings) AS TotalBookings,
        (SELECT ISNULL(SUM(TotalAmount), 0) FROM dbo.Bookings WHERE BookingStatus = N'Confirmed') AS TotalRevenue;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_Report_AggregateDailyHotelStatistics
    @BusinessDate DATE = NULL,
    @BusinessStartUtc DATETIME2(7) = NULL,
    @BusinessEndUtc DATETIME2(7) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SET @BusinessDate = ISNULL(@BusinessDate, DATEADD(DAY, -1, CONVERT(date, SYSUTCDATETIME())));
    SET @BusinessStartUtc = ISNULL(@BusinessStartUtc, CONVERT(datetime2(7), @BusinessDate));
    SET @BusinessEndUtc = ISNULL(@BusinessEndUtc, DATEADD(DAY, 1, @BusinessStartUtc));

    IF @BusinessEndUtc <= @BusinessStartUtc
    BEGIN
        SET @BusinessEndUtc = DATEADD(DAY, 1, @BusinessStartUtc);
    END

    DECLARE @Changed TABLE (ActionName NVARCHAR(10) NOT NULL);
    DECLARE @ProcessedCount INT =
    (
        SELECT COUNT(1)
        FROM dbo.Hotels
        WHERE ISNULL(IsDeleted, 0) = 0
          AND ISNULL(IsActive, 1) = 1
          AND Status = 'Active'
    );

    ;WITH ActiveHotels AS
    (
        SELECT HotelId
        FROM dbo.Hotels
        WHERE ISNULL(IsDeleted, 0) = 0
          AND ISNULL(IsActive, 1) = 1
          AND Status = 'Active'
    ),
    InventoryStats AS
    (
        SELECT HotelId,
               SUM(TotalRooms) AS TotalRooms,
               SUM(AvailableRooms) AS AvailableRooms,
               SUM(BookedRooms) AS BookedRooms,
               SUM(BlockedRooms) AS BlockedRooms
        FROM dbo.RoomInventories
        WHERE InventoryDate = @BusinessDate
          AND Status = 'Active'
        GROUP BY HotelId
    ),
    BookingStats AS
    (
        SELECT h.HotelId,
               SUM(CASE WHEN b.CheckInDate = @BusinessDate AND b.BookingStatus NOT IN ('Cancelled','NoShow') THEN 1 ELSE 0 END) AS Arrivals,
               SUM(CASE WHEN b.CheckoutDate = @BusinessDate AND b.BookingStatus IN ('CheckedOut','CheckedIn') THEN 1 ELSE 0 END) AS Departures,
               SUM(CASE WHEN b.BookingStatus = 'CheckedIn' AND b.CheckInDate <= @BusinessDate AND b.CheckoutDate >= @BusinessDate THEN 1 ELSE 0 END) AS InHouseGuests,
               SUM(CASE WHEN b.CreatedOnUtc >= @BusinessStartUtc AND b.CreatedOnUtc < @BusinessEndUtc THEN 1 ELSE 0 END) AS NewBookings,
               SUM(CASE WHEN b.BookingStatus = 'Cancelled' AND ISNULL(b.ModifiedOnUtc, b.CreatedOnUtc) >= @BusinessStartUtc AND ISNULL(b.ModifiedOnUtc, b.CreatedOnUtc) < @BusinessEndUtc THEN 1 ELSE 0 END) AS CancelledBookings,
               SUM(CASE WHEN b.BookingStatus = 'NoShow' AND ISNULL(b.ModifiedOnUtc, b.CreatedOnUtc) >= @BusinessStartUtc AND ISNULL(b.ModifiedOnUtc, b.CreatedOnUtc) < @BusinessEndUtc THEN 1 ELSE 0 END) AS NoShowBookings,
               SUM(CASE WHEN b.BookingStatus NOT IN ('Cancelled','NoShow') THEN b.BalanceAmount ELSE 0 END) AS BalanceAmount
        FROM ActiveHotels h
        LEFT JOIN dbo.Bookings b
               ON b.HotelId = h.HotelId
              AND ISNULL(b.IsDeleted, 0) = 0
              AND (b.CheckInDate <= @BusinessDate OR b.CreatedOnUtc < @BusinessEndUtc)
              AND (b.CheckoutDate >= @BusinessDate OR (ISNULL(b.ModifiedOnUtc, b.CreatedOnUtc) >= @BusinessStartUtc AND ISNULL(b.ModifiedOnUtc, b.CreatedOnUtc) < @BusinessEndUtc))
        GROUP BY h.HotelId
    ),
    InvoiceLineStats AS
    (
        SELECT i.HotelId,
               SUM(CASE WHEN il.LineType = 'RoomCharge' THEN il.NetAmount ELSE 0 END) AS RoomRevenue,
               SUM(CASE WHEN il.LineType = 'ExtraCharge' THEN il.NetAmount ELSE 0 END) AS ExtraRevenue,
               SUM(il.TaxAmount) AS TaxAmount
        FROM dbo.Invoices i
        LEFT JOIN dbo.InvoiceLines il ON il.InvoiceId = i.InvoiceId
        WHERE i.InvoiceStatus NOT IN ('Cancelled','Voided')
          AND i.InvoiceDateUtc >= @BusinessStartUtc
          AND i.InvoiceDateUtc < @BusinessEndUtc
        GROUP BY i.HotelId
    ),
    InvoiceHeaderStats AS
    (
        SELECT HotelId,
               SUM(GrandTotalAmount) AS TotalRevenue
        FROM dbo.Invoices
        WHERE InvoiceStatus NOT IN ('Cancelled','Voided')
          AND InvoiceDateUtc >= @BusinessStartUtc
          AND InvoiceDateUtc < @BusinessEndUtc
        GROUP BY HotelId
    ),
    PaymentStats AS
    (
        SELECT HotelId,
               SUM(CASE WHEN PaymentDirection = 'In' AND PaymentStatus = 'Success' THEN PaymentAmount ELSE 0 END) AS PaidAmount
        FROM dbo.BookingPayments
        WHERE ISNULL(PaidOnUtc, CreatedOnUtc) >= @BusinessStartUtc
          AND ISNULL(PaidOnUtc, CreatedOnUtc) < @BusinessEndUtc
        GROUP BY HotelId
    ),
    SourceRows AS
    (
        SELECT h.HotelId,
               @BusinessDate AS BusinessDate,
               ISNULL(i.TotalRooms, 0) AS TotalRooms,
               ISNULL(i.AvailableRooms, 0) AS AvailableRooms,
               ISNULL(i.BookedRooms, 0) AS BookedRooms,
               ISNULL(bs.InHouseGuests, 0) AS OccupiedRooms,
               ISNULL(i.BlockedRooms, 0) AS BlockedRooms,
               ISNULL(bs.Arrivals, 0) AS Arrivals,
               ISNULL(bs.Departures, 0) AS Departures,
               ISNULL(bs.InHouseGuests, 0) AS InHouseGuests,
               ISNULL(bs.NewBookings, 0) AS NewBookings,
               ISNULL(bs.CancelledBookings, 0) AS CancelledBookings,
               ISNULL(bs.NoShowBookings, 0) AS NoShowBookings,
               ISNULL(inv.RoomRevenue, 0) AS RoomRevenue,
               ISNULL(inv.ExtraRevenue, 0) AS ExtraRevenue,
               ISNULL(inv.TaxAmount, 0) AS TaxAmount,
               ISNULL(invh.TotalRevenue, 0) AS TotalRevenue,
               ISNULL(pay.PaidAmount, 0) AS PaidAmount,
               ISNULL(bs.BalanceAmount, 0) AS BalanceAmount,
               CAST(CASE WHEN ISNULL(i.TotalRooms, 0) - ISNULL(i.BlockedRooms, 0) = 0 THEN 0
                         ELSE ISNULL(i.BookedRooms, 0) * 100.0 / NULLIF(ISNULL(i.TotalRooms, 0) - ISNULL(i.BlockedRooms, 0), 0) END AS decimal(7,2)) AS OccupancyPercentage,
               CAST(CASE WHEN ISNULL(i.BookedRooms, 0) = 0 THEN 0
                         ELSE ISNULL(inv.RoomRevenue, 0) / NULLIF(ISNULL(i.BookedRooms, 0), 0) END AS decimal(18,2)) AS AverageDailyRate,
               CAST(CASE WHEN ISNULL(i.TotalRooms, 0) - ISNULL(i.BlockedRooms, 0) = 0 THEN 0
                         ELSE ISNULL(inv.RoomRevenue, 0) / NULLIF(ISNULL(i.TotalRooms, 0) - ISNULL(i.BlockedRooms, 0), 0) END AS decimal(18,2)) AS RevPar
        FROM ActiveHotels h
        LEFT JOIN InventoryStats i ON i.HotelId = h.HotelId
        LEFT JOIN BookingStats bs ON bs.HotelId = h.HotelId
        LEFT JOIN InvoiceLineStats inv ON inv.HotelId = h.HotelId
        LEFT JOIN InvoiceHeaderStats invh ON invh.HotelId = h.HotelId
        LEFT JOIN PaymentStats pay ON pay.HotelId = h.HotelId
    )
    MERGE dbo.DailyHotelStatistics AS target
    USING SourceRows AS source
       ON target.HotelId = source.HotelId
      AND target.BusinessDate = source.BusinessDate
    WHEN MATCHED AND EXISTS
    (
        SELECT source.TotalRooms, source.AvailableRooms, source.BookedRooms, source.OccupiedRooms, source.BlockedRooms, source.Arrivals,
               source.Departures, source.InHouseGuests, source.NewBookings, source.CancelledBookings, source.NoShowBookings, source.RoomRevenue,
               source.ExtraRevenue, source.TaxAmount, source.TotalRevenue, source.PaidAmount, source.BalanceAmount, source.OccupancyPercentage,
               source.AverageDailyRate, source.RevPar
        EXCEPT
        SELECT target.TotalRooms, target.AvailableRooms, target.BookedRooms, target.OccupiedRooms, target.BlockedRooms, target.Arrivals,
               target.Departures, target.InHouseGuests, target.NewBookings, target.CancelledBookings, target.NoShowBookings, target.RoomRevenue,
               target.ExtraRevenue, target.TaxAmount, target.TotalRevenue, target.PaidAmount, target.BalanceAmount, target.OccupancyPercentage,
               target.AverageDailyRate, target.RevPar
    ) THEN
        UPDATE SET TotalRooms = source.TotalRooms,
                   AvailableRooms = source.AvailableRooms,
                   BookedRooms = source.BookedRooms,
                   OccupiedRooms = source.OccupiedRooms,
                   BlockedRooms = source.BlockedRooms,
                   Arrivals = source.Arrivals,
                   Departures = source.Departures,
                   InHouseGuests = source.InHouseGuests,
                   NewBookings = source.NewBookings,
                   CancelledBookings = source.CancelledBookings,
                   NoShowBookings = source.NoShowBookings,
                   RoomRevenue = source.RoomRevenue,
                   ExtraRevenue = source.ExtraRevenue,
                   TaxAmount = source.TaxAmount,
                   TotalRevenue = source.TotalRevenue,
                   PaidAmount = source.PaidAmount,
                   BalanceAmount = source.BalanceAmount,
                   OccupancyPercentage = source.OccupancyPercentage,
                   AverageDailyRate = source.AverageDailyRate,
                   RevPar = source.RevPar,
                   CalculatedOnUtc = SYSUTCDATETIME()
    WHEN NOT MATCHED THEN
        INSERT (HotelId, BusinessDate, TotalRooms, AvailableRooms, BookedRooms, OccupiedRooms, BlockedRooms, Arrivals, Departures, InHouseGuests, NewBookings, CancelledBookings, NoShowBookings, RoomRevenue, ExtraRevenue, TaxAmount, TotalRevenue, PaidAmount, BalanceAmount, OccupancyPercentage, AverageDailyRate, RevPar)
        VALUES (source.HotelId, source.BusinessDate, source.TotalRooms, source.AvailableRooms, source.BookedRooms, source.OccupiedRooms, source.BlockedRooms, source.Arrivals, source.Departures, source.InHouseGuests, source.NewBookings, source.CancelledBookings, source.NoShowBookings, source.RoomRevenue, source.ExtraRevenue, source.TaxAmount, source.TotalRevenue, source.PaidAmount, source.BalanceAmount, source.OccupancyPercentage, source.AverageDailyRate, source.RevPar)
    OUTPUT $action INTO @Changed;

    DECLARE @InsertedCount INT = (SELECT COUNT(1) FROM @Changed WHERE ActionName = 'INSERT');
    DECLARE @UpdatedCount INT = (SELECT COUNT(1) FROM @Changed WHERE ActionName = 'UPDATE');
    DECLARE @ChangedCount INT = @InsertedCount + @UpdatedCount;

    SELECT @BusinessDate AS BusinessDate,
           @ProcessedCount AS AggregatedCount,
           @ProcessedCount AS ProcessedCount,
           @ChangedCount AS ChangedCount,
           @InsertedCount AS InsertedCount,
           @UpdatedCount AS UpdatedCount;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_Report_GetDefinitions
    @LanguageCode NVARCHAR(10) = 'en-IN',
    @Category NVARCHAR(50) = NULL,
    @ActiveOnly BIT = 1
AS
BEGIN
    SET NOCOUNT ON;

    SELECT Id, ReportCode, ReportName, ReportCategory, Description, RoutePath, ApiEndpoint,
           SupportsExportExcel, SupportsExportPdf, DisplayOrder, Status
    FROM dbo.ReportDefinitions
    WHERE (@Category IS NULL OR ReportCategory = @Category)
      AND (@ActiveOnly = 0 OR Status = 'Active')
    ORDER BY ReportCategory, DisplayOrder, ReportName;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_Dashboard_FrontDesk
    @HotelId UNIQUEIDENTIFIER,
    @LanguageCode NVARCHAR(10) = 'en-IN',
    @BusinessDate DATE
AS
BEGIN
    SET NOCOUNT ON;

    ;WITH BookingFlags AS
    (
        SELECT b.*,
               CASE WHEN EXISTS
               (
                   SELECT 1
                   FROM dbo.BookingRoomAssignments bra
                   WHERE bra.BookingId = b.BookingId
                     AND bra.AssignmentStatus IN ('Active','Assigned','CheckedIn')
               ) THEN 1 ELSE 0 END AS HasActiveAssignment
        FROM dbo.Bookings b
        WHERE b.HotelId = @HotelId AND ISNULL(b.IsDeleted, 0) = 0
    )
    SELECT
        SUM(CASE WHEN b.CheckInDate = @BusinessDate AND b.BookingStatus IN ('Confirmed','Hold','PendingPayment') THEN 1 ELSE 0 END) AS Arrivals,
        SUM(CASE WHEN b.CheckoutDate = @BusinessDate AND b.BookingStatus = 'CheckedIn' THEN 1 ELSE 0 END) AS Departures,
        SUM(CASE WHEN b.BookingStatus = 'CheckedIn' THEN 1 ELSE 0 END) AS InHouseGuests,
        SUM(CASE WHEN b.CheckInDate = @BusinessDate AND b.BookingStatus IN ('Confirmed','Hold','PendingPayment') THEN 1 ELSE 0 END) AS PendingCheckIns,
        SUM(CASE WHEN b.CheckoutDate <= @BusinessDate AND b.BookingStatus = 'CheckedIn' THEN 1 ELSE 0 END) AS PendingCheckouts,
        SUM(CASE WHEN b.CheckInDate = @BusinessDate AND b.BookingStatus IN ('Confirmed','Hold','PendingPayment')
                  AND b.HasActiveAssignment = 0 THEN 1 ELSE 0 END) AS UnassignedRooms,
        SUM(CASE WHEN b.BalanceAmount > 0 THEN 1 ELSE 0 END) AS BalanceDueBookings,
        SUM(CASE WHEN b.CheckInDate < @BusinessDate AND b.BookingStatus IN ('Confirmed','Hold') THEN 1 ELSE 0 END) AS NoShowPending,
        ISNULL((SELECT SUM(AvailableRooms) FROM dbo.RoomInventories WHERE HotelId = @HotelId AND InventoryDate = @BusinessDate AND Status = 'Active'), 0) AS AvailableRooms,
        SUM(CASE WHEN b.BalanceAmount > 0 THEN b.BalanceAmount ELSE 0 END) AS BalanceDueAmount
    FROM BookingFlags b;

    SELECT TOP (8) b.BookingId AS EntityId, ISNULL(b.BookingNumber, '') AS PrimaryText,
           LTRIM(RTRIM(CONCAT(ISNULL(g.FirstName, ''), ' ', ISNULL(g.LastName, '')))) AS SecondaryText,
           b.BookingStatus AS Status, b.BalanceAmount AS Amount, b.CheckInDate AS BusinessDate
    FROM dbo.Bookings b
    LEFT JOIN dbo.Guests g ON g.GuestId = b.PrimaryGuestId
    WHERE b.HotelId = @HotelId AND b.CheckInDate = @BusinessDate AND b.BookingStatus IN ('Confirmed','Hold','PendingPayment') AND ISNULL(b.IsDeleted, 0) = 0
    ORDER BY b.ExpectedArrivalTime, b.BookingNumber;

    SELECT TOP (8) b.BookingId AS EntityId, ISNULL(b.BookingNumber, '') AS PrimaryText,
           LTRIM(RTRIM(CONCAT(ISNULL(g.FirstName, ''), ' ', ISNULL(g.LastName, '')))) AS SecondaryText,
           b.PaymentStatus AS Status, b.BalanceAmount AS Amount, b.CheckoutDate AS BusinessDate
    FROM dbo.Bookings b
    LEFT JOIN dbo.Guests g ON g.GuestId = b.PrimaryGuestId
    WHERE b.HotelId = @HotelId AND b.CheckoutDate <= @BusinessDate AND b.BookingStatus = 'CheckedIn' AND ISNULL(b.IsDeleted, 0) = 0
    ORDER BY b.CheckoutDate, b.BookingNumber;

    SELECT TOP (8) b.BookingId AS EntityId, ISNULL(b.BookingNumber, '') AS PrimaryText,
           LTRIM(RTRIM(CONCAT(ISNULL(g.FirstName, ''), ' ', ISNULL(g.LastName, '')))) AS SecondaryText,
           b.BookingStatus AS Status, b.BalanceAmount AS Amount, b.CheckoutDate AS BusinessDate
    FROM dbo.Bookings b
    LEFT JOIN dbo.Guests g ON g.GuestId = b.PrimaryGuestId
    WHERE b.HotelId = @HotelId AND b.BookingStatus = 'CheckedIn' AND ISNULL(b.IsDeleted, 0) = 0
    ORDER BY b.CheckoutDate, b.BookingNumber;

    SELECT TOP (8) r.RoomId AS EntityId, r.RoomNumber AS PrimaryText,
           COALESCE(NULLIF(rtt.RoomTypeName, N''), NULLIF(rt.RoomTypeName, N''), rt.Name) AS SecondaryText, r.HousekeepingStatus AS Status,
           CAST(NULL AS decimal(18,2)) AS Amount, @BusinessDate AS BusinessDate
    FROM dbo.Rooms r
    LEFT JOIN dbo.RoomTypes rt ON rt.RoomTypeId = r.RoomTypeId
    LEFT JOIN dbo.RoomTypeTranslations rtt ON rtt.RoomTypeId = r.RoomTypeId AND rtt.LanguageCode = @LanguageCode
    WHERE r.HotelId = @HotelId AND ISNULL(r.IsDeleted, 0) = 0 AND r.HousekeepingStatus = 'Dirty'
    ORDER BY r.RoomNumber;

    SELECT TOP (8) b.BookingId AS EntityId, ISNULL(b.BookingNumber, '') AS PrimaryText,
           LTRIM(RTRIM(CONCAT(ISNULL(g.FirstName, ''), ' ', ISNULL(g.LastName, '')))) AS SecondaryText,
           b.PaymentStatus AS Status, b.BalanceAmount AS Amount, b.CheckoutDate AS BusinessDate
    FROM dbo.Bookings b
    LEFT JOIN dbo.Guests g ON g.GuestId = b.PrimaryGuestId
    WHERE b.HotelId = @HotelId AND b.BalanceAmount > 0 AND ISNULL(b.IsDeleted, 0) = 0
    ORDER BY b.CheckoutDate, b.BookingNumber;

    SELECT TOP (8) mr.Id AS EntityId, mr.RequestNumber AS PrimaryText, r.RoomNumber AS SecondaryText,
           mr.Priority AS Status, CAST(NULL AS decimal(18,2)) AS Amount, CAST(mr.ReportedOnUtc AS date) AS BusinessDate
    FROM dbo.MaintenanceRequests mr
    INNER JOIN dbo.Rooms r ON r.RoomId = mr.RoomId
    WHERE mr.HotelId = @HotelId AND mr.RequestStatus IN ('Open','Assigned','InProgress','Reopened')
    ORDER BY CASE mr.Priority WHEN 'Urgent' THEN 0 WHEN 'High' THEN 1 WHEN 'Normal' THEN 2 ELSE 3 END, mr.ReportedOnUtc;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_Dashboard_Management
    @HotelId UNIQUEIDENTIFIER,
    @LanguageCode NVARCHAR(10) = 'en-IN',
    @FromDate DATE,
    @ToDate DATE
AS
BEGIN
    SET NOCOUNT ON;

    ;WITH BookingScope AS
    (
        SELECT *
        FROM dbo.Bookings
        WHERE HotelId = @HotelId
          AND ISNULL(IsDeleted, 0) = 0
          AND CheckInDate <= @ToDate
          AND CheckoutDate >= @FromDate
    ),
    InvoiceScope AS
    (
        SELECT *
        FROM dbo.Invoices
        WHERE HotelId = @HotelId
          AND InvoiceStatus NOT IN ('Cancelled','Voided')
          AND CAST(InvoiceDateUtc AS date) BETWEEN @FromDate AND @ToDate
    ),
    InventoryScope AS
    (
        SELECT *
        FROM dbo.RoomInventories
        WHERE HotelId = @HotelId
          AND InventoryDate BETWEEN @FromDate AND @ToDate
          AND Status = 'Active'
    )
    SELECT
        (SELECT COUNT(1) FROM BookingScope) AS TotalBookings,
        (SELECT COUNT(1) FROM BookingScope WHERE BookingStatus = 'Confirmed') AS ConfirmedBookings,
        (SELECT COUNT(1) FROM BookingScope WHERE BookingStatus = 'CheckedIn') AS CheckedInBookings,
        (SELECT COUNT(1) FROM BookingScope WHERE BookingStatus = 'CheckedOut') AS CheckedOutBookings,
        (SELECT COUNT(1) FROM BookingScope WHERE BookingStatus = 'Cancelled') AS CancelledBookings,
        (SELECT COUNT(1) FROM BookingScope WHERE BookingStatus = 'NoShow') AS NoShowBookings,
        CAST(CASE WHEN SUM(NULLIF(TotalRooms - BlockedRooms, 0)) IS NULL THEN 0
                  ELSE SUM(BookedRooms) * 100.0 / NULLIF(SUM(TotalRooms - BlockedRooms), 0) END AS decimal(7,2)) AS OccupancyPercentage,
        ISNULL((SELECT SUM(NetAmount) FROM dbo.InvoiceLines il INNER JOIN InvoiceScope i ON i.InvoiceId = il.InvoiceId WHERE il.LineType = 'RoomCharge'), 0) AS RoomRevenue,
        ISNULL((SELECT SUM(NetAmount) FROM dbo.InvoiceLines il INNER JOIN InvoiceScope i ON i.InvoiceId = il.InvoiceId WHERE il.LineType = 'ExtraCharge'), 0) AS ExtraRevenue,
        ISNULL((SELECT SUM(GrandTotalAmount) FROM InvoiceScope), 0) AS TotalRevenue,
        ISNULL((SELECT SUM(CASE WHEN PaymentDirection = 'In' AND PaymentStatus = 'Success' THEN PaymentAmount ELSE 0 END) FROM dbo.BookingPayments WHERE HotelId = @HotelId AND CAST(ISNULL(PaidOnUtc, CreatedOnUtc) AS date) BETWEEN @FromDate AND @ToDate), 0) AS PaidAmount,
        ISNULL((SELECT SUM(BalanceAmount) FROM BookingScope WHERE BookingStatus NOT IN ('Cancelled','NoShow')), 0) AS BalanceAmount,
        CAST(CASE WHEN ISNULL((SELECT COUNT(1) FROM dbo.InvoiceLines il INNER JOIN InvoiceScope i ON i.InvoiceId = il.InvoiceId WHERE il.LineType = 'RoomCharge'), 0) = 0 THEN 0
                  ELSE ISNULL((SELECT SUM(NetAmount) FROM dbo.InvoiceLines il INNER JOIN InvoiceScope i ON i.InvoiceId = il.InvoiceId WHERE il.LineType = 'RoomCharge'), 0) /
                       NULLIF((SELECT COUNT(1) FROM dbo.InvoiceLines il INNER JOIN InvoiceScope i ON i.InvoiceId = il.InvoiceId WHERE il.LineType = 'RoomCharge'), 0) END AS decimal(18,2)) AS AverageDailyRate,
        CAST(CASE WHEN SUM(TotalRooms - BlockedRooms) = 0 THEN 0
                  ELSE ISNULL((SELECT SUM(NetAmount) FROM dbo.InvoiceLines il INNER JOIN InvoiceScope i ON i.InvoiceId = il.InvoiceId WHERE il.LineType = 'RoomCharge'), 0) /
                       NULLIF(SUM(TotalRooms - BlockedRooms), 0) END AS decimal(18,2)) AS RevenuePerAvailableRoom
    FROM InventoryScope;

    SELECT CAST(i.InvoiceDateUtc AS date) AS BusinessDate,
           CONVERT(varchar(10), CAST(i.InvoiceDateUtc AS date), 120) AS Label,
           SUM(CASE WHEN il.LineType = 'RoomCharge' THEN il.NetAmount ELSE 0 END) AS RoomRevenue,
           SUM(CASE WHEN il.LineType = 'ExtraCharge' THEN il.NetAmount ELSE 0 END) AS ExtraRevenue,
           SUM(il.TaxAmount) AS TaxAmount,
           SUM(il.NetAmount) AS TotalRevenue
    FROM dbo.Invoices i
    INNER JOIN dbo.InvoiceLines il ON il.InvoiceId = i.InvoiceId
    WHERE i.HotelId = @HotelId AND i.InvoiceStatus NOT IN ('Cancelled','Voided') AND CAST(i.InvoiceDateUtc AS date) BETWEEN @FromDate AND @ToDate
    GROUP BY CAST(i.InvoiceDateUtc AS date)
    ORDER BY BusinessDate;

    SELECT InventoryDate AS BusinessDate, CONVERT(varchar(10), InventoryDate, 120) AS Label,
           SUM(TotalRooms) AS TotalRooms, SUM(BookedRooms) AS BookedRooms, SUM(BlockedRooms) AS BlockedRooms,
           SUM(TotalRooms - BookedRooms - BlockedRooms) AS AvailableRooms,
           CAST(CASE WHEN SUM(TotalRooms - BlockedRooms) = 0 THEN 0 ELSE SUM(BookedRooms) * 100.0 / NULLIF(SUM(TotalRooms - BlockedRooms), 0) END AS decimal(7,2)) AS OccupancyPercentage
    FROM dbo.RoomInventories
    WHERE HotelId = @HotelId AND InventoryDate BETWEEN @FromDate AND @ToDate AND Status = 'Active'
    GROUP BY InventoryDate
    ORDER BY InventoryDate;

    SELECT COALESCE(NULLIF(bst.TranslatedValue, N''), bs.BookingSourceName, CASE WHEN @LanguageCode = 'mr-IN' THEN N'थेट' ELSE N'Direct' END) AS BookingSourceName,
           COUNT(1) AS BookingCount,
           SUM(ISNULL(b.GrandTotalAmount, 0)) AS RevenueAmount
    FROM dbo.Bookings b
    LEFT JOIN dbo.BookingSources bs ON bs.Id = b.BookingSourceId
    LEFT JOIN dbo.EntityTranslations bst
        ON bst.EntityType = N'BookingSources'
       AND bst.EntityId = CONVERT(nvarchar(100), bs.Id)
       AND bst.FieldName = N'BookingSourceName'
       AND bst.LanguageCode = @LanguageCode
    WHERE b.HotelId = @HotelId AND ISNULL(b.IsDeleted, 0) = 0 AND b.CheckInDate <= @ToDate AND b.CheckoutDate >= @FromDate
    GROUP BY COALESCE(NULLIF(bst.TranslatedValue, N''), bs.BookingSourceName, CASE WHEN @LanguageCode = 'mr-IN' THEN N'थेट' ELSE N'Direct' END)
    ORDER BY BookingCount DESC;

    SELECT brl.RoomTypeId, COALESCE(NULLIF(rtt.RoomTypeName, N''), NULLIF(rt.RoomTypeName, N''), brl.RoomTypeNameSnapshot, N'Room') AS RoomTypeName,
           SUM(ISNULL(brl.NumberOfRooms, 1)) AS RoomsSold,
           SUM(ISNULL(bdr.TotalAmount, brl.LineTotalAmount)) AS RoomRevenue,
           CAST(0 AS decimal(7,2)) AS OccupancyPercentage,
           CAST(SUM(ISNULL(bdr.TotalAmount, brl.LineTotalAmount)) / NULLIF(SUM(ISNULL(brl.NumberOfRooms, 1)), 0) AS decimal(18,2)) AS AverageDailyRate,
           CAST(0 AS decimal(18,2)) AS RevenuePerAvailableRoom
    FROM dbo.BookingRoomLines brl
    INNER JOIN dbo.Bookings b ON b.BookingId = brl.BookingId
    LEFT JOIN dbo.BookingDailyRates bdr ON bdr.BookingRoomLineId = brl.Id
    LEFT JOIN dbo.RoomTypes rt ON rt.RoomTypeId = brl.RoomTypeId
    LEFT JOIN dbo.RoomTypeTranslations rtt ON rtt.RoomTypeId = brl.RoomTypeId AND rtt.LanguageCode = @LanguageCode
    WHERE b.HotelId = @HotelId AND ISNULL(b.IsDeleted, 0) = 0 AND b.BookingStatus NOT IN ('Cancelled','NoShow') AND b.CheckInDate <= @ToDate AND b.CheckoutDate >= @FromDate
    GROUP BY brl.RoomTypeId, COALESCE(NULLIF(rtt.RoomTypeName, N''), NULLIF(rt.RoomTypeName, N''), brl.RoomTypeNameSnapshot, N'Room')
    ORDER BY RoomRevenue DESC;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_Dashboard_Revenue
    @HotelId UNIQUEIDENTIFIER,
    @LanguageCode NVARCHAR(10) = 'en-IN',
    @FromDate DATE,
    @ToDate DATE,
    @GroupBy NVARCHAR(10) = 'day'
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        ISNULL(SUM(CASE WHEN il.LineType = 'RoomCharge' THEN il.NetAmount ELSE 0 END), 0) AS RoomRevenue,
        ISNULL(SUM(CASE WHEN il.LineType = 'ExtraCharge' THEN il.NetAmount ELSE 0 END), 0) AS ExtraRevenue,
        ISNULL(MAX(invoiceTotals.InvoiceRevenue), 0) AS InvoiceRevenue,
        ISNULL(SUM(il.TaxAmount), 0) AS TaxAmount,
        ISNULL(MAX(paymentTotals.PaymentCollection), 0) AS PaymentCollection,
        ISNULL(MAX(paymentTotals.RefundAmount), 0) AS RefundAmount,
        ISNULL(MAX(balanceTotals.OutstandingBalance), 0) AS OutstandingBalance
    FROM dbo.Invoices i
    LEFT JOIN dbo.InvoiceLines il ON il.InvoiceId = i.InvoiceId
    OUTER APPLY (SELECT SUM(GrandTotalAmount) AS InvoiceRevenue FROM dbo.Invoices WHERE HotelId = @HotelId AND InvoiceStatus NOT IN ('Cancelled','Voided') AND CAST(InvoiceDateUtc AS date) BETWEEN @FromDate AND @ToDate) invoiceTotals
    OUTER APPLY (SELECT
                    SUM(CASE WHEN PaymentDirection = 'In' AND PaymentStatus = 'Success' THEN PaymentAmount ELSE 0 END) AS PaymentCollection,
                    SUM(CASE WHEN PaymentDirection = 'Out' AND PaymentType = 'Refund' AND PaymentStatus IN ('Success','Refunded') THEN PaymentAmount ELSE 0 END) AS RefundAmount
                 FROM dbo.BookingPayments WHERE HotelId = @HotelId AND CAST(ISNULL(PaidOnUtc, CreatedOnUtc) AS date) BETWEEN @FromDate AND @ToDate) paymentTotals
    OUTER APPLY (SELECT SUM(BalanceAmount) AS OutstandingBalance FROM dbo.Bookings WHERE HotelId = @HotelId AND ISNULL(IsDeleted, 0) = 0 AND BalanceAmount > 0) balanceTotals
    WHERE i.HotelId = @HotelId AND i.InvoiceStatus NOT IN ('Cancelled','Voided') AND CAST(i.InvoiceDateUtc AS date) BETWEEN @FromDate AND @ToDate;

    SELECT CAST(i.InvoiceDateUtc AS date) AS BusinessDate,
           CONVERT(varchar(10), CAST(i.InvoiceDateUtc AS date), 120) AS Label,
           SUM(CASE WHEN il.LineType = 'RoomCharge' THEN il.NetAmount ELSE 0 END) AS RoomRevenue,
           SUM(CASE WHEN il.LineType = 'ExtraCharge' THEN il.NetAmount ELSE 0 END) AS ExtraRevenue,
           SUM(il.TaxAmount) AS TaxAmount,
           SUM(il.NetAmount) AS TotalRevenue
    FROM dbo.Invoices i
    INNER JOIN dbo.InvoiceLines il ON il.InvoiceId = i.InvoiceId
    WHERE i.HotelId = @HotelId AND i.InvoiceStatus NOT IN ('Cancelled','Voided') AND CAST(i.InvoiceDateUtc AS date) BETWEEN @FromDate AND @ToDate
    GROUP BY CAST(i.InvoiceDateUtc AS date)
    ORDER BY BusinessDate;

    SELECT COALESCE(NULLIF(pmt.TranslatedValue, N''), pm.PaymentMethodName, bp.PaymentMode) AS PaymentMethodName,
           bp.PaymentMode,
           SUM(bp.PaymentAmount) AS Amount,
           COUNT(1) AS PaymentCount
    FROM dbo.BookingPayments bp
    LEFT JOIN dbo.PaymentMethods pm ON pm.Id = bp.PaymentMethodId
    LEFT JOIN dbo.EntityTranslations pmt
        ON pmt.EntityType = N'PaymentMethods'
       AND pmt.EntityId = CONVERT(nvarchar(100), pm.Id)
       AND pmt.FieldName = N'PaymentMethodName'
       AND pmt.LanguageCode = @LanguageCode
    WHERE bp.HotelId = @HotelId
      AND bp.PaymentStatus = 'Success'
      AND bp.PaymentDirection = 'In'
      AND CAST(ISNULL(bp.PaidOnUtc, bp.CreatedOnUtc) AS date) BETWEEN @FromDate AND @ToDate
    GROUP BY COALESCE(NULLIF(pmt.TranslatedValue, N''), pm.PaymentMethodName, bp.PaymentMode), bp.PaymentMode
    ORDER BY Amount DESC;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_Dashboard_HousekeepingSummary
    @HotelId UNIQUEIDENTIFIER,
    @BusinessDate DATE
AS
BEGIN
    SET NOCOUNT ON;

    SELECT @HotelId AS HotelId,
           @BusinessDate AS BusinessDate,
           SUM(CASE WHEN r.HousekeepingStatus = 'Dirty' THEN 1 ELSE 0 END) AS DirtyRooms,
           SUM(CASE WHEN r.HousekeepingStatus = 'InCleaning' THEN 1 ELSE 0 END) AS InCleaningRooms,
           SUM(CASE WHEN r.HousekeepingStatus = 'Clean' THEN 1 ELSE 0 END) AS CleanRooms,
           SUM(CASE WHEN r.HousekeepingStatus = 'Inspected' THEN 1 ELSE 0 END) AS InspectedRooms,
           ISNULL((SELECT COUNT(1) FROM dbo.HousekeepingTasks WHERE HotelId = @HotelId AND ScheduledDate = @BusinessDate AND TaskStatus = 'Pending'), 0) AS PendingTasks,
           ISNULL((SELECT COUNT(1) FROM dbo.HousekeepingTasks WHERE HotelId = @HotelId AND ScheduledDate = @BusinessDate AND TaskStatus = 'Assigned'), 0) AS AssignedTasks,
           ISNULL((SELECT COUNT(1) FROM dbo.HousekeepingTasks WHERE HotelId = @HotelId AND ScheduledDate = @BusinessDate AND TaskStatus IN ('Completed','Inspected')), 0) AS CompletedTasks,
           ISNULL((SELECT COUNT(1) FROM dbo.HousekeepingTasks WHERE HotelId = @HotelId AND ScheduledDate = @BusinessDate AND TaskStatus = 'FailedInspection'), 0) AS FailedInspections
    FROM dbo.Rooms r
    WHERE r.HotelId = @HotelId AND ISNULL(r.IsDeleted, 0) = 0;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_Dashboard_MaintenanceSummary
    @HotelId UNIQUEIDENTIFIER,
    @BusinessDate DATE
AS
BEGIN
    SET NOCOUNT ON;

    SELECT @HotelId AS HotelId,
           @BusinessDate AS BusinessDate,
           ISNULL(SUM(CASE WHEN mr.RequestStatus IN ('Open','Reopened') THEN 1 ELSE 0 END), 0) AS OpenRequests,
           ISNULL(SUM(CASE WHEN mr.RequestStatus = 'Assigned' THEN 1 ELSE 0 END), 0) AS AssignedRequests,
           ISNULL(SUM(CASE WHEN mr.RequestStatus = 'InProgress' THEN 1 ELSE 0 END), 0) AS InProgressRequests,
           ISNULL(SUM(CASE WHEN mr.RequestStatus = 'Completed' AND CAST(ISNULL(mr.CompletedOnUtc, mr.ModifiedOnUtc) AS date) = @BusinessDate THEN 1 ELSE 0 END), 0) AS CompletedRequests,
           ISNULL(SUM(CASE WHEN mr.Priority = 'Urgent' AND mr.RequestStatus NOT IN ('Completed','Cancelled') THEN 1 ELSE 0 END), 0) AS UrgentRequests,
           ISNULL((SELECT COUNT(1) FROM dbo.Rooms WHERE HotelId = @HotelId AND MaintenanceStatus = 'OutOfService' AND ISNULL(IsDeleted, 0) = 0), 0) AS OutOfServiceRooms,
           ISNULL((SELECT COUNT(1) FROM dbo.Rooms WHERE HotelId = @HotelId AND MaintenanceStatus = 'OutOfOrder' AND ISNULL(IsDeleted, 0) = 0), 0) AS OutOfOrderRooms,
           CAST(ISNULL(AVG(CASE WHEN mr.CompletedOnUtc IS NOT NULL THEN DATEDIFF(MINUTE, mr.ReportedOnUtc, mr.CompletedOnUtc) / 60.0 END), 0) AS decimal(18,2)) AS AverageResolutionHours
    FROM dbo.MaintenanceRequests mr
    WHERE mr.HotelId = @HotelId;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_Report_CreateExportHistory
    @ReportCode NVARCHAR(50),
    @HotelId UNIQUEIDENTIFIER = NULL,
    @LanguageCode NVARCHAR(10) = 'en-IN',
    @ExportFormat NVARCHAR(20),
    @FilterJson NVARCHAR(MAX) = NULL,
    @FileName NVARCHAR(255) = NULL,
    @RequestedBy UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @ReportDefinitionId INT;
    SELECT @ReportDefinitionId = Id FROM dbo.ReportDefinitions WHERE ReportCode = @ReportCode AND Status = 'Active';

    IF @ReportDefinitionId IS NULL
    BEGIN
        SELECT TOP (0) CAST(NULL AS uniqueidentifier) AS ExportId, CAST(NULL AS nvarchar(50)) AS ReportCode,
               CAST(NULL AS nvarchar(20)) AS ExportFormat, CAST(NULL AS nvarchar(30)) AS ExportStatus,
               CAST(NULL AS nvarchar(255)) AS FileName, CAST(NULL AS nvarchar(1000)) AS FileUrl,
               CAST(NULL AS datetime2) AS RequestedOnUtc;
        RETURN;
    END

    DECLARE @Id UNIQUEIDENTIFIER = NEWID();

    INSERT INTO dbo.ReportExportHistories
        (Id, HotelId, ReportDefinitionId, LanguageCode, ExportFormat, FilterJson, FileName, FileUrl, ExportStatus, RequestedBy)
    VALUES
        (@Id, @HotelId, @ReportDefinitionId, ISNULL(@LanguageCode, 'en-IN'), @ExportFormat, @FilterJson, @FileName, NULL, 'Completed', @RequestedBy);

    SELECT h.Id AS ExportId, d.ReportCode, h.ExportFormat, h.ExportStatus, h.FileName, h.FileUrl, h.RequestedOnUtc
    FROM dbo.ReportExportHistories h
    INNER JOIN dbo.ReportDefinitions d ON d.Id = h.ReportDefinitionId
    WHERE h.Id = @Id;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_Report_Execute
    @ReportCode NVARCHAR(50),
    @LanguageCode NVARCHAR(10) = 'en-IN',
    @HotelId UNIQUEIDENTIFIER = NULL,
    @FromDate DATE = NULL,
    @ToDate DATE = NULL,
    @DateType NVARCHAR(30) = NULL,
    @BookingStatus NVARCHAR(30) = NULL,
    @PaymentStatus NVARCHAR(30) = NULL,
    @RoomTypeId UNIQUEIDENTIFIER = NULL,
    @BookingSourceId INT = NULL,
    @PaymentMethodId INT = NULL,
    @SearchText NVARCHAR(200) = NULL,
    @PageNumber INT = 1,
    @PageSize INT = 25,
    @SortBy NVARCHAR(80) = NULL,
    @SortDirection NVARCHAR(4) = 'asc'
AS
BEGIN
    SET NOCOUNT ON;

    SET @PageNumber = CASE WHEN @PageNumber < 1 THEN 1 ELSE @PageNumber END;
    SET @PageSize = CASE WHEN @PageSize < 1 OR @PageSize > 200 THEN 25 ELSE @PageSize END;
    SET @FromDate = ISNULL(@FromDate, DATEFROMPARTS(YEAR(SYSUTCDATETIME()), MONTH(SYSUTCDATETIME()), 1));
    SET @ToDate = ISNULL(@ToDate, @FromDate);

    DECLARE @Offset INT = (@PageNumber - 1) * @PageSize;
    DECLARE @LikeSearch NVARCHAR(210) = CASE WHEN NULLIF(LTRIM(RTRIM(@SearchText)), '') IS NULL THEN NULL ELSE '%' + LTRIM(RTRIM(@SearchText)) + '%' END;

    DECLARE @ReportName NVARCHAR(150), @ReportCategory NVARCHAR(50);
    SELECT @ReportName = ReportName, @ReportCategory = ReportCategory
    FROM dbo.ReportDefinitions
    WHERE ReportCode = @ReportCode AND Status = 'Active';

    IF @ReportName IS NULL
    BEGIN
        SELECT TOP (0) CAST(NULL AS nvarchar(50)) AS ReportCode, CAST(NULL AS nvarchar(150)) AS ReportName, CAST(NULL AS nvarchar(50)) AS ReportCategory;
        RETURN;
    END

    SELECT @ReportCode AS ReportCode, @ReportName AS ReportName, @ReportCategory AS ReportCategory;

    CREATE TABLE #Columns
    (
        [Key] NVARCHAR(80) NOT NULL,
        Label NVARCHAR(120) NOT NULL,
        DataType NVARCHAR(30) NOT NULL,
        Align NVARCHAR(20) NOT NULL,
        DisplayOrder INT NOT NULL
    );

    CREATE TABLE #Rows
    (
        RowNumber INT IDENTITY(1,1) NOT NULL,
        BookingId UNIQUEIDENTIFIER NULL,
        BookingNumber NVARCHAR(50) NULL,
        ReportDate DATE NULL,
        GuestName NVARCHAR(250) NULL,
        Mobile NVARCHAR(30) NULL,
        CheckInDate DATE NULL,
        CheckoutDate DATE NULL,
        Nights INT NULL,
        RoomType NVARCHAR(150) NULL,
        RoomNumber NVARCHAR(200) NULL,
        BookingSource NVARCHAR(100) NULL,
        BookingStatus NVARCHAR(30) NULL,
        PaymentStatus NVARCHAR(30) NULL,
        TotalAmount DECIMAL(18,2) NULL,
        PaidAmount DECIMAL(18,2) NULL,
        BalanceAmount DECIMAL(18,2) NULL,
        ChargeAmount DECIMAL(18,2) NULL,
        RefundAmount DECIMAL(18,2) NULL,
        ReceiptNumber NVARCHAR(50) NULL,
        PaymentMethod NVARCHAR(100) NULL,
        PaymentType NVARCHAR(30) NULL,
        PaymentDirection NVARCHAR(10) NULL,
        InvoiceNumber NVARCHAR(50) NULL,
        InvoiceDate DATE NULL,
        TaxName NVARCHAR(100) NULL,
        TaxPercentage DECIMAL(7,4) NULL,
        TaxableAmount DECIMAL(18,2) NULL,
        TaxAmount DECIMAL(18,2) NULL,
        TotalRooms INT NULL,
        BookedRooms INT NULL,
        BlockedRooms INT NULL,
        AvailableRooms INT NULL,
        OccupancyPercentage DECIMAL(7,2) NULL,
        AverageDailyRate DECIMAL(18,2) NULL,
        RevenuePerAvailableRoom DECIMAL(18,2) NULL,
        TaskNumber NVARCHAR(50) NULL,
        TaskStatus NVARCHAR(30) NULL,
        RequestNumber NVARCHAR(50) NULL,
        Priority NVARCHAR(20) NULL,
        Remarks NVARCHAR(1000) NULL
    );

    IF @ReportCode IN ('booking-report','arrival-report','departure-report','in-house-guest-report')
    BEGIN
        INSERT INTO #Columns VALUES
        ('bookingNumber','Booking Number','text','left',1),
        ('guestName','Guest Name','text','left',2),
        ('mobile','Mobile','text','left',3),
        ('checkInDate','Check-in','date','left',4),
        ('checkoutDate','Checkout','date','left',5),
        ('nights','Nights','number','right',6),
        ('roomType','Room Type','text','left',7),
        ('roomNumber','Room','text','left',8),
        ('bookingSource','Source','text','left',9),
        ('bookingStatus','Booking Status','text','left',10),
        ('paymentStatus','Payment Status','text','left',11),
        ('totalAmount','Grand Total','currency','right',12),
        ('paidAmount','Paid','currency','right',13),
        ('balanceAmount','Balance','currency','right',14);

        INSERT INTO #Rows (BookingId, BookingNumber, ReportDate, GuestName, Mobile, CheckInDate, CheckoutDate, Nights, RoomType, RoomNumber, BookingSource, BookingStatus, PaymentStatus, TotalAmount, PaidAmount, BalanceAmount, Remarks)
        SELECT b.BookingId, b.BookingNumber,
               CASE WHEN @ReportCode = 'arrival-report' THEN b.CheckInDate WHEN @ReportCode = 'departure-report' THEN b.CheckoutDate ELSE CAST(b.CreatedOnUtc AS date) END,
               LTRIM(RTRIM(CONCAT(ISNULL(g.FirstName, ''), ' ', ISNULL(g.LastName, '')))) AS GuestName,
               g.MobileNumber,
               b.CheckInDate,
               b.CheckoutDate,
               DATEDIFF(DAY, b.CheckInDate, b.CheckoutDate),
               rooms.RoomTypeNames,
               rooms.RoomNumbers,
               COALESCE(NULLIF(bst.TranslatedValue, N''), bs.BookingSourceName, CASE WHEN @LanguageCode = 'mr-IN' THEN N'थेट' ELSE N'Direct' END),
               b.BookingStatus,
               b.PaymentStatus,
               b.GrandTotalAmount,
               b.PaidAmount,
               b.BalanceAmount,
               b.Remarks
        FROM dbo.Bookings b
        LEFT JOIN dbo.Guests g ON g.GuestId = b.PrimaryGuestId
        LEFT JOIN dbo.BookingSources bs ON bs.Id = b.BookingSourceId
        LEFT JOIN dbo.EntityTranslations bst
            ON bst.EntityType = N'BookingSources'
           AND bst.EntityId = CONVERT(nvarchar(100), bs.Id)
           AND bst.FieldName = N'BookingSourceName'
           AND bst.LanguageCode = @LanguageCode
        OUTER APPLY
        (
            SELECT STRING_AGG(COALESCE(NULLIF(rtt.RoomTypeName, N''), NULLIF(rt.RoomTypeName, N''), brl.RoomTypeNameSnapshot), ', ') AS RoomTypeNames,
                   STRING_AGG(r.RoomNumber, ', ') AS RoomNumbers
            FROM dbo.BookingRoomLines brl
            LEFT JOIN dbo.RoomTypes rt ON rt.RoomTypeId = brl.RoomTypeId
            LEFT JOIN dbo.RoomTypeTranslations rtt ON rtt.RoomTypeId = brl.RoomTypeId AND rtt.LanguageCode = @LanguageCode
            LEFT JOIN dbo.BookingRoomAssignments bra ON bra.BookingRoomLineId = brl.Id AND bra.AssignmentStatus IN ('Active','Assigned','CheckedIn','CheckedOut')
            LEFT JOIN dbo.Rooms r ON r.RoomId = bra.RoomId
            WHERE brl.BookingId = b.BookingId AND ISNULL(brl.LineStatus, 'Active') <> 'Cancelled'
        ) rooms
        WHERE (@HotelId IS NULL OR b.HotelId = @HotelId)
          AND ISNULL(b.IsDeleted, 0) = 0
          AND (@BookingStatus IS NULL OR b.BookingStatus = @BookingStatus)
          AND (@PaymentStatus IS NULL OR b.PaymentStatus = @PaymentStatus)
          AND (@BookingSourceId IS NULL OR b.BookingSourceId = @BookingSourceId)
          AND (@RoomTypeId IS NULL OR EXISTS (SELECT 1 FROM dbo.BookingRoomLines brl WHERE brl.BookingId = b.BookingId AND brl.RoomTypeId = @RoomTypeId))
          AND (
              (@ReportCode = 'booking-report' AND CAST(b.CreatedOnUtc AS date) BETWEEN @FromDate AND @ToDate)
              OR (@ReportCode = 'arrival-report' AND b.CheckInDate BETWEEN @FromDate AND @ToDate AND b.BookingStatus NOT IN ('Cancelled','NoShow'))
              OR (@ReportCode = 'departure-report' AND b.CheckoutDate BETWEEN @FromDate AND @ToDate AND b.BookingStatus NOT IN ('Cancelled','NoShow'))
              OR (@ReportCode = 'in-house-guest-report' AND b.BookingStatus = 'CheckedIn' AND b.CheckInDate <= @ToDate AND b.CheckoutDate >= @FromDate)
          )
          AND (@LikeSearch IS NULL OR b.BookingNumber LIKE @LikeSearch OR g.FirstName LIKE @LikeSearch OR g.LastName LIKE @LikeSearch OR g.MobileNumber LIKE @LikeSearch);
    END
    ELSE IF @ReportCode = 'cancellation-report'
    BEGIN
        INSERT INTO #Columns VALUES
        ('bookingNumber','Booking Number','text','left',1), ('guestName','Guest Name','text','left',2),
        ('checkInDate','Check-in','date','left',3), ('checkoutDate','Checkout','date','left',4),
        ('reportDate','Cancelled On','date','left',5), ('remarks','Cancellation Reason','text','left',6),
        ('totalAmount','Grand Total','currency','right',7), ('paidAmount','Paid','currency','right',8),
        ('chargeAmount','Cancellation Charge','currency','right',9), ('refundAmount','Refund Due','currency','right',10), ('paymentStatus','Payment Status','text','left',11);

        INSERT INTO #Rows (BookingId, BookingNumber, ReportDate, GuestName, Mobile, CheckInDate, CheckoutDate, BookingStatus, PaymentStatus, TotalAmount, PaidAmount, ChargeAmount, RefundAmount, BalanceAmount, Remarks)
        SELECT b.BookingId, b.BookingNumber, CAST(c.CancelledOnUtc AS date),
               LTRIM(RTRIM(CONCAT(ISNULL(g.FirstName, ''), ' ', ISNULL(g.LastName, '')))), g.MobileNumber,
               b.CheckInDate, b.CheckoutDate, b.BookingStatus, b.PaymentStatus,
               c.GrandTotalAmount, c.PaidAmount, c.CancellationCharge, c.RefundDueAmount, c.BalanceToCollect, c.CancellationReason
        FROM dbo.BookingCancellations c
        INNER JOIN dbo.Bookings b ON b.BookingId = c.BookingId
        LEFT JOIN dbo.Guests g ON g.GuestId = b.PrimaryGuestId
        WHERE (@HotelId IS NULL OR c.HotelId = @HotelId) AND c.Status = 'Active' AND CAST(c.CancelledOnUtc AS date) BETWEEN @FromDate AND @ToDate
          AND (@PaymentStatus IS NULL OR b.PaymentStatus = @PaymentStatus)
          AND (@LikeSearch IS NULL OR b.BookingNumber LIKE @LikeSearch OR g.FirstName LIKE @LikeSearch OR g.LastName LIKE @LikeSearch OR g.MobileNumber LIKE @LikeSearch);
    END
    ELSE IF @ReportCode = 'no-show-report'
    BEGIN
        INSERT INTO #Columns VALUES
        ('bookingNumber','Booking Number','text','left',1), ('guestName','Guest Name','text','left',2),
        ('checkInDate','Check-in','date','left',3), ('checkoutDate','Checkout','date','left',4),
        ('reportDate','No-show Date','date','left',5), ('remarks','No-show Reason','text','left',6),
        ('totalAmount','Grand Total','currency','right',7), ('paidAmount','Paid','currency','right',8),
        ('chargeAmount','No-show Charge','currency','right',9), ('refundAmount','Refund Due','currency','right',10), ('paymentStatus','Payment Status','text','left',11);

        INSERT INTO #Rows (BookingId, BookingNumber, ReportDate, GuestName, Mobile, CheckInDate, CheckoutDate, BookingStatus, PaymentStatus, TotalAmount, PaidAmount, ChargeAmount, RefundAmount, BalanceAmount, Remarks)
        SELECT b.BookingId, b.BookingNumber, CAST(n.MarkedOnUtc AS date),
               LTRIM(RTRIM(CONCAT(ISNULL(g.FirstName, ''), ' ', ISNULL(g.LastName, '')))), g.MobileNumber,
               b.CheckInDate, b.CheckoutDate, b.BookingStatus, b.PaymentStatus,
               n.GrandTotalAmount, n.PaidAmount, n.NoShowCharge, n.RefundDueAmount, n.BalanceToCollect, n.NoShowReason
        FROM dbo.BookingNoShows n
        INNER JOIN dbo.Bookings b ON b.BookingId = n.BookingId
        LEFT JOIN dbo.Guests g ON g.GuestId = b.PrimaryGuestId
        WHERE (@HotelId IS NULL OR n.HotelId = @HotelId) AND n.Status = 'Active' AND CAST(n.MarkedOnUtc AS date) BETWEEN @FromDate AND @ToDate
          AND (@PaymentStatus IS NULL OR b.PaymentStatus = @PaymentStatus)
          AND (@LikeSearch IS NULL OR b.BookingNumber LIKE @LikeSearch OR g.FirstName LIKE @LikeSearch OR g.LastName LIKE @LikeSearch OR g.MobileNumber LIKE @LikeSearch);
    END
    ELSE IF @ReportCode = 'daily-occupancy-report'
    BEGIN
        INSERT INTO #Columns VALUES
        ('reportDate','Date','date','left',1), ('roomType','Room Type','text','left',2), ('totalRooms','Total Rooms','number','right',3),
        ('bookedRooms','Booked Rooms','number','right',4), ('blockedRooms','Blocked Rooms','number','right',5), ('availableRooms','Available Rooms','number','right',6),
        ('occupancyPercentage','Occupancy %','number','right',7), ('averageDailyRate','ADR','currency','right',8), ('revenuePerAvailableRoom','RevPAR','currency','right',9);

        INSERT INTO #Rows (ReportDate, RoomType, TotalRooms, BookedRooms, BlockedRooms, AvailableRooms, OccupancyPercentage, AverageDailyRate, RevenuePerAvailableRoom, TotalAmount)
        SELECT ri.InventoryDate, COALESCE(NULLIF(rtt.RoomTypeName, N''), NULLIF(rt.RoomTypeName, N''), rt.Name), SUM(ri.TotalRooms), SUM(ri.BookedRooms), SUM(ri.BlockedRooms), SUM(ri.AvailableRooms),
               CAST(CASE WHEN SUM(ri.TotalRooms - ri.BlockedRooms) = 0 THEN 0 ELSE SUM(ri.BookedRooms) * 100.0 / NULLIF(SUM(ri.TotalRooms - ri.BlockedRooms), 0) END AS decimal(7,2)),
               CAST(CASE WHEN SUM(ri.BookedRooms) = 0 THEN 0 ELSE ISNULL(revenue.RoomRevenue, 0) / NULLIF(SUM(ri.BookedRooms), 0) END AS decimal(18,2)),
               CAST(CASE WHEN SUM(ri.TotalRooms - ri.BlockedRooms) = 0 THEN 0 ELSE ISNULL(revenue.RoomRevenue, 0) / NULLIF(SUM(ri.TotalRooms - ri.BlockedRooms), 0) END AS decimal(18,2)),
               ISNULL(revenue.RoomRevenue, 0)
        FROM dbo.RoomInventories ri
        LEFT JOIN dbo.RoomTypes rt ON rt.RoomTypeId = ri.RoomTypeId
        LEFT JOIN dbo.RoomTypeTranslations rtt ON rtt.RoomTypeId = ri.RoomTypeId AND rtt.LanguageCode = @LanguageCode
        OUTER APPLY
        (
            SELECT SUM(bdr.TotalAmount) AS RoomRevenue
            FROM dbo.BookingDailyRates bdr
            INNER JOIN dbo.BookingRoomLines brl ON brl.Id = bdr.BookingRoomLineId
            INNER JOIN dbo.Bookings b ON b.BookingId = bdr.BookingId
            WHERE b.HotelId = ri.HotelId AND brl.RoomTypeId = ri.RoomTypeId AND bdr.StayDate = ri.InventoryDate AND b.BookingStatus NOT IN ('Cancelled','NoShow')
        ) revenue
        WHERE (@HotelId IS NULL OR ri.HotelId = @HotelId) AND ri.InventoryDate BETWEEN @FromDate AND @ToDate AND ri.Status = 'Active'
          AND (@RoomTypeId IS NULL OR ri.RoomTypeId = @RoomTypeId)
        GROUP BY ri.InventoryDate, COALESCE(NULLIF(rtt.RoomTypeName, N''), NULLIF(rt.RoomTypeName, N''), rt.Name), revenue.RoomRevenue
        ORDER BY ri.InventoryDate;
    END
    ELSE IF @ReportCode = 'payment-collection-report'
    BEGIN
        INSERT INTO #Columns VALUES
        ('receiptNumber','Receipt Number','text','left',1), ('reportDate','Payment Date','date','left',2), ('bookingNumber','Booking Number','text','left',3),
        ('guestName','Guest Name','text','left',4), ('paymentType','Payment Type','text','left',5), ('paymentMethod','Payment Method','text','left',6),
        ('paymentDirection','Direction','text','left',7), ('paidAmount','Amount','currency','right',8), ('paymentStatus','Payment Status','text','left',9), ('remarks','Reference','text','left',10);

        INSERT INTO #Rows (BookingId, BookingNumber, ReportDate, GuestName, PaymentType, PaymentMethod, PaymentDirection, PaidAmount, TotalAmount, PaymentStatus, ReceiptNumber, Remarks)
        SELECT b.BookingId, b.BookingNumber, CAST(ISNULL(bp.PaidOnUtc, bp.CreatedOnUtc) AS date),
               LTRIM(RTRIM(CONCAT(ISNULL(g.FirstName, ''), ' ', ISNULL(g.LastName, '')))),
               bp.PaymentType, COALESCE(NULLIF(pmt.TranslatedValue, N''), pm.PaymentMethodName, bp.PaymentMode), bp.PaymentDirection, bp.PaymentAmount, bp.PaymentAmount, bp.PaymentStatus, bp.ReceiptNumber, bp.TransactionReference
        FROM dbo.BookingPayments bp
        INNER JOIN dbo.Bookings b ON b.BookingId = bp.BookingId
        LEFT JOIN dbo.Guests g ON g.GuestId = b.PrimaryGuestId
        LEFT JOIN dbo.PaymentMethods pm ON pm.Id = bp.PaymentMethodId
        LEFT JOIN dbo.EntityTranslations pmt
            ON pmt.EntityType = N'PaymentMethods'
           AND pmt.EntityId = CONVERT(nvarchar(100), pm.Id)
           AND pmt.FieldName = N'PaymentMethodName'
           AND pmt.LanguageCode = @LanguageCode
        WHERE (@HotelId IS NULL OR bp.HotelId = @HotelId) AND CAST(ISNULL(bp.PaidOnUtc, bp.CreatedOnUtc) AS date) BETWEEN @FromDate AND @ToDate
          AND bp.PaymentStatus = ISNULL(@PaymentStatus, bp.PaymentStatus)
          AND (@PaymentMethodId IS NULL OR bp.PaymentMethodId = @PaymentMethodId)
          AND (@LikeSearch IS NULL OR b.BookingNumber LIKE @LikeSearch OR bp.ReceiptNumber LIKE @LikeSearch OR bp.TransactionReference LIKE @LikeSearch OR g.FirstName LIKE @LikeSearch OR g.LastName LIKE @LikeSearch);
    END
    ELSE IF @ReportCode = 'balance-due-report'
    BEGIN
        INSERT INTO #Columns VALUES
        ('bookingNumber','Booking Number','text','left',1), ('guestName','Guest Name','text','left',2), ('mobile','Mobile','text','left',3),
        ('checkInDate','Check-in','date','left',4), ('checkoutDate','Checkout','date','left',5), ('totalAmount','Grand Total','currency','right',6),
        ('paidAmount','Paid','currency','right',7), ('balanceAmount','Balance','currency','right',8), ('bookingStatus','Booking Status','text','left',9), ('paymentStatus','Payment Status','text','left',10);

        INSERT INTO #Rows (BookingId, BookingNumber, GuestName, Mobile, CheckInDate, CheckoutDate, TotalAmount, PaidAmount, BalanceAmount, BookingStatus, PaymentStatus)
        SELECT b.BookingId, b.BookingNumber, LTRIM(RTRIM(CONCAT(ISNULL(g.FirstName, ''), ' ', ISNULL(g.LastName, '')))), g.MobileNumber,
               b.CheckInDate, b.CheckoutDate, b.GrandTotalAmount, b.PaidAmount, b.BalanceAmount, b.BookingStatus, b.PaymentStatus
        FROM dbo.Bookings b
        LEFT JOIN dbo.Guests g ON g.GuestId = b.PrimaryGuestId
        WHERE (@HotelId IS NULL OR b.HotelId = @HotelId) AND ISNULL(b.IsDeleted, 0) = 0 AND b.BalanceAmount > 0
          AND b.BookingStatus NOT IN ('Cancelled','NoShow')
          AND (@PaymentStatus IS NULL OR b.PaymentStatus = @PaymentStatus)
          AND (@LikeSearch IS NULL OR b.BookingNumber LIKE @LikeSearch OR g.FirstName LIKE @LikeSearch OR g.LastName LIKE @LikeSearch OR g.MobileNumber LIKE @LikeSearch);
    END
    ELSE IF @ReportCode IN ('invoice-report','tax-report')
    BEGIN
        IF @ReportCode = 'invoice-report'
        BEGIN
            INSERT INTO #Columns VALUES
            ('invoiceNumber','Invoice Number','text','left',1), ('invoiceDate','Invoice Date','date','left',2), ('bookingNumber','Booking Number','text','left',3),
            ('guestName','Billing Name','text','left',4), ('totalAmount','Grand Total','currency','right',5), ('paidAmount','Paid','currency','right',6), ('balanceAmount','Balance','currency','right',7), ('paymentStatus','Invoice Status','text','left',8);

            INSERT INTO #Rows (BookingId, BookingNumber, GuestName, InvoiceNumber, InvoiceDate, TotalAmount, PaidAmount, BalanceAmount, PaymentStatus)
            SELECT b.BookingId, b.BookingNumber, i.BillingName, i.InvoiceNumber, CAST(i.InvoiceDateUtc AS date), i.GrandTotalAmount, i.PaidAmount, i.BalanceAmount, i.InvoiceStatus
            FROM dbo.Invoices i
            INNER JOIN dbo.Bookings b ON b.BookingId = i.BookingId
            WHERE (@HotelId IS NULL OR i.HotelId = @HotelId) AND i.InvoiceStatus NOT IN ('Cancelled','Voided') AND CAST(i.InvoiceDateUtc AS date) BETWEEN @FromDate AND @ToDate
              AND (@LikeSearch IS NULL OR i.InvoiceNumber LIKE @LikeSearch OR b.BookingNumber LIKE @LikeSearch OR i.BillingName LIKE @LikeSearch);
        END
        ELSE
        BEGIN
            INSERT INTO #Columns VALUES
            ('invoiceDate','Invoice Date','date','left',1), ('invoiceNumber','Invoice Number','text','left',2), ('taxName','Tax Profile','text','left',3),
            ('taxPercentage','Tax %','number','right',4), ('taxableAmount','Taxable Amount','currency','right',5), ('taxAmount','Tax Amount','currency','right',6), ('guestName','Billing Name','text','left',7);

            INSERT INTO #Rows (InvoiceNumber, InvoiceDate, GuestName, TaxName, TaxPercentage, TaxableAmount, TaxAmount, TotalAmount)
            SELECT i.InvoiceNumber, CAST(i.InvoiceDateUtc AS date), i.BillingName, itb.TaxName, itb.TaxPercentage, itb.TaxableAmount, itb.TaxAmount, itb.TaxAmount
            FROM dbo.InvoiceTaxBreakdowns itb
            INNER JOIN dbo.Invoices i ON i.InvoiceId = itb.InvoiceId
            WHERE (@HotelId IS NULL OR i.HotelId = @HotelId) AND i.InvoiceStatus NOT IN ('Cancelled','Voided') AND CAST(i.InvoiceDateUtc AS date) BETWEEN @FromDate AND @ToDate
              AND (@LikeSearch IS NULL OR i.InvoiceNumber LIKE @LikeSearch OR i.BillingName LIKE @LikeSearch OR itb.TaxName LIKE @LikeSearch);
        END
    END
    ELSE IF @ReportCode = 'housekeeping-task-report'
    BEGIN
        INSERT INTO #Columns VALUES
        ('taskNumber','Task Number','text','left',1), ('roomNumber','Room','text','left',2), ('roomType','Room Type','text','left',3),
        ('reportDate','Task Date','date','left',4), ('priority','Priority','text','left',5), ('taskStatus','Task Status','text','left',6), ('remarks','Remarks','text','left',7);

        INSERT INTO #Rows (TaskNumber, RoomNumber, RoomType, ReportDate, Priority, TaskStatus, Remarks)
        SELECT t.TaskNumber, r.RoomNumber, COALESCE(NULLIF(rtt.RoomTypeName, N''), NULLIF(rt.RoomTypeName, N''), rt.Name), t.ScheduledDate, t.Priority, t.TaskStatus, t.Remarks
        FROM dbo.HousekeepingTasks t
        INNER JOIN dbo.Rooms r ON r.RoomId = t.RoomId
        LEFT JOIN dbo.RoomTypes rt ON rt.RoomTypeId = r.RoomTypeId
        LEFT JOIN dbo.RoomTypeTranslations rtt ON rtt.RoomTypeId = r.RoomTypeId AND rtt.LanguageCode = @LanguageCode
        WHERE (@HotelId IS NULL OR t.HotelId = @HotelId) AND ISNULL(t.ScheduledDate, CAST(t.CreatedOnUtc AS date)) BETWEEN @FromDate AND @ToDate
          AND (@LikeSearch IS NULL OR t.TaskNumber LIKE @LikeSearch OR r.RoomNumber LIKE @LikeSearch);
    END
    ELSE IF @ReportCode = 'maintenance-request-report'
    BEGIN
        INSERT INTO #Columns VALUES
        ('requestNumber','Request Number','text','left',1), ('roomNumber','Room','text','left',2), ('roomType','Room Type','text','left',3),
        ('reportDate','Reported On','date','left',4), ('priority','Priority','text','left',5), ('taskStatus','Status','text','left',6), ('remarks','Issue','text','left',7);

        INSERT INTO #Rows (RequestNumber, RoomNumber, RoomType, ReportDate, Priority, TaskStatus, Remarks)
        SELECT mr.RequestNumber, r.RoomNumber, COALESCE(NULLIF(rtt.RoomTypeName, N''), NULLIF(rt.RoomTypeName, N''), rt.Name), CAST(mr.ReportedOnUtc AS date), mr.Priority, mr.RequestStatus, mr.Description
        FROM dbo.MaintenanceRequests mr
        INNER JOIN dbo.Rooms r ON r.RoomId = mr.RoomId
        LEFT JOIN dbo.RoomTypes rt ON rt.RoomTypeId = r.RoomTypeId
        LEFT JOIN dbo.RoomTypeTranslations rtt ON rtt.RoomTypeId = r.RoomTypeId AND rtt.LanguageCode = @LanguageCode
        WHERE (@HotelId IS NULL OR mr.HotelId = @HotelId) AND CAST(mr.ReportedOnUtc AS date) BETWEEN @FromDate AND @ToDate
          AND (@LikeSearch IS NULL OR mr.RequestNumber LIKE @LikeSearch OR r.RoomNumber LIKE @LikeSearch OR mr.Description LIKE @LikeSearch);
    END

    SELECT COUNT(1) AS TotalRecords,
           ISNULL(SUM(ISNULL(TotalAmount, 0)), 0) AS TotalAmount,
           ISNULL(SUM(ISNULL(PaidAmount, 0)), 0) AS TotalPaid,
           ISNULL(SUM(ISNULL(BalanceAmount, 0)), 0) AS TotalBalance
    FROM #Rows;

    SELECT [Key], Label, DataType, Align
    FROM #Columns
    ORDER BY DisplayOrder;

    SELECT BookingId, BookingNumber, ReportDate, GuestName, Mobile, CheckInDate, CheckoutDate, Nights, RoomType, RoomNumber,
           BookingSource, BookingStatus, PaymentStatus, TotalAmount, PaidAmount, BalanceAmount, ChargeAmount, RefundAmount,
           ReceiptNumber, PaymentMethod, PaymentType, PaymentDirection, InvoiceNumber, InvoiceDate, TaxName, TaxPercentage,
           TaxableAmount, TaxAmount, TotalRooms, BookedRooms, BlockedRooms, AvailableRooms, OccupancyPercentage,
           AverageDailyRate, RevenuePerAvailableRoom, TaskNumber, TaskStatus, RequestNumber, Priority, Remarks
    FROM #Rows
    ORDER BY RowNumber
    OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO
