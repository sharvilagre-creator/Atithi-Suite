SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_Hotels_Get
    @HotelId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (1)
        HotelId,
        OwnerId,
        HotelCode,
        HotelName,
        LegalName,
        PropertyTypeId,
        [Description],
        StarRating,
        EstablishedYear,
        DefaultCurrencyCode,
        TimeZoneId,
        DefaultLanguageCode,
        [Status],
        IsDefaultHotel,
        DisplayOrder,
        Remarks,
        IsActive,
        CreatedOnUtc,
        CreatedBy,
        ModifiedBy,
        ModifiedOnUtc,
        IsDeleted,
        DeletedBy,
        DeletedOnUtc
    FROM dbo.Hotels
    WHERE HotelId = @HotelId
      AND ISNULL(IsDeleted, 0) = 0;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_Hotels_GetActiveByCode
    @HotelCode NVARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;
    SET @HotelCode = UPPER(NULLIF(LTRIM(RTRIM(@HotelCode)), N''));

    SELECT TOP (1)
        HotelId,
        OwnerId,
        HotelCode,
        HotelName,
        LegalName,
        PropertyTypeId,
        [Description],
        StarRating,
        EstablishedYear,
        DefaultCurrencyCode,
        TimeZoneId,
        DefaultLanguageCode,
        [Status],
        IsDefaultHotel,
        DisplayOrder,
        Remarks,
        IsActive,
        CreatedOnUtc,
        CreatedBy,
        ModifiedBy,
        ModifiedOnUtc,
        IsDeleted,
        DeletedBy,
        DeletedOnUtc
    FROM dbo.Hotels
    WHERE ISNULL(IsDeleted, 0) = 0
      AND UPPER(HotelCode) = @HotelCode
      AND (IsActive = 1 OR [Status] = N'Active');
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_BedTypes_Get
    @Id BIGINT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (1)
        Id,
        BedTypeCode,
        BedTypeName,
        [Description],
        DisplayOrder,
        [Status],
        CreatedBy,
        CreatedOnUtc,
        ModifiedBy,
        ModifiedOnUtc,
        IsDeleted,
        DeletedBy,
        DeletedOnUtc
    FROM dbo.BedTypes
    WHERE Id = @Id
      AND ISNULL(IsDeleted, 0) = 0;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_BedTypes_GetByCode
    @BedTypeCode NVARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;
    SET @BedTypeCode = UPPER(NULLIF(LTRIM(RTRIM(@BedTypeCode)), N''));

    SELECT TOP (1)
        Id,
        BedTypeCode,
        BedTypeName,
        [Description],
        DisplayOrder,
        [Status],
        CreatedBy,
        CreatedOnUtc,
        ModifiedBy,
        ModifiedOnUtc,
        IsDeleted,
        DeletedBy,
        DeletedOnUtc
    FROM dbo.BedTypes
    WHERE ISNULL(IsDeleted, 0) = 0
      AND UPPER(BedTypeCode) = @BedTypeCode;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_BedTypes_CodeExists
    @BedTypeCode NVARCHAR(50),
    @ExcludeId BIGINT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET @BedTypeCode = UPPER(NULLIF(LTRIM(RTRIM(@BedTypeCode)), N''));

    SELECT CAST(CASE WHEN EXISTS
    (
        SELECT 1
        FROM dbo.BedTypes
        WHERE ISNULL(IsDeleted, 0) = 0
          AND UPPER(BedTypeCode) = @BedTypeCode
          AND (@ExcludeId IS NULL OR Id <> @ExcludeId)
    ) THEN 1 ELSE 0 END AS bit);
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_RoomViewTypes_Get
    @Id BIGINT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (1)
        Id,
        ViewTypeCode,
        ViewTypeName,
        [Description],
        DisplayOrder,
        [Status],
        CreatedBy,
        CreatedOnUtc,
        ModifiedBy,
        ModifiedOnUtc,
        IsDeleted,
        DeletedBy,
        DeletedOnUtc
    FROM dbo.RoomViewTypes
    WHERE Id = @Id
      AND ISNULL(IsDeleted, 0) = 0;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_RoomViewTypes_GetByCode
    @ViewTypeCode NVARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;
    SET @ViewTypeCode = UPPER(NULLIF(LTRIM(RTRIM(@ViewTypeCode)), N''));

    SELECT TOP (1)
        Id,
        ViewTypeCode,
        ViewTypeName,
        [Description],
        DisplayOrder,
        [Status],
        CreatedBy,
        CreatedOnUtc,
        ModifiedBy,
        ModifiedOnUtc,
        IsDeleted,
        DeletedBy,
        DeletedOnUtc
    FROM dbo.RoomViewTypes
    WHERE ISNULL(IsDeleted, 0) = 0
      AND UPPER(ViewTypeCode) = @ViewTypeCode;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_RoomViewTypes_CodeExists
    @ViewTypeCode NVARCHAR(50),
    @ExcludeId BIGINT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET @ViewTypeCode = UPPER(NULLIF(LTRIM(RTRIM(@ViewTypeCode)), N''));

    SELECT CAST(CASE WHEN EXISTS
    (
        SELECT 1
        FROM dbo.RoomViewTypes
        WHERE ISNULL(IsDeleted, 0) = 0
          AND UPPER(ViewTypeCode) = @ViewTypeCode
          AND (@ExcludeId IS NULL OR Id <> @ExcludeId)
    ) THEN 1 ELSE 0 END AS bit);
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_Buildings_Get
    @HotelId UNIQUEIDENTIFIER,
    @Id BIGINT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (1)
        Id,
        HotelId,
        BuildingCode,
        BuildingName,
        [Description],
        DisplayOrder,
        [Status],
        CreatedBy,
        CreatedOnUtc,
        ModifiedBy,
        ModifiedOnUtc,
        IsDeleted,
        DeletedBy,
        DeletedOnUtc
    FROM dbo.Buildings
    WHERE HotelId = @HotelId
      AND Id = @Id
      AND ISNULL(IsDeleted, 0) = 0;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_Buildings_GetByCode
    @HotelId UNIQUEIDENTIFIER,
    @BuildingCode NVARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;
    SET @BuildingCode = UPPER(NULLIF(LTRIM(RTRIM(@BuildingCode)), N''));

    SELECT TOP (1)
        Id,
        HotelId,
        BuildingCode,
        BuildingName,
        [Description],
        DisplayOrder,
        [Status],
        CreatedBy,
        CreatedOnUtc,
        ModifiedBy,
        ModifiedOnUtc,
        IsDeleted,
        DeletedBy,
        DeletedOnUtc
    FROM dbo.Buildings
    WHERE HotelId = @HotelId
      AND UPPER(BuildingCode) = @BuildingCode
      AND ISNULL(IsDeleted, 0) = 0;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_Buildings_Exists
    @HotelId UNIQUEIDENTIFIER,
    @Id BIGINT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT CAST(CASE WHEN EXISTS
    (
        SELECT 1
        FROM dbo.Buildings
        WHERE HotelId = @HotelId
          AND Id = @Id
          AND ISNULL(IsDeleted, 0) = 0
    ) THEN 1 ELSE 0 END AS bit);
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_Buildings_CodeExists
    @HotelId UNIQUEIDENTIFIER,
    @BuildingCode NVARCHAR(50),
    @ExcludeId BIGINT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET @BuildingCode = UPPER(NULLIF(LTRIM(RTRIM(@BuildingCode)), N''));

    SELECT CAST(CASE WHEN EXISTS
    (
        SELECT 1
        FROM dbo.Buildings
        WHERE HotelId = @HotelId
          AND UPPER(BuildingCode) = @BuildingCode
          AND ISNULL(IsDeleted, 0) = 0
          AND (@ExcludeId IS NULL OR Id <> @ExcludeId)
    ) THEN 1 ELSE 0 END AS bit);
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_Floors_Get
    @HotelId UNIQUEIDENTIFIER,
    @Id BIGINT,
    @BuildingId BIGINT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (1)
        Id,
        HotelId,
        BuildingId,
        FloorCode,
        FloorName,
        FloorNumber,
        [Description],
        DisplayOrder,
        [Status],
        CreatedBy,
        CreatedOnUtc,
        ModifiedBy,
        ModifiedOnUtc,
        IsDeleted,
        DeletedBy,
        DeletedOnUtc
    FROM dbo.Floors
    WHERE HotelId = @HotelId
      AND Id = @Id
      AND (@BuildingId IS NULL OR BuildingId = @BuildingId)
      AND ISNULL(IsDeleted, 0) = 0;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_Floors_GetByCode
    @HotelId UNIQUEIDENTIFIER,
    @BuildingId BIGINT,
    @FloorCode NVARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;
    SET @FloorCode = UPPER(NULLIF(LTRIM(RTRIM(@FloorCode)), N''));

    SELECT TOP (1)
        Id,
        HotelId,
        BuildingId,
        FloorCode,
        FloorName,
        FloorNumber,
        [Description],
        DisplayOrder,
        [Status],
        CreatedBy,
        CreatedOnUtc,
        ModifiedBy,
        ModifiedOnUtc,
        IsDeleted,
        DeletedBy,
        DeletedOnUtc
    FROM dbo.Floors
    WHERE HotelId = @HotelId
      AND BuildingId = @BuildingId
      AND UPPER(FloorCode) = @FloorCode
      AND ISNULL(IsDeleted, 0) = 0;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_Floors_Exists
    @HotelId UNIQUEIDENTIFIER,
    @Id BIGINT,
    @BuildingId BIGINT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT CAST(CASE WHEN EXISTS
    (
        SELECT 1
        FROM dbo.Floors
        WHERE HotelId = @HotelId
          AND Id = @Id
          AND (@BuildingId IS NULL OR BuildingId = @BuildingId)
          AND ISNULL(IsDeleted, 0) = 0
    ) THEN 1 ELSE 0 END AS bit);
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_Floors_CodeExists
    @HotelId UNIQUEIDENTIFIER,
    @FloorCode NVARCHAR(50),
    @ExcludeId BIGINT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET @FloorCode = UPPER(NULLIF(LTRIM(RTRIM(@FloorCode)), N''));

    SELECT CAST(CASE WHEN EXISTS
    (
        SELECT 1
        FROM dbo.Floors
        WHERE HotelId = @HotelId
          AND UPPER(FloorCode) = @FloorCode
          AND ISNULL(IsDeleted, 0) = 0
          AND (@ExcludeId IS NULL OR Id <> @ExcludeId)
    ) THEN 1 ELSE 0 END AS bit);
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_RoomTypes_GetRow
    @HotelId UNIQUEIDENTIFIER,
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
    WHERE HotelId = @HotelId
      AND RoomTypeId = @RoomTypeId
      AND ISNULL(IsDeleted, 0) = 0;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_RoomTypes_GetByCode
    @HotelId UNIQUEIDENTIFIER,
    @RoomTypeCode NVARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;
    SET @RoomTypeCode = UPPER(NULLIF(LTRIM(RTRIM(@RoomTypeCode)), N''));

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
    WHERE HotelId = @HotelId
      AND UPPER(RoomTypeCode) = @RoomTypeCode
      AND ISNULL(IsDeleted, 0) = 0;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_RoomTypes_Exists
    @HotelId UNIQUEIDENTIFIER,
    @RoomTypeId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    SELECT CAST(CASE WHEN EXISTS
    (
        SELECT 1
        FROM dbo.RoomTypes
        WHERE HotelId = @HotelId
          AND RoomTypeId = @RoomTypeId
          AND ISNULL(IsDeleted, 0) = 0
    ) THEN 1 ELSE 0 END AS bit);
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_RoomTypes_CodeExists
    @HotelId UNIQUEIDENTIFIER,
    @RoomTypeCode NVARCHAR(50),
    @ExcludeRoomTypeId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET @RoomTypeCode = UPPER(NULLIF(LTRIM(RTRIM(@RoomTypeCode)), N''));

    SELECT CAST(CASE WHEN EXISTS
    (
        SELECT 1
        FROM dbo.RoomTypes
        WHERE HotelId = @HotelId
          AND UPPER(RoomTypeCode) = @RoomTypeCode
          AND ISNULL(IsDeleted, 0) = 0
          AND (@ExcludeRoomTypeId IS NULL OR RoomTypeId <> @ExcludeRoomTypeId)
    ) THEN 1 ELSE 0 END AS bit);
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_RoomTypes_Create
    @RoomTypeId UNIQUEIDENTIFIER,
    @HotelId UNIQUEIDENTIFIER,
    @Name NVARCHAR(200),
    @MaxAdults TINYINT,
    @MaxChildren TINYINT,
    @BasePrice DECIMAL(18, 2),
    @IsActive BIT,
    @RoomTypeCode NVARCHAR(50),
    @RoomTypeName NVARCHAR(200),
    @Description NVARCHAR(MAX) = NULL,
    @BaseOccupancy INT,
    @MaxOccupancy INT,
    @BaseRate DECIMAL(18, 2) = NULL,
    @DisplayOrder INT,
    @Status NVARCHAR(30),
    @CreatedBy UNIQUEIDENTIFIER = NULL,
    @ModifiedBy UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF @RoomTypeId IS NULL OR @RoomTypeId = '00000000-0000-0000-0000-000000000000' SET @RoomTypeId = NEWID();

    INSERT INTO dbo.RoomTypes
    (
        RoomTypeId, HotelId, [Name], MaxAdults, MaxChildren, BasePrice, IsActive,
        RoomTypeCode, RoomTypeName, [Description], BaseOccupancy, MaxOccupancy,
        BaseRate, DisplayOrder, [Status], CreatedBy, CreatedOnUtc, IsDeleted
    )
    VALUES
    (
        @RoomTypeId, @HotelId, @Name, @MaxAdults, @MaxChildren, @BasePrice, @IsActive,
        UPPER(LTRIM(RTRIM(@RoomTypeCode))), @RoomTypeName, @Description, @BaseOccupancy, @MaxOccupancy,
        @BaseRate, @DisplayOrder, @Status, @CreatedBy, SYSUTCDATETIME(), 0
    );

    SELECT @RoomTypeId;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_RoomTypes_Update
    @RoomTypeId UNIQUEIDENTIFIER,
    @HotelId UNIQUEIDENTIFIER,
    @Name NVARCHAR(200),
    @MaxAdults TINYINT,
    @MaxChildren TINYINT,
    @BasePrice DECIMAL(18, 2),
    @IsActive BIT,
    @RoomTypeCode NVARCHAR(50),
    @RoomTypeName NVARCHAR(200),
    @Description NVARCHAR(MAX) = NULL,
    @BaseOccupancy INT,
    @MaxOccupancy INT,
    @BaseRate DECIMAL(18, 2) = NULL,
    @DisplayOrder INT,
    @Status NVARCHAR(30),
    @CreatedBy UNIQUEIDENTIFIER = NULL,
    @ModifiedBy UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.RoomTypes
    SET [Name] = @Name,
        MaxAdults = @MaxAdults,
        MaxChildren = @MaxChildren,
        BasePrice = @BasePrice,
        IsActive = @IsActive,
        RoomTypeCode = UPPER(LTRIM(RTRIM(@RoomTypeCode))),
        RoomTypeName = @RoomTypeName,
        [Description] = @Description,
        BaseOccupancy = @BaseOccupancy,
        MaxOccupancy = @MaxOccupancy,
        BaseRate = @BaseRate,
        DisplayOrder = @DisplayOrder,
        [Status] = @Status,
        ModifiedBy = @ModifiedBy,
        ModifiedOnUtc = SYSUTCDATETIME()
    WHERE HotelId = @HotelId
      AND RoomTypeId = @RoomTypeId
      AND ISNULL(IsDeleted, 0) = 0;

    SELECT @@ROWCOUNT;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_RoomTypes_Delete
    @HotelId UNIQUEIDENTIFIER,
    @RoomTypeId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.RoomTypes
    SET IsDeleted = 1,
        IsActive = 0,
        [Status] = N'Inactive',
        DeletedOnUtc = SYSUTCDATETIME()
    WHERE HotelId = @HotelId
      AND RoomTypeId = @RoomTypeId
      AND ISNULL(IsDeleted, 0) = 0;

    SELECT @@ROWCOUNT;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_Rooms_GetRow
    @HotelId UNIQUEIDENTIFIER = NULL,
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
      AND (@HotelId IS NULL OR HotelId = @HotelId)
      AND ISNULL(IsDeleted, 0) = 0;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_Rooms_GetDetails
    @HotelId UNIQUEIDENTIFIER = NULL,
    @RoomId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @ResolvedHotelId UNIQUEIDENTIFIER;
    DECLARE @BuildingId BIGINT;
    DECLARE @FloorId BIGINT;
    DECLARE @RoomTypeId UNIQUEIDENTIFIER;
    DECLARE @BedTypeId BIGINT;
    DECLARE @RoomViewTypeId BIGINT;

    SELECT TOP (1)
        @ResolvedHotelId = HotelId,
        @BuildingId = BuildingId,
        @FloorId = FloorId,
        @RoomTypeId = RoomTypeId,
        @BedTypeId = BedTypeId,
        @RoomViewTypeId = RoomViewTypeId
    FROM dbo.Rooms
    WHERE RoomId = @RoomId
      AND (@HotelId IS NULL OR HotelId = @HotelId)
      AND ISNULL(IsDeleted, 0) = 0;

    EXEC dbo.sp_RoomSetup_Rooms_GetRow @HotelId, @RoomId;
    EXEC dbo.sp_RoomSetup_Hotels_Get @ResolvedHotelId;
    EXEC dbo.sp_RoomSetup_Buildings_Get @ResolvedHotelId, @BuildingId;
    EXEC dbo.sp_RoomSetup_Floors_Get @ResolvedHotelId, @FloorId, NULL;
    EXEC dbo.sp_RoomSetup_RoomTypes_GetRow @ResolvedHotelId, @RoomTypeId;
    EXEC dbo.sp_RoomSetup_BedTypes_Get @BedTypeId;
    EXEC dbo.sp_RoomSetup_RoomViewTypes_Get @RoomViewTypeId;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_Rooms_Exists
    @RoomId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;
    SELECT CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.Rooms WHERE RoomId = @RoomId AND ISNULL(IsDeleted, 0) = 0) THEN 1 ELSE 0 END AS bit);
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_Rooms_NumberExists
    @HotelId UNIQUEIDENTIFIER,
    @RoomNumber NVARCHAR(50),
    @ExcludeRoomId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET @RoomNumber = UPPER(NULLIF(LTRIM(RTRIM(@RoomNumber)), N''));

    SELECT CAST(CASE WHEN EXISTS
    (
        SELECT 1
        FROM dbo.Rooms
        WHERE HotelId = @HotelId
          AND UPPER(RoomNumber) = @RoomNumber
          AND ISNULL(IsDeleted, 0) = 0
          AND (@ExcludeRoomId IS NULL OR RoomId <> @ExcludeRoomId)
    ) THEN 1 ELSE 0 END AS bit);
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_Rooms_ListExistingNumbers
    @HotelId UNIQUEIDENTIFIER,
    @RoomNumbersJson NVARCHAR(MAX)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT r.RoomId, r.RoomNumber
    FROM dbo.Rooms r
    INNER JOIN OPENJSON(@RoomNumbersJson) input
        ON UPPER(r.RoomNumber) = UPPER(CONVERT(NVARCHAR(50), input.value))
    WHERE r.HotelId = @HotelId
      AND ISNULL(r.IsDeleted, 0) = 0;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_Rooms_ExistsForAccess
    @RoomId UNIQUEIDENTIFIER,
    @CurrentUserId UNIQUEIDENTIFIER = NULL,
    @CanViewAll BIT = 1,
    @HotelAccessIdsJson NVARCHAR(MAX) = N'[]'
AS
BEGIN
    SET NOCOUNT ON;

    SELECT CAST(CASE WHEN EXISTS
    (
        SELECT 1
        FROM dbo.Rooms r
        INNER JOIN dbo.RoomTypes rt ON rt.RoomTypeId = r.RoomTypeId
        WHERE r.RoomId = @RoomId
          AND ISNULL(r.IsDeleted, 0) = 0
          AND
          (
              @CanViewAll = 1
              OR EXISTS (SELECT 1 FROM OPENJSON(@HotelAccessIdsJson) h WHERE TRY_CONVERT(UNIQUEIDENTIFIER, h.value) = rt.HotelId)
              OR EXISTS (SELECT 1 FROM dbo.Hotels h WHERE h.HotelId = rt.HotelId AND h.OwnerId = @CurrentUserId)
              OR EXISTS
              (
                  SELECT 1
                  FROM dbo.HotelStaffAssignments hsa
                  WHERE hsa.HotelId = rt.HotelId
                    AND hsa.UserId = @CurrentUserId
                    AND hsa.CanAccessHotel = 1
                    AND hsa.Status = N'Active'
              )
          )
    ) THEN 1 ELSE 0 END AS bit);
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_Rooms_Create
    @RoomId UNIQUEIDENTIFIER,
    @HotelId UNIQUEIDENTIFIER,
    @BuildingId BIGINT,
    @FloorId BIGINT,
    @Floor TINYINT = NULL,
    @RoomTypeId UNIQUEIDENTIFIER,
    @RoomNumber NVARCHAR(50),
    @RoomName NVARCHAR(100) = NULL,
    @RoomDisplayName NVARCHAR(150) = NULL,
    @RoomDescription NVARCHAR(1000) = NULL,
    @BedTypeId BIGINT = NULL,
    @RoomViewTypeId BIGINT = NULL,
    @PhoneExtension NVARCHAR(20) = NULL,
    @KeyCardNumber NVARCHAR(100) = NULL,
    @DoorLockReference NVARCHAR(100) = NULL,
    @AreaSqFt DECIMAL(10, 2) = NULL,
    @AreaSqMtr DECIMAL(10, 2) = NULL,
    @SmokingAllowed BIT = 0,
    @ExtraBedAllowed BIT = 0,
    @MaxExtraBeds INT = 0,
    @OccupancyStatus NVARCHAR(30),
    @HousekeepingStatus NVARCHAR(30),
    @MaintenanceStatus NVARCHAR(30),
    @OperationalStatus NVARCHAR(30),
    @IsAvailableForBooking BIT,
    @IsFeatured BIT = 0,
    @DisplayOrder INT = 0,
    @Remarks NVARCHAR(500) = NULL,
    @IsActive BIT = 1,
    @CreatedBy UNIQUEIDENTIFIER = NULL,
    @ModifiedBy UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF @RoomId IS NULL OR @RoomId = '00000000-0000-0000-0000-000000000000' SET @RoomId = NEWID();

    INSERT INTO dbo.Rooms
    (
        RoomId, HotelId, BuildingId, FloorId, [Floor], RoomTypeId, RoomNumber,
        RoomName, RoomDisplayName, RoomDescription, BedTypeId, RoomViewTypeId,
        PhoneExtension, KeyCardNumber, DoorLockReference, AreaSqFt, AreaSqMtr,
        SmokingAllowed, ExtraBedAllowed, MaxExtraBeds, OccupancyStatus,
        HousekeepingStatus, MaintenanceStatus, OperationalStatus, IsAvailableForBooking,
        IsFeatured, DisplayOrder, Remarks, IsActive, CreatedBy, CreatedOnUtc, IsDeleted
    )
    VALUES
    (
        @RoomId, @HotelId, @BuildingId, @FloorId, @Floor, @RoomTypeId, LTRIM(RTRIM(@RoomNumber)),
        @RoomName, @RoomDisplayName, @RoomDescription, @BedTypeId, @RoomViewTypeId,
        @PhoneExtension, @KeyCardNumber, @DoorLockReference, @AreaSqFt, @AreaSqMtr,
        @SmokingAllowed, @ExtraBedAllowed, @MaxExtraBeds, @OccupancyStatus,
        @HousekeepingStatus, @MaintenanceStatus, @OperationalStatus, @IsAvailableForBooking,
        @IsFeatured, @DisplayOrder, @Remarks, @IsActive, @CreatedBy, SYSUTCDATETIME(), 0
    );

    SELECT @RoomId;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_Rooms_Update
    @RoomId UNIQUEIDENTIFIER,
    @HotelId UNIQUEIDENTIFIER,
    @BuildingId BIGINT,
    @FloorId BIGINT,
    @Floor TINYINT = NULL,
    @RoomTypeId UNIQUEIDENTIFIER,
    @RoomNumber NVARCHAR(50),
    @RoomName NVARCHAR(100) = NULL,
    @RoomDisplayName NVARCHAR(150) = NULL,
    @RoomDescription NVARCHAR(1000) = NULL,
    @BedTypeId BIGINT = NULL,
    @RoomViewTypeId BIGINT = NULL,
    @PhoneExtension NVARCHAR(20) = NULL,
    @KeyCardNumber NVARCHAR(100) = NULL,
    @DoorLockReference NVARCHAR(100) = NULL,
    @AreaSqFt DECIMAL(10, 2) = NULL,
    @AreaSqMtr DECIMAL(10, 2) = NULL,
    @SmokingAllowed BIT = 0,
    @ExtraBedAllowed BIT = 0,
    @MaxExtraBeds INT = 0,
    @OccupancyStatus NVARCHAR(30),
    @HousekeepingStatus NVARCHAR(30),
    @MaintenanceStatus NVARCHAR(30),
    @OperationalStatus NVARCHAR(30),
    @IsAvailableForBooking BIT,
    @IsFeatured BIT = 0,
    @DisplayOrder INT = 0,
    @Remarks NVARCHAR(500) = NULL,
    @IsActive BIT = 1,
    @CreatedBy UNIQUEIDENTIFIER = NULL,
    @ModifiedBy UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.Rooms
    SET BuildingId = @BuildingId,
        FloorId = @FloorId,
        [Floor] = @Floor,
        RoomTypeId = @RoomTypeId,
        RoomNumber = LTRIM(RTRIM(@RoomNumber)),
        RoomName = @RoomName,
        RoomDisplayName = @RoomDisplayName,
        RoomDescription = @RoomDescription,
        BedTypeId = @BedTypeId,
        RoomViewTypeId = @RoomViewTypeId,
        PhoneExtension = @PhoneExtension,
        KeyCardNumber = @KeyCardNumber,
        DoorLockReference = @DoorLockReference,
        AreaSqFt = @AreaSqFt,
        AreaSqMtr = @AreaSqMtr,
        SmokingAllowed = @SmokingAllowed,
        ExtraBedAllowed = @ExtraBedAllowed,
        MaxExtraBeds = @MaxExtraBeds,
        OccupancyStatus = @OccupancyStatus,
        HousekeepingStatus = @HousekeepingStatus,
        MaintenanceStatus = @MaintenanceStatus,
        OperationalStatus = @OperationalStatus,
        IsAvailableForBooking = @IsAvailableForBooking,
        IsFeatured = @IsFeatured,
        DisplayOrder = @DisplayOrder,
        Remarks = @Remarks,
        IsActive = @IsActive,
        ModifiedBy = @ModifiedBy,
        ModifiedOnUtc = SYSUTCDATETIME()
    WHERE HotelId = @HotelId
      AND RoomId = @RoomId
      AND ISNULL(IsDeleted, 0) = 0;

    SELECT @@ROWCOUNT;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_Rooms_Delete
    @HotelId UNIQUEIDENTIFIER,
    @RoomId UNIQUEIDENTIFIER,
    @ActorUserId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.Rooms
    SET IsDeleted = 1,
        IsActive = 0,
        OperationalStatus = N'Inactive',
        IsAvailableForBooking = 0,
        DeletedBy = @ActorUserId,
        DeletedOnUtc = SYSUTCDATETIME()
    WHERE HotelId = @HotelId
      AND RoomId = @RoomId
      AND ISNULL(IsDeleted, 0) = 0;

    SELECT @@ROWCOUNT;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_Rooms_StatusInventorySnapshots
    @HotelId UNIQUEIDENTIFIER,
    @RoomIdsJson NVARCHAR(MAX)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        r.RoomId,
        r.RoomTypeId,
        r.OperationalStatus,
        r.MaintenanceStatus,
        r.IsAvailableForBooking
    FROM dbo.Rooms r
    INNER JOIN OPENJSON(@RoomIdsJson) ids
        ON TRY_CONVERT(UNIQUEIDENTIFIER, ids.value) = r.RoomId
    WHERE r.HotelId = @HotelId
      AND ISNULL(r.IsDeleted, 0) = 0;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_Rooms_UpdateStatus
    @RoomId UNIQUEIDENTIFIER,
    @HotelId UNIQUEIDENTIFIER,
    @OccupancyStatus NVARCHAR(30),
    @HousekeepingStatus NVARCHAR(30),
    @MaintenanceStatus NVARCHAR(30),
    @OperationalStatus NVARCHAR(30),
    @IsAvailableForBooking BIT,
    @IsActive BIT,
    @ModifiedBy UNIQUEIDENTIFIER = NULL,
    @ModifiedOnUtc DATETIME2 = NULL,
    @HistoryId UNIQUEIDENTIFIER,
    @PreviousOccupancyStatus NVARCHAR(30) = NULL,
    @NewOccupancyStatus NVARCHAR(30) = NULL,
    @PreviousHousekeepingStatus NVARCHAR(30) = NULL,
    @NewHousekeepingStatus NVARCHAR(30) = NULL,
    @PreviousMaintenanceStatus NVARCHAR(30) = NULL,
    @NewMaintenanceStatus NVARCHAR(30) = NULL,
    @PreviousOperationalStatus NVARCHAR(30) = NULL,
    @NewOperationalStatus NVARCHAR(30) = NULL,
    @PreviousIsAvailableForBooking BIT = NULL,
    @NewIsAvailableForBooking BIT = NULL,
    @EffectiveFrom DATE = NULL,
    @EffectiveTo DATE = NULL,
    @Reason NVARCHAR(500) = NULL,
    @OverrideAllowed BIT = 0,
    @HistoryCreatedBy UNIQUEIDENTIFIER = NULL,
    @HistoryCreatedOnUtc DATETIME2 = NULL,
    @CorrelationId NVARCHAR(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET @ModifiedOnUtc = COALESCE(@ModifiedOnUtc, SYSUTCDATETIME());
    SET @HistoryCreatedOnUtc = COALESCE(@HistoryCreatedOnUtc, SYSUTCDATETIME());

    BEGIN TRANSACTION;

    UPDATE dbo.Rooms
    SET OccupancyStatus = @OccupancyStatus,
        HousekeepingStatus = @HousekeepingStatus,
        MaintenanceStatus = @MaintenanceStatus,
        OperationalStatus = @OperationalStatus,
        IsAvailableForBooking = @IsAvailableForBooking,
        IsActive = @IsActive,
        ModifiedBy = @ModifiedBy,
        ModifiedOnUtc = @ModifiedOnUtc
    WHERE RoomId = @RoomId
      AND HotelId = @HotelId
      AND ISNULL(IsDeleted, 0) = 0;

    DECLARE @Affected INT = @@ROWCOUNT;

    IF @Affected > 0
    BEGIN
        INSERT INTO dbo.RoomStatusHistory
        (
            Id, RoomId, PreviousOccupancyStatus, NewOccupancyStatus,
            PreviousHousekeepingStatus, NewHousekeepingStatus,
            PreviousMaintenanceStatus, NewMaintenanceStatus,
            PreviousOperationalStatus, NewOperationalStatus,
            PreviousIsAvailableForBooking, NewIsAvailableForBooking,
            EffectiveFrom, EffectiveTo, Reason, OverrideAllowed,
            CreatedBy, CreatedOnUtc, CorrelationId
        )
        VALUES
        (
            @HistoryId, @RoomId, @PreviousOccupancyStatus, @NewOccupancyStatus,
            @PreviousHousekeepingStatus, @NewHousekeepingStatus,
            @PreviousMaintenanceStatus, @NewMaintenanceStatus,
            @PreviousOperationalStatus, @NewOperationalStatus,
            @PreviousIsAvailableForBooking, @NewIsAvailableForBooking,
            @EffectiveFrom, @EffectiveTo, @Reason, @OverrideAllowed,
            @HistoryCreatedBy, @HistoryCreatedOnUtc, @CorrelationId
        );
    END

    COMMIT TRANSACTION;
    SELECT @Affected;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_RoomStatusHistory_List
    @RoomId UNIQUEIDENTIFIER,
    @Page INT = 1,
    @PageSize INT = 100
AS
BEGIN
    SET NOCOUNT ON;
    SET @Page = CASE WHEN @Page < 1 THEN 1 ELSE @Page END;
    SET @PageSize = CASE WHEN @PageSize < 1 THEN 100 WHEN @PageSize > 100 THEN 100 ELSE @PageSize END;

    WITH Rows AS
    (
        SELECT h.*, COUNT(1) OVER() AS TotalCount
        FROM dbo.RoomStatusHistory h
        WHERE h.RoomId = @RoomId
    )
    SELECT *
    FROM Rows
    ORDER BY CreatedOnUtc DESC
    OFFSET (@Page - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_BookingRooms_HasFutureAssignment
    @RoomId UNIQUEIDENTIFIER,
    @FromDate DATE
AS
BEGIN
    SET NOCOUNT ON;
    SELECT CAST(CASE WHEN EXISTS
    (
        SELECT 1
        FROM dbo.BookingRooms br
        INNER JOIN dbo.Bookings b ON b.BookingId = br.BookingId
        WHERE br.RoomId = @RoomId
          AND b.CheckOutDate >= @FromDate
    ) THEN 1 ELSE 0 END AS bit);
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_BookingRooms_HasAssignmentHistory
    @RoomId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;
    SELECT CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.BookingRooms WHERE RoomId = @RoomId) THEN 1 ELSE 0 END AS bit);
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_RoomImportBatches_Create
    @Id UNIQUEIDENTIFIER,
    @HotelId UNIQUEIDENTIFIER,
    @SourceType NVARCHAR(50),
    @FileName NVARCHAR(260) = NULL,
    @Status NVARCHAR(30),
    @TotalRows INT,
    @ValidRows INT,
    @FailedRows INT,
    @CreatedBy UNIQUEIDENTIFIER = NULL,
    @CreatedOnUtc DATETIME2,
    @RowsJson NVARCHAR(MAX)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRANSACTION;

    INSERT INTO dbo.RoomImportBatches
    (
        Id, HotelId, SourceType, FileName, [Status],
        TotalRows, ValidRows, FailedRows, CreatedBy, CreatedOnUtc
    )
    VALUES
    (
        @Id, @HotelId, @SourceType, @FileName, @Status,
        @TotalRows, @ValidRows, @FailedRows, @CreatedBy, @CreatedOnUtc
    );

    INSERT INTO dbo.RoomImportRows
    (
        Id, BatchId, RowNumber, HotelCode, BuildingCode, FloorCode,
        RoomTypeCode, RoomNumber, RoomName, BedTypeCode, RoomViewTypeCode,
        ValidationStatus, [Message], CreatedRoomId
    )
    SELECT
        TRY_CONVERT(UNIQUEIDENTIFIER, JSON_VALUE(value, '$.id')),
        @Id,
        TRY_CONVERT(INT, JSON_VALUE(value, '$.rowNumber')),
        JSON_VALUE(value, '$.hotelCode'),
        JSON_VALUE(value, '$.buildingCode'),
        JSON_VALUE(value, '$.floorCode'),
        JSON_VALUE(value, '$.roomTypeCode'),
        JSON_VALUE(value, '$.roomNumber'),
        JSON_VALUE(value, '$.roomName'),
        JSON_VALUE(value, '$.bedTypeCode'),
        JSON_VALUE(value, '$.roomViewTypeCode'),
        JSON_VALUE(value, '$.validationStatus'),
        JSON_VALUE(value, '$.message'),
        TRY_CONVERT(UNIQUEIDENTIFIER, JSON_VALUE(value, '$.createdRoomId'))
    FROM OPENJSON(@RowsJson);

    COMMIT TRANSACTION;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_RoomImportBatches_Get
    @BatchId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (1)
        Id, HotelId, SourceType, FileName, [Status],
        TotalRows, ValidRows, FailedRows, CreatedBy, CreatedOnUtc, CompletedOnUtc
    FROM dbo.RoomImportBatches
    WHERE Id = @BatchId;

    SELECT
        Id, BatchId, RowNumber, HotelCode, BuildingCode, FloorCode,
        RoomTypeCode, RoomNumber, RoomName, BedTypeCode, RoomViewTypeCode,
        ValidationStatus, [Message], CreatedRoomId
    FROM dbo.RoomImportRows
    WHERE BatchId = @BatchId
    ORDER BY RowNumber;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_RoomImportBatches_Complete
    @Id UNIQUEIDENTIFIER,
    @Status NVARCHAR(30),
    @ValidRows INT,
    @FailedRows INT,
    @CompletedOnUtc DATETIME2,
    @RowsJson NVARCHAR(MAX)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRANSACTION;

    UPDATE dbo.RoomImportBatches
    SET [Status] = @Status,
        ValidRows = @ValidRows,
        FailedRows = @FailedRows,
        CompletedOnUtc = @CompletedOnUtc
    WHERE Id = @Id;

    ;WITH Payload AS
    (
        SELECT
            TRY_CONVERT(UNIQUEIDENTIFIER, JSON_VALUE(value, '$.id')) AS Id,
            JSON_VALUE(value, '$.validationStatus') AS ValidationStatus,
            JSON_VALUE(value, '$.message') AS [Message],
            TRY_CONVERT(UNIQUEIDENTIFIER, JSON_VALUE(value, '$.createdRoomId')) AS CreatedRoomId
        FROM OPENJSON(@RowsJson)
    )
    UPDATE row
    SET ValidationStatus = payload.ValidationStatus,
        [Message] = payload.[Message],
        CreatedRoomId = payload.CreatedRoomId
    FROM dbo.RoomImportRows row
    INNER JOIN Payload payload ON payload.Id = row.Id
    WHERE row.BatchId = @Id;

    COMMIT TRANSACTION;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_RoomPhotos_List
    @RoomId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    SELECT *
    FROM dbo.RoomMediaAssets
    WHERE RoomId = @RoomId
      AND AssetType = N'Photo'
      AND ISNULL(IsDeleted, 0) = 0
    ORDER BY IsPrimary DESC, DisplayOrder, CreatedOnUtc;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_RoomPhotos_Get
    @RoomId UNIQUEIDENTIFIER,
    @PhotoId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (1) *
    FROM dbo.RoomMediaAssets
    WHERE RoomId = @RoomId
      AND Id = @PhotoId
      AND AssetType = N'Photo'
      AND ISNULL(IsDeleted, 0) = 0;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_RoomPhotos_Count
    @RoomId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    SELECT COUNT(1)
    FROM dbo.RoomMediaAssets
    WHERE RoomId = @RoomId
      AND AssetType = N'Photo'
      AND ISNULL(IsDeleted, 0) = 0;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_RoomPhotos_Create
    @PhotoId UNIQUEIDENTIFIER,
    @RoomId UNIQUEIDENTIFIER,
    @HotelId UNIQUEIDENTIFIER,
    @AssetType NVARCHAR(30),
    @FileName NVARCHAR(260) = NULL,
    @FileUrl NVARCHAR(1000) = NULL,
    @FileStoragePath NVARCHAR(1000) = NULL,
    @ContentType NVARCHAR(100) = NULL,
    @FileSizeInBytes BIGINT = NULL,
    @AltText NVARCHAR(250) = NULL,
    @DisplayOrder INT,
    @IsPrimary BIT,
    @Status NVARCHAR(30),
    @CreatedBy UNIQUEIDENTIFIER = NULL,
    @CreatedOnUtc DATETIME2,
    @ModifiedBy UNIQUEIDENTIFIER = NULL,
    @ModifiedOnUtc DATETIME2 = NULL
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO dbo.RoomMediaAssets
    (
        Id, RoomId, HotelId, AssetType, FileName, FileUrl, FileStoragePath,
        ContentType, FileSizeInBytes, AltText, DisplayOrder, IsPrimary,
        [Status], CreatedBy, CreatedOnUtc, ModifiedBy, ModifiedOnUtc, IsDeleted
    )
    VALUES
    (
        @PhotoId, @RoomId, @HotelId, @AssetType, @FileName, @FileUrl, @FileStoragePath,
        @ContentType, @FileSizeInBytes, @AltText, @DisplayOrder, @IsPrimary,
        @Status, @CreatedBy, @CreatedOnUtc, @ModifiedBy, @ModifiedOnUtc, 0
    );
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_RoomPhotos_Update
    @PhotoId UNIQUEIDENTIFIER,
    @RoomId UNIQUEIDENTIFIER,
    @HotelId UNIQUEIDENTIFIER,
    @AssetType NVARCHAR(30),
    @FileName NVARCHAR(260) = NULL,
    @FileUrl NVARCHAR(1000) = NULL,
    @FileStoragePath NVARCHAR(1000) = NULL,
    @ContentType NVARCHAR(100) = NULL,
    @FileSizeInBytes BIGINT = NULL,
    @AltText NVARCHAR(250) = NULL,
    @DisplayOrder INT,
    @IsPrimary BIT,
    @Status NVARCHAR(30),
    @CreatedBy UNIQUEIDENTIFIER = NULL,
    @CreatedOnUtc DATETIME2,
    @ModifiedBy UNIQUEIDENTIFIER = NULL,
    @ModifiedOnUtc DATETIME2 = NULL
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.RoomMediaAssets
    SET AltText = @AltText,
        DisplayOrder = @DisplayOrder,
        IsPrimary = @IsPrimary,
        [Status] = @Status,
        ModifiedBy = @ModifiedBy,
        ModifiedOnUtc = COALESCE(@ModifiedOnUtc, SYSUTCDATETIME())
    WHERE Id = @PhotoId
      AND RoomId = @RoomId
      AND AssetType = N'Photo'
      AND ISNULL(IsDeleted, 0) = 0;

    SELECT @@ROWCOUNT;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_RoomPhotos_Delete
    @RoomId UNIQUEIDENTIFIER,
    @PhotoId UNIQUEIDENTIFIER,
    @ActorUserId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.RoomMediaAssets
    SET IsDeleted = 1,
        [Status] = N'Inactive',
        IsPrimary = 0,
        ModifiedBy = @ActorUserId,
        ModifiedOnUtc = SYSUTCDATETIME()
    WHERE RoomId = @RoomId
      AND Id = @PhotoId
      AND AssetType = N'Photo'
      AND ISNULL(IsDeleted, 0) = 0;

    SELECT @@ROWCOUNT;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_RoomPhotos_ClearPrimary
    @RoomId UNIQUEIDENTIFIER,
    @ExceptPhotoId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.RoomMediaAssets
    SET IsPrimary = 0,
        ModifiedOnUtc = SYSUTCDATETIME()
    WHERE RoomId = @RoomId
      AND Id <> @ExceptPhotoId
      AND AssetType = N'Photo'
      AND IsPrimary = 1
      AND ISNULL(IsDeleted, 0) = 0;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_Amenities_ListByIds
    @AmenityIdsJson NVARCHAR(MAX)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        a.Id AS AmenityId,
        a.AmenityCode,
        a.AmenityName AS [Name],
        a.AmenityCategoryId,
        a.AmenityLevel,
        a.Icon,
        a.[Description],
        a.IsChargeable,
        a.DefaultChargeAmount,
        a.DisplayOrder,
        a.[Status],
        a.CreatedBy,
        a.CreatedOnUtc,
        a.ModifiedBy,
        a.ModifiedOnUtc,
        a.IsDeleted
    FROM dbo.Amenities a
    INNER JOIN OPENJSON(@AmenityIdsJson) ids
        ON TRY_CONVERT(INT, ids.value) = a.Id;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_Amenities_ListActiveRoomAssignable
    @AmenityIdsJson NVARCHAR(MAX)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        a.Id AS AmenityId,
        a.AmenityCode,
        a.AmenityName AS [Name],
        a.AmenityCategoryId,
        a.AmenityLevel,
        a.Icon,
        a.[Description],
        a.IsChargeable,
        a.DefaultChargeAmount,
        a.DisplayOrder,
        a.[Status],
        a.CreatedBy,
        a.CreatedOnUtc,
        a.ModifiedBy,
        a.ModifiedOnUtc,
        a.IsDeleted
    FROM dbo.Amenities a
    INNER JOIN OPENJSON(@AmenityIdsJson) ids
        ON TRY_CONVERT(INT, ids.value) = a.Id
    WHERE ISNULL(a.IsDeleted, 0) = 0
      AND a.[Status] = N'Active'
      AND a.AmenityLevel IN (N'RoomType', N'Both');
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_RoomAmenities_List
    @RoomId UNIQUEIDENTIFIER,
    @Search NVARCHAR(200) = NULL,
    @Sort NVARCHAR(100) = NULL,
    @Page INT = 1,
    @PageSize INT = 100
AS
BEGIN
    SET NOCOUNT ON;
    SET @Search = NULLIF(LTRIM(RTRIM(@Search)), N'');
    SET @Sort = LOWER(NULLIF(LTRIM(RTRIM(@Sort)), N''));
    SET @Page = CASE WHEN @Page < 1 THEN 1 ELSE @Page END;
    SET @PageSize = CASE WHEN @PageSize < 1 THEN 100 WHEN @PageSize > 100 THEN 100 ELSE @PageSize END;

    WITH Rows AS
    (
        SELECT
            ra.Id,
            ra.RoomId,
            ra.AmenityId,
            a.AmenityCode,
            a.AmenityName AS [Name],
            a.AmenityCategoryId,
            ac.CategoryName AS AmenityCategoryName,
            a.AmenityLevel,
            a.Icon,
            ra.IsAvailable,
            ra.IsFree,
            ra.ChargeAmount,
            ra.[Description],
            ra.[Status],
            ra.CreatedBy,
            ra.CreatedOnUtc,
            ra.ModifiedBy,
            ra.ModifiedOnUtc,
            ra.IsDeleted,
            COUNT(1) OVER() AS TotalCount
        FROM dbo.RoomAmenities ra
        INNER JOIN dbo.Amenities a ON a.Id = ra.AmenityId
        LEFT JOIN dbo.AmenityCategories ac ON ac.Id = a.AmenityCategoryId
        WHERE ra.RoomId = @RoomId
          AND ISNULL(ra.IsDeleted, 0) = 0
          AND ISNULL(a.IsDeleted, 0) = 0
          AND
          (
              @Search IS NULL
              OR a.AmenityCode LIKE N'%' + @Search + N'%'
              OR a.AmenityName LIKE N'%' + @Search + N'%'
              OR ra.[Description] LIKE N'%' + @Search + N'%'
              OR ra.[Status] LIKE N'%' + @Search + N'%'
              OR ac.CategoryName LIKE N'%' + @Search + N'%'
          )
    )
    SELECT *
    FROM Rows
    ORDER BY
        CASE WHEN @Sort IN (N'code:desc', N'amenitycode:desc') THEN AmenityCode END DESC,
        CASE WHEN @Sort IN (N'code:asc', N'amenitycode:asc') THEN AmenityCode END ASC,
        CASE WHEN @Sort = N'status:desc' THEN [Status] END DESC,
        CASE WHEN @Sort = N'status:asc' THEN [Status] END ASC,
        CASE WHEN @Sort = N'chargeamount:desc' THEN ChargeAmount END DESC,
        CASE WHEN @Sort = N'chargeamount:asc' THEN ChargeAmount END ASC,
        CASE WHEN @Sort IN (N'name:desc', N'amenityname:desc') THEN [Name] END DESC,
        [Name],
        AmenityCode
    OFFSET (@Page - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_RoomAmenities_Replace
    @RoomId UNIQUEIDENTIFIER,
    @ActorUserId UNIQUEIDENTIFIER = NULL,
    @AssignmentsJson NVARCHAR(MAX)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRANSACTION;

    UPDATE dbo.RoomAmenities
    SET IsDeleted = 1,
        [Status] = N'Inactive',
        ModifiedBy = @ActorUserId,
        ModifiedOnUtc = SYSUTCDATETIME()
    WHERE RoomId = @RoomId
      AND ISNULL(IsDeleted, 0) = 0;

    INSERT INTO dbo.RoomAmenities
    (
        Id, RoomId, AmenityId, IsAvailable, IsFree, ChargeAmount,
        [Description], [Status], CreatedBy, CreatedOnUtc, IsDeleted
    )
    SELECT
        TRY_CONVERT(UNIQUEIDENTIFIER, JSON_VALUE(value, '$.id')),
        @RoomId,
        TRY_CONVERT(INT, JSON_VALUE(value, '$.amenityId')),
        COALESCE(TRY_CONVERT(BIT, JSON_VALUE(value, '$.isAvailable')), 1),
        COALESCE(TRY_CONVERT(BIT, JSON_VALUE(value, '$.isFree')), 1),
        TRY_CONVERT(DECIMAL(18, 2), JSON_VALUE(value, '$.chargeAmount')),
        JSON_VALUE(value, '$.description'),
        COALESCE(JSON_VALUE(value, '$.status'), N'Active'),
        @ActorUserId,
        COALESCE(TRY_CONVERT(DATETIME2, JSON_VALUE(value, '$.createdOnUtc')), SYSUTCDATETIME()),
        0
    FROM OPENJSON(@AssignmentsJson);

    COMMIT TRANSACTION;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_RoomInventory_AdjustFuture
    @HotelId UNIQUEIDENTIFIER,
    @RoomTypeId UNIQUEIDENTIFIER,
    @TotalRoomsDelta INT,
    @FromDate DATE
AS
BEGIN
    SET NOCOUNT ON;

    IF @TotalRoomsDelta = 0 RETURN;

    DECLARE @NowUtc DATETIME2(7) = SYSUTCDATETIME();
    DECLARE @CurrentTotalRooms INT;

    SELECT @CurrentTotalRooms = COUNT(1)
    FROM dbo.Rooms r
    WHERE r.HotelId = @HotelId
      AND r.RoomTypeId = @RoomTypeId
      AND ISNULL(r.IsDeleted, 0) = 0
      AND ISNULL(r.IsActive, 1) = 1
      AND ISNULL(r.IsAvailableForBooking, 0) = 1
      AND ISNULL(r.OperationalStatus, N'Active') = N'Active'
      AND ISNULL(r.MaintenanceStatus, N'None') = N'None';

    UPDATE dbo.RoomInventories
    SET TotalRooms = CASE
            WHEN TotalRooms + @TotalRoomsDelta < BookedRooms + BlockedRooms THEN BookedRooms + BlockedRooms
            ELSE TotalRooms + @TotalRoomsDelta
        END,
        ModifiedOnUtc = @NowUtc
    WHERE HotelId = @HotelId
      AND RoomTypeId = @RoomTypeId
      AND InventoryDate >= @FromDate;

    IF @TotalRoomsDelta > 0 AND @CurrentTotalRooms > 0
    BEGIN
        DECLARE @HorizonEnd DATE;

        SELECT @HorizonEnd = MAX(InventoryDate)
        FROM dbo.RoomInventories
        WHERE HotelId = @HotelId
          AND InventoryDate >= @FromDate;

        SET @HorizonEnd = COALESCE(@HorizonEnd, DATEADD(DAY, 365, @FromDate));
        IF @HorizonEnd < DATEADD(DAY, 365, @FromDate)
            SET @HorizonEnd = DATEADD(DAY, 365, @FromDate);

        ;WITH Dates AS
        (
            SELECT @FromDate AS InventoryDate
            UNION ALL
            SELECT DATEADD(DAY, 1, InventoryDate)
            FROM Dates
            WHERE InventoryDate < @HorizonEnd
        )
        INSERT INTO dbo.RoomInventories
            (Id, HotelId, RoomTypeId, InventoryDate, TotalRooms, BookedRooms, BlockedRooms, StopSell, Status, CreatedOnUtc, ModifiedOnUtc, Remarks)
        SELECT
            NEWID(), @HotelId, @RoomTypeId, d.InventoryDate, @CurrentTotalRooms, 0, 0, 0, N'Active', @NowUtc, @NowUtc, N'Auto inventory'
        FROM Dates d
        WHERE NOT EXISTS
        (
            SELECT 1
            FROM dbo.RoomInventories existing WITH (UPDLOCK, HOLDLOCK)
            WHERE existing.HotelId = @HotelId
              AND existing.RoomTypeId = @RoomTypeId
              AND existing.InventoryDate = d.InventoryDate
        )
        OPTION (MAXRECURSION 0);
    END
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_Reports_Rooms_List
    @HotelId UNIQUEIDENTIFIER = NULL,
    @BuildingId BIGINT = NULL,
    @FloorId BIGINT = NULL,
    @RoomTypeId UNIQUEIDENTIFIER = NULL,
    @FromDate DATE = NULL,
    @ToDate DATE = NULL,
    @OccupancyStatus NVARCHAR(30) = NULL,
    @HousekeepingStatus NVARCHAR(30) = NULL,
    @MaintenanceStatus NVARCHAR(30) = NULL,
    @OperationalStatus NVARCHAR(30) = NULL,
    @Search NVARCHAR(200) = NULL,
    @Sort NVARCHAR(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET @Search = NULLIF(LTRIM(RTRIM(@Search)), N'');
    SET @Sort = LOWER(NULLIF(LTRIM(RTRIM(@Sort)), N''));

    SELECT
        r.RoomId,
        r.HotelId,
        r.BuildingId,
        r.FloorId,
        r.RoomTypeId,
        r.RoomNumber,
        r.RoomName,
        r.OccupancyStatus,
        r.HousekeepingStatus,
        r.MaintenanceStatus,
        r.OperationalStatus,
        r.IsAvailableForBooking,
        r.IsActive,
        r.IsDeleted,
        h.HotelName,
        b.BuildingName,
        f.FloorName,
        COALESCE(NULLIF(rt.RoomTypeName, N''), rt.Name) AS RoomTypeName
    FROM dbo.Rooms r
    INNER JOIN dbo.Hotels h ON h.HotelId = r.HotelId
    LEFT JOIN dbo.Buildings b ON b.Id = r.BuildingId
    LEFT JOIN dbo.Floors f ON f.Id = r.FloorId
    INNER JOIN dbo.RoomTypes rt ON rt.RoomTypeId = r.RoomTypeId
    WHERE ISNULL(r.IsDeleted, 0) = 0
      AND (@HotelId IS NULL OR r.HotelId = @HotelId)
      AND (@BuildingId IS NULL OR r.BuildingId = @BuildingId)
      AND (@FloorId IS NULL OR r.FloorId = @FloorId)
      AND (@RoomTypeId IS NULL OR r.RoomTypeId = @RoomTypeId)
      AND (@OccupancyStatus IS NULL OR r.OccupancyStatus = @OccupancyStatus)
      AND (@HousekeepingStatus IS NULL OR r.HousekeepingStatus = @HousekeepingStatus)
      AND (@MaintenanceStatus IS NULL OR r.MaintenanceStatus = @MaintenanceStatus)
      AND (@OperationalStatus IS NULL OR r.OperationalStatus = @OperationalStatus)
      AND
      (
          @Search IS NULL
          OR r.RoomNumber LIKE N'%' + @Search + N'%'
          OR r.RoomName LIKE N'%' + @Search + N'%'
          OR h.HotelName LIKE N'%' + @Search + N'%'
          OR b.BuildingName LIKE N'%' + @Search + N'%'
          OR f.FloorName LIKE N'%' + @Search + N'%'
          OR rt.RoomTypeName LIKE N'%' + @Search + N'%'
          OR rt.Name LIKE N'%' + @Search + N'%'
      )
    ORDER BY
        CASE WHEN @Sort = N'roomnumber:desc' THEN r.RoomNumber END DESC,
        CASE WHEN @Sort = N'roomnumber:asc' THEN r.RoomNumber END ASC,
        r.DisplayOrder,
        r.RoomNumber;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_Reports_StatusHistory_List
    @HotelId UNIQUEIDENTIFIER = NULL,
    @BuildingId BIGINT = NULL,
    @FloorId BIGINT = NULL,
    @RoomTypeId UNIQUEIDENTIFIER = NULL,
    @FromDate DATE = NULL,
    @ToDate DATE = NULL,
    @OccupancyStatus NVARCHAR(30) = NULL,
    @HousekeepingStatus NVARCHAR(30) = NULL,
    @MaintenanceStatus NVARCHAR(30) = NULL,
    @OperationalStatus NVARCHAR(30) = NULL,
    @Search NVARCHAR(200) = NULL,
    @Sort NVARCHAR(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        hst.Id,
        hst.PreviousOccupancyStatus,
        hst.NewOccupancyStatus,
        hst.PreviousHousekeepingStatus,
        hst.NewHousekeepingStatus,
        hst.PreviousMaintenanceStatus,
        hst.NewMaintenanceStatus,
        hst.PreviousOperationalStatus,
        hst.NewOperationalStatus,
        hst.PreviousIsAvailableForBooking,
        hst.NewIsAvailableForBooking,
        hst.EffectiveFrom,
        hst.EffectiveTo,
        hst.Reason,
        hst.OverrideAllowed,
        hst.CreatedBy,
        hst.CreatedOnUtc,
        hst.CorrelationId,
        r.RoomId,
        r.HotelId,
        r.BuildingId,
        r.FloorId,
        r.RoomTypeId,
        r.RoomNumber,
        r.RoomName,
        r.OccupancyStatus,
        r.HousekeepingStatus,
        r.MaintenanceStatus,
        r.OperationalStatus,
        r.IsAvailableForBooking,
        r.IsActive,
        r.IsDeleted,
        hotel.HotelName,
        b.BuildingName,
        f.FloorName,
        COALESCE(NULLIF(rt.RoomTypeName, N''), rt.Name) AS RoomTypeName
    FROM dbo.RoomStatusHistory hst
    INNER JOIN dbo.Rooms r ON r.RoomId = hst.RoomId
    INNER JOIN dbo.Hotels hotel ON hotel.HotelId = r.HotelId
    LEFT JOIN dbo.Buildings b ON b.Id = r.BuildingId
    LEFT JOIN dbo.Floors f ON f.Id = r.FloorId
    INNER JOIN dbo.RoomTypes rt ON rt.RoomTypeId = r.RoomTypeId
    WHERE ISNULL(r.IsDeleted, 0) = 0
      AND (@HotelId IS NULL OR r.HotelId = @HotelId)
      AND (@BuildingId IS NULL OR r.BuildingId = @BuildingId)
      AND (@FloorId IS NULL OR r.FloorId = @FloorId)
      AND (@RoomTypeId IS NULL OR r.RoomTypeId = @RoomTypeId)
      AND (@FromDate IS NULL OR CAST(hst.CreatedOnUtc AS DATE) >= @FromDate)
      AND (@ToDate IS NULL OR CAST(hst.CreatedOnUtc AS DATE) <= @ToDate)
    ORDER BY hst.CreatedOnUtc DESC, r.RoomNumber;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_RoomSetup_Reports_Assignments_List
    @HotelId UNIQUEIDENTIFIER = NULL,
    @BuildingId BIGINT = NULL,
    @FloorId BIGINT = NULL,
    @RoomTypeId UNIQUEIDENTIFIER = NULL,
    @FromDate DATE = NULL,
    @ToDate DATE = NULL,
    @OccupancyStatus NVARCHAR(30) = NULL,
    @HousekeepingStatus NVARCHAR(30) = NULL,
    @MaintenanceStatus NVARCHAR(30) = NULL,
    @OperationalStatus NVARCHAR(30) = NULL,
    @Search NVARCHAR(200) = NULL,
    @Sort NVARCHAR(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET @Search = NULLIF(LTRIM(RTRIM(@Search)), N'');

    SELECT
        bra.Id AS BookingRoomId,
        bra.BookingId,
        bra.RoomId,
        CAST(COALESCE(NULLIF(brl.BaseAmount, 0), NULLIF(brl.LineTotalAmount, 0), 0) AS DECIMAL(18,2)) AS PricePerNight,
        booking.UserId,
        booking.CheckInDate,
        booking.CheckOutDate,
        booking.BookingStatus,
        [user].FirstName,
        [user].LastName,
        r.HotelId,
        r.BuildingId,
        r.FloorId,
        r.RoomTypeId,
        r.RoomNumber,
        r.RoomName,
        r.OccupancyStatus,
        r.HousekeepingStatus,
        r.MaintenanceStatus,
        r.OperationalStatus,
        r.IsAvailableForBooking,
        r.IsActive,
        r.IsDeleted,
        hotel.HotelName,
        b.BuildingName,
        f.FloorName,
        COALESCE(NULLIF(rt.RoomTypeName, N''), rt.Name) AS RoomTypeName
    FROM dbo.BookingRoomAssignments bra
    INNER JOIN dbo.Bookings booking ON booking.BookingId = bra.BookingId
    INNER JOIN dbo.Users [user] ON [user].UserId = booking.UserId
    INNER JOIN dbo.Rooms r ON r.RoomId = bra.RoomId
    LEFT JOIN dbo.BookingRoomLines brl ON brl.BookingId = bra.BookingId
        AND COALESCE(brl.Id, brl.BookingRoomLineId) = bra.BookingRoomLineId
    INNER JOIN dbo.Hotels hotel ON hotel.HotelId = r.HotelId
    LEFT JOIN dbo.Buildings b ON b.Id = r.BuildingId
    LEFT JOIN dbo.Floors f ON f.Id = r.FloorId
    INNER JOIN dbo.RoomTypes rt ON rt.RoomTypeId = r.RoomTypeId
    WHERE ISNULL(r.IsDeleted, 0) = 0
      AND (@HotelId IS NULL OR r.HotelId = @HotelId)
      AND (@BuildingId IS NULL OR r.BuildingId = @BuildingId)
      AND (@FloorId IS NULL OR r.FloorId = @FloorId)
      AND (@RoomTypeId IS NULL OR r.RoomTypeId = @RoomTypeId)
      AND (@FromDate IS NULL OR booking.CheckInDate >= @FromDate)
      AND (@ToDate IS NULL OR booking.CheckOutDate <= @ToDate)
      AND ISNULL(bra.AssignmentStatus, N'Active') IN (N'Active', N'Assigned', N'CheckedIn', N'CheckedOut')
      AND
      (
          @Search IS NULL
          OR r.RoomNumber LIKE N'%' + @Search + N'%'
          OR rt.RoomTypeName LIKE N'%' + @Search + N'%'
          OR booking.BookingStatus LIKE N'%' + @Search + N'%'
          OR [user].FirstName LIKE N'%' + @Search + N'%'
          OR [user].LastName LIKE N'%' + @Search + N'%'
      )
    ORDER BY booking.CheckInDate DESC, r.RoomNumber;
END
GO
