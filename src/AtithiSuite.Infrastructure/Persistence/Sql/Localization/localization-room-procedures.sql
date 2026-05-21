SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_Rooms_List
    @HotelId UNIQUEIDENTIFIER,
    @LanguageCode NVARCHAR(10) = N'en-IN',
    @Search NVARCHAR(200) = NULL,
    @BuildingId BIGINT = NULL,
    @FloorId BIGINT = NULL,
    @RoomTypeId UNIQUEIDENTIFIER = NULL,
    @OccupancyStatus NVARCHAR(30) = NULL,
    @HousekeepingStatus NVARCHAR(30) = NULL,
    @MaintenanceStatus NVARCHAR(30) = NULL,
    @OperationalStatus NVARCHAR(30) = NULL,
    @IsAvailableForBooking BIT = NULL,
    @Sort NVARCHAR(100) = NULL,
    @Page INT = 1,
    @PageSize INT = 100
AS
BEGIN
    SET NOCOUNT ON;

    SET @LanguageCode = CASE WHEN @LanguageCode = N'mr-IN' THEN N'mr-IN' ELSE N'en-IN' END;
    SET @Search = NULLIF(LTRIM(RTRIM(@Search)), N'');
    SET @Sort = LOWER(NULLIF(LTRIM(RTRIM(@Sort)), N''));
    SET @OccupancyStatus = NULLIF(LTRIM(RTRIM(@OccupancyStatus)), N'');
    SET @HousekeepingStatus = NULLIF(LTRIM(RTRIM(@HousekeepingStatus)), N'');
    SET @MaintenanceStatus = NULLIF(LTRIM(RTRIM(@MaintenanceStatus)), N'');
    SET @OperationalStatus = NULLIF(LTRIM(RTRIM(@OperationalStatus)), N'');
    SET @Page = CASE WHEN @Page < 1 THEN 1 ELSE @Page END;
    SET @PageSize = CASE WHEN @PageSize < 1 THEN 100 WHEN @PageSize > 100 THEN 100 ELSE @PageSize END;

    WITH LocalizedRows AS
    (
        SELECT
            r.RoomId,
            r.HotelId,
            COALESCE(NULLIF(hct.DisplayName, N''), h.HotelName) AS HotelName,
            ISNULL(r.BuildingId, 0) AS BuildingId,
            COALESCE(NULLIF(buildingTranslation.TranslatedValue, N''), b.BuildingName, N'') AS BuildingName,
            ISNULL(r.FloorId, 0) AS FloorId,
            COALESCE(NULLIF(floorTranslation.TranslatedValue, N''), f.FloorName, N'') AS FloorName,
            r.RoomTypeId,
            COALESCE(NULLIF(rtt.RoomTypeName, N''), NULLIF(rt.RoomTypeName, N''), rt.Name) AS RoomTypeName,
            r.RoomNumber,
            r.RoomName,
            r.RoomDisplayName,
            r.RoomDescription,
            r.BedTypeId,
            COALESCE(NULLIF(bedTypeTranslation.TranslatedValue, N''), bt.BedTypeName) AS BedTypeName,
            r.RoomViewTypeId,
            COALESCE(NULLIF(viewTypeTranslation.TranslatedValue, N''), rvt.ViewTypeName) AS RoomViewTypeName,
            r.PhoneExtension,
            r.KeyCardNumber,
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
            r.Remarks
        FROM dbo.Rooms r
        INNER JOIN dbo.Hotels h
            ON h.HotelId = r.HotelId
        INNER JOIN dbo.RoomTypes rt
            ON rt.RoomTypeId = r.RoomTypeId
        LEFT JOIN dbo.HotelContentTranslations hct
            ON hct.HotelId = r.HotelId
           AND hct.LanguageCode = @LanguageCode
        LEFT JOIN dbo.Buildings b
            ON b.Id = r.BuildingId
           AND ISNULL(b.IsDeleted, 0) = 0
        LEFT JOIN dbo.EntityTranslations buildingTranslation
            ON buildingTranslation.EntityType = N'Buildings'
           AND buildingTranslation.EntityId = CONVERT(NVARCHAR(100), b.Id)
           AND buildingTranslation.FieldName = N'BuildingName'
           AND buildingTranslation.LanguageCode = @LanguageCode
        LEFT JOIN dbo.Floors f
            ON f.Id = r.FloorId
           AND ISNULL(f.IsDeleted, 0) = 0
        LEFT JOIN dbo.EntityTranslations floorTranslation
            ON floorTranslation.EntityType = N'Floors'
           AND floorTranslation.EntityId = CONVERT(NVARCHAR(100), f.Id)
           AND floorTranslation.FieldName = N'FloorName'
           AND floorTranslation.LanguageCode = @LanguageCode
        LEFT JOIN dbo.RoomTypeTranslations rtt
            ON rtt.RoomTypeId = r.RoomTypeId
           AND rtt.LanguageCode = @LanguageCode
        LEFT JOIN dbo.BedTypes bt
            ON bt.Id = r.BedTypeId
           AND ISNULL(bt.IsDeleted, 0) = 0
        LEFT JOIN dbo.EntityTranslations bedTypeTranslation
            ON bedTypeTranslation.EntityType = N'BedTypes'
           AND bedTypeTranslation.EntityId = CONVERT(NVARCHAR(100), bt.Id)
           AND bedTypeTranslation.FieldName = N'BedTypeName'
           AND bedTypeTranslation.LanguageCode = @LanguageCode
        LEFT JOIN dbo.RoomViewTypes rvt
            ON rvt.Id = r.RoomViewTypeId
           AND ISNULL(rvt.IsDeleted, 0) = 0
        LEFT JOIN dbo.EntityTranslations viewTypeTranslation
            ON viewTypeTranslation.EntityType = N'RoomViewTypes'
           AND viewTypeTranslation.EntityId = CONVERT(NVARCHAR(100), rvt.Id)
           AND viewTypeTranslation.FieldName = N'ViewTypeName'
           AND viewTypeTranslation.LanguageCode = @LanguageCode
        WHERE r.HotelId = @HotelId
          AND ISNULL(r.IsDeleted, 0) = 0
          AND (@BuildingId IS NULL OR r.BuildingId = @BuildingId)
          AND (@FloorId IS NULL OR r.FloorId = @FloorId)
          AND (@RoomTypeId IS NULL OR r.RoomTypeId = @RoomTypeId)
          AND (@OccupancyStatus IS NULL OR r.OccupancyStatus = @OccupancyStatus)
          AND (@HousekeepingStatus IS NULL OR r.HousekeepingStatus = @HousekeepingStatus)
          AND (@MaintenanceStatus IS NULL OR r.MaintenanceStatus = @MaintenanceStatus)
          AND (@OperationalStatus IS NULL OR r.OperationalStatus = @OperationalStatus)
          AND (@IsAvailableForBooking IS NULL OR r.IsAvailableForBooking = @IsAvailableForBooking)
          AND
          (
              @Search IS NULL
              OR r.RoomNumber LIKE N'%' + @Search + N'%'
              OR r.RoomName LIKE N'%' + @Search + N'%'
              OR r.RoomDisplayName LIKE N'%' + @Search + N'%'
              OR h.HotelName LIKE N'%' + @Search + N'%'
              OR hct.DisplayName LIKE N'%' + @Search + N'%'
              OR b.BuildingName LIKE N'%' + @Search + N'%'
              OR buildingTranslation.TranslatedValue LIKE N'%' + @Search + N'%'
              OR f.FloorName LIKE N'%' + @Search + N'%'
              OR floorTranslation.TranslatedValue LIKE N'%' + @Search + N'%'
              OR rt.RoomTypeName LIKE N'%' + @Search + N'%'
              OR rtt.RoomTypeName LIKE N'%' + @Search + N'%'
              OR bt.BedTypeName LIKE N'%' + @Search + N'%'
              OR bedTypeTranslation.TranslatedValue LIKE N'%' + @Search + N'%'
              OR rvt.ViewTypeName LIKE N'%' + @Search + N'%'
              OR viewTypeTranslation.TranslatedValue LIKE N'%' + @Search + N'%'
          )
    ),
    NumberedRows AS
    (
        SELECT *, COUNT(1) OVER() AS TotalCount
        FROM LocalizedRows
    )
    SELECT
        RoomId,
        HotelId,
        HotelName,
        BuildingId,
        BuildingName,
        FloorId,
        FloorName,
        RoomTypeId,
        RoomTypeName,
        RoomNumber,
        RoomName,
        RoomDisplayName,
        RoomDescription,
        BedTypeId,
        BedTypeName,
        RoomViewTypeId,
        RoomViewTypeName,
        PhoneExtension,
        KeyCardNumber,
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
        TotalCount
    FROM NumberedRows
    ORDER BY
        CASE WHEN @Sort = N'roomnumber:desc' THEN RoomNumber END DESC,
        CASE WHEN @Sort = N'roomnumber:asc' THEN RoomNumber END ASC,
        CASE WHEN @Sort IN (N'roomtype:desc', N'roomtypename:desc') THEN RoomTypeName END DESC,
        CASE WHEN @Sort IN (N'roomtype:asc', N'roomtypename:asc') THEN RoomTypeName END ASC,
        CASE WHEN @Sort = N'displayorder:desc' THEN DisplayOrder END DESC,
        DisplayOrder ASC,
        RoomNumber ASC
    OFFSET (@Page - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_Rooms_BulkCreate
    @HotelId UNIQUEIDENTIFIER,
    @BuildingId BIGINT,
    @FloorId BIGINT,
    @RoomTypeId UNIQUEIDENTIFIER,
    @BedTypeId BIGINT = NULL,
    @RoomViewTypeId BIGINT = NULL,
    @RoomDescription NVARCHAR(1000) = NULL,
    @AreaSqFt DECIMAL(10, 2) = NULL,
    @AreaSqMtr DECIMAL(10, 2) = NULL,
    @SmokingAllowed BIT = 0,
    @ExtraBedAllowed BIT = 0,
    @MaxExtraBeds INT = 0,
    @OccupancyStatus NVARCHAR(30) = N'Vacant',
    @HousekeepingStatus NVARCHAR(30) = N'Clean',
    @MaintenanceStatus NVARCHAR(30) = N'None',
    @OperationalStatus NVARCHAR(30) = N'Active',
    @IsAvailableForBooking BIT = 1,
    @IsFeatured BIT = 0,
    @Remarks NVARCHAR(500) = NULL,
    @RoomsJson NVARCHAR(MAX)
AS
BEGIN
    SET NOCOUNT ON;

    IF @BedTypeId IS NOT NULL AND @BedTypeId <= 0 SET @BedTypeId = NULL;
    IF @RoomViewTypeId IS NOT NULL AND @RoomViewTypeId <= 0 SET @RoomViewTypeId = NULL;
    SET @RoomDescription = NULLIF(LTRIM(RTRIM(@RoomDescription)), N'');
    SET @Remarks = NULLIF(LTRIM(RTRIM(@Remarks)), N'');
    SET @MaxExtraBeds = CASE WHEN @MaxExtraBeds < 0 THEN 0 ELSE @MaxExtraBeds END;

    IF ISJSON(@RoomsJson) <> 1
        THROW 51010, 'Bulk room payload is invalid.', 1;

    IF NOT EXISTS (SELECT 1 FROM dbo.Hotels WHERE HotelId = @HotelId AND ISNULL(IsDeleted, 0) = 0)
        THROW 51011, 'Hotel is invalid.', 1;

    IF NOT EXISTS (SELECT 1 FROM dbo.Buildings WHERE Id = @BuildingId AND HotelId = @HotelId AND ISNULL(IsDeleted, 0) = 0)
        THROW 51012, 'Building / Wing is invalid.', 1;

    DECLARE @LegacyFloor TINYINT = NULL;
    SELECT @LegacyFloor = CASE WHEN FloorNumber BETWEEN 0 AND 255 THEN CAST(FloorNumber AS TINYINT) ELSE NULL END
    FROM dbo.Floors
    WHERE Id = @FloorId
      AND HotelId = @HotelId
      AND BuildingId = @BuildingId
      AND ISNULL(IsDeleted, 0) = 0;

    IF @LegacyFloor IS NULL
       AND NOT EXISTS
       (
           SELECT 1
           FROM dbo.Floors
           WHERE Id = @FloorId
             AND HotelId = @HotelId
             AND BuildingId = @BuildingId
             AND ISNULL(IsDeleted, 0) = 0
       )
        THROW 51013, 'Floor is invalid.', 1;

    IF NOT EXISTS (SELECT 1 FROM dbo.RoomTypes WHERE RoomTypeId = @RoomTypeId AND HotelId = @HotelId AND ISNULL(IsDeleted, 0) = 0)
        THROW 51014, 'Room type is invalid.', 1;

    IF @BedTypeId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.BedTypes WHERE Id = @BedTypeId AND ISNULL(IsDeleted, 0) = 0)
        THROW 51015, 'Bed type is invalid.', 1;

    IF @RoomViewTypeId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.RoomViewTypes WHERE Id = @RoomViewTypeId AND ISNULL(IsDeleted, 0) = 0)
        THROW 51016, 'Room view type is invalid.', 1;

    DECLARE @Input TABLE
    (
        PayloadIndex INT NOT NULL,
        RoomNumber NVARCHAR(200) NULL,
        RoomName NVARCHAR(100) NULL,
        RoomDisplayName NVARCHAR(150) NULL,
        DisplayOrder INT NOT NULL,
        PhoneExtension NVARCHAR(20) NULL,
        KeyCardNumber NVARCHAR(100) NULL
    );

    INSERT INTO @Input
    (
        PayloadIndex,
        RoomNumber,
        RoomName,
        RoomDisplayName,
        DisplayOrder,
        PhoneExtension,
        KeyCardNumber
    )
    SELECT
        TRY_CONVERT(INT, item.[key]) AS PayloadIndex,
        LTRIM(RTRIM(JSON_VALUE(item.value, N'$.roomNumber'))) AS RoomNumber,
        NULLIF(LEFT(LTRIM(RTRIM(JSON_VALUE(item.value, N'$.roomName'))), 100), N'') AS RoomName,
        NULLIF(LEFT(LTRIM(RTRIM(JSON_VALUE(item.value, N'$.roomDisplayName'))), 150), N'') AS RoomDisplayName,
        COALESCE(TRY_CONVERT(INT, JSON_VALUE(item.value, N'$.displayOrder')), 0) AS DisplayOrder,
        NULLIF(LEFT(LTRIM(RTRIM(JSON_VALUE(item.value, N'$.phoneExtension'))), 20), N'') AS PhoneExtension,
        NULLIF(LEFT(LTRIM(RTRIM(JSON_VALUE(item.value, N'$.keyCardNumber'))), 100), N'') AS KeyCardNumber
    FROM OPENJSON(@RoomsJson) item;

    IF NOT EXISTS (SELECT 1 FROM @Input)
        THROW 51017, 'At least one room is required.', 1;

    IF EXISTS (SELECT 1 FROM @Input WHERE NULLIF(RoomNumber, N'') IS NULL)
        THROW 51018, 'Room number is required.', 1;

    IF EXISTS (SELECT 1 FROM @Input WHERE LEN(RoomNumber) > 50)
        THROW 51019, 'Room number cannot exceed 50 characters.', 1;

    DECLARE @Results TABLE
    (
        PayloadIndex INT NOT NULL,
        RoomId UNIQUEIDENTIFIER NULL,
        RoomNumber NVARCHAR(50) NOT NULL,
        ResultCode NVARCHAR(30) NOT NULL,
        ResultMessage NVARCHAR(200) NOT NULL
    );

    ;WITH DuplicateNumbers AS
    (
        SELECT UPPER(RoomNumber) AS NormalizedRoomNumber
        FROM @Input
        GROUP BY UPPER(RoomNumber)
        HAVING COUNT(1) > 1
    )
    INSERT INTO @Results (PayloadIndex, RoomId, RoomNumber, ResultCode, ResultMessage)
    SELECT
        i.PayloadIndex,
        NULL,
        i.RoomNumber,
        N'DuplicateInRequest',
        N'Duplicate room number in this batch.'
    FROM @Input i
    INNER JOIN DuplicateNumbers d
        ON d.NormalizedRoomNumber = UPPER(i.RoomNumber);

    INSERT INTO @Results (PayloadIndex, RoomId, RoomNumber, ResultCode, ResultMessage)
    SELECT
        i.PayloadIndex,
        NULL,
        i.RoomNumber,
        N'AlreadyExists',
        N'Room number already exists for this hotel.'
    FROM @Input i
    WHERE NOT EXISTS (SELECT 1 FROM @Results r WHERE r.PayloadIndex = i.PayloadIndex)
      AND EXISTS
      (
          SELECT 1
          FROM dbo.Rooms existing
          WHERE existing.HotelId = @HotelId
            AND ISNULL(existing.IsDeleted, 0) = 0
            AND UPPER(existing.RoomNumber) = UPPER(i.RoomNumber)
      );

    DECLARE @Inserted TABLE
    (
        RoomId UNIQUEIDENTIFIER NOT NULL,
        RoomNumber NVARCHAR(50) NOT NULL
    );

    INSERT INTO dbo.Rooms
    (
        RoomId,
        HotelId,
        BuildingId,
        FloorId,
        Floor,
        RoomTypeId,
        RoomNumber,
        RoomName,
        RoomDisplayName,
        RoomDescription,
        BedTypeId,
        RoomViewTypeId,
        PhoneExtension,
        KeyCardNumber,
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
        IsActive,
        CreatedOnUtc,
        IsDeleted
    )
    OUTPUT inserted.RoomId, inserted.RoomNumber INTO @Inserted (RoomId, RoomNumber)
    SELECT
        NEWID(),
        @HotelId,
        @BuildingId,
        @FloorId,
        @LegacyFloor,
        @RoomTypeId,
        i.RoomNumber,
        i.RoomName,
        i.RoomDisplayName,
        @RoomDescription,
        @BedTypeId,
        @RoomViewTypeId,
        i.PhoneExtension,
        i.KeyCardNumber,
        @AreaSqFt,
        @AreaSqMtr,
        @SmokingAllowed,
        @ExtraBedAllowed,
        CASE WHEN @ExtraBedAllowed = 1 THEN @MaxExtraBeds ELSE 0 END,
        @OccupancyStatus,
        @HousekeepingStatus,
        @MaintenanceStatus,
        @OperationalStatus,
        @IsAvailableForBooking,
        @IsFeatured,
        i.DisplayOrder,
        @Remarks,
        CASE WHEN @OperationalStatus = N'Active' THEN 1 ELSE 0 END,
        SYSUTCDATETIME(),
        0
    FROM @Input i
    WHERE NOT EXISTS (SELECT 1 FROM @Results r WHERE r.PayloadIndex = i.PayloadIndex);

    INSERT INTO @Results (PayloadIndex, RoomId, RoomNumber, ResultCode, ResultMessage)
    SELECT
        i.PayloadIndex,
        inserted.RoomId,
        i.RoomNumber,
        N'Created',
        N'Room created.'
    FROM @Input i
    INNER JOIN @Inserted inserted
        ON UPPER(inserted.RoomNumber) = UPPER(i.RoomNumber)
    WHERE NOT EXISTS (SELECT 1 FROM @Results r WHERE r.PayloadIndex = i.PayloadIndex);

    SELECT
        RoomId,
        RoomNumber,
        ResultCode,
        ResultMessage
    FROM @Results
    ORDER BY PayloadIndex;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_Rooms_StatusUpdate
    @HotelId UNIQUEIDENTIFIER,
    @RoomIdsJson NVARCHAR(MAX),
    @OccupancyStatus NVARCHAR(30) = NULL,
    @HousekeepingStatus NVARCHAR(30) = NULL,
    @MaintenanceStatus NVARCHAR(30) = NULL,
    @OperationalStatus NVARCHAR(30) = NULL,
    @IsAvailableForBooking BIT = NULL,
    @Reason NVARCHAR(500) = NULL,
    @OverrideAllowed BIT = 0,
    @ActorUserId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SET @OccupancyStatus = NULLIF(LTRIM(RTRIM(@OccupancyStatus)), N'');
    SET @HousekeepingStatus = NULLIF(LTRIM(RTRIM(@HousekeepingStatus)), N'');
    SET @MaintenanceStatus = NULLIF(LTRIM(RTRIM(@MaintenanceStatus)), N'');
    SET @OperationalStatus = NULLIF(LTRIM(RTRIM(@OperationalStatus)), N'');
    SET @Reason = NULLIF(LTRIM(RTRIM(@Reason)), N'');

    IF ISJSON(@RoomIdsJson) <> 1
        THROW 51030, 'Room status update payload is invalid.', 1;

    IF @OccupancyStatus IS NULL
       AND @HousekeepingStatus IS NULL
       AND @MaintenanceStatus IS NULL
       AND @OperationalStatus IS NULL
       AND @IsAvailableForBooking IS NULL
        THROW 51031, 'Choose at least one status to update.', 1;

    IF @OccupancyStatus IS NOT NULL AND @OccupancyStatus NOT IN (N'Vacant', N'Occupied', N'Reserved', N'DueIn', N'DueOut', N'CheckedOut')
        THROW 51032, 'Occupancy status is invalid.', 1;

    IF @HousekeepingStatus IS NOT NULL AND @HousekeepingStatus NOT IN (N'Clean', N'Dirty', N'InCleaning', N'Inspected', N'Blocked')
        THROW 51033, 'Housekeeping status is invalid.', 1;

    IF @MaintenanceStatus IS NOT NULL AND @MaintenanceStatus NOT IN (N'None', N'UnderMaintenance', N'OutOfService', N'OutOfOrder')
        THROW 51034, 'Maintenance status is invalid.', 1;

    IF @OperationalStatus IS NOT NULL AND @OperationalStatus NOT IN (N'Active', N'Inactive')
        THROW 51035, 'Operational status is invalid.', 1;

    DECLARE @Input TABLE
    (
        PayloadIndex INT NOT NULL,
        RawRoomId NVARCHAR(100) NULL,
        RoomId UNIQUEIDENTIFIER NULL
    );

    INSERT INTO @Input (PayloadIndex, RawRoomId, RoomId)
    SELECT
        TRY_CONVERT(INT, item.[key]) AS PayloadIndex,
        item.value AS RawRoomId,
        TRY_CONVERT(UNIQUEIDENTIFIER, item.value) AS RoomId
    FROM OPENJSON(@RoomIdsJson) item;

    IF NOT EXISTS (SELECT 1 FROM @Input)
        THROW 51036, 'Select at least one room.', 1;

    DECLARE @Results TABLE
    (
        PayloadIndex INT NOT NULL,
        RoomId UNIQUEIDENTIFIER NULL,
        RoomNumber NVARCHAR(100) NOT NULL,
        ResultCode NVARCHAR(30) NOT NULL,
        ResultMessage NVARCHAR(200) NOT NULL
    );

    INSERT INTO @Results (PayloadIndex, RoomId, RoomNumber, ResultCode, ResultMessage)
    SELECT
        PayloadIndex,
        NULL,
        ISNULL(RawRoomId, N''),
        N'InvalidRoomId',
        N'Room id is invalid.'
    FROM @Input
    WHERE RoomId IS NULL;

    ;WITH DuplicateRooms AS
    (
        SELECT RoomId
        FROM @Input
        WHERE RoomId IS NOT NULL
        GROUP BY RoomId
        HAVING COUNT(1) > 1
    )
    INSERT INTO @Results (PayloadIndex, RoomId, RoomNumber, ResultCode, ResultMessage)
    SELECT
        i.PayloadIndex,
        i.RoomId,
        CONVERT(NVARCHAR(100), i.RoomId),
        N'DuplicateInRequest',
        N'Duplicate room in this update.'
    FROM @Input i
    INNER JOIN DuplicateRooms d
        ON d.RoomId = i.RoomId
    WHERE NOT EXISTS (SELECT 1 FROM @Results r WHERE r.PayloadIndex = i.PayloadIndex);

    INSERT INTO @Results (PayloadIndex, RoomId, RoomNumber, ResultCode, ResultMessage)
    SELECT
        i.PayloadIndex,
        i.RoomId,
        CONVERT(NVARCHAR(100), i.RoomId),
        N'NotFound',
        N'Room was not found for this hotel.'
    FROM @Input i
    WHERE i.RoomId IS NOT NULL
      AND NOT EXISTS (SELECT 1 FROM @Results r WHERE r.PayloadIndex = i.PayloadIndex)
      AND NOT EXISTS
      (
          SELECT 1
          FROM dbo.Rooms room
          WHERE room.RoomId = i.RoomId
            AND room.HotelId = @HotelId
            AND ISNULL(room.IsDeleted, 0) = 0
      );

    DECLARE @Candidates TABLE
    (
        PayloadIndex INT NOT NULL,
        RoomId UNIQUEIDENTIFIER NOT NULL,
        RoomNumber NVARCHAR(50) NOT NULL,
        PreviousOccupancyStatus NVARCHAR(30) NOT NULL,
        NewOccupancyStatus NVARCHAR(30) NOT NULL,
        PreviousHousekeepingStatus NVARCHAR(30) NOT NULL,
        NewHousekeepingStatus NVARCHAR(30) NOT NULL,
        PreviousMaintenanceStatus NVARCHAR(30) NOT NULL,
        NewMaintenanceStatus NVARCHAR(30) NOT NULL,
        PreviousOperationalStatus NVARCHAR(30) NOT NULL,
        NewOperationalStatus NVARCHAR(30) NOT NULL,
        PreviousIsAvailableForBooking BIT NOT NULL,
        NewIsAvailableForBooking BIT NOT NULL,
        Changed BIT NOT NULL
    );

    INSERT INTO @Candidates
    (
        PayloadIndex,
        RoomId,
        RoomNumber,
        PreviousOccupancyStatus,
        NewOccupancyStatus,
        PreviousHousekeepingStatus,
        NewHousekeepingStatus,
        PreviousMaintenanceStatus,
        NewMaintenanceStatus,
        PreviousOperationalStatus,
        NewOperationalStatus,
        PreviousIsAvailableForBooking,
        NewIsAvailableForBooking,
        Changed
    )
    SELECT
        i.PayloadIndex,
        room.RoomId,
        room.RoomNumber,
        room.OccupancyStatus,
        COALESCE(@OccupancyStatus, room.OccupancyStatus),
        room.HousekeepingStatus,
        COALESCE(@HousekeepingStatus, room.HousekeepingStatus),
        room.MaintenanceStatus,
        COALESCE(@MaintenanceStatus, room.MaintenanceStatus),
        room.OperationalStatus,
        COALESCE(@OperationalStatus, room.OperationalStatus),
        room.IsAvailableForBooking,
        COALESCE(@IsAvailableForBooking, room.IsAvailableForBooking),
        CASE
            WHEN room.OccupancyStatus <> COALESCE(@OccupancyStatus, room.OccupancyStatus)
              OR room.HousekeepingStatus <> COALESCE(@HousekeepingStatus, room.HousekeepingStatus)
              OR room.MaintenanceStatus <> COALESCE(@MaintenanceStatus, room.MaintenanceStatus)
              OR room.OperationalStatus <> COALESCE(@OperationalStatus, room.OperationalStatus)
              OR room.IsAvailableForBooking <> COALESCE(@IsAvailableForBooking, room.IsAvailableForBooking)
            THEN 1
            ELSE 0
        END AS Changed
    FROM @Input i
    INNER JOIN dbo.Rooms room
        ON room.RoomId = i.RoomId
       AND room.HotelId = @HotelId
       AND ISNULL(room.IsDeleted, 0) = 0
    WHERE NOT EXISTS (SELECT 1 FROM @Results r WHERE r.PayloadIndex = i.PayloadIndex);

    INSERT INTO @Results (PayloadIndex, RoomId, RoomNumber, ResultCode, ResultMessage)
    SELECT
        PayloadIndex,
        RoomId,
        RoomNumber,
        N'NoChange',
        N'Room already has the requested status.'
    FROM @Candidates
    WHERE Changed = 0;

    UPDATE room
       SET room.OccupancyStatus = candidate.NewOccupancyStatus,
           room.HousekeepingStatus = candidate.NewHousekeepingStatus,
           room.MaintenanceStatus = candidate.NewMaintenanceStatus,
           room.OperationalStatus = candidate.NewOperationalStatus,
           room.IsAvailableForBooking = candidate.NewIsAvailableForBooking,
           room.IsActive = CASE WHEN candidate.NewOperationalStatus = N'Active' THEN 1 ELSE 0 END,
           room.ModifiedBy = @ActorUserId,
           room.ModifiedOnUtc = SYSUTCDATETIME()
    FROM dbo.Rooms room
    INNER JOIN @Candidates candidate
        ON candidate.RoomId = room.RoomId
    WHERE candidate.Changed = 1;

    INSERT INTO dbo.RoomStatusHistory
    (
        Id,
        RoomId,
        PreviousOccupancyStatus,
        NewOccupancyStatus,
        PreviousHousekeepingStatus,
        NewHousekeepingStatus,
        PreviousMaintenanceStatus,
        NewMaintenanceStatus,
        PreviousOperationalStatus,
        NewOperationalStatus,
        PreviousIsAvailableForBooking,
        NewIsAvailableForBooking,
        EffectiveFrom,
        Reason,
        OverrideAllowed,
        CreatedBy,
        CreatedOnUtc,
        CorrelationId,
        HotelId,
        StatusCategory,
        OldStatus,
        NewStatus,
        Remarks,
        SourceTransactionType
    )
    SELECT
        NEWID(),
        candidate.RoomId,
        candidate.PreviousOccupancyStatus,
        candidate.NewOccupancyStatus,
        candidate.PreviousHousekeepingStatus,
        candidate.NewHousekeepingStatus,
        candidate.PreviousMaintenanceStatus,
        candidate.NewMaintenanceStatus,
        candidate.PreviousOperationalStatus,
        candidate.NewOperationalStatus,
        candidate.PreviousIsAvailableForBooking,
        candidate.NewIsAvailableForBooking,
        CAST(SYSUTCDATETIME() AS DATE),
        COALESCE(@Reason, N'Room status updated from Room Setup.'),
        @OverrideAllowed,
        @ActorUserId,
        SYSUTCDATETIME(),
        CONVERT(NVARCHAR(100), NEWID()),
        @HotelId,
        N'RoomStatusUpdate',
        LEFT(CONCAT(
            candidate.PreviousOccupancyStatus, N' / ',
            candidate.PreviousHousekeepingStatus, N' / ',
            candidate.PreviousMaintenanceStatus, N' / ',
            candidate.PreviousOperationalStatus, N' / ',
            CASE WHEN candidate.PreviousIsAvailableForBooking = 1 THEN N'Available' ELSE N'NotAvailable' END
        ), 50),
        LEFT(CONCAT(
            candidate.NewOccupancyStatus, N' / ',
            candidate.NewHousekeepingStatus, N' / ',
            candidate.NewMaintenanceStatus, N' / ',
            candidate.NewOperationalStatus, N' / ',
            CASE WHEN candidate.NewIsAvailableForBooking = 1 THEN N'Available' ELSE N'NotAvailable' END
        ), 50),
        @Reason,
        N'RoomSetupStatusUpdate'
    FROM @Candidates candidate
    WHERE candidate.Changed = 1;

    INSERT INTO @Results (PayloadIndex, RoomId, RoomNumber, ResultCode, ResultMessage)
    SELECT
        PayloadIndex,
        RoomId,
        RoomNumber,
        N'Updated',
        N'Room status updated.'
    FROM @Candidates
    WHERE Changed = 1;

    SELECT
        RoomId,
        RoomNumber,
        ResultCode,
        ResultMessage
    FROM @Results
    ORDER BY PayloadIndex;
END
GO
