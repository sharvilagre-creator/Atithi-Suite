CREATE OR ALTER PROCEDURE dbo.sp_Payments_BookingPayments_RecordAndUpdateStatus
    @PaymentId UNIQUEIDENTIFIER,
    @BookingId UNIQUEIDENTIFIER,
    @Provider NVARCHAR(100) = NULL,
    @TransactionId NVARCHAR(150) = NULL,
    @Amount DECIMAL(18, 2),
    @Status NVARCHAR(30),
    @PaidAt DATETIME2(7) = NULL,
    @BookingStatus NVARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @PaymentId IS NULL OR @PaymentId = '00000000-0000-0000-0000-000000000000'
        SET @PaymentId = NEWID();

    BEGIN TRANSACTION;

    INSERT INTO dbo.Payments (PaymentId, BookingId, Provider, TransactionId, Amount, Status, PaidAt)
    VALUES (@PaymentId, @BookingId, @Provider, @TransactionId, @Amount, @Status, @PaidAt);

    UPDATE dbo.Bookings
    SET BookingStatus = @BookingStatus
    WHERE BookingId = @BookingId;

    COMMIT TRANSACTION;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_Payments_BookingPayments_RecordCancelAndReleaseInventory
    @PaymentId UNIQUEIDENTIFIER,
    @BookingId UNIQUEIDENTIFIER,
    @Provider NVARCHAR(100) = NULL,
    @TransactionId NVARCHAR(150) = NULL,
    @Amount DECIMAL(18, 2),
    @Status NVARCHAR(30),
    @PaidAt DATETIME2(7) = NULL,
    @BookingStatus NVARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @PaymentId IS NULL OR @PaymentId = '00000000-0000-0000-0000-000000000000'
        SET @PaymentId = NEWID();

    BEGIN TRANSACTION;

    INSERT INTO dbo.Payments (PaymentId, BookingId, Provider, TransactionId, Amount, Status, PaidAt)
    VALUES (@PaymentId, @BookingId, @Provider, @TransactionId, @Amount, @Status, @PaidAt);

    UPDATE dbo.Bookings
    SET BookingStatus = @BookingStatus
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
