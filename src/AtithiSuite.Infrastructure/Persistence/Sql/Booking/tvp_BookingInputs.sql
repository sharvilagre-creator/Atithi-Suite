/*
    Company-standard TVPs for dbo.sp_CreateBooking.

    SQL Server table types cannot be altered in place. On an existing database
    that already has the legacy type definitions, deploy by dropping dependent
    procedures, dropping the old types, creating these types, then recreating
    dbo.sp_CreateBooking.
*/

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
