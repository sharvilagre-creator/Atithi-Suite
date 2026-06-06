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

    UPDATE ra
    SET IsBooked = 0
    FROM dbo.RoomAvailability ra
    INNER JOIN dbo.BookingRooms br ON br.RoomId = ra.RoomId
    INNER JOIN dbo.Bookings b ON b.BookingId = br.BookingId
    WHERE b.BookingId = @BookingId
      AND ra.[Date] >= b.CheckInDate
      AND ra.[Date] < b.CheckOutDate;

    COMMIT TRANSACTION;
END;
GO
