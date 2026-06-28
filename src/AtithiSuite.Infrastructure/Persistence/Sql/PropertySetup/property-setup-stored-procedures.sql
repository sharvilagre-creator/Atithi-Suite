IF OBJECT_ID(N'dbo.Hotels', N'U') IS NOT NULL
   AND COL_LENGTH(N'dbo.Hotels', N'Name') IS NULL
   AND COL_LENGTH(N'dbo.Hotels', N'HotelName') IS NOT NULL
BEGIN
    ALTER TABLE dbo.Hotels ADD [Name] AS HotelName;
END;
GO

IF OBJECT_ID(N'dbo.Hotels', N'U') IS NOT NULL
   AND COL_LENGTH(N'dbo.Hotels', N'CreatedAt') IS NULL
   AND COL_LENGTH(N'dbo.Hotels', N'CreatedOnUtc') IS NOT NULL
BEGIN
    ALTER TABLE dbo.Hotels ADD CreatedAt AS CreatedOnUtc;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_PropertySetup_Hotels_LegacyGet
    @HotelId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    SELECT *
    FROM dbo.Hotels
    WHERE HotelId = @HotelId
      AND ISNULL(IsDeleted, 0) = 0;

    SELECT *
    FROM dbo.HotelAddresses
    WHERE HotelId = @HotelId
      AND ISNULL(IsDeleted, 0) = 0;

    SELECT *
    FROM dbo.HotelOperationalSettings
    WHERE HotelId = @HotelId;

    SELECT *
    FROM dbo.HotelAmenities
    WHERE HotelId = @HotelId
      AND ISNULL(IsDeleted, 0) = 0;

    SELECT
        a.Id AS AmenityId,
        a.AmenityCode,
        a.AmenityName AS [Name],
        a.AmenityCategoryId,
        a.AmenityLevel,
        a.Icon,
        a.Description,
        a.IsChargeable,
        a.DefaultChargeAmount,
        a.DisplayOrder,
        a.Status,
        a.CreatedBy,
        a.CreatedOnUtc,
        a.ModifiedBy,
        a.ModifiedOnUtc,
        a.IsDeleted
    FROM dbo.Amenities a
    INNER JOIN dbo.HotelAmenities ha ON ha.AmenityId = a.Id
    WHERE ha.HotelId = @HotelId
      AND ISNULL(ha.IsDeleted, 0) = 0
      AND ISNULL(a.IsDeleted, 0) = 0;

    SELECT *
    FROM dbo.RoomTypes
    WHERE HotelId = @HotelId
      AND ISNULL(IsDeleted, 0) = 0;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_PropertySetup_Hotels_LegacyListByOwner
    @OwnerId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    SELECT *
    FROM dbo.Hotels
    WHERE OwnerId = @OwnerId
      AND ISNULL(IsDeleted, 0) = 0
    ORDER BY Name;

    SELECT address.*
    FROM dbo.HotelAddresses address
    INNER JOIN dbo.Hotels hotel ON hotel.HotelId = address.HotelId
    WHERE hotel.OwnerId = @OwnerId
      AND ISNULL(hotel.IsDeleted, 0) = 0
      AND ISNULL(address.IsDeleted, 0) = 0;

    SELECT settings.*
    FROM dbo.HotelOperationalSettings settings
    INNER JOIN dbo.Hotels hotel ON hotel.HotelId = settings.HotelId
    WHERE hotel.OwnerId = @OwnerId
      AND ISNULL(hotel.IsDeleted, 0) = 0;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_PropertySetup_Hotels_LegacyCreate
    @HotelId UNIQUEIDENTIFIER,
    @OwnerId UNIQUEIDENTIFIER,
    @HotelCode NVARCHAR(50),
    @Name NVARCHAR(250),
    @LegalName NVARCHAR(250) = NULL,
    @PropertyTypeId INT = NULL,
    @Description NVARCHAR(MAX) = NULL,
    @StarRating TINYINT = NULL,
    @EstablishedYear INT = NULL,
    @DefaultCurrencyCode NVARCHAR(10),
    @TimeZoneId INT = NULL,
    @DefaultLanguageCode NVARCHAR(20),
    @Status NVARCHAR(30),
    @IsDefaultHotel BIT,
    @DisplayOrder INT,
    @Remarks NVARCHAR(MAX) = NULL,
    @IsActive BIT,
    @CreatedAt DATETIME2,
    @CreatedBy UNIQUEIDENTIFIER = NULL,
    @ModifiedBy UNIQUEIDENTIFIER = NULL,
    @ModifiedOnUtc DATETIME2 = NULL,
    @IsDeleted BIT = 0,
    @DeletedBy UNIQUEIDENTIFIER = NULL,
    @DeletedOnUtc DATETIME2 = NULL
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO dbo.Hotels
    (
        HotelId,
        OwnerId,
        HotelCode,
        HotelName,
        LegalName,
        PropertyTypeId,
        Description,
        StarRating,
        EstablishedYear,
        DefaultCurrencyCode,
        TimeZoneId,
        DefaultLanguageCode,
        Status,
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
    )
    VALUES
    (
        @HotelId,
        @OwnerId,
        @HotelCode,
        @Name,
        @LegalName,
        @PropertyTypeId,
        @Description,
        @StarRating,
        @EstablishedYear,
        @DefaultCurrencyCode,
        @TimeZoneId,
        @DefaultLanguageCode,
        @Status,
        @IsDefaultHotel,
        @DisplayOrder,
        @Remarks,
        @IsActive,
        @CreatedAt,
        @CreatedBy,
        @ModifiedBy,
        @ModifiedOnUtc,
        @IsDeleted,
        @DeletedBy,
        @DeletedOnUtc
    );
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_PropertySetup_Hotels_LegacyUpdate
    @HotelId UNIQUEIDENTIFIER,
    @OwnerId UNIQUEIDENTIFIER,
    @HotelCode NVARCHAR(50),
    @Name NVARCHAR(250),
    @LegalName NVARCHAR(250) = NULL,
    @PropertyTypeId INT = NULL,
    @Description NVARCHAR(MAX) = NULL,
    @StarRating TINYINT = NULL,
    @EstablishedYear INT = NULL,
    @DefaultCurrencyCode NVARCHAR(10),
    @TimeZoneId INT = NULL,
    @DefaultLanguageCode NVARCHAR(20),
    @Status NVARCHAR(30),
    @IsDefaultHotel BIT,
    @DisplayOrder INT,
    @Remarks NVARCHAR(MAX) = NULL,
    @IsActive BIT,
    @CreatedAt DATETIME2,
    @CreatedBy UNIQUEIDENTIFIER = NULL,
    @ModifiedBy UNIQUEIDENTIFIER = NULL,
    @ModifiedOnUtc DATETIME2 = NULL,
    @IsDeleted BIT = 0,
    @DeletedBy UNIQUEIDENTIFIER = NULL,
    @DeletedOnUtc DATETIME2 = NULL
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.Hotels
    SET OwnerId = @OwnerId,
        HotelCode = @HotelCode,
        HotelName = @Name,
        LegalName = @LegalName,
        PropertyTypeId = @PropertyTypeId,
        Description = @Description,
        StarRating = @StarRating,
        EstablishedYear = @EstablishedYear,
        DefaultCurrencyCode = @DefaultCurrencyCode,
        TimeZoneId = @TimeZoneId,
        DefaultLanguageCode = @DefaultLanguageCode,
        Status = @Status,
        IsDefaultHotel = @IsDefaultHotel,
        DisplayOrder = @DisplayOrder,
        Remarks = @Remarks,
        IsActive = @IsActive,
        CreatedOnUtc = @CreatedAt,
        CreatedBy = @CreatedBy,
        ModifiedBy = @ModifiedBy,
        ModifiedOnUtc = @ModifiedOnUtc,
        IsDeleted = @IsDeleted,
        DeletedBy = @DeletedBy,
        DeletedOnUtc = @DeletedOnUtc
    WHERE HotelId = @HotelId;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_PropertySetup_Hotels_LegacyDelete
    @HotelId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    DELETE FROM dbo.Hotels
    WHERE HotelId = @HotelId;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_PropertySetup_Hotels_LegacyDeactivate
    @HotelId UNIQUEIDENTIFIER,
    @DeletedOnUtc DATETIME2
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.Hotels
    SET Status = N'Inactive',
        IsActive = 0,
        IsDeleted = 1,
        DeletedOnUtc = @DeletedOnUtc
    WHERE HotelId = @HotelId
      AND ISNULL(IsDeleted, 0) = 0;

    SELECT @@ROWCOUNT;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_PropertySetup_PropertyTypes_GetIdByCode
    @PropertyTypeCode NVARCHAR(80),
    @PropertyTypeName NVARCHAR(150)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (1) Id
    FROM dbo.PropertyTypes
    WHERE PropertyTypeCode = @PropertyTypeCode
       OR PropertyTypeName = @PropertyTypeName
    ORDER BY Id;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_PropertySetup_TimeZones_GetIdByCode
    @TimeZoneCode NVARCHAR(80)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (1) Id
    FROM dbo.TimeZones
    WHERE TimeZoneCode = @TimeZoneCode
    ORDER BY Id;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_PropertySetup_TimeZones_GetCodeById
    @TimeZoneId INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP (1) TimeZoneCode
    FROM dbo.TimeZones
    WHERE Id = @TimeZoneId
    ORDER BY Id;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_Hotels_Search
    @City NVARCHAR(120),
    @CheckIn DATE,
    @CheckOut DATE,
    @Adults INT,
    @RoomCount INT = 1
AS
BEGIN
    SET NOCOUNT ON;

    SET @RoomCount = CASE WHEN ISNULL(@RoomCount, 1) < 1 THEN 1 ELSE @RoomCount END;
    SET @Adults = CASE WHEN ISNULL(@Adults, 1) < 1 THEN 1 ELSE @Adults END;

    SELECT
        h.HotelId,
        h.HotelName AS [Name],
        ha.City,
        h.StarRating,
        rt.RoomTypeId,
        rt.[Name] AS RoomTypeName,
        rt.BasePrice,
        MIN(ri.TotalRooms - ri.BookedRooms - ri.BlockedRooms) AS AvailableCount
    FROM dbo.Hotels h
    INNER JOIN dbo.HotelAddresses ha
        ON ha.HotelId = h.HotelId
       AND ha.IsPrimary = 1
       AND ISNULL(ha.IsDeleted, 0) = 0
    INNER JOIN dbo.RoomTypes rt
        ON rt.HotelId = h.HotelId
       AND ISNULL(rt.IsActive, 1) = 1
       AND ISNULL(rt.IsDeleted, 0) = 0
    INNER JOIN dbo.RoomInventories ri
        ON ri.HotelId = h.HotelId
       AND ri.RoomTypeId = rt.RoomTypeId
       AND ri.InventoryDate >= @CheckIn
       AND ri.InventoryDate < @CheckOut
       AND ri.Status = N'Active'
       AND ri.StopSell = 0
    WHERE ISNULL(h.IsActive, 1) = 1
      AND ISNULL(h.IsDeleted, 0) = 0
      AND LOWER(ha.City) = LOWER(@City)
      AND rt.MaxAdults >= @Adults
    GROUP BY h.HotelId, h.HotelName, ha.City, h.StarRating,
             rt.RoomTypeId, rt.[Name], rt.BasePrice
    HAVING COUNT(DISTINCT ri.InventoryDate) = DATEDIFF(DAY, @CheckIn, @CheckOut)
       AND MIN(ri.TotalRooms - ri.BookedRooms - ri.BlockedRooms) >= @RoomCount;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_PropertySetup_Hotels_CodeExists
    @HotelCode NVARCHAR(50),
    @ExcludingHotelId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT CAST(CASE WHEN EXISTS
    (
        SELECT 1
        FROM dbo.Hotels
        WHERE HotelCode = @HotelCode
          AND ISNULL(IsDeleted, 0) = 0
          AND (@ExcludingHotelId IS NULL OR HotelId <> @ExcludingHotelId)
    ) THEN 1 ELSE 0 END AS BIT);
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_PropertySetup_Hotels_List
    @Search NVARCHAR(200) = NULL,
    @OwnerId UNIQUEIDENTIFIER = NULL,
    @PropertyTypeId INT = NULL,
    @City NVARCHAR(120) = NULL,
    @Status NVARCHAR(30) = NULL,
    @IsDefaultHotel BIT = NULL,
    @StarRating INT = NULL,
    @Sort NVARCHAR(80) = NULL,
    @Page INT = 1,
    @Size INT = 20,
    @CurrentUserId UNIQUEIDENTIFIER = NULL,
    @CanViewAll BIT = 1
AS
BEGIN
    SET NOCOUNT ON;
    SET @Page = CASE WHEN ISNULL(@Page, 1) < 1 THEN 1 ELSE @Page END;
    SET @Size = CASE WHEN ISNULL(@Size, 20) < 1 THEN 20 ELSE @Size END;

    DECLARE @PagedHotels TABLE (HotelId UNIQUEIDENTIFIER NOT NULL PRIMARY KEY);

    INSERT INTO @PagedHotels (HotelId)
    SELECT h.HotelId
    FROM dbo.Hotels h
    WHERE ISNULL(h.IsDeleted, 0) = 0
      AND (@CanViewAll = 1 OR h.OwnerId = @CurrentUserId OR EXISTS
          (SELECT 1 FROM dbo.HotelStaffAssignments a WHERE a.HotelId = h.HotelId AND a.UserId = @CurrentUserId AND a.CanAccessHotel = 1 AND a.Status = N'Active'))
      AND (@OwnerId IS NULL OR h.OwnerId = @OwnerId)
      AND (@PropertyTypeId IS NULL OR h.PropertyTypeId = @PropertyTypeId)
      AND (@Status IS NULL OR h.Status = @Status)
      AND (@IsDefaultHotel IS NULL OR h.IsDefaultHotel = @IsDefaultHotel)
      AND (@StarRating IS NULL OR h.StarRating = @StarRating)
      AND (@City IS NULL OR EXISTS (SELECT 1 FROM dbo.HotelAddresses a WHERE a.HotelId = h.HotelId AND ISNULL(a.IsDeleted, 0) = 0 AND a.City = @City))
      AND (@Search IS NULL OR h.HotelCode LIKE N'%' + @Search + N'%' OR h.Name LIKE N'%' + @Search + N'%')
    ORDER BY h.DisplayOrder, h.Name
    OFFSET (@Page - 1) * @Size ROWS FETCH NEXT @Size ROWS ONLY;

    SELECT h.*
    FROM dbo.Hotels h
    INNER JOIN @PagedHotels paged ON paged.HotelId = h.HotelId
    ORDER BY h.DisplayOrder, h.Name;

    SELECT a.*
    FROM dbo.HotelAddresses a
    INNER JOIN @PagedHotels h ON h.HotelId = a.HotelId
    WHERE ISNULL(a.IsDeleted, 0) = 0;

    SELECT c.*
    FROM dbo.HotelContacts c
    INNER JOIN @PagedHotels h ON h.HotelId = c.HotelId
    WHERE ISNULL(c.IsDeleted, 0) = 0;

    SELECT COUNT(1)
    FROM dbo.Hotels h
    WHERE ISNULL(h.IsDeleted, 0) = 0
      AND (@CanViewAll = 1 OR h.OwnerId = @CurrentUserId OR EXISTS
          (SELECT 1 FROM dbo.HotelStaffAssignments a WHERE a.HotelId = h.HotelId AND a.UserId = @CurrentUserId AND a.CanAccessHotel = 1 AND a.Status = N'Active'))
      AND (@OwnerId IS NULL OR h.OwnerId = @OwnerId)
      AND (@PropertyTypeId IS NULL OR h.PropertyTypeId = @PropertyTypeId)
      AND (@Status IS NULL OR h.Status = @Status)
      AND (@IsDefaultHotel IS NULL OR h.IsDefaultHotel = @IsDefaultHotel)
      AND (@StarRating IS NULL OR h.StarRating = @StarRating)
      AND (@City IS NULL OR EXISTS (SELECT 1 FROM dbo.HotelAddresses a WHERE a.HotelId = h.HotelId AND ISNULL(a.IsDeleted, 0) = 0 AND a.City = @City))
      AND (@Search IS NULL OR h.HotelCode LIKE N'%' + @Search + N'%' OR h.Name LIKE N'%' + @Search + N'%');
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_PropertySetup_Hotels_Get
    @HotelId UNIQUEIDENTIFIER,
    @CurrentUserId UNIQUEIDENTIFIER = NULL,
    @CanViewAll BIT = 1
AS
BEGIN
    SET NOCOUNT ON;

    SELECT *
    FROM dbo.Hotels h
    WHERE h.HotelId = @HotelId
      AND ISNULL(h.IsDeleted, 0) = 0
      AND (@CanViewAll = 1 OR h.OwnerId = @CurrentUserId OR EXISTS
          (SELECT 1 FROM dbo.HotelStaffAssignments a WHERE a.HotelId = h.HotelId AND a.UserId = @CurrentUserId AND a.CanAccessHotel = 1 AND a.Status = N'Active'));

    SELECT * FROM dbo.HotelAddresses WHERE HotelId = @HotelId;
    SELECT * FROM dbo.HotelContacts WHERE HotelId = @HotelId;
    SELECT * FROM dbo.HotelOperationalSettings WHERE HotelId = @HotelId;
    SELECT * FROM dbo.HotelBookingPolicySettings WHERE HotelId = @HotelId;
    SELECT * FROM dbo.HotelBillingSettings WHERE HotelId = @HotelId;
    SELECT * FROM dbo.HotelTaxRegistrations WHERE HotelId = @HotelId;
    SELECT * FROM dbo.HotelNumberSequences WHERE HotelId = @HotelId;
    SELECT * FROM dbo.HotelAmenities WHERE HotelId = @HotelId;
    SELECT * FROM dbo.Buildings WHERE HotelId = @HotelId;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_PropertySetup_Hotels_SaveGraph
    @HotelId UNIQUEIDENTIFIER,
    @OwnerId UNIQUEIDENTIFIER,
    @HotelCode NVARCHAR(50),
    @Name NVARCHAR(250),
    @LegalName NVARCHAR(250) = NULL,
    @PropertyTypeId INT = NULL,
    @Description NVARCHAR(MAX) = NULL,
    @StarRating TINYINT = NULL,
    @EstablishedYear INT = NULL,
    @DefaultCurrencyCode NVARCHAR(10),
    @TimeZoneId INT = NULL,
    @DefaultLanguageCode NVARCHAR(20),
    @Status NVARCHAR(30),
    @IsDefaultHotel BIT,
    @DisplayOrder INT,
    @Remarks NVARCHAR(MAX) = NULL,
    @IsActive BIT,
    @CreatedAt DATETIME2,
    @CreatedBy UNIQUEIDENTIFIER = NULL,
    @ModifiedBy UNIQUEIDENTIFIER = NULL,
    @ModifiedOnUtc DATETIME2 = NULL,
    @IsDeleted BIT = 0,
    @DeletedBy UNIQUEIDENTIFIER = NULL,
    @DeletedOnUtc DATETIME2 = NULL,
    @AddressesJson NVARCHAR(MAX) = NULL,
    @ContactsJson NVARCHAR(MAX) = NULL,
    @OperationalSettingsJson NVARCHAR(MAX) = NULL,
    @BookingPolicySettingsJson NVARCHAR(MAX) = NULL,
    @BillingSettingsJson NVARCHAR(MAX) = NULL,
    @TaxRegistrationsJson NVARCHAR(MAX) = NULL,
    @NumberSequencesJson NVARCHAR(MAX) = NULL,
    @HotelAmenitiesJson NVARCHAR(MAX) = NULL,
    @BuildingsJson NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRANSACTION;

    IF EXISTS (SELECT 1 FROM dbo.Hotels WHERE HotelId = @HotelId)
    BEGIN
        UPDATE dbo.Hotels
        SET OwnerId = @OwnerId,
            HotelCode = @HotelCode,
            HotelName = @Name,
            LegalName = @LegalName,
            PropertyTypeId = @PropertyTypeId,
            Description = @Description,
            StarRating = @StarRating,
            EstablishedYear = @EstablishedYear,
            DefaultCurrencyCode = @DefaultCurrencyCode,
            TimeZoneId = @TimeZoneId,
            DefaultLanguageCode = @DefaultLanguageCode,
            Status = @Status,
            IsDefaultHotel = @IsDefaultHotel,
            DisplayOrder = @DisplayOrder,
            Remarks = @Remarks,
            IsActive = @IsActive,
            ModifiedBy = @ModifiedBy,
            ModifiedOnUtc = @ModifiedOnUtc,
            IsDeleted = @IsDeleted,
            DeletedBy = @DeletedBy,
            DeletedOnUtc = @DeletedOnUtc
        WHERE HotelId = @HotelId;
    END
    ELSE
    BEGIN
        INSERT INTO dbo.Hotels
            (HotelId, OwnerId, HotelCode, HotelName, LegalName, PropertyTypeId, Description, StarRating,
             EstablishedYear, DefaultCurrencyCode, TimeZoneId, DefaultLanguageCode, Status, IsDefaultHotel,
             DisplayOrder, Remarks, IsActive, CreatedOnUtc, CreatedBy, ModifiedBy, ModifiedOnUtc, IsDeleted, DeletedBy, DeletedOnUtc)
        VALUES
            (@HotelId, @OwnerId, @HotelCode, @Name, @LegalName, @PropertyTypeId, @Description, @StarRating,
             @EstablishedYear, @DefaultCurrencyCode, @TimeZoneId, @DefaultLanguageCode, @Status, @IsDefaultHotel,
             @DisplayOrder, @Remarks, @IsActive, @CreatedAt, @CreatedBy, @ModifiedBy, @ModifiedOnUtc, @IsDeleted, @DeletedBy, @DeletedOnUtc);
    END

    DELETE FROM dbo.HotelAddresses WHERE HotelId = @HotelId;
    INSERT INTO dbo.HotelAddresses
        (Id, HotelId, AddressType, AddressLine1, AddressLine2, Landmark, City, State, Country, PostalCode, Latitude, Longitude, MapUrl, IsPrimary, Status, CreatedBy, CreatedOnUtc, ModifiedBy, ModifiedOnUtc, IsDeleted)
    SELECT Id, @HotelId, AddressType, AddressLine1, AddressLine2, Landmark, City, State, Country, PostalCode, Latitude, Longitude, MapUrl, IsPrimary, Status, CreatedBy, CreatedOnUtc, ModifiedBy, ModifiedOnUtc, IsDeleted
    FROM OPENJSON(COALESCE(@AddressesJson, N'[]')) WITH
    (
        Id UNIQUEIDENTIFIER '$.id', AddressType NVARCHAR(50) '$.addressType', AddressLine1 NVARCHAR(250) '$.addressLine1',
        AddressLine2 NVARCHAR(250) '$.addressLine2', Landmark NVARCHAR(150) '$.landmark', City NVARCHAR(120) '$.city',
        State NVARCHAR(120) '$.state', Country NVARCHAR(120) '$.country', PostalCode NVARCHAR(30) '$.postalCode',
        Latitude DECIMAL(18,8) '$.latitude', Longitude DECIMAL(18,8) '$.longitude', MapUrl NVARCHAR(500) '$.mapUrl',
        IsPrimary BIT '$.isPrimary', Status NVARCHAR(30) '$.status', CreatedBy UNIQUEIDENTIFIER '$.createdBy',
        CreatedOnUtc DATETIME2 '$.createdOnUtc', ModifiedBy UNIQUEIDENTIFIER '$.modifiedBy', ModifiedOnUtc DATETIME2 '$.modifiedOnUtc',
        IsDeleted BIT '$.isDeleted'
    );

    DELETE FROM dbo.HotelContacts WHERE HotelId = @HotelId;
    INSERT INTO dbo.HotelContacts
        (Id, HotelId, ContactType, ContactValue, ContactPersonName, Department, IsPrimary, IsVerified, DisplayOrder, Status, CreatedBy, CreatedOnUtc, ModifiedBy, ModifiedOnUtc, IsDeleted)
    SELECT Id, @HotelId, ContactType, ContactValue, ContactPersonName, Department, IsPrimary, IsVerified, DisplayOrder, Status, CreatedBy, CreatedOnUtc, ModifiedBy, ModifiedOnUtc, IsDeleted
    FROM OPENJSON(COALESCE(@ContactsJson, N'[]')) WITH
    (
        Id UNIQUEIDENTIFIER '$.id', ContactType NVARCHAR(80) '$.contactType', ContactValue NVARCHAR(250) '$.contactValue',
        ContactPersonName NVARCHAR(150) '$.contactPersonName', Department NVARCHAR(100) '$.department',
        IsPrimary BIT '$.isPrimary', IsVerified BIT '$.isVerified', DisplayOrder INT '$.displayOrder',
        Status NVARCHAR(30) '$.status', CreatedBy UNIQUEIDENTIFIER '$.createdBy', CreatedOnUtc DATETIME2 '$.createdOnUtc',
        ModifiedBy UNIQUEIDENTIFIER '$.modifiedBy', ModifiedOnUtc DATETIME2 '$.modifiedOnUtc', IsDeleted BIT '$.isDeleted'
    );

    DELETE FROM dbo.HotelTaxRegistrations WHERE HotelId = @HotelId;
    INSERT INTO dbo.HotelTaxRegistrations
        (Id, HotelId, TaxRegistrationType, TaxRegistrationNumber, BusinessIdType, BusinessIdNumber, LegalBillingName, PlaceOfSupply, StateCode, EffectiveFrom, EffectiveTo, IsDefault, Status, CreatedBy, CreatedOnUtc, ModifiedBy, ModifiedOnUtc, IsDeleted)
    SELECT Id, @HotelId, TaxRegistrationType, TaxRegistrationNumber, BusinessIdType, BusinessIdNumber, LegalBillingName, PlaceOfSupply, StateCode, EffectiveFrom, EffectiveTo, IsDefault, Status, CreatedBy, CreatedOnUtc, ModifiedBy, ModifiedOnUtc, IsDeleted
    FROM OPENJSON(COALESCE(@TaxRegistrationsJson, N'[]')) WITH
    (
        Id UNIQUEIDENTIFIER '$.id', TaxRegistrationType NVARCHAR(80) '$.taxRegistrationType',
        TaxRegistrationNumber NVARCHAR(150) '$.taxRegistrationNumber', BusinessIdType NVARCHAR(80) '$.businessIdType',
        BusinessIdNumber NVARCHAR(150) '$.businessIdNumber', LegalBillingName NVARCHAR(250) '$.legalBillingName',
        PlaceOfSupply NVARCHAR(120) '$.placeOfSupply', StateCode NVARCHAR(30) '$.stateCode',
        EffectiveFrom DATE '$.effectiveFrom', EffectiveTo DATE '$.effectiveTo', IsDefault BIT '$.isDefault',
        Status NVARCHAR(30) '$.status', CreatedBy UNIQUEIDENTIFIER '$.createdBy', CreatedOnUtc DATETIME2 '$.createdOnUtc',
        ModifiedBy UNIQUEIDENTIFIER '$.modifiedBy', ModifiedOnUtc DATETIME2 '$.modifiedOnUtc', IsDeleted BIT '$.isDeleted'
    );

    DELETE FROM dbo.HotelNumberSequences WHERE HotelId = @HotelId;
    INSERT INTO dbo.HotelNumberSequences
        (Id, HotelId, SequenceType, Prefix, Suffix, StartingNumber, CurrentNumber, NumberLength, ResetFrequency, LastResetDate, FormatPreview, Status, CreatedBy, CreatedOnUtc, ModifiedBy, ModifiedOnUtc)
    SELECT Id, @HotelId, SequenceType, Prefix, Suffix, StartingNumber, CurrentNumber, NumberLength, ResetFrequency, LastResetDate, FormatPreview, Status, CreatedBy, CreatedOnUtc, ModifiedBy, ModifiedOnUtc
    FROM OPENJSON(COALESCE(@NumberSequencesJson, N'[]')) WITH
    (
        Id UNIQUEIDENTIFIER '$.id', SequenceType NVARCHAR(80) '$.sequenceType', Prefix NVARCHAR(30) '$.prefix',
        Suffix NVARCHAR(30) '$.suffix', StartingNumber BIGINT '$.startingNumber', CurrentNumber BIGINT '$.currentNumber',
        NumberLength INT '$.numberLength', ResetFrequency NVARCHAR(30) '$.resetFrequency', LastResetDate DATE '$.lastResetDate',
        FormatPreview NVARCHAR(120) '$.formatPreview', Status NVARCHAR(30) '$.status', CreatedBy UNIQUEIDENTIFIER '$.createdBy',
        CreatedOnUtc DATETIME2 '$.createdOnUtc', ModifiedBy UNIQUEIDENTIFIER '$.modifiedBy', ModifiedOnUtc DATETIME2 '$.modifiedOnUtc'
    );

    DELETE FROM dbo.HotelAmenities WHERE HotelId = @HotelId;
    INSERT INTO dbo.HotelAmenities
        (Id, HotelId, AmenityId, IsAvailable, IsFree, ChargeAmount, Description, DisplayOrder, Status, CreatedBy, CreatedOnUtc, ModifiedBy, ModifiedOnUtc, IsDeleted)
    SELECT Id, @HotelId, AmenityId, IsAvailable, IsFree, ChargeAmount, Description, DisplayOrder, Status, CreatedBy, CreatedOnUtc, ModifiedBy, ModifiedOnUtc, IsDeleted
    FROM OPENJSON(COALESCE(@HotelAmenitiesJson, N'[]')) WITH
    (
        Id UNIQUEIDENTIFIER '$.id', AmenityId INT '$.amenityId', IsAvailable BIT '$.isAvailable',
        IsFree BIT '$.isFree', ChargeAmount DECIMAL(18,2) '$.chargeAmount', Description NVARCHAR(MAX) '$.description',
        DisplayOrder INT '$.displayOrder', Status NVARCHAR(30) '$.status', CreatedBy UNIQUEIDENTIFIER '$.createdBy',
        CreatedOnUtc DATETIME2 '$.createdOnUtc', ModifiedBy UNIQUEIDENTIFIER '$.modifiedBy', ModifiedOnUtc DATETIME2 '$.modifiedOnUtc',
        IsDeleted BIT '$.isDeleted'
    );

    IF @OperationalSettingsJson IS NOT NULL
    BEGIN
        EXEC dbo.sp_PropertySetup_OperationalSettings_UpsertJson @OperationalSettingsJson;
    END

    IF @BookingPolicySettingsJson IS NOT NULL
    BEGIN
        EXEC dbo.sp_PropertySetup_BookingPolicySettings_UpsertJson @BookingPolicySettingsJson;
    END

    IF @BillingSettingsJson IS NOT NULL
    BEGIN
        EXEC dbo.sp_PropertySetup_BillingSettings_UpsertJson @BillingSettingsJson;
    END

    EXEC dbo.sp_PropertySetup_Buildings_UpsertJson @HotelId, @BuildingsJson;

    COMMIT TRANSACTION;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_PropertySetup_Hotels_ClearOtherDefaults
    @HotelId UNIQUEIDENTIFIER,
    @CurrentUserId UNIQUEIDENTIFIER,
    @CanViewAll BIT = 1
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Hotels
    SET IsDefaultHotel = 0,
        ModifiedBy = @CurrentUserId,
        ModifiedOnUtc = SYSUTCDATETIME()
    WHERE HotelId <> @HotelId
      AND IsDefaultHotel = 1
      AND ISNULL(IsDeleted, 0) = 0
      AND (@CanViewAll = 1 OR OwnerId = @CurrentUserId);
    SELECT @@ROWCOUNT;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_PropertySetup_Hotels_SetDefault
    @HotelId UNIQUEIDENTIFIER,
    @CurrentUserId UNIQUEIDENTIFIER,
    @ModifiedOnUtc DATETIME2,
    @CanViewAll BIT = 1
AS
BEGIN
    SET NOCOUNT ON;
    EXEC dbo.sp_PropertySetup_Hotels_ClearOtherDefaults @HotelId, @CurrentUserId, @CanViewAll;
    UPDATE h
    SET IsDefaultHotel = 1,
        ModifiedBy = @CurrentUserId,
        ModifiedOnUtc = @ModifiedOnUtc
    FROM dbo.Hotels h
    WHERE h.HotelId = @HotelId
      AND ISNULL(h.IsDeleted, 0) = 0
      AND h.Status = N'Active'
      AND h.IsActive = 1
      AND (@CanViewAll = 1 OR h.OwnerId = @CurrentUserId OR EXISTS
          (SELECT 1 FROM dbo.HotelStaffAssignments a WHERE a.HotelId = h.HotelId AND a.UserId = @CurrentUserId AND a.CanAccessHotel = 1 AND a.Status = N'Active'));
    SELECT @@ROWCOUNT;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_PropertySetup_Hotels_SetStatus
    @HotelId UNIQUEIDENTIFIER,
    @Status NVARCHAR(30),
    @IsActive BIT,
    @IsDeleted BIT,
    @CurrentUserId UNIQUEIDENTIFIER,
    @ModifiedOnUtc DATETIME2,
    @CanViewAll BIT = 1
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE h
    SET Status = @Status,
        IsActive = @IsActive,
        IsDeleted = @IsDeleted,
        IsDefaultHotel = CASE WHEN @IsActive = 0 OR @IsDeleted = 1 OR @Status <> N'Active' THEN 0 ELSE IsDefaultHotel END,
        ModifiedBy = @CurrentUserId,
        ModifiedOnUtc = @ModifiedOnUtc,
        DeletedBy = CASE WHEN @IsDeleted = 1 THEN @CurrentUserId ELSE DeletedBy END,
        DeletedOnUtc = CASE WHEN @IsDeleted = 1 THEN @ModifiedOnUtc ELSE DeletedOnUtc END
    FROM dbo.Hotels h
    WHERE h.HotelId = @HotelId
      AND (@CanViewAll = 1 OR h.OwnerId = @CurrentUserId OR EXISTS
          (SELECT 1 FROM dbo.HotelStaffAssignments a WHERE a.HotelId = h.HotelId AND a.UserId = @CurrentUserId AND a.CanAccessHotel = 1 AND a.Status = N'Active'));
    SELECT @@ROWCOUNT;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_PropertySetup_PropertyTypes_List AS
BEGIN
    SET NOCOUNT ON;
    SELECT * FROM dbo.PropertyTypes ORDER BY PropertyTypeName;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_PropertySetup_Currencies_List AS
BEGIN
    SET NOCOUNT ON;
    SELECT * FROM dbo.Currencies ORDER BY CurrencyName;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_PropertySetup_TimeZones_List AS
BEGIN
    SET NOCOUNT ON;
    SELECT * FROM dbo.TimeZones ORDER BY DisplayName;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_PropertySetup_PaymentMethods_List AS
BEGIN
    SET NOCOUNT ON;
    SELECT * FROM dbo.PaymentMethods WHERE ISNULL(IsDeleted, 0) = 0 ORDER BY PaymentMethodName;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_PropertySetup_TaxProfiles_List AS
BEGIN
    SET NOCOUNT ON;
    SELECT * FROM dbo.TaxProfiles ORDER BY TaxProfileName;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_PropertySetup_CancellationPolicies_List AS
BEGIN
    SET NOCOUNT ON;
    SELECT * FROM dbo.CancellationPolicies ORDER BY PolicyName;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_PropertySetup_CancellationPolicies_Names
    @IdsCsv NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT Id, PolicyName
    FROM dbo.CancellationPolicies
    WHERE Id IN (SELECT TRY_CONVERT(INT, value) FROM STRING_SPLIT(COALESCE(@IdsCsv, N''), N','));
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_PropertySetup_CancellationPolicies_ActiveCount
    @IdsCsv NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT COUNT(DISTINCT Id)
    FROM dbo.CancellationPolicies
    WHERE Status = N'Active'
      AND Id IN (SELECT TRY_CONVERT(INT, value) FROM STRING_SPLIT(COALESCE(@IdsCsv, N''), N','));
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_PropertySetup_OperationalSettings_List
    @HotelId UNIQUEIDENTIFIER = NULL,
    @Search NVARCHAR(200) = NULL,
    @Status NVARCHAR(30) = NULL,
    @Sort NVARCHAR(80) = NULL,
    @Page INT = 1,
    @Size INT = 20,
    @CurrentUserId UNIQUEIDENTIFIER = NULL,
    @CanViewAll BIT = 1
AS
BEGIN
    SET NOCOUNT ON;
    SET @Page = CASE WHEN ISNULL(@Page, 1) < 1 THEN 1 ELSE @Page END;
    SET @Size = CASE WHEN ISNULL(@Size, 20) < 1 THEN 20 ELSE @Size END;

    ;WITH filtered AS
    (
        SELECT s.*, h.HotelCode, h.Name AS HotelName, h.Status AS HotelStatus
        FROM dbo.HotelOperationalSettings s
        INNER JOIN dbo.Hotels h ON h.HotelId = s.HotelId
        WHERE ISNULL(h.IsDeleted, 0) = 0
          AND (@HotelId IS NULL OR s.HotelId = @HotelId)
          AND (@Status IS NULL OR s.Status = @Status)
          AND (@Search IS NULL OR h.HotelCode LIKE N'%' + @Search + N'%' OR h.Name LIKE N'%' + @Search + N'%')
          AND (@CanViewAll = 1 OR h.OwnerId = @CurrentUserId OR EXISTS
              (SELECT 1 FROM dbo.HotelStaffAssignments a WHERE a.HotelId = h.HotelId AND a.UserId = @CurrentUserId AND a.CanAccessHotel = 1 AND a.Status = N'Active'))
    )
    SELECT *
    FROM filtered
    ORDER BY HotelName, HotelCode
    OFFSET (@Page - 1) * @Size ROWS FETCH NEXT @Size ROWS ONLY;

    SELECT COUNT(1)
    FROM dbo.HotelOperationalSettings s
    INNER JOIN dbo.Hotels h ON h.HotelId = s.HotelId
    WHERE ISNULL(h.IsDeleted, 0) = 0
      AND (@HotelId IS NULL OR s.HotelId = @HotelId)
      AND (@Status IS NULL OR s.Status = @Status)
      AND (@Search IS NULL OR h.HotelCode LIKE N'%' + @Search + N'%' OR h.Name LIKE N'%' + @Search + N'%')
      AND (@CanViewAll = 1 OR h.OwnerId = @CurrentUserId OR EXISTS
          (SELECT 1 FROM dbo.HotelStaffAssignments a WHERE a.HotelId = h.HotelId AND a.UserId = @CurrentUserId AND a.CanAccessHotel = 1 AND a.Status = N'Active'));
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_PropertySetup_OperationalSettings_Get
    @Id UNIQUEIDENTIFIER,
    @CurrentUserId UNIQUEIDENTIFIER = NULL,
    @CanViewAll BIT = 1
AS
BEGIN
    SET NOCOUNT ON;
    SELECT s.*, h.HotelCode, h.Name AS HotelName, h.Status AS HotelStatus
    FROM dbo.HotelOperationalSettings s
    INNER JOIN dbo.Hotels h ON h.HotelId = s.HotelId
    WHERE s.Id = @Id
      AND ISNULL(h.IsDeleted, 0) = 0
      AND (@CanViewAll = 1 OR h.OwnerId = @CurrentUserId OR EXISTS
          (SELECT 1 FROM dbo.HotelStaffAssignments a WHERE a.HotelId = h.HotelId AND a.UserId = @CurrentUserId AND a.CanAccessHotel = 1 AND a.Status = N'Active'));
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_PropertySetup_OperationalSettings_ExistsForHotel
    @HotelId UNIQUEIDENTIFIER,
    @ExcludingId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT CAST(CASE WHEN EXISTS
    (
        SELECT 1 FROM dbo.HotelOperationalSettings WHERE HotelId = @HotelId AND (@ExcludingId IS NULL OR Id <> @ExcludingId)
    ) THEN 1 ELSE 0 END AS BIT);
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_PropertySetup_OperationalSettings_Create
    @Id UNIQUEIDENTIFIER,
    @HotelId UNIQUEIDENTIFIER,
    @DefaultCheckInTime TIME,
    @DefaultCheckoutTime TIME,
    @EarlyCheckInAllowed BIT,
    @LateCheckoutAllowed BIT,
    @MinimumBookingNights INT,
    @MaximumBookingNights INT = NULL,
    @AdvanceBookingDays INT = NULL,
    @SameDayBookingAllowed BIT,
    @AutoRoomAssignment BIT,
    @OverbookingAllowed BIT,
    @HousekeepingRequiredBeforeCheckIn BIT,
    @DefaultRoomStatusOnCheckout NVARCHAR(40),
    @Status NVARCHAR(30),
    @CreatedBy UNIQUEIDENTIFIER = NULL,
    @CreatedOnUtc DATETIME2,
    @ModifiedBy UNIQUEIDENTIFIER = NULL,
    @ModifiedOnUtc DATETIME2 = NULL
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO dbo.HotelOperationalSettings
        (Id, HotelId, DefaultCheckInTime, DefaultCheckoutTime, EarlyCheckInAllowed, LateCheckoutAllowed,
         MinimumBookingNights, MaximumBookingNights, AdvanceBookingDays, SameDayBookingAllowed, AutoRoomAssignment,
         OverbookingAllowed, HousekeepingRequiredBeforeCheckIn, DefaultRoomStatusOnCheckout, Status, CreatedBy,
         CreatedOnUtc, ModifiedBy, ModifiedOnUtc)
    VALUES
        (@Id, @HotelId, @DefaultCheckInTime, @DefaultCheckoutTime, @EarlyCheckInAllowed, @LateCheckoutAllowed,
         @MinimumBookingNights, @MaximumBookingNights, @AdvanceBookingDays, @SameDayBookingAllowed, @AutoRoomAssignment,
         @OverbookingAllowed, @HousekeepingRequiredBeforeCheckIn, @DefaultRoomStatusOnCheckout, @Status, @CreatedBy,
         @CreatedOnUtc, @ModifiedBy, @ModifiedOnUtc);
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_PropertySetup_OperationalSettings_Update
    @Id UNIQUEIDENTIFIER,
    @HotelId UNIQUEIDENTIFIER,
    @DefaultCheckInTime TIME,
    @DefaultCheckoutTime TIME,
    @EarlyCheckInAllowed BIT,
    @LateCheckoutAllowed BIT,
    @MinimumBookingNights INT,
    @MaximumBookingNights INT = NULL,
    @AdvanceBookingDays INT = NULL,
    @SameDayBookingAllowed BIT,
    @AutoRoomAssignment BIT,
    @OverbookingAllowed BIT,
    @HousekeepingRequiredBeforeCheckIn BIT,
    @DefaultRoomStatusOnCheckout NVARCHAR(40),
    @Status NVARCHAR(30),
    @CreatedBy UNIQUEIDENTIFIER = NULL,
    @CreatedOnUtc DATETIME2 = NULL,
    @ModifiedBy UNIQUEIDENTIFIER = NULL,
    @ModifiedOnUtc DATETIME2 = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.HotelOperationalSettings
    SET HotelId = @HotelId,
        DefaultCheckInTime = @DefaultCheckInTime,
        DefaultCheckoutTime = @DefaultCheckoutTime,
        EarlyCheckInAllowed = @EarlyCheckInAllowed,
        LateCheckoutAllowed = @LateCheckoutAllowed,
        MinimumBookingNights = @MinimumBookingNights,
        MaximumBookingNights = @MaximumBookingNights,
        AdvanceBookingDays = @AdvanceBookingDays,
        SameDayBookingAllowed = @SameDayBookingAllowed,
        AutoRoomAssignment = @AutoRoomAssignment,
        OverbookingAllowed = @OverbookingAllowed,
        HousekeepingRequiredBeforeCheckIn = @HousekeepingRequiredBeforeCheckIn,
        DefaultRoomStatusOnCheckout = @DefaultRoomStatusOnCheckout,
        Status = @Status,
        ModifiedBy = @ModifiedBy,
        ModifiedOnUtc = @ModifiedOnUtc
    WHERE Id = @Id;
    SELECT @@ROWCOUNT;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_PropertySetup_OperationalSettings_SetStatus
    @Id UNIQUEIDENTIFIER,
    @Status NVARCHAR(30),
    @CurrentUserId UNIQUEIDENTIFIER,
    @ModifiedOnUtc DATETIME2,
    @CanViewAll BIT = 1
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE s
    SET Status = @Status,
        ModifiedBy = @CurrentUserId,
        ModifiedOnUtc = @ModifiedOnUtc
    FROM dbo.HotelOperationalSettings s
    INNER JOIN dbo.Hotels h ON h.HotelId = s.HotelId
    WHERE s.Id = @Id
      AND (@CanViewAll = 1 OR h.OwnerId = @CurrentUserId OR EXISTS
          (SELECT 1 FROM dbo.HotelStaffAssignments a WHERE a.HotelId = h.HotelId AND a.UserId = @CurrentUserId AND a.CanAccessHotel = 1 AND a.Status = N'Active'));
    SELECT @@ROWCOUNT;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_PropertySetup_OperationalSettings_UpsertJson
    @Json NVARCHAR(MAX)
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @row TABLE
    (
        Id UNIQUEIDENTIFIER, HotelId UNIQUEIDENTIFIER, DefaultCheckInTime TIME, DefaultCheckoutTime TIME,
        EarlyCheckInAllowed BIT, LateCheckoutAllowed BIT, MinimumBookingNights INT, MaximumBookingNights INT,
        AdvanceBookingDays INT, SameDayBookingAllowed BIT, AutoRoomAssignment BIT, OverbookingAllowed BIT,
        HousekeepingRequiredBeforeCheckIn BIT, DefaultRoomStatusOnCheckout NVARCHAR(40), Status NVARCHAR(30),
        CreatedBy UNIQUEIDENTIFIER, CreatedOnUtc DATETIME2, ModifiedBy UNIQUEIDENTIFIER, ModifiedOnUtc DATETIME2
    );
    INSERT INTO @row
    SELECT * FROM OPENJSON(@Json) WITH
    (
        Id UNIQUEIDENTIFIER '$.id', HotelId UNIQUEIDENTIFIER '$.hotelId', DefaultCheckInTime TIME '$.defaultCheckInTime',
        DefaultCheckoutTime TIME '$.defaultCheckoutTime', EarlyCheckInAllowed BIT '$.earlyCheckInAllowed',
        LateCheckoutAllowed BIT '$.lateCheckoutAllowed', MinimumBookingNights INT '$.minimumBookingNights',
        MaximumBookingNights INT '$.maximumBookingNights', AdvanceBookingDays INT '$.advanceBookingDays',
        SameDayBookingAllowed BIT '$.sameDayBookingAllowed', AutoRoomAssignment BIT '$.autoRoomAssignment',
        OverbookingAllowed BIT '$.overbookingAllowed', HousekeepingRequiredBeforeCheckIn BIT '$.housekeepingRequiredBeforeCheckIn',
        DefaultRoomStatusOnCheckout NVARCHAR(40) '$.defaultRoomStatusOnCheckout', Status NVARCHAR(30) '$.status',
        CreatedBy UNIQUEIDENTIFIER '$.createdBy', CreatedOnUtc DATETIME2 '$.createdOnUtc',
        ModifiedBy UNIQUEIDENTIFIER '$.modifiedBy', ModifiedOnUtc DATETIME2 '$.modifiedOnUtc'
    );
    MERGE dbo.HotelOperationalSettings AS target
    USING @row AS source ON target.Id = source.Id
    WHEN MATCHED THEN UPDATE SET HotelId = source.HotelId, DefaultCheckInTime = source.DefaultCheckInTime, DefaultCheckoutTime = source.DefaultCheckoutTime,
        EarlyCheckInAllowed = source.EarlyCheckInAllowed, LateCheckoutAllowed = source.LateCheckoutAllowed,
        MinimumBookingNights = source.MinimumBookingNights, MaximumBookingNights = source.MaximumBookingNights,
        AdvanceBookingDays = source.AdvanceBookingDays, SameDayBookingAllowed = source.SameDayBookingAllowed,
        AutoRoomAssignment = source.AutoRoomAssignment, OverbookingAllowed = source.OverbookingAllowed,
        HousekeepingRequiredBeforeCheckIn = source.HousekeepingRequiredBeforeCheckIn, DefaultRoomStatusOnCheckout = source.DefaultRoomStatusOnCheckout,
        Status = source.Status, ModifiedBy = source.ModifiedBy, ModifiedOnUtc = source.ModifiedOnUtc
    WHEN NOT MATCHED THEN INSERT
        (Id, HotelId, DefaultCheckInTime, DefaultCheckoutTime, EarlyCheckInAllowed, LateCheckoutAllowed, MinimumBookingNights,
         MaximumBookingNights, AdvanceBookingDays, SameDayBookingAllowed, AutoRoomAssignment, OverbookingAllowed,
         HousekeepingRequiredBeforeCheckIn, DefaultRoomStatusOnCheckout, Status, CreatedBy, CreatedOnUtc, ModifiedBy, ModifiedOnUtc)
    VALUES
        (source.Id, source.HotelId, source.DefaultCheckInTime, source.DefaultCheckoutTime, source.EarlyCheckInAllowed,
         source.LateCheckoutAllowed, source.MinimumBookingNights, source.MaximumBookingNights, source.AdvanceBookingDays,
         source.SameDayBookingAllowed, source.AutoRoomAssignment, source.OverbookingAllowed,
         source.HousekeepingRequiredBeforeCheckIn, source.DefaultRoomStatusOnCheckout, source.Status, source.CreatedBy,
         source.CreatedOnUtc, source.ModifiedBy, source.ModifiedOnUtc);
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_PropertySetup_BookingPolicySettings_List
    @HotelId UNIQUEIDENTIFIER = NULL,
    @Search NVARCHAR(200) = NULL,
    @Status NVARCHAR(30) = NULL,
    @Sort NVARCHAR(80) = NULL,
    @Page INT = 1,
    @Size INT = 20,
    @CurrentUserId UNIQUEIDENTIFIER = NULL,
    @CanViewAll BIT = 1
AS
BEGIN
    SET NOCOUNT ON;
    SET @Page = CASE WHEN ISNULL(@Page, 1) < 1 THEN 1 ELSE @Page END;
    SET @Size = CASE WHEN ISNULL(@Size, 20) < 1 THEN 20 ELSE @Size END;
    ;WITH filtered AS
    (
        SELECT s.*, h.HotelCode, h.Name AS HotelName, h.Status AS HotelStatus
        FROM dbo.HotelBookingPolicySettings s
        INNER JOIN dbo.Hotels h ON h.HotelId = s.HotelId
        WHERE ISNULL(h.IsDeleted, 0) = 0
          AND (@HotelId IS NULL OR s.HotelId = @HotelId)
          AND (@Status IS NULL OR s.Status = @Status)
          AND (@Search IS NULL OR h.HotelCode LIKE N'%' + @Search + N'%' OR h.Name LIKE N'%' + @Search + N'%')
          AND (@CanViewAll = 1 OR h.OwnerId = @CurrentUserId OR EXISTS
              (SELECT 1 FROM dbo.HotelStaffAssignments a WHERE a.HotelId = h.HotelId AND a.UserId = @CurrentUserId AND a.CanAccessHotel = 1 AND a.Status = N'Active'))
    )
    SELECT *
    FROM filtered
    ORDER BY HotelName, HotelCode
    OFFSET (@Page - 1) * @Size ROWS FETCH NEXT @Size ROWS ONLY;
    SELECT COUNT(1)
    FROM dbo.HotelBookingPolicySettings s
    INNER JOIN dbo.Hotels h ON h.HotelId = s.HotelId
    WHERE ISNULL(h.IsDeleted, 0) = 0
      AND (@HotelId IS NULL OR s.HotelId = @HotelId)
      AND (@Status IS NULL OR s.Status = @Status)
      AND (@Search IS NULL OR h.HotelCode LIKE N'%' + @Search + N'%' OR h.Name LIKE N'%' + @Search + N'%')
      AND (@CanViewAll = 1 OR h.OwnerId = @CurrentUserId OR EXISTS
          (SELECT 1 FROM dbo.HotelStaffAssignments a WHERE a.HotelId = h.HotelId AND a.UserId = @CurrentUserId AND a.CanAccessHotel = 1 AND a.Status = N'Active'));
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_PropertySetup_BookingPolicySettings_Get
    @Id UNIQUEIDENTIFIER,
    @CurrentUserId UNIQUEIDENTIFIER = NULL,
    @CanViewAll BIT = 1
AS
BEGIN
    SET NOCOUNT ON;
    SELECT s.*, h.HotelCode, h.Name AS HotelName, h.Status AS HotelStatus
    FROM dbo.HotelBookingPolicySettings s
    INNER JOIN dbo.Hotels h ON h.HotelId = s.HotelId
    WHERE s.Id = @Id
      AND ISNULL(h.IsDeleted, 0) = 0
      AND (@CanViewAll = 1 OR h.OwnerId = @CurrentUserId OR EXISTS
          (SELECT 1 FROM dbo.HotelStaffAssignments a WHERE a.HotelId = h.HotelId AND a.UserId = @CurrentUserId AND a.CanAccessHotel = 1 AND a.Status = N'Active'));
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_PropertySetup_BookingPolicySettings_ExistsForHotel
    @HotelId UNIQUEIDENTIFIER,
    @ExcludingId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT CAST(CASE WHEN EXISTS
    (
        SELECT 1 FROM dbo.HotelBookingPolicySettings WHERE HotelId = @HotelId AND (@ExcludingId IS NULL OR Id <> @ExcludingId)
    ) THEN 1 ELSE 0 END AS BIT);
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_PropertySetup_BookingPolicySettings_Create
    @Id UNIQUEIDENTIFIER,
    @HotelId UNIQUEIDENTIFIER,
    @IdProofRequired BIT,
    @IdProofRequiredAt NVARCHAR(30),
    @MinimumGuestAge INT,
    @ChildrenAllowed BIT,
    @ChildAgeLimit INT = NULL,
    @PetsAllowed BIT,
    @SmokingAllowed BIT,
    @UnmarriedCouplesAllowed BIT,
    @LocalIdAllowed BIT,
    @DefaultCancellationPolicyId INT = NULL,
    @DefaultNoShowPolicyId INT = NULL,
    @TermsAndConditions NVARCHAR(MAX) = NULL,
    @PrivacyPolicyText NVARCHAR(MAX) = NULL,
    @Status NVARCHAR(30),
    @CreatedBy UNIQUEIDENTIFIER = NULL,
    @CreatedOnUtc DATETIME2,
    @ModifiedBy UNIQUEIDENTIFIER = NULL,
    @ModifiedOnUtc DATETIME2 = NULL
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO dbo.HotelBookingPolicySettings
        (Id, HotelId, IdProofRequired, IdProofRequiredAt, MinimumGuestAge, ChildrenAllowed, ChildAgeLimit,
         PetsAllowed, SmokingAllowed, UnmarriedCouplesAllowed, LocalIdAllowed, DefaultCancellationPolicyId,
         DefaultNoShowPolicyId, TermsAndConditions, PrivacyPolicyText, Status, CreatedBy, CreatedOnUtc, ModifiedBy, ModifiedOnUtc)
    VALUES
        (@Id, @HotelId, @IdProofRequired, @IdProofRequiredAt, @MinimumGuestAge, @ChildrenAllowed, @ChildAgeLimit,
         @PetsAllowed, @SmokingAllowed, @UnmarriedCouplesAllowed, @LocalIdAllowed, @DefaultCancellationPolicyId,
         @DefaultNoShowPolicyId, @TermsAndConditions, @PrivacyPolicyText, @Status, @CreatedBy, @CreatedOnUtc, @ModifiedBy, @ModifiedOnUtc);
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_PropertySetup_BookingPolicySettings_Update
    @Id UNIQUEIDENTIFIER,
    @HotelId UNIQUEIDENTIFIER,
    @IdProofRequired BIT,
    @IdProofRequiredAt NVARCHAR(30),
    @MinimumGuestAge INT,
    @ChildrenAllowed BIT,
    @ChildAgeLimit INT = NULL,
    @PetsAllowed BIT,
    @SmokingAllowed BIT,
    @UnmarriedCouplesAllowed BIT,
    @LocalIdAllowed BIT,
    @DefaultCancellationPolicyId INT = NULL,
    @DefaultNoShowPolicyId INT = NULL,
    @TermsAndConditions NVARCHAR(MAX) = NULL,
    @PrivacyPolicyText NVARCHAR(MAX) = NULL,
    @Status NVARCHAR(30),
    @CreatedBy UNIQUEIDENTIFIER = NULL,
    @CreatedOnUtc DATETIME2 = NULL,
    @ModifiedBy UNIQUEIDENTIFIER = NULL,
    @ModifiedOnUtc DATETIME2 = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.HotelBookingPolicySettings
    SET HotelId = @HotelId, IdProofRequired = @IdProofRequired, IdProofRequiredAt = @IdProofRequiredAt,
        MinimumGuestAge = @MinimumGuestAge, ChildrenAllowed = @ChildrenAllowed, ChildAgeLimit = @ChildAgeLimit,
        PetsAllowed = @PetsAllowed, SmokingAllowed = @SmokingAllowed, UnmarriedCouplesAllowed = @UnmarriedCouplesAllowed,
        LocalIdAllowed = @LocalIdAllowed, DefaultCancellationPolicyId = @DefaultCancellationPolicyId,
        DefaultNoShowPolicyId = @DefaultNoShowPolicyId, TermsAndConditions = @TermsAndConditions,
        PrivacyPolicyText = @PrivacyPolicyText, Status = @Status, ModifiedBy = @ModifiedBy, ModifiedOnUtc = @ModifiedOnUtc
    WHERE Id = @Id;
    SELECT @@ROWCOUNT;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_PropertySetup_BookingPolicySettings_SetStatus
    @Id UNIQUEIDENTIFIER,
    @Status NVARCHAR(30),
    @CurrentUserId UNIQUEIDENTIFIER,
    @ModifiedOnUtc DATETIME2,
    @CanViewAll BIT = 1
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE s
    SET Status = @Status,
        ModifiedBy = @CurrentUserId,
        ModifiedOnUtc = @ModifiedOnUtc
    FROM dbo.HotelBookingPolicySettings s
    INNER JOIN dbo.Hotels h ON h.HotelId = s.HotelId
    WHERE s.Id = @Id
      AND (@CanViewAll = 1 OR h.OwnerId = @CurrentUserId OR EXISTS
          (SELECT 1 FROM dbo.HotelStaffAssignments a WHERE a.HotelId = h.HotelId AND a.UserId = @CurrentUserId AND a.CanAccessHotel = 1 AND a.Status = N'Active'));
    SELECT @@ROWCOUNT;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_PropertySetup_BookingPolicySettings_UpsertJson
    @Json NVARCHAR(MAX)
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @row TABLE
    (
        Id UNIQUEIDENTIFIER, HotelId UNIQUEIDENTIFIER, IdProofRequired BIT, IdProofRequiredAt NVARCHAR(30),
        MinimumGuestAge INT, ChildrenAllowed BIT, ChildAgeLimit INT, PetsAllowed BIT, SmokingAllowed BIT,
        UnmarriedCouplesAllowed BIT, LocalIdAllowed BIT, DefaultCancellationPolicyId INT, DefaultNoShowPolicyId INT,
        TermsAndConditions NVARCHAR(MAX), PrivacyPolicyText NVARCHAR(MAX), Status NVARCHAR(30),
        CreatedBy UNIQUEIDENTIFIER, CreatedOnUtc DATETIME2, ModifiedBy UNIQUEIDENTIFIER, ModifiedOnUtc DATETIME2
    );
    INSERT INTO @row
    SELECT * FROM OPENJSON(@Json) WITH
    (
        Id UNIQUEIDENTIFIER '$.id', HotelId UNIQUEIDENTIFIER '$.hotelId', IdProofRequired BIT '$.idProofRequired',
        IdProofRequiredAt NVARCHAR(30) '$.idProofRequiredAt', MinimumGuestAge INT '$.minimumGuestAge',
        ChildrenAllowed BIT '$.childrenAllowed', ChildAgeLimit INT '$.childAgeLimit', PetsAllowed BIT '$.petsAllowed',
        SmokingAllowed BIT '$.smokingAllowed', UnmarriedCouplesAllowed BIT '$.unmarriedCouplesAllowed',
        LocalIdAllowed BIT '$.localIdAllowed', DefaultCancellationPolicyId INT '$.defaultCancellationPolicyId',
        DefaultNoShowPolicyId INT '$.defaultNoShowPolicyId', TermsAndConditions NVARCHAR(MAX) '$.termsAndConditions',
        PrivacyPolicyText NVARCHAR(MAX) '$.privacyPolicyText', Status NVARCHAR(30) '$.status',
        CreatedBy UNIQUEIDENTIFIER '$.createdBy', CreatedOnUtc DATETIME2 '$.createdOnUtc',
        ModifiedBy UNIQUEIDENTIFIER '$.modifiedBy', ModifiedOnUtc DATETIME2 '$.modifiedOnUtc'
    );
    MERGE dbo.HotelBookingPolicySettings AS target
    USING @row AS source ON target.Id = source.Id
    WHEN MATCHED THEN UPDATE SET HotelId = source.HotelId, IdProofRequired = source.IdProofRequired,
        IdProofRequiredAt = source.IdProofRequiredAt, MinimumGuestAge = source.MinimumGuestAge,
        ChildrenAllowed = source.ChildrenAllowed, ChildAgeLimit = source.ChildAgeLimit, PetsAllowed = source.PetsAllowed,
        SmokingAllowed = source.SmokingAllowed, UnmarriedCouplesAllowed = source.UnmarriedCouplesAllowed,
        LocalIdAllowed = source.LocalIdAllowed, DefaultCancellationPolicyId = source.DefaultCancellationPolicyId,
        DefaultNoShowPolicyId = source.DefaultNoShowPolicyId, TermsAndConditions = source.TermsAndConditions,
        PrivacyPolicyText = source.PrivacyPolicyText, Status = source.Status, ModifiedBy = source.ModifiedBy,
        ModifiedOnUtc = source.ModifiedOnUtc
    WHEN NOT MATCHED THEN INSERT
        (Id, HotelId, IdProofRequired, IdProofRequiredAt, MinimumGuestAge, ChildrenAllowed, ChildAgeLimit,
         PetsAllowed, SmokingAllowed, UnmarriedCouplesAllowed, LocalIdAllowed, DefaultCancellationPolicyId,
         DefaultNoShowPolicyId, TermsAndConditions, PrivacyPolicyText, Status, CreatedBy, CreatedOnUtc, ModifiedBy, ModifiedOnUtc)
    VALUES
        (source.Id, source.HotelId, source.IdProofRequired, source.IdProofRequiredAt, source.MinimumGuestAge,
         source.ChildrenAllowed, source.ChildAgeLimit, source.PetsAllowed, source.SmokingAllowed,
         source.UnmarriedCouplesAllowed, source.LocalIdAllowed, source.DefaultCancellationPolicyId,
         source.DefaultNoShowPolicyId, source.TermsAndConditions, source.PrivacyPolicyText, source.Status,
         source.CreatedBy, source.CreatedOnUtc, source.ModifiedBy, source.ModifiedOnUtc);
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_PropertySetup_BillingSettings_UpsertJson
    @Json NVARCHAR(MAX)
AS
BEGIN
    SET NOCOUNT ON;
    DELETE FROM dbo.HotelBillingSettings
    WHERE HotelId = JSON_VALUE(@Json, '$.hotelId');
    INSERT INTO dbo.HotelBillingSettings
        (Id, HotelId, DefaultPaymentMethodId, TaxApplicable, DefaultTaxProfileId, AdvancePaymentRequired,
         DefaultAdvancePercentage, AllowPayAtHotel, AllowOnlinePayment, AllowPartialPayment, InvoiceFooterText,
         ReceiptFooterText, Status, CreatedBy, CreatedOnUtc, ModifiedBy, ModifiedOnUtc)
    SELECT *
    FROM OPENJSON(@Json) WITH
    (
        Id UNIQUEIDENTIFIER '$.id', HotelId UNIQUEIDENTIFIER '$.hotelId', DefaultPaymentMethodId INT '$.defaultPaymentMethodId',
        TaxApplicable BIT '$.taxApplicable', DefaultTaxProfileId INT '$.defaultTaxProfileId',
        AdvancePaymentRequired BIT '$.advancePaymentRequired', DefaultAdvancePercentage DECIMAL(18,2) '$.defaultAdvancePercentage',
        AllowPayAtHotel BIT '$.allowPayAtHotel', AllowOnlinePayment BIT '$.allowOnlinePayment',
        AllowPartialPayment BIT '$.allowPartialPayment', InvoiceFooterText NVARCHAR(MAX) '$.invoiceFooterText',
        ReceiptFooterText NVARCHAR(MAX) '$.receiptFooterText', Status NVARCHAR(30) '$.status',
        CreatedBy UNIQUEIDENTIFIER '$.createdBy', CreatedOnUtc DATETIME2 '$.createdOnUtc',
        ModifiedBy UNIQUEIDENTIFIER '$.modifiedBy', ModifiedOnUtc DATETIME2 '$.modifiedOnUtc'
    );
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_PropertySetup_Buildings_UpsertJson
    @HotelId UNIQUEIDENTIFIER,
    @Json NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @rows TABLE
    (
        Id BIGINT, HotelId UNIQUEIDENTIFIER, BuildingCode NVARCHAR(80), BuildingName NVARCHAR(150),
        Description NVARCHAR(MAX), DisplayOrder INT, Status NVARCHAR(30), CreatedBy UNIQUEIDENTIFIER,
        CreatedOnUtc DATETIME2, ModifiedBy UNIQUEIDENTIFIER, ModifiedOnUtc DATETIME2, IsDeleted BIT,
        DeletedBy UNIQUEIDENTIFIER, DeletedOnUtc DATETIME2
    );
    INSERT INTO @rows
    SELECT * FROM OPENJSON(COALESCE(@Json, N'[]')) WITH
    (
        Id BIGINT '$.id', HotelId UNIQUEIDENTIFIER '$.hotelId', BuildingCode NVARCHAR(80) '$.buildingCode',
        BuildingName NVARCHAR(150) '$.buildingName', Description NVARCHAR(MAX) '$.description',
        DisplayOrder INT '$.displayOrder', Status NVARCHAR(30) '$.status', CreatedBy UNIQUEIDENTIFIER '$.createdBy',
        CreatedOnUtc DATETIME2 '$.createdOnUtc', ModifiedBy UNIQUEIDENTIFIER '$.modifiedBy',
        ModifiedOnUtc DATETIME2 '$.modifiedOnUtc', IsDeleted BIT '$.isDeleted', DeletedBy UNIQUEIDENTIFIER '$.deletedBy',
        DeletedOnUtc DATETIME2 '$.deletedOnUtc'
    );
    UPDATE target
    SET BuildingCode = source.BuildingCode,
        BuildingName = source.BuildingName,
        Description = source.Description,
        DisplayOrder = source.DisplayOrder,
        Status = source.Status,
        ModifiedBy = source.ModifiedBy,
        ModifiedOnUtc = source.ModifiedOnUtc,
        IsDeleted = source.IsDeleted,
        DeletedBy = source.DeletedBy,
        DeletedOnUtc = source.DeletedOnUtc
    FROM dbo.Buildings target
    INNER JOIN @rows source ON source.Id = target.Id
    WHERE target.HotelId = @HotelId AND source.Id > 0;

    INSERT INTO dbo.Buildings
        (HotelId, BuildingCode, BuildingName, Description, DisplayOrder, Status, CreatedBy, CreatedOnUtc, ModifiedBy, ModifiedOnUtc, IsDeleted, DeletedBy, DeletedOnUtc)
    SELECT @HotelId, BuildingCode, BuildingName, Description, DisplayOrder, Status, CreatedBy, CreatedOnUtc, ModifiedBy, ModifiedOnUtc, IsDeleted, DeletedBy, DeletedOnUtc
    FROM @rows
    WHERE ISNULL(Id, 0) <= 0;
END;
GO
