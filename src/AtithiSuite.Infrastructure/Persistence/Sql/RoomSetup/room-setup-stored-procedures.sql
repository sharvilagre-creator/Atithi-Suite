CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_RoomTypes_Get
    @RoomTypeId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (1)
        RoomTypeId,
        HotelId,
        [Name],
        MaxAdults,
        MaxChildren,
        BasePrice,
        IsActive,
        RoomTypeCode,
        RoomTypeName,
        [Description],
        BaseOccupancy,
        MaxOccupancy,
        BaseRate,
        DisplayOrder,
        [Status],
        CreatedBy,
        CreatedOnUtc,
        ModifiedBy,
        ModifiedOnUtc,
        IsDeleted,
        DeletedBy,
        DeletedOnUtc
    FROM dbo.RoomTypes
    WHERE RoomTypeId = @RoomTypeId
      AND ISNULL(IsDeleted, 0) = 0;

    SELECT
        RoomId,
        RoomTypeId,
        RoomNumber,
        [Floor],
        IsActive,
        HotelId,
        BuildingId,
        FloorId,
        RoomName,
        RoomDisplayName,
        RoomDescription,
        BedTypeId,
        RoomViewTypeId,
        PhoneExtension,
        KeyCardNumber,
        DoorLockReference,
        AreaSqFt,
        AreaSqMtr,
        SmokingAllowed,
        ExtraBedAllowed,
        MaxExtraBeds,
        OccupancyStatus,
        HousekeepingStatus,
        MaintenanceStatus,
        OperationalStatus,
        IsAvailableForBooking,
        IsFeatured,
        DisplayOrder,
        Remarks,
        CreatedBy,
        CreatedOnUtc,
        ModifiedBy,
        ModifiedOnUtc,
        IsDeleted,
        DeletedBy,
        DeletedOnUtc
    FROM dbo.Rooms
    WHERE RoomTypeId = @RoomTypeId
      AND ISNULL(IsDeleted, 0) = 0
    ORDER BY RoomNumber;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_RoomTypes_ListByHotel
    @HotelId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        RoomTypeId,
        HotelId,
        [Name],
        MaxAdults,
        MaxChildren,
        BasePrice,
        IsActive,
        RoomTypeCode,
        RoomTypeName,
        [Description],
        BaseOccupancy,
        MaxOccupancy,
        BaseRate,
        DisplayOrder,
        [Status],
        CreatedBy,
        CreatedOnUtc,
        ModifiedBy,
        ModifiedOnUtc,
        IsDeleted,
        DeletedBy,
        DeletedOnUtc
    FROM dbo.RoomTypes
    WHERE HotelId = @HotelId
      AND IsActive = 1
      AND ISNULL(IsDeleted, 0) = 0
    ORDER BY DisplayOrder, [Name], RoomTypeName;

    SELECT
        r.RoomId,
        r.RoomTypeId,
        r.RoomNumber,
        r.[Floor],
        r.IsActive,
        r.HotelId,
        r.BuildingId,
        r.FloorId,
        r.RoomName,
        r.RoomDisplayName,
        r.RoomDescription,
        r.BedTypeId,
        r.RoomViewTypeId,
        r.PhoneExtension,
        r.KeyCardNumber,
        r.DoorLockReference,
        r.AreaSqFt,
        r.AreaSqMtr,
        r.SmokingAllowed,
        r.ExtraBedAllowed,
        r.MaxExtraBeds,
        r.OccupancyStatus,
        r.HousekeepingStatus,
        r.MaintenanceStatus,
        r.OperationalStatus,
        r.IsAvailableForBooking,
        r.IsFeatured,
        r.DisplayOrder,
        r.Remarks,
        r.CreatedBy,
        r.CreatedOnUtc,
        r.ModifiedBy,
        r.ModifiedOnUtc,
        r.IsDeleted,
        r.DeletedBy,
        r.DeletedOnUtc
    FROM dbo.Rooms r
    INNER JOIN dbo.RoomTypes rt ON rt.RoomTypeId = r.RoomTypeId
    WHERE rt.HotelId = @HotelId
      AND rt.IsActive = 1
      AND ISNULL(rt.IsDeleted, 0) = 0
      AND ISNULL(r.IsDeleted, 0) = 0
    ORDER BY r.RoomNumber;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_RoomTypes_CreateLegacy
    @RoomTypeId UNIQUEIDENTIFIER,
    @HotelId UNIQUEIDENTIFIER,
    @Name NVARCHAR(200),
    @MaxAdults TINYINT,
    @MaxChildren TINYINT,
    @BasePrice DECIMAL(18, 2),
    @IsActive BIT = 1,
    @RoomTypeCode NVARCHAR(50) = NULL,
    @RoomTypeName NVARCHAR(200) = NULL,
    @Description NVARCHAR(MAX) = NULL,
    @BaseOccupancy INT = 1,
    @MaxOccupancy INT = 1,
    @BaseRate DECIMAL(18, 2) = NULL,
    @DisplayOrder INT = 0,
    @Status NVARCHAR(30) = N'Active',
    @CreatedBy UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF @RoomTypeId IS NULL OR @RoomTypeId = '00000000-0000-0000-0000-000000000000'
        SET @RoomTypeId = NEWID();

    DECLARE @NormalizedCode NVARCHAR(50) = NULLIF(LTRIM(RTRIM(@RoomTypeCode)), N'');
    DECLARE @NormalizedName NVARCHAR(200) = COALESCE(NULLIF(LTRIM(RTRIM(@RoomTypeName)), N''), NULLIF(LTRIM(RTRIM(@Name)), N''), N'Room Type');

    INSERT INTO dbo.RoomTypes
    (
        RoomTypeId,
        HotelId,
        [Name],
        MaxAdults,
        MaxChildren,
        BasePrice,
        IsActive,
        RoomTypeCode,
        RoomTypeName,
        [Description],
        BaseOccupancy,
        MaxOccupancy,
        BaseRate,
        DisplayOrder,
        [Status],
        CreatedBy,
        CreatedOnUtc,
        IsDeleted
    )
    VALUES
    (
        @RoomTypeId,
        @HotelId,
        COALESCE(NULLIF(LTRIM(RTRIM(@Name)), N''), @NormalizedName),
        @MaxAdults,
        @MaxChildren,
        @BasePrice,
        @IsActive,
        @NormalizedCode,
        @NormalizedName,
        @Description,
        CASE WHEN @BaseOccupancy <= 0 THEN 1 ELSE @BaseOccupancy END,
        CASE WHEN @MaxOccupancy <= 0 THEN IIF(@MaxAdults + @MaxChildren > 0, @MaxAdults + @MaxChildren, 1) ELSE @MaxOccupancy END,
        COALESCE(@BaseRate, @BasePrice),
        @DisplayOrder,
        COALESCE(NULLIF(LTRIM(RTRIM(@Status)), N''), CASE WHEN @IsActive = 1 THEN N'Active' ELSE N'Inactive' END),
        @CreatedBy,
        SYSUTCDATETIME(),
        0
    );

    SELECT @RoomTypeId;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_Rooms_Get
    @RoomId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (1)
        RoomId,
        RoomTypeId,
        RoomNumber,
        [Floor],
        IsActive,
        HotelId,
        BuildingId,
        FloorId,
        RoomName,
        RoomDisplayName,
        RoomDescription,
        BedTypeId,
        RoomViewTypeId,
        PhoneExtension,
        KeyCardNumber,
        DoorLockReference,
        AreaSqFt,
        AreaSqMtr,
        SmokingAllowed,
        ExtraBedAllowed,
        MaxExtraBeds,
        OccupancyStatus,
        HousekeepingStatus,
        MaintenanceStatus,
        OperationalStatus,
        IsAvailableForBooking,
        IsFeatured,
        DisplayOrder,
        Remarks,
        CreatedBy,
        CreatedOnUtc,
        ModifiedBy,
        ModifiedOnUtc,
        IsDeleted,
        DeletedBy,
        DeletedOnUtc
    FROM dbo.Rooms
    WHERE RoomId = @RoomId
      AND ISNULL(IsDeleted, 0) = 0;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_Rooms_CreateLegacy
    @RoomId UNIQUEIDENTIFIER,
    @RoomTypeId UNIQUEIDENTIFIER,
    @RoomNumber NVARCHAR(50),
    @Floor TINYINT = NULL,
    @IsActive BIT = 1,
    @HotelId UNIQUEIDENTIFIER = NULL,
    @BuildingId BIGINT = NULL,
    @FloorId BIGINT = NULL,
    @RoomName NVARCHAR(150) = NULL,
    @RoomDisplayName NVARCHAR(150) = NULL,
    @RoomDescription NVARCHAR(MAX) = NULL,
    @BedTypeId BIGINT = NULL,
    @RoomViewTypeId BIGINT = NULL,
    @PhoneExtension NVARCHAR(30) = NULL,
    @KeyCardNumber NVARCHAR(50) = NULL,
    @DoorLockReference NVARCHAR(100) = NULL,
    @AreaSqFt DECIMAL(18, 2) = NULL,
    @AreaSqMtr DECIMAL(18, 2) = NULL,
    @SmokingAllowed BIT = 0,
    @ExtraBedAllowed BIT = 0,
    @MaxExtraBeds INT = 0,
    @OccupancyStatus NVARCHAR(30) = N'Vacant',
    @HousekeepingStatus NVARCHAR(30) = N'Clean',
    @MaintenanceStatus NVARCHAR(30) = N'None',
    @OperationalStatus NVARCHAR(30) = N'Active',
    @IsAvailableForBooking BIT = 1,
    @IsFeatured BIT = 0,
    @DisplayOrder INT = 0,
    @Remarks NVARCHAR(MAX) = NULL,
    @CreatedBy UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF @RoomId IS NULL OR @RoomId = '00000000-0000-0000-0000-000000000000'
        SET @RoomId = NEWID();

    SELECT @HotelId = COALESCE(@HotelId, HotelId)
    FROM dbo.RoomTypes
    WHERE RoomTypeId = @RoomTypeId
      AND ISNULL(IsDeleted, 0) = 0;

    INSERT INTO dbo.Rooms
    (
        RoomId,
        RoomTypeId,
        RoomNumber,
        [Floor],
        IsActive,
        HotelId,
        BuildingId,
        FloorId,
        RoomName,
        RoomDisplayName,
        RoomDescription,
        BedTypeId,
        RoomViewTypeId,
        PhoneExtension,
        KeyCardNumber,
        DoorLockReference,
        AreaSqFt,
        AreaSqMtr,
        SmokingAllowed,
        ExtraBedAllowed,
        MaxExtraBeds,
        OccupancyStatus,
        HousekeepingStatus,
        MaintenanceStatus,
        OperationalStatus,
        IsAvailableForBooking,
        IsFeatured,
        DisplayOrder,
        Remarks,
        CreatedBy,
        CreatedOnUtc,
        IsDeleted
    )
    VALUES
    (
        @RoomId,
        @RoomTypeId,
        @RoomNumber,
        @Floor,
        @IsActive,
        @HotelId,
        @BuildingId,
        @FloorId,
        @RoomName,
        @RoomDisplayName,
        @RoomDescription,
        @BedTypeId,
        @RoomViewTypeId,
        @PhoneExtension,
        @KeyCardNumber,
        @DoorLockReference,
        @AreaSqFt,
        @AreaSqMtr,
        @SmokingAllowed,
        @ExtraBedAllowed,
        @MaxExtraBeds,
        COALESCE(NULLIF(LTRIM(RTRIM(@OccupancyStatus)), N''), N'Vacant'),
        COALESCE(NULLIF(LTRIM(RTRIM(@HousekeepingStatus)), N''), N'Clean'),
        COALESCE(NULLIF(LTRIM(RTRIM(@MaintenanceStatus)), N''), N'None'),
        COALESCE(NULLIF(LTRIM(RTRIM(@OperationalStatus)), N''), N'Active'),
        @IsAvailableForBooking,
        @IsFeatured,
        @DisplayOrder,
        @Remarks,
        @CreatedBy,
        SYSUTCDATETIME(),
        0
    );

    SELECT @RoomId;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_RoomAvailability_Generate
    @RoomId UNIQUEIDENTIFIER,
    @StartDate DATE,
    @Days INT = 365
AS
BEGIN
    SET NOCOUNT ON;

    IF @Days IS NULL OR @Days <= 0
        RETURN;

    WITH date_offsets AS
    (
        SELECT TOP (@Days) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) - 1 AS OffsetDay
        FROM sys.all_objects
    )
    INSERT INTO dbo.RoomAvailability (RoomId, [Date], IsBooked)
    SELECT @RoomId, DATEADD(DAY, OffsetDay, @StartDate), 0
    FROM date_offsets o
    WHERE NOT EXISTS
    (
        SELECT 1
        FROM dbo.RoomAvailability existing WITH (UPDLOCK, HOLDLOCK)
        WHERE existing.RoomId = @RoomId
          AND existing.[Date] = DATEADD(DAY, o.OffsetDay, @StartDate)
    );
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_RoomAvailability_SetBooked
    @RoomId UNIQUEIDENTIFIER,
    @DatesJson NVARCHAR(MAX),
    @IsBooked BIT
AS
BEGIN
    SET NOCOUNT ON;

    ;WITH parsed AS
    (
        SELECT DISTINCT TRY_CONVERT(DATE, [value]) AS AvailabilityDate
        FROM OPENJSON(@DatesJson)
        WHERE TRY_CONVERT(DATE, [value]) IS NOT NULL
    )
    UPDATE ra
        SET IsBooked = @IsBooked
    FROM dbo.RoomAvailability ra
    INNER JOIN parsed p ON p.AvailabilityDate = ra.[Date]
    WHERE ra.RoomId = @RoomId;
END;
GO
