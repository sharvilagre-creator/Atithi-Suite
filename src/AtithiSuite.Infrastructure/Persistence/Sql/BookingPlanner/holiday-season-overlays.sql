/*
    Holiday / Season Demand Calendar overlay deployment artifact.

    Rollback outline:
    - Drop dbo.sp_PlannerOverlays_Get.
    - Drop tables in dependency order:
      SeasonRateRules, SeasonDateRanges, Seasons, HotelHolidayCalendarMappings,
      HolidayCalendarItems, HolidayImportBatches, HolidayCalendars.
    - Remove seeded permissions from dbo.RolePermissions and dbo.Permissions if the feature is withdrawn.
*/

IF OBJECT_ID(N'dbo.HolidayCalendars', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.HolidayCalendars
    (
        HolidayCalendarId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_HolidayCalendars_Id DEFAULT NEWSEQUENTIALID(),
        CalendarCode NVARCHAR(50) NOT NULL,
        CalendarName NVARCHAR(150) NOT NULL,
        CountryCode NVARCHAR(10) NOT NULL CONSTRAINT DF_HolidayCalendars_CountryCode DEFAULT N'IN',
        StateCode NVARCHAR(50) NULL,
        CityName NVARCHAR(100) NULL,
        CalendarScope NVARCHAR(30) NOT NULL,
        YearNumber INT NOT NULL,
        IsSystemCalendar BIT NOT NULL CONSTRAINT DF_HolidayCalendars_IsSystemCalendar DEFAULT 0,
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_HolidayCalendars_Status DEFAULT N'Active',
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_HolidayCalendars_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_HolidayCalendars PRIMARY KEY CLUSTERED (HolidayCalendarId),
        CONSTRAINT UQ_HolidayCalendars_Code_Year UNIQUE (CalendarCode, YearNumber),
        CONSTRAINT CK_HolidayCalendars_Scope CHECK (CalendarScope IN (N'National', N'State', N'City', N'Hotel', N'Bank', N'Custom')),
        CONSTRAINT CK_HolidayCalendars_Status CHECK (Status IN (N'Active', N'Inactive'))
    );
END
GO

IF OBJECT_ID(N'dbo.HolidayImportBatches', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.HolidayImportBatches
    (
        HolidayImportBatchId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_HolidayImportBatches_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NULL,
        HolidayCalendarId UNIQUEIDENTIFIER NOT NULL,
        SourceType NVARCHAR(30) NOT NULL CONSTRAINT DF_HolidayImportBatches_SourceType DEFAULT N'Spreadsheet',
        FileName NVARCHAR(260) NULL,
        YearNumber INT NOT NULL,
        Status NVARCHAR(30) NOT NULL CONSTRAINT DF_HolidayImportBatches_Status DEFAULT N'Uploaded',
        TotalRows INT NOT NULL CONSTRAINT DF_HolidayImportBatches_TotalRows DEFAULT 0,
        ValidRows INT NOT NULL CONSTRAINT DF_HolidayImportBatches_ValidRows DEFAULT 0,
        InvalidRows INT NOT NULL CONSTRAINT DF_HolidayImportBatches_InvalidRows DEFAULT 0,
        ErrorSummary NVARCHAR(MAX) NULL,
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_HolidayImportBatches_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ReviewedBy UNIQUEIDENTIFIER NULL,
        ReviewedOnUtc DATETIME2(7) NULL,
        CONSTRAINT PK_HolidayImportBatches PRIMARY KEY CLUSTERED (HolidayImportBatchId),
        CONSTRAINT FK_HolidayImportBatches_Calendars FOREIGN KEY (HolidayCalendarId) REFERENCES dbo.HolidayCalendars (HolidayCalendarId),
        CONSTRAINT CK_HolidayImportBatches_SourceType CHECK (SourceType IN (N'Spreadsheet', N'OfficialManual', N'OfficialProvider')),
        CONSTRAINT CK_HolidayImportBatches_Status CHECK (Status IN (N'Uploaded', N'Validated', N'NeedsReview', N'Approved', N'Rejected', N'Applied'))
    );
END
GO

IF OBJECT_ID(N'dbo.HolidayCalendarItems', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.HolidayCalendarItems
    (
        HolidayCalendarItemId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_HolidayCalendarItems_Id DEFAULT NEWSEQUENTIALID(),
        HolidayCalendarId UNIQUEIDENTIFIER NOT NULL,
        HolidayDate DATE NOT NULL,
        HolidayName NVARCHAR(200) NOT NULL,
        HolidayNameLocal NVARCHAR(200) NULL,
        HolidayType NVARCHAR(50) NOT NULL,
        IsFullDay BIT NOT NULL CONSTRAINT DF_HolidayCalendarItems_IsFullDay DEFAULT 1,
        StartTime TIME(7) NULL,
        EndTime TIME(7) NULL,
        DemandLevel NVARCHAR(20) NOT NULL CONSTRAINT DF_HolidayCalendarItems_DemandLevel DEFAULT N'Normal',
        DisplayColor NVARCHAR(20) NULL,
        IconName NVARCHAR(50) NULL,
        IsPublicHoliday BIT NOT NULL CONSTRAINT DF_HolidayCalendarItems_IsPublicHoliday DEFAULT 1,
        IsRateImpact BIT NOT NULL CONSTRAINT DF_HolidayCalendarItems_IsRateImpact DEFAULT 0,
        Notes NVARCHAR(1000) NULL,
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_HolidayCalendarItems_Status DEFAULT N'Active',
        ReviewStatus NVARCHAR(20) NOT NULL CONSTRAINT DF_HolidayCalendarItems_ReviewStatus DEFAULT N'Confirmed',
        ImportBatchId UNIQUEIDENTIFIER NULL,
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_HolidayCalendarItems_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_HolidayCalendarItems PRIMARY KEY CLUSTERED (HolidayCalendarItemId),
        CONSTRAINT FK_HolidayCalendarItems_Calendar FOREIGN KEY (HolidayCalendarId) REFERENCES dbo.HolidayCalendars (HolidayCalendarId) ON DELETE CASCADE,
        CONSTRAINT FK_HolidayCalendarItems_ImportBatch FOREIGN KEY (ImportBatchId) REFERENCES dbo.HolidayImportBatches (HolidayImportBatchId),
        CONSTRAINT CK_HolidayCalendarItems_HolidayType CHECK (HolidayType IN (N'NationalHoliday', N'StateHoliday', N'BankHoliday', N'ReligiousFestival', N'LocalFestival', N'SchoolVacation', N'WeddingSeason', N'LongWeekend', N'LocalEvent', N'CustomHotelEvent')),
        CONSTRAINT CK_HolidayCalendarItems_DemandLevel CHECK (DemandLevel IN (N'Low', N'Normal', N'High', N'Peak')),
        CONSTRAINT CK_HolidayCalendarItems_Status CHECK (Status IN (N'Active', N'Inactive')),
        CONSTRAINT CK_HolidayCalendarItems_ReviewStatus CHECK (ReviewStatus IN (N'Draft', N'NeedsReview', N'Confirmed', N'Rejected')),
        CONSTRAINT CK_HolidayCalendarItems_Time CHECK ((IsFullDay = 1 AND StartTime IS NULL AND EndTime IS NULL) OR (IsFullDay = 0 AND StartTime IS NOT NULL AND EndTime IS NOT NULL AND EndTime > StartTime))
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_HolidayCalendarItems_Date' AND object_id = OBJECT_ID(N'dbo.HolidayCalendarItems'))
    CREATE INDEX IX_HolidayCalendarItems_Date ON dbo.HolidayCalendarItems (HolidayDate, Status, ReviewStatus);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_HolidayCalendarItems_Calendar_Date' AND object_id = OBJECT_ID(N'dbo.HolidayCalendarItems'))
    CREATE INDEX IX_HolidayCalendarItems_Calendar_Date ON dbo.HolidayCalendarItems (HolidayCalendarId, HolidayDate, Status);
GO

IF OBJECT_ID(N'dbo.HotelHolidayCalendarMappings', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.HotelHolidayCalendarMappings
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_HotelHolidayCalendarMappings_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NOT NULL,
        HolidayCalendarId UNIQUEIDENTIFIER NOT NULL,
        IsPrimary BIT NOT NULL CONSTRAINT DF_HotelHolidayCalendarMappings_IsPrimary DEFAULT 0,
        ApplyToPlanner BIT NOT NULL CONSTRAINT DF_HotelHolidayCalendarMappings_ApplyToPlanner DEFAULT 1,
        ApplyToRateRules BIT NOT NULL CONSTRAINT DF_HotelHolidayCalendarMappings_ApplyToRateRules DEFAULT 0,
        Priority INT NOT NULL CONSTRAINT DF_HotelHolidayCalendarMappings_Priority DEFAULT 100,
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_HotelHolidayCalendarMappings_Status DEFAULT N'Active',
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_HotelHolidayCalendarMappings_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_HotelHolidayCalendarMappings PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_HotelHolidayCalendarMappings_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT FK_HotelHolidayCalendarMappings_Calendars FOREIGN KEY (HolidayCalendarId) REFERENCES dbo.HolidayCalendars (HolidayCalendarId),
        CONSTRAINT CK_HotelHolidayCalendarMappings_Status CHECK (Status IN (N'Active', N'Inactive'))
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_HotelHolidayCalendarMappings_Hotel_Calendar' AND object_id = OBJECT_ID(N'dbo.HotelHolidayCalendarMappings'))
    CREATE UNIQUE INDEX UX_HotelHolidayCalendarMappings_Hotel_Calendar ON dbo.HotelHolidayCalendarMappings (HotelId, HolidayCalendarId);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_HotelHolidayCalendarMappings_Hotel_Status' AND object_id = OBJECT_ID(N'dbo.HotelHolidayCalendarMappings'))
    CREATE INDEX IX_HotelHolidayCalendarMappings_Hotel_Status ON dbo.HotelHolidayCalendarMappings (HotelId, Status, ApplyToPlanner);
GO

IF OBJECT_ID(N'dbo.Seasons', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Seasons
    (
        SeasonId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_Seasons_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NOT NULL,
        SeasonCode NVARCHAR(50) NOT NULL,
        SeasonName NVARCHAR(150) NOT NULL,
        SeasonNameLocal NVARCHAR(150) NULL,
        SeasonType NVARCHAR(50) NOT NULL,
        DemandLevel NVARCHAR(20) NOT NULL CONSTRAINT DF_Seasons_DemandLevel DEFAULT N'Normal',
        DisplayColor NVARCHAR(20) NULL,
        IconName NVARCHAR(50) NULL,
        IsRateImpact BIT NOT NULL CONSTRAINT DF_Seasons_IsRateImpact DEFAULT 1,
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_Seasons_Status DEFAULT N'Active',
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_Seasons_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT PK_Seasons PRIMARY KEY CLUSTERED (SeasonId),
        CONSTRAINT FK_Seasons_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT UQ_Seasons_Hotel_Code UNIQUE (HotelId, SeasonCode),
        CONSTRAINT CK_Seasons_SeasonType CHECK (SeasonType IN (N'PeakSeason', N'ShoulderSeason', N'LowSeason', N'FestivalSeason', N'WeddingSeason', N'SchoolVacation', N'WeekendSeason', N'CustomSeason')),
        CONSTRAINT CK_Seasons_DemandLevel CHECK (DemandLevel IN (N'Low', N'Normal', N'High', N'Peak')),
        CONSTRAINT CK_Seasons_Status CHECK (Status IN (N'Active', N'Inactive'))
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Seasons_Hotel_Status_Type' AND object_id = OBJECT_ID(N'dbo.Seasons'))
    CREATE INDEX IX_Seasons_Hotel_Status_Type ON dbo.Seasons (HotelId, Status, SeasonType);
GO

IF OBJECT_ID(N'dbo.SeasonDateRanges', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SeasonDateRanges
    (
        SeasonDateRangeId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_SeasonDateRanges_Id DEFAULT NEWSEQUENTIALID(),
        SeasonId UNIQUEIDENTIFIER NOT NULL,
        FromDate DATE NOT NULL,
        ToDate DATE NOT NULL,
        AppliesToWeekdays BIT NOT NULL CONSTRAINT DF_SeasonDateRanges_AppliesToWeekdays DEFAULT 1,
        AppliesToWeekends BIT NOT NULL CONSTRAINT DF_SeasonDateRanges_AppliesToWeekends DEFAULT 1,
        Notes NVARCHAR(1000) NULL,
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_SeasonDateRanges_Status DEFAULT N'Active',
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_SeasonDateRanges_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_SeasonDateRanges PRIMARY KEY CLUSTERED (SeasonDateRangeId),
        CONSTRAINT FK_SeasonDateRanges_Seasons FOREIGN KEY (SeasonId) REFERENCES dbo.Seasons (SeasonId) ON DELETE CASCADE,
        CONSTRAINT CK_SeasonDateRanges_Dates CHECK (ToDate > FromDate),
        CONSTRAINT CK_SeasonDateRanges_Applies CHECK (AppliesToWeekdays = 1 OR AppliesToWeekends = 1),
        CONSTRAINT CK_SeasonDateRanges_Status CHECK (Status IN (N'Active', N'Inactive'))
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_SeasonDateRanges_Date' AND object_id = OBJECT_ID(N'dbo.SeasonDateRanges'))
    CREATE INDEX IX_SeasonDateRanges_Date ON dbo.SeasonDateRanges (FromDate, ToDate, Status);
GO

IF OBJECT_ID(N'dbo.SeasonRateRules', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SeasonRateRules
    (
        SeasonRateRuleId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_SeasonRateRules_Id DEFAULT NEWSEQUENTIALID(),
        SeasonId UNIQUEIDENTIFIER NOT NULL,
        HotelId UNIQUEIDENTIFIER NOT NULL,
        RoomTypeId UNIQUEIDENTIFIER NULL,
        RatePlanId UNIQUEIDENTIFIER NULL,
        AdjustmentType NVARCHAR(30) NOT NULL,
        AdjustmentValue DECIMAL(18,2) NOT NULL,
        MinimumStay INT NULL,
        MaximumStay INT NULL,
        StopSell BIT NOT NULL CONSTRAINT DF_SeasonRateRules_StopSell DEFAULT 0,
        ClosedToArrival BIT NOT NULL CONSTRAINT DF_SeasonRateRules_CTA DEFAULT 0,
        ClosedToDeparture BIT NOT NULL CONSTRAINT DF_SeasonRateRules_CTD DEFAULT 0,
        ApprovalStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_SeasonRateRules_ApprovalStatus DEFAULT N'Draft',
        ApprovedBy UNIQUEIDENTIFIER NULL,
        ApprovedOnUtc DATETIME2(7) NULL,
        AppliedOnUtc DATETIME2(7) NULL,
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_SeasonRateRules_Status DEFAULT N'Active',
        CreatedBy UNIQUEIDENTIFIER NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_SeasonRateRules_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_SeasonRateRules PRIMARY KEY CLUSTERED (SeasonRateRuleId),
        CONSTRAINT FK_SeasonRateRules_Seasons FOREIGN KEY (SeasonId) REFERENCES dbo.Seasons (SeasonId),
        CONSTRAINT FK_SeasonRateRules_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT FK_SeasonRateRules_RoomTypes FOREIGN KEY (RoomTypeId) REFERENCES dbo.RoomTypes (RoomTypeId),
        CONSTRAINT FK_SeasonRateRules_RatePlans FOREIGN KEY (RatePlanId) REFERENCES dbo.RatePlans (Id),
        CONSTRAINT CK_SeasonRateRules_AdjustmentType CHECK (AdjustmentType IN (N'None', N'FixedIncrease', N'FixedDecrease', N'PercentageIncrease', N'PercentageDecrease', N'OverrideRate')),
        CONSTRAINT CK_SeasonRateRules_ApprovalStatus CHECK (ApprovalStatus IN (N'Draft', N'PendingApproval', N'Approved', N'Rejected', N'Applied')),
        CONSTRAINT CK_SeasonRateRules_Stay CHECK ((MinimumStay IS NULL OR MinimumStay >= 1) AND (MaximumStay IS NULL OR MaximumStay >= 1) AND (MinimumStay IS NULL OR MaximumStay IS NULL OR MaximumStay >= MinimumStay)),
        CONSTRAINT CK_SeasonRateRules_Status CHECK (Status IN (N'Active', N'Inactive'))
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_SeasonRateRules_Hotel' AND object_id = OBJECT_ID(N'dbo.SeasonRateRules'))
    CREATE INDEX IX_SeasonRateRules_Hotel ON dbo.SeasonRateRules (HotelId, RoomTypeId, RatePlanId, ApprovalStatus, Status);
GO

CREATE OR ALTER PROCEDURE dbo.sp_PlannerOverlays_Get
    @HotelId UNIQUEIDENTIFIER,
    @FromDate DATE,
    @ToDate DATE,
    @IncludeHolidays BIT = 1,
    @IncludeSeasons BIT = 1,
    @IncludeEvents BIT = 1,
    @IncludeRateRules BIT = 0
AS
BEGIN
    SET NOCOUNT ON;

    IF @HotelId IS NULL OR @HotelId = '00000000-0000-0000-0000-000000000000'
        THROW 51400, 'Hotel is required.', 1;

    IF @FromDate IS NULL OR @ToDate IS NULL OR @FromDate > @ToDate
        THROW 51401, 'Planner overlay date range is invalid.', 1;

    ;WITH CalendarOverlays AS
    (
        SELECT
            item.HolidayCalendarItemId AS OverlayId,
            item.HolidayDate AS [Date],
            CAST(NULL AS DATE) AS FromDate,
            CAST(NULL AS DATE) AS ToDate,
            CASE
                WHEN item.HolidayType IN (N'LocalEvent', N'CustomHotelEvent') THEN N'Event'
                WHEN item.HolidayType = N'LongWeekend' THEN N'LongWeekend'
                ELSE N'Holiday'
            END AS OverlayType,
            item.HolidayName AS Title,
            item.HolidayNameLocal AS TitleLocal,
            item.HolidayType,
            CAST(NULL AS NVARCHAR(50)) AS SeasonType,
            item.DemandLevel,
            COALESCE(item.DisplayColor,
                CASE
                    WHEN item.HolidayType = N'NationalHoliday' THEN N'#FFF3CD'
                    WHEN item.HolidayType = N'StateHoliday' THEN N'#DBEAFE'
                    WHEN item.HolidayType IN (N'LocalEvent', N'CustomHotelEvent') THEN N'#EDE9FE'
                    ELSE N'#F8FAFC'
                END) AS DisplayColor,
            item.IconName,
            CASE
                WHEN cal.CalendarScope IN (N'Hotel', N'Custom') OR item.HolidayType = N'CustomHotelEvent' THEN 320 + mapping.Priority
                WHEN item.HolidayType = N'NationalHoliday' THEN 300
                WHEN item.HolidayType = N'StateHoliday' THEN 250
                WHEN item.HolidayType IN (N'LocalEvent', N'CustomHotelEvent') THEN 200
                WHEN item.HolidayType = N'LongWeekend' THEN 180
                ELSE 220
            END AS [Priority],
            item.IsRateImpact,
            CAST(NULL AS INT) AS MinimumStay,
            CAST(NULL AS NVARCHAR(400)) AS RateRuleSummary,
            CONCAT(item.HolidayName, N' | Type: ', item.HolidayType, N' | Demand: ', item.DemandLevel) AS Tooltip,
            cal.CalendarCode AS [Source]
        FROM dbo.HotelHolidayCalendarMappings mapping
        JOIN dbo.HolidayCalendars cal ON cal.HolidayCalendarId = mapping.HolidayCalendarId
        JOIN dbo.HolidayCalendarItems item ON item.HolidayCalendarId = cal.HolidayCalendarId
        WHERE mapping.HotelId = @HotelId
          AND mapping.Status = N'Active'
          AND mapping.ApplyToPlanner = 1
          AND cal.Status = N'Active'
          AND item.Status = N'Active'
          AND item.ReviewStatus = N'Confirmed'
          AND item.HolidayDate BETWEEN @FromDate AND @ToDate
          AND (
              (@IncludeEvents = 1 AND item.HolidayType IN (N'LocalEvent', N'CustomHotelEvent')) OR
              (@IncludeHolidays = 1 AND item.HolidayType NOT IN (N'LocalEvent', N'CustomHotelEvent'))
          )
    ),
    SeasonOverlays AS
    (
        SELECT
            season.SeasonId AS OverlayId,
            CAST(NULL AS DATE) AS [Date],
            CASE WHEN ranges.FromDate < @FromDate THEN @FromDate ELSE ranges.FromDate END AS FromDate,
            CASE WHEN ranges.ToDate > DATEADD(DAY, 1, @ToDate) THEN DATEADD(DAY, 1, @ToDate) ELSE ranges.ToDate END AS ToDate,
            N'Season' AS OverlayType,
            season.SeasonName AS Title,
            season.SeasonNameLocal AS TitleLocal,
            CAST(NULL AS NVARCHAR(50)) AS HolidayType,
            season.SeasonType,
            season.DemandLevel,
            COALESCE(season.DisplayColor,
                CASE
                    WHEN season.SeasonType = N'PeakSeason' THEN N'#F8D7DA'
                    WHEN season.SeasonType = N'LowSeason' THEN N'#DCFCE7'
                    ELSE N'#E0F2FE'
                END) AS DisplayColor,
            season.IconName,
            CASE
                WHEN rateRule.StopSell = 1 THEN 500
                WHEN season.SeasonType = N'PeakSeason' THEN 400
                WHEN season.SeasonType = N'LowSeason' THEN 80
                ELSE 220
            END AS [Priority],
            season.IsRateImpact,
            rateRule.MinimumStay,
            CASE
                WHEN @IncludeRateRules = 1 AND rateRule.SeasonRateRuleId IS NOT NULL
                    THEN CONCAT(
                        rateRule.AdjustmentType, N' ', CONVERT(NVARCHAR(40), rateRule.AdjustmentValue),
                        N'; approval ', rateRule.ApprovalStatus,
                        CASE WHEN rateRule.MinimumStay IS NOT NULL THEN CONCAT(N'; min stay ', rateRule.MinimumStay) ELSE N'' END,
                        CASE WHEN rateRule.MaximumStay IS NOT NULL THEN CONCAT(N'; max stay ', rateRule.MaximumStay) ELSE N'' END,
                        CASE WHEN rateRule.StopSell = 1 THEN N'; stop sell' ELSE N'' END,
                        CASE WHEN rateRule.ClosedToArrival = 1 THEN N'; CTA' ELSE N'' END,
                        CASE WHEN rateRule.ClosedToDeparture = 1 THEN N'; CTD' ELSE N'' END)
                ELSE NULL
            END AS RateRuleSummary,
            CONCAT(season.SeasonName, N' | Type: ', season.SeasonType, N' | Demand: ', season.DemandLevel) AS Tooltip,
            season.SeasonCode AS [Source]
        FROM dbo.Seasons season
        JOIN dbo.SeasonDateRanges ranges ON ranges.SeasonId = season.SeasonId
        OUTER APPLY
        (
            SELECT TOP (1) r.*
            FROM dbo.SeasonRateRules r
            WHERE r.SeasonId = season.SeasonId
              AND r.HotelId = season.HotelId
              AND r.Status = N'Active'
            ORDER BY CASE r.ApprovalStatus WHEN N'Approved' THEN 1 WHEN N'PendingApproval' THEN 2 ELSE 3 END, r.CreatedOnUtc DESC
        ) rateRule
        WHERE @IncludeSeasons = 1
          AND season.HotelId = @HotelId
          AND season.Status = N'Active'
          AND ranges.Status = N'Active'
          AND ranges.FromDate <= @ToDate
          AND ranges.ToDate > @FromDate
    )
    SELECT *
    FROM
    (
        SELECT *
        FROM CalendarOverlays
        UNION ALL
        SELECT *
        FROM SeasonOverlays
    ) overlays
    ORDER BY COALESCE(overlays.[Date], overlays.FromDate), overlays.[Priority] DESC, overlays.Title;
END
GO
