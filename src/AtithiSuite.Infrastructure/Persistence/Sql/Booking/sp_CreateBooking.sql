USE [AtithiSuite_V1]
GO
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

IF TYPE_ID(N'dbo.BookingRoomLineInput') IS NULL
    EXEC(N'CREATE TYPE dbo.BookingRoomLineInput AS TABLE (
        LineNumber INT NOT NULL,
        RoomTypeId UNIQUEIDENTIFIER NOT NULL,
        RatePlanId UNIQUEIDENTIFIER NOT NULL,
        RoomId UNIQUEIDENTIFIER NULL,
        RoomTypeNameSnapshot NVARCHAR(150) NULL,
        RatePlanNameSnapshot NVARCHAR(150) NULL,
        NumberOfRooms INT NOT NULL,
        Adults INT NOT NULL,
        Children INT NOT NULL,
        ExtraBedRequired BIT NOT NULL,
        ExtraBedCount INT NOT NULL,
        RoomPreference NVARCHAR(250) NULL,
        BaseAmount DECIMAL(18,2) NOT NULL,
        ExtraAdultAmount DECIMAL(18,2) NOT NULL,
        ExtraChildAmount DECIMAL(18,2) NOT NULL,
        ExtraBedAmount DECIMAL(18,2) NOT NULL,
        DiscountAmount DECIMAL(18,2) NOT NULL,
        TaxAmount DECIMAL(18,2) NOT NULL,
        LineTotalAmount DECIMAL(18,2) NOT NULL
    )');
GO

IF TYPE_ID(N'dbo.BookingDailyRateInput') IS NULL
    EXEC(N'CREATE TYPE dbo.BookingDailyRateInput AS TABLE (
        LineNumber INT NOT NULL,
        StayDate DATE NOT NULL,
        RoomRate DECIMAL(18,2) NOT NULL,
        ExtraAdultRate DECIMAL(18,2) NOT NULL,
        ExtraChildRate DECIMAL(18,2) NOT NULL,
        ExtraBedRate DECIMAL(18,2) NOT NULL,
        DiscountAmount DECIMAL(18,2) NOT NULL,
        TaxProfileId INT NULL,
        TaxPercentage DECIMAL(7,4) NOT NULL,
        TaxAmount DECIMAL(18,2) NOT NULL,
        TotalAmount DECIMAL(18,2) NOT NULL
    )');
GO

IF TYPE_ID(N'dbo.BookingGuestInput') IS NULL
    EXEC(N'CREATE TYPE dbo.BookingGuestInput AS TABLE (
        GuestInputId INT NOT NULL,
        GuestId UNIQUEIDENTIFIER NULL,
        GuestTypeId INT NOT NULL,
        GuestCategoryId INT NULL,
        RoomLineNumber INT NULL,
        IsPrimaryGuest BIT NOT NULL,
        IsBooker BIT NOT NULL,
        IsPayer BIT NOT NULL,
        AgeAtCheckIn INT NULL,
        IdentityVerified BIT NOT NULL,
        FirstName NVARCHAR(100) NOT NULL,
        LastName NVARCHAR(100) NULL,
        Gender NVARCHAR(20) NULL,
        DateOfBirth DATE NULL,
        MobileNumber NVARCHAR(30) NULL,
        Email NVARCHAR(254) NULL,
        Nationality NVARCHAR(100) NULL,
        AddressLine NVARCHAR(1000) NULL,
        City NVARCHAR(100) NULL,
        State NVARCHAR(100) NULL,
        Country NVARCHAR(100) NULL,
        PostalCode NVARCHAR(20) NULL,
        IsVip BIT NOT NULL,
        Preferences NVARCHAR(1000) NULL,
        Remarks NVARCHAR(1000) NULL
    )');
GO

IF TYPE_ID(N'dbo.GuestDocumentInput') IS NULL
    EXEC(N'CREATE TYPE dbo.GuestDocumentInput AS TABLE (
        GuestInputId INT NOT NULL,
        GuestId UNIQUEIDENTIFIER NULL,
        DocumentTypeId INT NOT NULL,
        DocumentNumber NVARCHAR(100) NOT NULL,
        IssuingCountry NVARCHAR(100) NULL,
        IssueDate DATE NULL,
        ExpiryDate DATE NULL,
        FileName NVARCHAR(255) NULL,
        FileUrl NVARCHAR(1000) NULL,
        FileStoragePath NVARCHAR(1000) NULL,
        IsVerified BIT NOT NULL,
        VerifiedBy UNIQUEIDENTIFIER NULL,
        VerifiedOnUtc DATETIME2(7) NULL
    )');
GO

IF TYPE_ID(N'dbo.BookingPaymentInput') IS NULL
    EXEC(N'CREATE TYPE dbo.BookingPaymentInput AS TABLE (
        PaymentMethodId INT NULL,
        PaymentType NVARCHAR(30) NOT NULL,
        PaymentDirection NVARCHAR(10) NOT NULL,
        PaymentAmount DECIMAL(18,2) NOT NULL,
        CurrencyCode CHAR(3) NOT NULL,
        PaymentStatus NVARCHAR(30) NOT NULL,
        PaymentMode NVARCHAR(30) NOT NULL,
        ReceiptNumber NVARCHAR(50) NULL,
        TransactionReference NVARCHAR(150) NULL,
        GatewayTransactionId NVARCHAR(150) NULL,
        PaidOnUtc DATETIME2(7) NULL,
        Remarks NVARCHAR(500) NULL
    )');
GO

IF OBJECT_ID(N'dbo.Customers', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Customers
    (
        CustomerId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_Customers_CustomerId DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NOT NULL,
        FirstName NVARCHAR(100) NOT NULL,
        LastName NVARCHAR(100) NULL,
        Phone NVARCHAR(30) NULL,
        Email NVARCHAR(256) NULL,
        IdProofType NVARCHAR(50) NULL,
        IdProofNumber NVARCHAR(100) NULL,
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_Customers_Status DEFAULT 'Active',
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_Customers_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_Customers PRIMARY KEY CLUSTERED (CustomerId)
    );
    CREATE INDEX IX_Customers_Hotel_Phone_Email ON dbo.Customers(HotelId, Phone, Email);
END
GO

IF OBJECT_ID(N'dbo.Guests', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Guests
    (
        GuestId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_Guests_GuestId DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NOT NULL,
        FirstName NVARCHAR(100) NOT NULL,
        LastName NVARCHAR(100) NULL,
        Age INT NULL,
        Gender NVARCHAR(20) NULL,
        Phone NVARCHAR(30) NULL,
        Email NVARCHAR(256) NULL,
        IdProofType NVARCHAR(50) NULL,
        IdProofNumber NVARCHAR(100) NULL,
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_Guests_Status DEFAULT 'Active',
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_Guests_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_Guests PRIMARY KEY CLUSTERED (GuestId)
    );
    CREATE INDEX IX_Guests_Hotel_Phone_Email ON dbo.Guests(HotelId, Phone, Email);
END
GO

IF COL_LENGTH('dbo.Bookings', 'BookingNumber') IS NULL ALTER TABLE dbo.Bookings ADD BookingNumber NVARCHAR(50) NULL;
IF COL_LENGTH('dbo.Bookings', 'CustomerId') IS NULL ALTER TABLE dbo.Bookings ADD CustomerId UNIQUEIDENTIFIER NULL;
IF COL_LENGTH('dbo.Bookings', 'CurrencyCode') IS NULL ALTER TABLE dbo.Bookings ADD CurrencyCode NVARCHAR(10) NULL;
IF COL_LENGTH('dbo.Bookings', 'RoomCharges') IS NULL ALTER TABLE dbo.Bookings ADD RoomCharges DECIMAL(18,2) NULL;
IF COL_LENGTH('dbo.Bookings', 'ExtraAdultAmount') IS NULL ALTER TABLE dbo.Bookings ADD ExtraAdultAmount DECIMAL(18,2) NULL;
IF COL_LENGTH('dbo.Bookings', 'ExtraChildAmount') IS NULL ALTER TABLE dbo.Bookings ADD ExtraChildAmount DECIMAL(18,2) NULL;
IF COL_LENGTH('dbo.Bookings', 'ExtraBedAmount') IS NULL ALTER TABLE dbo.Bookings ADD ExtraBedAmount DECIMAL(18,2) NULL;
IF COL_LENGTH('dbo.Bookings', 'DiscountAmount') IS NULL ALTER TABLE dbo.Bookings ADD DiscountAmount DECIMAL(18,2) NULL;
IF COL_LENGTH('dbo.Bookings', 'TaxAmount') IS NULL ALTER TABLE dbo.Bookings ADD TaxAmount DECIMAL(18,2) NULL;
IF COL_LENGTH('dbo.Bookings', 'GrandTotalAmount') IS NULL ALTER TABLE dbo.Bookings ADD GrandTotalAmount DECIMAL(18,2) NULL;
IF COL_LENGTH('dbo.Bookings', 'AdvanceRequiredAmount') IS NULL ALTER TABLE dbo.Bookings ADD AdvanceRequiredAmount DECIMAL(18,2) NULL;
IF COL_LENGTH('dbo.Bookings', 'BalanceAmount') IS NULL ALTER TABLE dbo.Bookings ADD BalanceAmount DECIMAL(18,2) NULL;
IF COL_LENGTH('dbo.Bookings', 'AmountPaid') IS NULL ALTER TABLE dbo.Bookings ADD AmountPaid DECIMAL(18,2) NOT NULL CONSTRAINT DF_Bookings_AmountPaid DEFAULT 0;
IF COL_LENGTH('dbo.Bookings', 'ModifiedOnUtc') IS NULL ALTER TABLE dbo.Bookings ADD ModifiedOnUtc DATETIME2(7) NULL;
GO

IF OBJECT_ID(N'dbo.BookingRoomLines', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.BookingRoomLines
    (
        BookingRoomLineId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_BookingRoomLines_Id DEFAULT NEWSEQUENTIALID(),
        BookingId UNIQUEIDENTIFIER NOT NULL,
        HotelId UNIQUEIDENTIFIER NOT NULL,
        RoomTypeId UNIQUEIDENTIFIER NOT NULL,
        RatePlanId UNIQUEIDENTIFIER NOT NULL,
        RoomId UNIQUEIDENTIFIER NULL,
        Rooms INT NOT NULL,
        Adults INT NOT NULL,
        Children INT NOT NULL,
        ExtraBeds INT NOT NULL,
        LineTotalAmount DECIMAL(18,2) NOT NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_BookingRoomLines_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_BookingRoomLines PRIMARY KEY CLUSTERED (BookingRoomLineId)
    );
    CREATE INDEX IX_BookingRoomLines_BookingId ON dbo.BookingRoomLines(BookingId);
END
GO

IF OBJECT_ID(N'dbo.BookingDailyRates', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.BookingDailyRates
    (
        BookingDailyRateId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_BookingDailyRates_Id DEFAULT NEWSEQUENTIALID(),
        BookingId UNIQUEIDENTIFIER NOT NULL,
        BookingRoomLineId UNIQUEIDENTIFIER NOT NULL,
        RateDate DATE NOT NULL,
        BaseRate DECIMAL(18,2) NOT NULL,
        RoomCharge DECIMAL(18,2) NOT NULL,
        ExtraAdultAmount DECIMAL(18,2) NOT NULL,
        ExtraChildAmount DECIMAL(18,2) NOT NULL,
        ExtraBedAmount DECIMAL(18,2) NOT NULL,
        DiscountAmount DECIMAL(18,2) NOT NULL,
        TaxProfileId INT NULL,
        TaxAmount DECIMAL(18,2) NOT NULL,
        TotalAmount DECIMAL(18,2) NOT NULL,
        CONSTRAINT PK_BookingDailyRates PRIMARY KEY CLUSTERED (BookingDailyRateId)
    );
    CREATE INDEX IX_BookingDailyRates_BookingId_Date ON dbo.BookingDailyRates(BookingId, RateDate);
END
GO

IF OBJECT_ID(N'dbo.BookingGuests', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.BookingGuests
    (
        BookingGuestId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_BookingGuests_Id DEFAULT NEWSEQUENTIALID(),
        BookingId UNIQUEIDENTIFIER NOT NULL,
        BookingRoomLineId UNIQUEIDENTIFIER NOT NULL,
        GuestId UNIQUEIDENTIFIER NOT NULL,
        IsPrimary BIT NOT NULL,
        CONSTRAINT PK_BookingGuests PRIMARY KEY CLUSTERED (BookingGuestId)
    );
    CREATE INDEX IX_BookingGuests_BookingId ON dbo.BookingGuests(BookingId);
END
GO

IF OBJECT_ID(N'dbo.BookingPayments', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.BookingPayments
    (
        BookingPaymentId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_BookingPayments_Id DEFAULT NEWSEQUENTIALID(),
        BookingId UNIQUEIDENTIFIER NOT NULL,
        PaymentMethodId INT NULL,
        PaymentStatus NVARCHAR(20) NOT NULL,
        Amount DECIMAL(18,2) NOT NULL,
        TransactionReference NVARCHAR(200) NULL,
        PaidOnUtc DATETIME2(7) NULL,
        CreatedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_BookingPayments_CreatedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_BookingPayments PRIMARY KEY CLUSTERED (BookingPaymentId)
    );
    CREATE INDEX IX_BookingPayments_BookingId ON dbo.BookingPayments(BookingId);
END
GO

IF OBJECT_ID(N'dbo.BookingStatusHistories', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.BookingStatusHistories
    (
        BookingStatusHistoryId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_BookingStatusHistories_Id DEFAULT NEWSEQUENTIALID(),
        Id UNIQUEIDENTIFIER NULL,
        BookingId UNIQUEIDENTIFIER NOT NULL,
        FromStatus NVARCHAR(30) NULL,
        ToStatus NVARCHAR(30) NOT NULL,
        ChangedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_BookingStatusHistories_ChangedOnUtc DEFAULT SYSUTCDATETIME(),
        ChangedBy UNIQUEIDENTIFIER NULL,
        Remarks NVARCHAR(500) NULL,
        Reason NVARCHAR(250) NULL,
        SourceAction NVARCHAR(50) NULL,
        CONSTRAINT PK_BookingStatusHistories PRIMARY KEY CLUSTERED (BookingStatusHistoryId)
    );
    CREATE INDEX IX_BookingStatusHistories_BookingId ON dbo.BookingStatusHistories(BookingId, ChangedOnUtc);
END
GO

IF OBJECT_ID(N'dbo.RoomInventoryCalendar') IS NULL AND OBJECT_ID(N'dbo.RoomInventories', N'U') IS NOT NULL
BEGIN
    EXEC(N'CREATE VIEW dbo.RoomInventoryCalendar AS
    SELECT Id, HotelId, RoomTypeId, InventoryDate, TotalRooms, BookedRooms, BlockedRooms,
           StopSell, Status, CreatedOnUtc, ModifiedOnUtc
    FROM dbo.RoomInventories;');
END
GO

CREATE OR ALTER PROCEDURE [dbo].[sp_CreateBooking]
    @BookingId UNIQUEIDENTIFIER,
    @HotelId UNIQUEIDENTIFIER,
    @ActorUserId UNIQUEIDENTIFIER = NULL,
    @BookingType NVARCHAR(30),
    @BookingSourceId INT,
    @CorporateCustomerId UNIQUEIDENTIFIER = NULL,
    @TravelAgentId UNIQUEIDENTIFIER = NULL,
    @SourceReferenceNumber NVARCHAR(100) = NULL,
    @RoomTypeId UNIQUEIDENTIFIER,
    @RatePlanId UNIQUEIDENTIFIER,
    @CheckIn DATE,
    @CheckOut DATE,
    @ExpectedArrivalTime TIME(7) = NULL,
    @Adults INT = 1,
    @Children INT = 0,
    @Infants INT = 0,
    @Rooms INT = 1,
    @TotalRooms INT = 1,
    @ExtraBeds INT = 0,
    @QuoteId NVARCHAR(200) = NULL,
    @AvailabilityOptionId NVARCHAR(200) = NULL,
    @PromoCodeId UNIQUEIDENTIFIER = NULL,
    @PromoCode NVARCHAR(50) = NULL,
    @CancellationPolicyId INT = NULL,
    @NoShowPolicyId INT = NULL,
    @PaymentOption NVARCHAR(30) = 'PayAtHotel',
    @SpecialRequests NVARCHAR(1000) = NULL,
    @SpecialRequest NVARCHAR(1000) = NULL,
    @Remarks NVARCHAR(1000) = NULL,
    @BookingAction NVARCHAR(30) = 'ConfirmBooking',
    @ConfirmBooking BIT = 1,
    @SendEmail BIT = 0,
    @SendSms BIT = 0,
    @SendWhatsApp BIT = 0,
    @HoldExpiresOnUtc DATETIME2(7) = NULL,
    @AssignedRoomId UNIQUEIDENTIFIER = NULL,
    @CurrencyCode CHAR(3) = 'INR',
    @RoomCharges DECIMAL(18,2) = 0,
    @ExtraAdultAmount DECIMAL(18,2) = 0,
    @ExtraChildAmount DECIMAL(18,2) = 0,
    @ExtraBedAmount DECIMAL(18,2) = 0,
    @DiscountAmount DECIMAL(18,2) = 0,
    @TaxAmount DECIMAL(18,2) = 0,
    @GrandTotalAmount DECIMAL(18,2) = 0,
    @AdvanceRequiredAmount DECIMAL(18,2) = 0,
    @BalanceAmount DECIMAL(18,2) = NULL,
    @CustomerId UNIQUEIDENTIFIER = NULL,
    @CustomerTypeId INT,
    @CustomerCode NVARCHAR(30) = NULL,
    @LinkedUserId UNIQUEIDENTIFIER = NULL,
    @CustomerFirstName NVARCHAR(100) = NULL,
    @CustomerLastName NVARCHAR(100) = NULL,
    @CustomerCompanyName NVARCHAR(200) = NULL,
    @CustomerPhone NVARCHAR(30) = NULL,
    @CustomerMobileNumber NVARCHAR(30) = NULL,
    @CustomerEmail NVARCHAR(254) = NULL,
    @CustomerIdProofType NVARCHAR(50) = NULL,
    @CustomerIdProofNumber NVARCHAR(100) = NULL,
    @CustomerTaxRegistrationNumber NVARCHAR(80) = NULL,
    @CustomerBillingName NVARCHAR(250) = NULL,
    @CustomerBillingAddress NVARCHAR(1000) = NULL,
    @CustomerIsVip BIT = 0,
    @RoomLines dbo.BookingRoomLineInput READONLY,
    @DailyRates dbo.BookingDailyRateInput READONLY,
    @Guests dbo.BookingGuestInput READONLY,
    @GuestDocuments dbo.GuestDocumentInput READONLY,
    @Payments dbo.BookingPaymentInput READONLY,
    @CreatedBookingId UNIQUEIDENTIFIER OUTPUT,
    @BookingNumber NVARCHAR(50) OUTPUT,
    @CustomerIdOut UNIQUEIDENTIFIER OUTPUT,
    @PrimaryGuestIdOut UNIQUEIDENTIFIER OUTPUT,
    @BookingStatusOut NVARCHAR(30) OUTPUT,
    @PaymentStatusOut NVARCHAR(30) OUTPUT,
    @PaidAmountOut DECIMAL(18,2) OUTPUT,
    @BalanceAmountOut DECIMAL(18,2) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @NowUtc DATETIME2(7) = SYSUTCDATETIME();
    DECLARE @Nights INT = DATEDIFF(DAY, @CheckIn, @CheckOut);
    DECLARE @OwnerId UNIQUEIDENTIFIER;
    DECLARE @SequenceId UNIQUEIDENTIFIER;
    DECLARE @SequenceCurrent BIGINT;
    DECLARE @SequencePrefix NVARCHAR(20);
    DECLARE @SequenceSuffix NVARCHAR(20);
    DECLARE @NumberLength INT;
    DECLARE @SubTotalAmount DECIMAL(18,2) = @RoomCharges + @ExtraAdultAmount + @ExtraChildAmount + @ExtraBedAmount;
    DECLARE @PaidAmount DECIMAL(18,2) = 0;
    DECLARE @EffectiveBalanceAmount DECIMAL(18,2);
    DECLARE @BookingStatus NVARCHAR(30);
    DECLARE @PaymentStatus NVARCHAR(30);
    DECLARE @PrimaryGuestId UNIQUEIDENTIFIER = NULL;
    DECLARE @MinimumBookingNights INT = 1;
    DECLARE @MaximumBookingNights INT = NULL;
    DECLARE @ChildrenAllowed BIT = 1;
    DECLARE @AdvancePaymentRequired BIT = 0;
    DECLARE @AllowPayAtHotel BIT = 1;
    DECLARE @AllowOnlinePayment BIT = 1;
    DECLARE @AllowPartialPayment BIT = 1;
    DECLARE @AssignedRoomLineId UNIQUEIDENTIFIER = NULL;
    DECLARE @AssignedGuestId UNIQUEIDENTIFIER = NULL;
    DECLARE @AssignmentStatus NVARCHAR(20) = NULL;
    DECLARE @PreviousOccupancyStatus NVARCHAR(30) = NULL;
    DECLARE @PreviousHousekeepingStatus NVARCHAR(30) = NULL;
    DECLARE @PreviousMaintenanceStatus NVARCHAR(30) = NULL;
    DECLARE @PreviousOperationalStatus NVARCHAR(30) = NULL;
    DECLARE @PreviousIsAvailableForBooking BIT = NULL;
    DECLARE @UseAssignedRoomFallback BIT = 0;
    DECLARE @AssignedRooms TABLE
    (
        LineNumber INT NOT NULL PRIMARY KEY,
        RoomId UNIQUEIDENTIFIER NOT NULL,
        RoomTypeId UNIQUEIDENTIFIER NOT NULL,
        PreviousOccupancyStatus NVARCHAR(30) NULL,
        PreviousHousekeepingStatus NVARCHAR(30) NULL,
        PreviousMaintenanceStatus NVARCHAR(30) NULL,
        PreviousOperationalStatus NVARCHAR(30) NULL,
        PreviousIsAvailableForBooking BIT NULL
    );

    IF @Nights <= 0 THROW 51001, 'Check-out date must be after check-in date.', 1;
    IF @Adults <= 0 OR @Children < 0 OR @Infants < 0 OR @TotalRooms <= 0 THROW 51004, 'Invalid guest or room counts.', 1;
    IF NOT EXISTS (SELECT 1 FROM @RoomLines) THROW 51014, 'At least one room line is required.', 1;
    IF NOT EXISTS (SELECT 1 FROM @Guests WHERE IsPrimaryGuest = 1) THROW 51016, 'At least one primary guest is required.', 1;
    IF EXISTS (SELECT 1 FROM @RoomLines WHERE NumberOfRooms <= 0 OR Adults <= 0 OR Children < 0 OR ExtraBedCount < 0) THROW 51015, 'Room line values are invalid.', 1;
    IF EXISTS (SELECT LineNumber FROM @RoomLines GROUP BY LineNumber HAVING COUNT(*) > 1) THROW 51015, 'Room line numbers must be unique.', 1;
    IF EXISTS (SELECT 1 FROM @Payments WHERE PaymentAmount > 0 AND PaymentMethodId IS NULL) THROW 51020, 'Payment method is required when amount is paid.', 1;
    IF EXISTS (SELECT 1 FROM @Payments WHERE PaymentAmount > 0 AND CurrencyCode <> @CurrencyCode) THROW 51020, 'Payment currency must match booking currency.', 1;

    SET @UseAssignedRoomFallback = CASE WHEN (SELECT COUNT(*) FROM @RoomLines) = 1 THEN 1 ELSE 0 END;
    IF @UseAssignedRoomFallback = 0
       AND @AssignedRoomId IS NOT NULL
       AND EXISTS (SELECT 1 FROM @RoomLines WHERE RoomId IS NULL)
        THROW 51034, 'AssignedRoomId fallback is only supported for single-line bookings; set RoomId on each assigned room line.', 1;

    SELECT @PaidAmount = COALESCE(SUM(CASE WHEN PaymentAmount > 0 THEN PaymentAmount ELSE 0 END), 0)
    FROM @Payments;
    SET @EffectiveBalanceAmount = COALESCE(@BalanceAmount, CASE WHEN @GrandTotalAmount > @PaidAmount THEN @GrandTotalAmount - @PaidAmount ELSE 0 END);
    SET @PaymentStatus = CASE
        WHEN @PaidAmount <= 0 THEN 'Unpaid'
        WHEN @PaidAmount < @GrandTotalAmount THEN 'PartiallyPaid'
        ELSE 'Paid'
    END;
    SET @BookingStatus = CASE
        WHEN @BookingAction = 'SaveDraft' THEN 'Draft'
        WHEN @BookingAction = 'HoldBooking' THEN 'Hold'
        WHEN @BookingAction = 'ConfirmAndCheckIn' THEN 'CheckedIn'
        WHEN @ConfirmBooking = 0 THEN 'PendingPayment'
        ELSE 'Confirmed'
    END;

    DECLARE @StayedDates TABLE (StayDate DATE NOT NULL PRIMARY KEY);
    ;WITH StayedDates AS
    (
        SELECT @CheckIn AS StayDate
        UNION ALL
        SELECT DATEADD(DAY, 1, StayDate)
        FROM StayedDates
        WHERE DATEADD(DAY, 1, StayDate) < @CheckOut
    )
    INSERT INTO @StayedDates (StayDate)
    SELECT StayDate
    FROM StayedDates
    OPTION (MAXRECURSION 366);

    IF EXISTS (SELECT 1 FROM @DailyRates dr WHERE dr.StayDate < @CheckIn OR dr.StayDate >= @CheckOut)
        THROW 51012, 'Daily rates must be supplied only for stayed dates.', 1;

    IF EXISTS
    (
        SELECT rl.LineNumber, sd.StayDate
        FROM @RoomLines rl
        CROSS JOIN @StayedDates sd
        EXCEPT
        SELECT dr.LineNumber, dr.StayDate
        FROM @DailyRates dr
    )
        THROW 51013, 'A daily rate is required for every stayed date and room line.', 1;

    IF OBJECT_ID(N'dbo.Hotels', N'U') IS NOT NULL
    BEGIN
        SELECT @OwnerId = OwnerId
        FROM dbo.Hotels WITH (HOLDLOCK)
        WHERE HotelId = @HotelId AND Status = 'Active' AND IsActive = 1;

        IF @OwnerId IS NULL THROW 51010, 'Hotel is not active.', 1;
    END
    SET @OwnerId = COALESCE(@OwnerId, @ActorUserId);

    IF OBJECT_ID(N'dbo.HotelOperationalSettings', N'U') IS NOT NULL
    BEGIN
        SELECT TOP (1)
            @MinimumBookingNights = COALESCE(NULLIF(MinimumBookingNights, 0), 1),
            @MaximumBookingNights = MaximumBookingNights
        FROM dbo.HotelOperationalSettings
        WHERE HotelId = @HotelId AND Status = 'Active'
        ORDER BY CreatedOnUtc DESC;

        IF @Nights < @MinimumBookingNights THROW 51017, 'Stay does not satisfy hotel minimum booking nights.', 1;
        IF @MaximumBookingNights IS NOT NULL AND @Nights > @MaximumBookingNights THROW 51018, 'Stay exceeds hotel maximum booking nights.', 1;
    END

    IF OBJECT_ID(N'dbo.HotelBookingPolicySettings', N'U') IS NOT NULL
    BEGIN
        SELECT TOP (1) @ChildrenAllowed = ChildrenAllowed
        FROM dbo.HotelBookingPolicySettings
        WHERE HotelId = @HotelId AND Status = 'Active'
        ORDER BY CreatedOnUtc DESC;

        IF @ChildrenAllowed = 0 AND @Children > 0 THROW 51019, 'Children are not allowed by hotel policy.', 1;
    END

    IF OBJECT_ID(N'dbo.HotelBillingSettings', N'U') IS NOT NULL
    BEGIN
        SELECT TOP (1)
            @AdvancePaymentRequired = AdvancePaymentRequired,
            @AllowPayAtHotel = AllowPayAtHotel,
            @AllowOnlinePayment = AllowOnlinePayment,
            @AllowPartialPayment = AllowPartialPayment
        FROM dbo.HotelBillingSettings
        WHERE HotelId = @HotelId AND Status = 'Active'
        ORDER BY CreatedOnUtc DESC;

        IF @PaymentOption = 'PayAtHotel' AND @AllowPayAtHotel = 0 THROW 51022, 'Pay at hotel is not allowed for this hotel.', 1;
        IF @PaymentOption = 'PayNow' AND @AllowOnlinePayment = 0 THROW 51022, 'Online payment is not allowed for this hotel.', 1;
        IF @AllowPartialPayment = 0 AND @PaidAmount > 0 AND @PaidAmount < @GrandTotalAmount THROW 51023, 'Partial payment is not allowed for this hotel.', 1;
        IF @AdvancePaymentRequired = 1 AND @BookingStatus IN ('Confirmed', 'CheckedIn') AND @PaidAmount < @AdvanceRequiredAmount THROW 51024, 'Required advance payment has not been collected.', 1;
    END

    IF OBJECT_ID(N'dbo.RoomTypes', N'U') IS NOT NULL
       AND EXISTS
       (
            SELECT 1
            FROM @RoomLines rl
            LEFT JOIN dbo.RoomTypes rt ON rt.RoomTypeId = rl.RoomTypeId AND rt.HotelId = @HotelId AND rt.Status = 'Active' AND rt.IsActive = 1 AND rt.IsDeleted = 0
            WHERE rt.RoomTypeId IS NULL
       )
        THROW 51011, 'Room type is not active for the selected hotel.', 1;

    IF OBJECT_ID(N'dbo.RatePlans', N'U') IS NOT NULL
       AND EXISTS
       (
            SELECT 1
            FROM @RoomLines rl
            LEFT JOIN dbo.RatePlans rp ON rp.Id = rl.RatePlanId AND rp.HotelId = @HotelId AND rp.Status = 'Active' AND rp.IsDeleted = 0
            WHERE rp.Id IS NULL
       )
        THROW 51011, 'Rate plan is not active for the selected hotel.', 1;

    IF OBJECT_ID(N'dbo.RoomRateCalendars', N'U') IS NOT NULL
       AND EXISTS
       (
            SELECT 1
            FROM @RoomLines rl
            CROSS JOIN @StayedDates sd
            LEFT JOIN dbo.RoomRateCalendars rrc
                ON rrc.HotelId = @HotelId
               AND rrc.RoomTypeId = rl.RoomTypeId
               AND rrc.RatePlanId = rl.RatePlanId
               AND rrc.RateDate = sd.StayDate
               AND rrc.Status = 'Active'
               AND rrc.StopSell = 0
            WHERE rrc.Id IS NULL
       )
        THROW 51013, 'Rate calendar is missing or stopped for one or more stayed dates.', 1;

    IF OBJECT_ID(N'dbo.BookingSources', N'U') IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM dbo.BookingSources WHERE Id = @BookingSourceId AND Status = 'Active' AND IsDeleted = 0)
        THROW 51025, 'Booking source is invalid.', 1;

    IF @BookingType = 'Corporate' AND @CorporateCustomerId IS NULL THROW 51026, 'Corporate customer is required.', 1;
    IF @BookingType IN ('TravelAgent', 'OTA') AND @TravelAgentId IS NULL THROW 51027, 'Travel agent or OTA partner is required.', 1;
    IF @BookingType = 'OTA' AND NULLIF(LTRIM(RTRIM(@SourceReferenceNumber)), '') IS NULL THROW 51028, 'OTA source reference number is required.', 1;

    IF @CorporateCustomerId IS NOT NULL
       AND OBJECT_ID(N'dbo.CorporateCustomers', N'U') IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM dbo.CorporateCustomers WHERE Id = @CorporateCustomerId AND HotelId = @HotelId AND Status = 'Active' AND IsDeleted = 0)
        THROW 51026, 'Corporate customer is invalid.', 1;

    IF @TravelAgentId IS NOT NULL
       AND OBJECT_ID(N'dbo.TravelAgents', N'U') IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM dbo.TravelAgents WHERE Id = @TravelAgentId AND HotelId = @HotelId AND Status = 'Active' AND IsDeleted = 0)
        THROW 51027, 'Travel agent or OTA partner is invalid.', 1;

    IF NULLIF(LTRIM(RTRIM(@SourceReferenceNumber)), '') IS NOT NULL
       AND EXISTS
       (
            SELECT 1
            FROM dbo.Bookings WITH (UPDLOCK, HOLDLOCK)
            WHERE HotelId = @HotelId
              AND BookingSourceId = @BookingSourceId
              AND SourceReferenceNumber = @SourceReferenceNumber
              AND IsDeleted = 0
       )
        THROW 51029, 'A booking already exists for this source reference number.', 1;

    INSERT INTO @AssignedRooms
        (LineNumber, RoomId, RoomTypeId, PreviousOccupancyStatus, PreviousHousekeepingStatus,
         PreviousMaintenanceStatus, PreviousOperationalStatus, PreviousIsAvailableForBooking)
    SELECT rl.LineNumber,
           effective.EffectiveRoomId,
           rl.RoomTypeId,
           r.OccupancyStatus,
           r.HousekeepingStatus,
           r.MaintenanceStatus,
           r.OperationalStatus,
           r.IsAvailableForBooking
    FROM @RoomLines rl
    CROSS APPLY
    (
        SELECT EffectiveRoomId =
            CASE WHEN @UseAssignedRoomFallback = 1 THEN COALESCE(rl.RoomId, @AssignedRoomId) ELSE rl.RoomId END
    ) effective
    LEFT JOIN dbo.Rooms r WITH (UPDLOCK, HOLDLOCK)
        ON r.RoomId = effective.EffectiveRoomId
       AND r.HotelId = @HotelId
       AND r.IsDeleted = 0
    WHERE effective.EffectiveRoomId IS NOT NULL;

    IF @BookingStatus = 'CheckedIn'
       AND EXISTS
       (
            SELECT 1
            FROM @RoomLines rl
            CROSS APPLY
            (
                SELECT EffectiveRoomId =
                    CASE WHEN @UseAssignedRoomFallback = 1 THEN COALESCE(rl.RoomId, @AssignedRoomId) ELSE rl.RoomId END
            ) effective
            WHERE effective.EffectiveRoomId IS NULL
       )
        THROW 51032, 'A physical room is required for every walk-in check-in room line.', 1;

    IF EXISTS
       (
            SELECT RoomId
            FROM @AssignedRooms
            GROUP BY RoomId
            HAVING COUNT(*) > 1
       )
        THROW 51033, 'The same physical room cannot be assigned more than once.', 1;

    IF EXISTS (SELECT 1 FROM @AssignedRooms WHERE PreviousOperationalStatus IS NULL)
        THROW 51033, 'Selected room is not valid for this hotel and room type.', 1;

    IF EXISTS
       (
            SELECT 1
            FROM @AssignedRooms ar
            INNER JOIN dbo.Rooms r WITH (UPDLOCK, HOLDLOCK)
                ON r.RoomId = ar.RoomId
               AND r.HotelId = @HotelId
               AND r.IsDeleted = 0
            WHERE r.RoomTypeId <> ar.RoomTypeId
       )
        THROW 51033, 'Selected room is not valid for this hotel and room type.', 1;

    IF EXISTS
       (
            SELECT 1
            FROM @AssignedRooms
            WHERE PreviousOperationalStatus <> 'Active'
               OR PreviousOccupancyStatus <> 'Vacant'
               OR PreviousHousekeepingStatus NOT IN ('Clean', 'Inspected')
               OR PreviousMaintenanceStatus <> 'None'
               OR COALESCE(PreviousIsAvailableForBooking, 0) = 0
       )
        THROW 51033, 'Selected room is not physically assignable for walk-in check-in.', 1;

    IF OBJECT_ID(N'dbo.BookingRoomAssignments', N'U') IS NOT NULL
       AND EXISTS
       (
            SELECT 1
            FROM @AssignedRooms ar
            INNER JOIN dbo.BookingRoomAssignments bra WITH (UPDLOCK, HOLDLOCK)
                ON bra.RoomId = ar.RoomId
            WHERE bra.AssignmentStatus IN ('Active', 'Assigned', 'CheckedIn')
              AND COALESCE(bra.AssignedFromDate, @CheckIn) < @CheckOut
              AND COALESCE(bra.AssignedToDate, @CheckOut) > @CheckIn
       )
        THROW 51034, 'Selected room is already assigned for the selected stay.', 1;

    IF EXISTS
       (
            SELECT 1
            FROM @AssignedRooms ar
            INNER JOIN dbo.BookingRoomLines brl WITH (UPDLOCK, HOLDLOCK)
                ON brl.RoomId = ar.RoomId
            INNER JOIN dbo.Bookings b WITH (UPDLOCK, HOLDLOCK)
                ON b.BookingId = brl.BookingId
            WHERE brl.LineStatus = 'Active'
              AND b.BookingStatus IN ('Hold', 'Confirmed', 'CheckedIn')
              AND b.IsDeleted = 0
              AND b.CheckInDate < @CheckOut
              AND b.CheckOutDate > @CheckIn
       )
        THROW 51034, 'Selected room is already booked for the selected stay.', 1;

    IF @PromoCodeId IS NOT NULL
       AND OBJECT_ID(N'dbo.PromoCodes', N'U') IS NOT NULL
       AND NOT EXISTS
       (
            SELECT 1
            FROM dbo.PromoCodes
            WHERE Id = @PromoCodeId
              AND HotelId = @HotelId
              AND Status = 'Active'
              AND IsDeleted = 0
              AND @CheckIn >= CONVERT(DATE, ValidFrom)
              AND @CheckIn <= CONVERT(DATE, ValidTo)
       )
        THROW 51030, 'Promo code is invalid for the selected stay.', 1;

    IF EXISTS
       (
            SELECT 1
            FROM @DailyRates dr
            LEFT JOIN dbo.TaxProfiles tp
                ON tp.Id = dr.TaxProfileId
               AND tp.Status = 'Active'
               AND dr.StayDate >= tp.EffectiveFrom
               AND (tp.EffectiveTo IS NULL OR dr.StayDate <= tp.EffectiveTo)
            WHERE dr.TaxProfileId IS NOT NULL AND tp.Id IS NULL
       )
        THROW 51031, 'Tax profile is invalid for one or more daily rates.', 1;

    SET TRANSACTION ISOLATION LEVEL SERIALIZABLE;
    BEGIN TRY
        BEGIN TRANSACTION;

        DECLARE @RequiredInventory TABLE
        (
            RoomTypeId UNIQUEIDENTIFIER NOT NULL,
            InventoryDate DATE NOT NULL,
            RequiredRooms INT NOT NULL,
            PRIMARY KEY (RoomTypeId, InventoryDate)
        );

        INSERT INTO @RequiredInventory (RoomTypeId, InventoryDate, RequiredRooms)
        SELECT rl.RoomTypeId, sd.StayDate, SUM(rl.NumberOfRooms)
        FROM @RoomLines rl
        CROSS JOIN @StayedDates sd
        GROUP BY rl.RoomTypeId, sd.StayDate;

        IF @BookingStatus <> 'Draft'
        BEGIN
            IF EXISTS
            (
                SELECT 1
                FROM @RequiredInventory req
                LEFT JOIN dbo.RoomInventories ri WITH (UPDLOCK, HOLDLOCK)
                    ON ri.HotelId = @HotelId
                   AND ri.RoomTypeId = req.RoomTypeId
                   AND ri.InventoryDate = req.InventoryDate
                WHERE ri.Id IS NULL
                   OR ri.StopSell = 1
                   OR ri.Status <> 'Active'
                   OR (ri.TotalRooms - ri.BookedRooms - ri.BlockedRooms) < req.RequiredRooms
            )
                THROW 51000, 'Inventory is no longer available for the selected stay.', 1;
        END

        SELECT TOP (1)
            @SequenceId = Id,
            @SequenceCurrent = CurrentNumber + 1,
            @SequencePrefix = ISNULL(Prefix, 'BK-'),
            @SequenceSuffix = ISNULL(Suffix, ''),
            @NumberLength = ISNULL(NumberLength, 6)
        FROM dbo.HotelNumberSequences WITH (UPDLOCK, HOLDLOCK)
        WHERE HotelId = @HotelId AND SequenceType IN ('Booking','BOOKING','Reservation') AND Status = 'Active'
        ORDER BY CASE SequenceType WHEN 'Booking' THEN 0 WHEN 'BOOKING' THEN 1 ELSE 2 END;

        IF @SequenceId IS NULL THROW 51003, 'Booking number sequence is not configured.', 1;

        UPDATE dbo.HotelNumberSequences WITH (UPDLOCK, HOLDLOCK)
        SET CurrentNumber = @SequenceCurrent,
            LastResetDate = COALESCE(LastResetDate, CONVERT(DATE, @NowUtc)),
            ModifiedBy = @ActorUserId,
            ModifiedOnUtc = @NowUtc
        WHERE Id = @SequenceId;

        SET @BookingNumber = CONCAT(@SequencePrefix, RIGHT(REPLICATE('0', @NumberLength) + CONVERT(NVARCHAR(30), @SequenceCurrent), @NumberLength), @SequenceSuffix);

        IF @CustomerId IS NULL
        BEGIN
            SELECT TOP (1) @CustomerId = CustomerId
            FROM dbo.Customers WITH (UPDLOCK, HOLDLOCK)
            WHERE OwnerId = @OwnerId
              AND IsDeleted = 0
              AND (
                    (NULLIF(@CustomerMobileNumber, '') IS NOT NULL AND MobileNumber = @CustomerMobileNumber)
                 OR (NULLIF(@CustomerPhone, '') IS NOT NULL AND Phone = @CustomerPhone)
                 OR (NULLIF(@CustomerEmail, '') IS NOT NULL AND Email = @CustomerEmail)
              )
            ORDER BY CreatedOnUtc DESC;
        END

        IF @CustomerId IS NULL
        BEGIN
            SET @CustomerId = NEWID();

            INSERT INTO dbo.Customers
                (CustomerId, HotelId, OwnerId, CustomerTypeId, LinkedUserId, CustomerCode,
                 FirstName, LastName, CompanyName, MobileNumber, Phone, Email, IdProofType, IdProofNumber,
                 TaxRegistrationNumber, BillingName, BillingAddress, IsVip, IsBlacklisted,
                 Status, CreatedBy, CreatedOnUtc, IsDeleted)
            VALUES
                (@CustomerId, @HotelId, @OwnerId, @CustomerTypeId, @LinkedUserId, @CustomerCode,
                 COALESCE(NULLIF(@CustomerFirstName, ''), 'Guest'), @CustomerLastName, @CustomerCompanyName,
                 COALESCE(NULLIF(@CustomerMobileNumber, ''), @CustomerPhone, 'UNKNOWN'), @CustomerPhone, @CustomerEmail,
                 @CustomerIdProofType, @CustomerIdProofNumber, @CustomerTaxRegistrationNumber,
                 @CustomerBillingName, @CustomerBillingAddress, @CustomerIsVip, 0,
                 'Active', @ActorUserId, @NowUtc, 0);
        END

        INSERT INTO dbo.Bookings
            (BookingId, HotelId, UserId, CustomerId, PrimaryGuestId, BookingNumber,
             BookingType, BookingSourceId, CorporateCustomerId, TravelAgentId, SourceReferenceNumber,
             CheckInDate, CheckOutDate, BookingStatus, Adults, Children, Infants, TotalRooms,
             BaseAmount, GstAmount, TotalAmount, CurrencyCode, RoomCharges, ExtraAdultAmount, ExtraChildAmount,
             ExtraBedAmount, DiscountAmount, TaxAmount, GrandTotalAmount, SubTotalAmount, AdvanceRequiredAmount,
             AmountPaid, PaidAmount, BalanceAmount, RefundDueAmount, PromoCodeId, PromoCode,
             CancellationPolicyId, NoShowPolicyId, ExpectedArrivalTime, SpecialRequest, PaymentOption,
             PaymentStatus, HoldExpiresOnUtc, ConfirmedOnUtc, CheckedInOnUtc, Remarks,
             CreatedAt, CreatedBy, CreatedOnUtc, IsDeleted)
        VALUES
            (@BookingId, @HotelId, COALESCE(@ActorUserId, @CustomerId), @CustomerId, NULL, @BookingNumber,
             @BookingType, @BookingSourceId, @CorporateCustomerId, @TravelAgentId, @SourceReferenceNumber,
             @CheckIn, @CheckOut, @BookingStatus, @Adults, @Children, @Infants, @TotalRooms,
             @SubTotalAmount, @TaxAmount, @GrandTotalAmount, @CurrencyCode, @RoomCharges, @ExtraAdultAmount, @ExtraChildAmount,
             @ExtraBedAmount, @DiscountAmount, @TaxAmount, @GrandTotalAmount, @SubTotalAmount, @AdvanceRequiredAmount,
             @PaidAmount, @PaidAmount, @EffectiveBalanceAmount, 0, @PromoCodeId, @PromoCode,
             @CancellationPolicyId, @NoShowPolicyId, @ExpectedArrivalTime, COALESCE(@SpecialRequest, @SpecialRequests), @PaymentOption,
             @PaymentStatus, CASE WHEN @BookingStatus = 'Hold' THEN @HoldExpiresOnUtc ELSE NULL END,
             CASE WHEN @BookingStatus IN ('Confirmed', 'CheckedIn') THEN @NowUtc ELSE NULL END,
             CASE WHEN @BookingStatus = 'CheckedIn' THEN @NowUtc ELSE NULL END,
             @Remarks, @NowUtc, @ActorUserId, @NowUtc, 0);

        DECLARE @LineMap TABLE (LineNumber INT NOT NULL PRIMARY KEY, BookingRoomLineId UNIQUEIDENTIFIER NOT NULL);
        INSERT INTO @LineMap (LineNumber, BookingRoomLineId)
        SELECT LineNumber, NEWID()
        FROM @RoomLines;

        INSERT INTO dbo.BookingRoomLines
            (BookingRoomLineId, Id, BookingId, HotelId, LineNumber, RoomTypeId, RatePlanId,
             RoomTypeNameSnapshot, RatePlanNameSnapshot, RoomId, Rooms, NumberOfRooms, Adults, Children,
             ExtraBeds, ExtraBedRequired, ExtraBedCount, RoomPreference,
             BaseAmount, ExtraAdultAmount, ExtraChildAmount, ExtraBedAmount, DiscountAmount, TaxAmount,
             LineTotalAmount, LineStatus, CreatedBy, CreatedOnUtc)
        SELECT lm.BookingRoomLineId, lm.BookingRoomLineId, @BookingId, @HotelId, rl.LineNumber, rl.RoomTypeId, rl.RatePlanId,
               rl.RoomTypeNameSnapshot, rl.RatePlanNameSnapshot, effective.EffectiveRoomId, rl.NumberOfRooms, rl.NumberOfRooms, rl.Adults, rl.Children,
               rl.ExtraBedCount, rl.ExtraBedRequired, rl.ExtraBedCount, rl.RoomPreference,
               rl.BaseAmount, rl.ExtraAdultAmount, rl.ExtraChildAmount, rl.ExtraBedAmount, rl.DiscountAmount, rl.TaxAmount,
               rl.LineTotalAmount, 'Active', @ActorUserId, @NowUtc
        FROM @RoomLines rl
        CROSS APPLY
        (
            SELECT EffectiveRoomId =
                CASE WHEN @UseAssignedRoomFallback = 1 THEN COALESCE(rl.RoomId, @AssignedRoomId) ELSE rl.RoomId END
        ) effective
        INNER JOIN @LineMap lm ON lm.LineNumber = rl.LineNumber;

        INSERT INTO dbo.BookingDailyRates
            (BookingDailyRateId, Id, BookingId, BookingRoomLineId, RateDate, StayDate,
             BaseRate, RoomCharge, RoomRate, ExtraAdultAmount, ExtraChildAmount, ExtraBedAmount,
             ExtraAdultRate, ExtraChildRate, ExtraBedRate, DiscountAmount, TaxProfileId,
             TaxPercentage, TaxAmount, TotalAmount, CreatedOnUtc)
        SELECT NEWID(), NEWID(), @BookingId, lm.BookingRoomLineId, dr.StayDate, dr.StayDate,
               dr.RoomRate, dr.RoomRate, dr.RoomRate, dr.ExtraAdultRate, dr.ExtraChildRate, dr.ExtraBedRate,
               dr.ExtraAdultRate, dr.ExtraChildRate, dr.ExtraBedRate, dr.DiscountAmount, dr.TaxProfileId,
               dr.TaxPercentage, dr.TaxAmount, dr.TotalAmount, @NowUtc
        FROM @DailyRates dr
        INNER JOIN @LineMap lm ON lm.LineNumber = dr.LineNumber
        WHERE dr.StayDate >= @CheckIn AND dr.StayDate < @CheckOut;

        DECLARE @GuestMap TABLE
        (
            GuestInputId INT NOT NULL PRIMARY KEY,
            GuestId UNIQUEIDENTIFIER NOT NULL,
            RoomLineNumber INT NULL,
            IsPrimaryGuest BIT NOT NULL
        );

        INSERT INTO @GuestMap (GuestInputId, GuestId, RoomLineNumber, IsPrimaryGuest)
        SELECT GuestInputId, COALESCE(GuestId, NEWID()), RoomLineNumber, IsPrimaryGuest
        FROM @Guests;

        INSERT INTO dbo.Guests
            (GuestId, HotelId, OwnerId, GuestCategoryId, FirstName, LastName, Age, Gender, DateOfBirth,
             Phone, MobileNumber, Email, IdProofType, IdProofNumber, Nationality, AddressLine, City,
             State, Country, PostalCode, IsVip, IsBlacklisted, Preferences, Remarks,
             Status, CreatedBy, CreatedOnUtc, IsDeleted)
        SELECT gm.GuestId, @HotelId, @OwnerId, g.GuestCategoryId, g.FirstName, g.LastName, g.AgeAtCheckIn, g.Gender, g.DateOfBirth,
               g.MobileNumber, g.MobileNumber, g.Email, NULL, NULL, g.Nationality, g.AddressLine, g.City,
               g.State, g.Country, g.PostalCode, g.IsVip, 0, g.Preferences, g.Remarks,
               'Active', @ActorUserId, @NowUtc, 0
        FROM @Guests g
        INNER JOIN @GuestMap gm ON gm.GuestInputId = g.GuestInputId
        WHERE NOT EXISTS (SELECT 1 FROM dbo.Guests existing WITH (UPDLOCK, HOLDLOCK) WHERE existing.GuestId = gm.GuestId);

        INSERT INTO dbo.GuestDocuments
            (Id, GuestId, DocumentTypeId, DocumentNumber, IssuingCountry, IssueDate, ExpiryDate,
             FileName, FileUrl, FileStoragePath, IsVerified, VerifiedBy, VerifiedOnUtc,
             Status, CreatedBy, CreatedOnUtc, IsDeleted)
        SELECT NEWID(), COALESCE(gm.GuestId, gd.GuestId), gd.DocumentTypeId, gd.DocumentNumber, gd.IssuingCountry, gd.IssueDate, gd.ExpiryDate,
               gd.FileName, gd.FileUrl, gd.FileStoragePath, gd.IsVerified, gd.VerifiedBy, gd.VerifiedOnUtc,
               'Active', @ActorUserId, @NowUtc, 0
        FROM @GuestDocuments gd
        LEFT JOIN @GuestMap gm ON gm.GuestInputId = gd.GuestInputId
        WHERE COALESCE(gm.GuestId, gd.GuestId) IS NOT NULL;

        INSERT INTO dbo.BookingGuests
            (BookingGuestId, Id, BookingId, BookingRoomLineId, GuestId, GuestTypeId,
             IsPrimary, IsPrimaryGuest, IsBooker, IsPayer, AgeAtCheckIn, IdentityVerified,
             Status, CreatedBy, CreatedOnUtc)
        SELECT NEWID(), NEWID(), @BookingId, lm.BookingRoomLineId, gm.GuestId, g.GuestTypeId,
               g.IsPrimaryGuest, g.IsPrimaryGuest, g.IsBooker, g.IsPayer, g.AgeAtCheckIn, g.IdentityVerified,
               'Active', @ActorUserId, @NowUtc
        FROM @Guests g
        INNER JOIN @GuestMap gm ON gm.GuestInputId = g.GuestInputId
        LEFT JOIN @LineMap lm ON lm.LineNumber = COALESCE(g.RoomLineNumber, 1);

        SELECT TOP (1) @PrimaryGuestId = GuestId
        FROM @GuestMap
        WHERE IsPrimaryGuest = 1;

        UPDATE dbo.Bookings
        SET PrimaryGuestId = @PrimaryGuestId
        WHERE BookingId = @BookingId;

        IF EXISTS (SELECT 1 FROM @AssignedRooms) AND @BookingStatus IN ('Confirmed', 'CheckedIn')
        BEGIN
            SET @AssignedGuestId = @PrimaryGuestId;
            SET @AssignmentStatus = CASE WHEN @BookingStatus = 'CheckedIn' THEN 'CheckedIn' ELSE 'Assigned' END;

            IF OBJECT_ID(N'dbo.BookingRoomAssignments', N'U') IS NOT NULL
            BEGIN
                INSERT INTO dbo.BookingRoomAssignments
                    (Id, BookingId, BookingRoomLineId, HotelId, RoomId, GuestId,
                     AssignedFromDate, AssignedToDate, AssignmentStatus, AssignedOnUtc, AssignedBy,
                     Remarks, CreatedBy, CreatedOnUtc)
                SELECT NEWID(), @BookingId, lm.BookingRoomLineId, @HotelId, ar.RoomId, @AssignedGuestId,
                       @CheckIn, @CheckOut, @AssignmentStatus, @NowUtc, @ActorUserId,
                       CASE WHEN @BookingStatus = 'CheckedIn' THEN 'Walk-in checked in' ELSE 'Walk-in room assigned' END,
                       @ActorUserId, @NowUtc
                FROM @AssignedRooms ar
                INNER JOIN @LineMap lm ON lm.LineNumber = ar.LineNumber;
            END

            IF @BookingStatus = 'CheckedIn' AND OBJECT_ID(N'dbo.Rooms', N'U') IS NOT NULL
            BEGIN
                UPDATE r
                SET r.OccupancyStatus = 'Occupied',
                    r.ModifiedBy = @ActorUserId,
                    r.ModifiedOnUtc = @NowUtc
                FROM dbo.Rooms r WITH (UPDLOCK, HOLDLOCK)
                INNER JOIN @AssignedRooms ar
                    ON ar.RoomId = r.RoomId
                WHERE r.HotelId = @HotelId
                  AND r.OccupancyStatus = ar.PreviousOccupancyStatus
                  AND r.HousekeepingStatus = ar.PreviousHousekeepingStatus
                  AND r.MaintenanceStatus = ar.PreviousMaintenanceStatus
                  AND r.OperationalStatus = ar.PreviousOperationalStatus
                  AND r.IsAvailableForBooking = ar.PreviousIsAvailableForBooking
                  AND r.IsDeleted = 0;

                IF @@ROWCOUNT <> (SELECT COUNT(*) FROM @AssignedRooms)
                    THROW 51034, 'Selected room status changed before check-in could be completed.', 1;

                IF OBJECT_ID(N'dbo.RoomStatusHistory', N'U') IS NOT NULL
                BEGIN
                    INSERT INTO dbo.RoomStatusHistory
                        (Id, RoomId, PreviousOccupancyStatus, NewOccupancyStatus,
                         PreviousHousekeepingStatus, NewHousekeepingStatus,
                         PreviousMaintenanceStatus, NewMaintenanceStatus,
                         PreviousOperationalStatus, NewOperationalStatus,
                         PreviousIsAvailableForBooking, NewIsAvailableForBooking,
                         EffectiveFrom, EffectiveTo, Reason, OverrideAllowed, CreatedBy, CreatedOnUtc, CorrelationId)
                    SELECT NEWID(), ar.RoomId, ar.PreviousOccupancyStatus, 'Occupied',
                           ar.PreviousHousekeepingStatus, ar.PreviousHousekeepingStatus,
                           ar.PreviousMaintenanceStatus, ar.PreviousMaintenanceStatus,
                           ar.PreviousOperationalStatus, ar.PreviousOperationalStatus,
                           ar.PreviousIsAvailableForBooking, ar.PreviousIsAvailableForBooking,
                           @CheckIn, @CheckOut, 'Walk-in check-in', 0, @ActorUserId, @NowUtc, CONVERT(NVARCHAR(50), @BookingId)
                    FROM @AssignedRooms ar;
                END
            END
        END

        INSERT INTO dbo.BookingPayments
            (BookingPaymentId, Id, BookingId, HotelId, PaymentMethodId, PaymentType, PaymentDirection,
             PaymentStatus, Amount, PaymentAmount, CurrencyCode, PaymentMode, ReceiptNumber,
             TransactionReference, GatewayTransactionId, PaidOnUtc, Remarks, CreatedBy, CreatedOnUtc)
        SELECT NEWID(), NEWID(), @BookingId, @HotelId, p.PaymentMethodId, p.PaymentType, p.PaymentDirection,
               CASE WHEN p.PaymentStatus IN ('Paid', 'Partial', 'PartiallyPaid', 'Success') THEN 'Success'
                    WHEN p.PaymentStatus IN ('Unpaid', 'Pending') THEN 'Pending'
                    ELSE p.PaymentStatus END,
               p.PaymentAmount, p.PaymentAmount, p.CurrencyCode, p.PaymentMode, p.ReceiptNumber,
               p.TransactionReference, p.GatewayTransactionId, COALESCE(p.PaidOnUtc, @NowUtc), p.Remarks, @ActorUserId, @NowUtc
        FROM @Payments p
        WHERE p.PaymentAmount > 0;

        IF @BookingStatus <> 'Draft'
        BEGIN
            UPDATE ri WITH (UPDLOCK, HOLDLOCK)
            SET BookedRooms = ri.BookedRooms + req.RequiredRooms,
                ModifiedBy = @ActorUserId,
                ModifiedOnUtc = @NowUtc
            FROM dbo.RoomInventories ri
            INNER JOIN @RequiredInventory req
                ON req.RoomTypeId = ri.RoomTypeId
               AND req.InventoryDate = ri.InventoryDate
            WHERE ri.HotelId = @HotelId
              AND ri.InventoryDate >= @CheckIn
              AND ri.InventoryDate < @CheckOut;

            IF @@ROWCOUNT <> (SELECT COUNT(*) FROM @RequiredInventory)
                THROW 51002, 'Failed to reserve all requested inventory dates.', 1;
        END

        INSERT INTO dbo.BookingStatusHistories
            (BookingStatusHistoryId, Id, BookingId, FromStatus, ToStatus, ChangedOnUtc, ChangedBy, Remarks, Reason, SourceAction)
        VALUES
            (NEWID(), NEWID(), @BookingId, NULL, @BookingStatus, @NowUtc, @ActorUserId,
             COALESCE(@Remarks, 'Reservation created'), 'Reservation created', @BookingAction);

        SET @CreatedBookingId = @BookingId;
        SET @CustomerIdOut = @CustomerId;
        SET @PrimaryGuestIdOut = @PrimaryGuestId;
        SET @BookingStatusOut = @BookingStatus;
        SET @PaymentStatusOut = @PaymentStatus;
        SET @PaidAmountOut = @PaidAmount;
        SET @BalanceAmountOut = @EffectiveBalanceAmount;

        COMMIT;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0 ROLLBACK;
        THROW;
    END CATCH
END
GO
