CREATE OR ALTER PROCEDURE dbo.sp_Reviews_Reviews_ExistsForBooking
    @BookingId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    SELECT CAST(CASE WHEN EXISTS
    (
        SELECT 1
        FROM dbo.Reviews
        WHERE BookingId = @BookingId
    ) THEN 1 ELSE 0 END AS BIT) AS ExistsForBooking;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_Reviews_Reviews_Create
    @ReviewId UNIQUEIDENTIFIER,
    @BookingId UNIQUEIDENTIFIER,
    @HotelId UNIQUEIDENTIFIER,
    @UserId UNIQUEIDENTIFIER,
    @Rating TINYINT,
    @Comment NVARCHAR(MAX) = NULL,
    @CreatedAt DATETIME2(7) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF @ReviewId IS NULL OR @ReviewId = '00000000-0000-0000-0000-000000000000'
        SET @ReviewId = NEWID();

    INSERT INTO dbo.Reviews
    (
        ReviewId,
        BookingId,
        HotelId,
        UserId,
        Rating,
        Comment,
        CreatedAt
    )
    VALUES
    (
        @ReviewId,
        @BookingId,
        @HotelId,
        @UserId,
        @Rating,
        @Comment,
        COALESCE(@CreatedAt, SYSUTCDATETIME())
    );
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_Reviews_Reviews_ListByHotel
    @HotelId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        ReviewId,
        BookingId,
        HotelId,
        UserId,
        Rating,
        Comment,
        CreatedAt
    FROM dbo.Reviews
    WHERE HotelId = @HotelId
    ORDER BY CreatedAt DESC;

    SELECT DISTINCT
        u.UserId,
        u.FirstName,
        u.LastName,
        u.Email,
        u.PasswordHash,
        u.Phone,
        u.IsActive,
        u.CreatedOnUtc AS CreatedAt
    FROM dbo.Reviews r
    INNER JOIN dbo.Users u ON u.UserId = r.UserId
    WHERE r.HotelId = @HotelId
      AND ISNULL(u.IsDeleted, 0) = 0;
END;
GO
