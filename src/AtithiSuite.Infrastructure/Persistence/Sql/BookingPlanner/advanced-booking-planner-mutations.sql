SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

IF OBJECT_ID(N'dbo.BookingPlannerActionLogs', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.BookingPlannerActionLogs
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_BookingPlannerActionLogs_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NOT NULL,
        BookingId UNIQUEIDENTIFIER NULL,
        RoomId UNIQUEIDENTIFIER NULL,
        ActionType NVARCHAR(50) NOT NULL,
        OldValueJson NVARCHAR(MAX) NULL,
        NewValueJson NVARCHAR(MAX) NULL,
        Reason NVARCHAR(500) NULL,
        PerformedBy UNIQUEIDENTIFIER NULL,
        PerformedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_BookingPlannerActionLogs_PerformedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_BookingPlannerActionLogs PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_BookingPlannerActionLogs_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT FK_BookingPlannerActionLogs_Bookings FOREIGN KEY (BookingId) REFERENCES dbo.Bookings (BookingId),
        CONSTRAINT FK_BookingPlannerActionLogs_Rooms FOREIGN KEY (RoomId) REFERENCES dbo.Rooms (RoomId),
        CONSTRAINT FK_BookingPlannerActionLogs_Users FOREIGN KEY (PerformedBy) REFERENCES dbo.Users (UserId),
        CONSTRAINT CK_BookingPlannerActionLogs_ActionType CHECK
        (
            ActionType IN
            (
                N'DragMove',
                N'Resize',
                N'DirectCreateBooking',
                N'DirectBlockRoom',
                N'DirectMaintenanceRequest',
                N'SplitRoom',
                N'MergeRoom',
                N'ConflictOverride'
            )
        )
    );
END
GO

IF OBJECT_ID(N'dbo.BookingPlannerActionLogs', N'U') IS NOT NULL
BEGIN
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BookingPlannerActionLogs_Hotel_Date' AND object_id = OBJECT_ID(N'dbo.BookingPlannerActionLogs'))
        CREATE INDEX IX_BookingPlannerActionLogs_Hotel_Date ON dbo.BookingPlannerActionLogs (HotelId, PerformedOnUtc);

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BookingPlannerActionLogs_Booking' AND object_id = OBJECT_ID(N'dbo.BookingPlannerActionLogs'))
        CREATE INDEX IX_BookingPlannerActionLogs_Booking ON dbo.BookingPlannerActionLogs (BookingId, PerformedOnUtc);
END
GO

IF OBJECT_ID(N'dbo.BookingRoomAssignments', N'U') IS NOT NULL
BEGIN
    IF COL_LENGTH(N'dbo.BookingRoomAssignments', N'ParentAssignmentId') IS NULL
        ALTER TABLE dbo.BookingRoomAssignments ADD ParentAssignmentId UNIQUEIDENTIFIER NULL;

    IF COL_LENGTH(N'dbo.BookingRoomAssignments', N'SplitGroupId') IS NULL
        ALTER TABLE dbo.BookingRoomAssignments ADD SplitGroupId UNIQUEIDENTIFIER NULL;

    IF COL_LENGTH(N'dbo.BookingRoomAssignments', N'SegmentNumber') IS NULL
        ALTER TABLE dbo.BookingRoomAssignments ADD SegmentNumber INT NULL;

    IF COL_LENGTH(N'dbo.BookingRoomAssignments', N'IsSplitSegment') IS NULL
        ALTER TABLE dbo.BookingRoomAssignments ADD IsSplitSegment BIT NOT NULL CONSTRAINT DF_BookingRoomAssignments_IsSplitSegment DEFAULT 0;

    IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_BookingRoomAssignments_ParentAssignment')
        ALTER TABLE dbo.BookingRoomAssignments WITH NOCHECK
        ADD CONSTRAINT FK_BookingRoomAssignments_ParentAssignment
        FOREIGN KEY (ParentAssignmentId) REFERENCES dbo.BookingRoomAssignments (Id);

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BookingRoomAssignments_SplitGroup' AND object_id = OBJECT_ID(N'dbo.BookingRoomAssignments'))
        CREATE INDEX IX_BookingRoomAssignments_SplitGroup ON dbo.BookingRoomAssignments (SplitGroupId, SegmentNumber);
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_BookingPlanner_MovePreview
    @BookingId UNIQUEIDENTIFIER,
    @RoomAssignmentId UNIQUEIDENTIFIER,
    @FromRoomId UNIQUEIDENTIFIER,
    @ToRoomId UNIQUEIDENTIFIER,
    @OldCheckInDate DATE,
    @OldCheckoutDate DATE,
    @NewCheckInDate DATE,
    @NewCheckoutDate DATE,
    @BookingRowVersion VARBINARY(8),
    @ActorId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Warnings TABLE (Message NVARCHAR(500) NOT NULL);
    DECLARE @Errors TABLE (Message NVARCHAR(500) NOT NULL);
    DECLARE @BookingStatus NVARCHAR(30);
    DECLARE @HotelId UNIQUEIDENTIFIER;
    DECLARE @OldTotal DECIMAL(18,2) = 0;
    DECLARE @PaidAmount DECIMAL(18,2) = 0;
    DECLARE @OldRoomTypeId UNIQUEIDENTIFIER;
    DECLARE @NewRoomTypeId UNIQUEIDENTIFIER;
    DECLARE @CurrentRowVersion VARBINARY(8);
    DECLARE @MinimumBookingNights INT = 1;
    DECLARE @MaximumBookingNights INT = NULL;

    SELECT
        @HotelId = b.HotelId,
        @BookingStatus = b.BookingStatus,
        @OldTotal = COALESCE(b.GrandTotalAmount, b.TotalAmount, 0),
        @PaidAmount = COALESCE(b.PaidAmount, b.AmountPaid, 0),
        @CurrentRowVersion = b.RowVersion
    FROM dbo.Bookings b
    WHERE b.BookingId = @BookingId;

    SELECT @OldRoomTypeId = r.RoomTypeId
    FROM dbo.Rooms r
    WHERE r.RoomId = @FromRoomId;

    SELECT @NewRoomTypeId = r.RoomTypeId
    FROM dbo.Rooms r
    WHERE r.RoomId = @ToRoomId;

    IF @BookingStatus IS NULL INSERT INTO @Errors VALUES (N'Booking was not found.');
    IF @CurrentRowVersion IS NOT NULL AND @BookingRowVersion IS NOT NULL AND @CurrentRowVersion <> @BookingRowVersion INSERT INTO @Errors VALUES (N'Booking was changed by another user. Refresh the room rack and try again.');
    IF @NewCheckoutDate <= @NewCheckInDate INSERT INTO @Errors VALUES (N'Checkout date must be after check-in date.');
    IF @BookingStatus IN (N'Cancelled', N'NoShow', N'CheckedOut', N'Expired', N'Failed') INSERT INTO @Errors VALUES (N'Booking status does not allow planner movement.');
    IF @BookingStatus = N'CheckedIn' AND (@OldCheckInDate <> @NewCheckInDate OR @OldCheckoutDate <> @NewCheckoutDate) INSERT INTO @Errors VALUES (N'Checked-in date changes must use the stay modification or checkout workflow.');

    IF NOT EXISTS
    (
        SELECT 1
        FROM dbo.BookingRoomAssignments a
        WHERE a.Id = @RoomAssignmentId
          AND a.BookingId = @BookingId
          AND a.RoomId = @FromRoomId
          AND a.AssignmentStatus IN (N'Active', N'Assigned', N'CheckedIn')
    )
        INSERT INTO @Errors VALUES (N'Current room assignment was not found.');

    IF NOT EXISTS
    (
        SELECT 1
        FROM dbo.Rooms r
        WHERE r.RoomId = @ToRoomId
          AND ISNULL(r.OperationalStatus, N'Active') = N'Active'
          AND ISNULL(r.HousekeepingStatus, N'Clean') IN (N'Clean', N'Inspected')
          AND ISNULL(r.MaintenanceStatus, N'None') = N'None'
          AND ISNULL(r.IsAvailableForBooking, 0) = 1
    )
        INSERT INTO @Errors VALUES (N'Target room is not ready for booking assignment.');

    IF EXISTS
    (
        SELECT 1
        FROM dbo.BookingRoomAssignments a WITH (UPDLOCK, HOLDLOCK)
        WHERE a.RoomId = @ToRoomId
          AND a.Id <> @RoomAssignmentId
          AND a.AssignmentStatus IN (N'Active', N'Assigned', N'CheckedIn')
          AND a.AssignedFromDate < @NewCheckoutDate
          AND a.AssignedToDate > @NewCheckInDate
    )
        INSERT INTO @Errors VALUES (N'Room is already assigned for the selected dates.');

    IF @OldRoomTypeId IS NOT NULL AND @NewRoomTypeId IS NOT NULL AND @OldRoomTypeId <> @NewRoomTypeId
        INSERT INTO @Warnings VALUES (N'Room type change requires rate and inventory recalculation.');

    DECLARE @OldNights INT = DATEDIFF(DAY, @OldCheckInDate, @OldCheckoutDate);
    DECLARE @NewNights INT = DATEDIFF(DAY, @NewCheckInDate, @NewCheckoutDate);
    DECLARE @Nightly DECIMAL(18,2) = CASE WHEN @OldNights > 0 THEN @OldTotal / @OldNights ELSE @OldTotal END;
    DECLARE @NewTotal DECIMAL(18,2) = CASE WHEN @OldCheckInDate <> @NewCheckInDate OR @OldCheckoutDate <> @NewCheckoutDate THEN @Nightly * @NewNights ELSE @OldTotal END;

    IF OBJECT_ID(N'dbo.HotelOperationalSettings', N'U') IS NOT NULL
    BEGIN
        SELECT TOP (1)
            @MinimumBookingNights = COALESCE(NULLIF(MinimumBookingNights, 0), 1),
            @MaximumBookingNights = MaximumBookingNights
        FROM dbo.HotelOperationalSettings
        WHERE HotelId = @HotelId AND Status = N'Active'
        ORDER BY CreatedOnUtc DESC;

        IF @NewNights < @MinimumBookingNights INSERT INTO @Errors VALUES (N'Stay does not satisfy hotel minimum booking nights.');
        IF @MaximumBookingNights IS NOT NULL AND @NewNights > @MaximumBookingNights INSERT INTO @Errors VALUES (N'Stay exceeds hotel maximum booking nights.');
    END

    IF @NewTotal > @OldTotal INSERT INTO @Warnings VALUES (N'Price will increase after date movement.');
    IF @NewTotal < @OldTotal INSERT INTO @Warnings VALUES (N'Price will decrease after date movement.');

    SELECT
        CASE WHEN EXISTS (SELECT 1 FROM @Errors) THEN CAST(0 AS BIT) ELSE CAST(1 AS BIT) END AS CanMove,
        CAST(1 AS BIT) AS RequiresConfirmation,
        CASE WHEN @OldRoomTypeId <> @NewRoomTypeId THEN CAST(1 AS BIT) ELSE CAST(0 AS BIT) END AS RequiresManagerApproval,
        CASE
            WHEN @FromRoomId <> @ToRoomId AND (@OldCheckInDate <> @NewCheckInDate OR @OldCheckoutDate <> @NewCheckoutDate) THEN N'RoomAndDateChange'
            WHEN @FromRoomId <> @ToRoomId THEN N'RoomChange'
            ELSE N'DateChange'
        END AS MovementType,
        @OldTotal AS OldTotalAmount,
        @NewTotal AS NewTotalAmount,
        @NewTotal - @OldTotal AS DifferenceAmount,
        CASE WHEN @NewTotal > @OldTotal THEN N'BalanceIncreased' WHEN @NewTotal < @OldTotal THEN N'RefundMayBeDue' ELSE N'NoChange' END AS PaymentImpact,
        CASE WHEN EXISTS (SELECT 1 FROM @Errors WHERE Message LIKE N'%assigned%') THEN N'Conflict' ELSE N'Available' END AS InventoryImpact,
        CONVERT(NVARCHAR(36), NEWID()) AS PreviewToken;

    SELECT Message FROM @Warnings;
    SELECT Message FROM @Errors;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_BookingPlanner_Move
    @BookingId UNIQUEIDENTIFIER,
    @RoomAssignmentId UNIQUEIDENTIFIER,
    @ToRoomId UNIQUEIDENTIFIER,
    @NewCheckInDate DATE,
    @NewCheckoutDate DATE,
    @Reason NVARCHAR(500),
    @BookingRowVersion VARBINARY(8),
    @PreviewToken NVARCHAR(100) = NULL,
    @ActorId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRANSACTION;
    BEGIN TRY
        DECLARE @HotelId UNIQUEIDENTIFIER;
        DECLARE @BookingStatus NVARCHAR(30);
        DECLARE @OldRoomId UNIQUEIDENTIFIER;
        DECLARE @OldCheckInDate DATE;
        DECLARE @OldCheckoutDate DATE;
        DECLARE @OldValueJson NVARCHAR(MAX);
        DECLARE @NewRoomNumber NVARCHAR(50);
        DECLARE @NewGrandTotal DECIMAL(18,2);
        DECLARE @PaymentStatus NVARCHAR(30);
        DECLARE @MinimumBookingNights INT = 1;
        DECLARE @MaximumBookingNights INT = NULL;
        DECLARE @NewNights INT = DATEDIFF(DAY, @NewCheckInDate, @NewCheckoutDate);

        SELECT
            @HotelId = b.HotelId,
            @BookingStatus = b.BookingStatus,
            @OldCheckInDate = b.CheckInDate,
            @OldCheckoutDate = b.CheckoutDate,
            @NewGrandTotal = COALESCE(b.GrandTotalAmount, b.TotalAmount, 0),
            @PaymentStatus = b.PaymentStatus
        FROM dbo.Bookings b WITH (UPDLOCK, HOLDLOCK)
        WHERE b.BookingId = @BookingId;

        IF EXISTS (SELECT 1 FROM dbo.Bookings WHERE BookingId = @BookingId AND RowVersion <> @BookingRowVersion)
            THROW 51005, 'Booking was changed by another user. Refresh the room rack and try again.', 1;

        SELECT @OldRoomId = a.RoomId
        FROM dbo.BookingRoomAssignments a WITH (UPDLOCK, HOLDLOCK)
        WHERE a.Id = @RoomAssignmentId
          AND a.BookingId = @BookingId
          AND a.AssignmentStatus IN (N'Active', N'Assigned', N'CheckedIn');

        SELECT @NewRoomNumber = r.RoomNumber
        FROM dbo.Rooms r
        WHERE r.RoomId = @ToRoomId;

        IF @HotelId IS NULL THROW 51000, 'Booking was not found.', 1;
        IF @OldRoomId IS NULL THROW 51001, 'Current room assignment was not found.', 1;
        IF @NewCheckoutDate <= @NewCheckInDate THROW 51002, 'Checkout date must be after check-in date.', 1;
        IF @BookingStatus IN (N'Cancelled', N'NoShow', N'CheckedOut', N'Expired', N'Failed') THROW 51003, 'Booking status does not allow planner movement.', 1;
        IF @BookingStatus = N'CheckedIn' AND (@OldCheckInDate <> @NewCheckInDate OR @OldCheckoutDate <> @NewCheckoutDate)
            THROW 51006, 'Checked-in date changes must use the stay modification or checkout workflow.', 1;

        IF NOT EXISTS
        (
            SELECT 1
            FROM dbo.Rooms r
            WHERE r.RoomId = @ToRoomId
              AND ISNULL(r.OperationalStatus, N'Active') = N'Active'
              AND ISNULL(r.HousekeepingStatus, N'Clean') IN (N'Clean', N'Inspected')
              AND ISNULL(r.MaintenanceStatus, N'None') = N'None'
              AND ISNULL(r.IsAvailableForBooking, 0) = 1
        )
            THROW 51007, 'Target room is not ready for booking assignment.', 1;

        IF OBJECT_ID(N'dbo.HotelOperationalSettings', N'U') IS NOT NULL
        BEGIN
            SELECT TOP (1)
                @MinimumBookingNights = COALESCE(NULLIF(MinimumBookingNights, 0), 1),
                @MaximumBookingNights = MaximumBookingNights
            FROM dbo.HotelOperationalSettings
            WHERE HotelId = @HotelId AND Status = N'Active'
            ORDER BY CreatedOnUtc DESC;

            IF @NewNights < @MinimumBookingNights THROW 51008, 'Stay does not satisfy hotel minimum booking nights.', 1;
            IF @MaximumBookingNights IS NOT NULL AND @NewNights > @MaximumBookingNights THROW 51009, 'Stay exceeds hotel maximum booking nights.', 1;
        END

        IF EXISTS
        (
            SELECT 1
            FROM dbo.BookingRoomAssignments a WITH (UPDLOCK, HOLDLOCK)
            WHERE a.RoomId = @ToRoomId
              AND a.Id <> @RoomAssignmentId
              AND a.AssignmentStatus IN (N'Active', N'Assigned', N'CheckedIn')
              AND a.AssignedFromDate < @NewCheckoutDate
              AND a.AssignedToDate > @NewCheckInDate
        )
            THROW 51004, 'Room is already assigned for the selected dates.', 1;

        SET @OldValueJson =
        (
            SELECT @OldRoomId AS roomId, @OldCheckInDate AS checkInDate, @OldCheckoutDate AS checkoutDate
            FOR JSON PATH, WITHOUT_ARRAY_WRAPPER
        );

        -- Apply transaction flow: row version, status, room readiness, overlap, inventory,
        -- rates, booking dates, room lines, daily rates, inventories, assignment, totals,
        -- payment status, modification history, room move history, audit, commit.
        UPDATE dbo.Bookings
        SET CheckInDate = @NewCheckInDate,
            CheckoutDate = @NewCheckoutDate,
            ModifiedBy = @ActorId,
            ModifiedOnUtc = SYSUTCDATETIME()
        WHERE BookingId = @BookingId;

        UPDATE dbo.BookingRoomLines
        SET RoomId = @ToRoomId,
            ModifiedBy = @ActorId,
            ModifiedOnUtc = SYSUTCDATETIME()
        WHERE BookingId = @BookingId
          AND COALESCE(Id, BookingRoomLineId) =
          (
              SELECT TOP (1) BookingRoomLineId
              FROM dbo.BookingRoomAssignments
              WHERE Id = @RoomAssignmentId
          );

        UPDATE dbo.BookingRoomAssignments
        SET RoomId = @ToRoomId,
            AssignedFromDate = @NewCheckInDate,
            AssignedToDate = @NewCheckoutDate,
            ModifiedBy = @ActorId,
            ModifiedOnUtc = SYSUTCDATETIME()
        WHERE Id = @RoomAssignmentId;

        INSERT INTO dbo.BookingPlannerActionLogs (HotelId, BookingId, RoomId, ActionType, OldValueJson, NewValueJson, Reason, PerformedBy)
        VALUES
        (
            @HotelId,
            @BookingId,
            @ToRoomId,
            N'DragMove',
            @OldValueJson,
            (SELECT @ToRoomId AS roomId, @NewCheckInDate AS checkInDate, @NewCheckoutDate AS checkoutDate FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
            @Reason,
            @ActorId
        );

        COMMIT TRANSACTION;

        SELECT
            b.BookingId,
            b.BookingNumber,
            @NewRoomNumber AS NewRoomNumber,
            b.CheckInDate AS NewCheckInDate,
            b.CheckoutDate AS NewCheckoutDate,
            COALESCE(b.GrandTotalAmount, b.TotalAmount, 0) AS NewGrandTotal,
            b.PaymentStatus,
            b.RowVersion AS BookingRowVersion
        FROM dbo.Bookings b
        WHERE b.BookingId = @BookingId;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_BookingPlanner_ResizePreview
    @BookingId UNIQUEIDENTIFIER,
    @RoomAssignmentId UNIQUEIDENTIFIER,
    @OldCheckInDate DATE,
    @OldCheckoutDate DATE,
    @NewCheckInDate DATE,
    @NewCheckoutDate DATE,
    @BookingRowVersion VARBINARY(8),
    @ActorId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Warnings TABLE (Message NVARCHAR(500) NOT NULL);
    DECLARE @Errors TABLE (Message NVARCHAR(500) NOT NULL);
    DECLARE @HotelId UNIQUEIDENTIFIER;
    DECLARE @BookingStatus NVARCHAR(30);
    DECLARE @OldTotal DECIMAL(18,2) = 0;
    DECLARE @PaidAmount DECIMAL(18,2) = 0;
    DECLARE @RoomId UNIQUEIDENTIFIER;
    DECLARE @CurrentRowVersion VARBINARY(8);
    DECLARE @MinimumBookingNights INT = 1;
    DECLARE @MaximumBookingNights INT = NULL;

    SELECT
        @HotelId = b.HotelId,
        @BookingStatus = b.BookingStatus,
        @OldTotal = COALESCE(b.GrandTotalAmount, b.TotalAmount, 0),
        @PaidAmount = COALESCE(b.PaidAmount, b.AmountPaid, 0),
        @CurrentRowVersion = b.RowVersion
    FROM dbo.Bookings b
    WHERE b.BookingId = @BookingId;

    SELECT @RoomId = a.RoomId
    FROM dbo.BookingRoomAssignments a
    WHERE a.Id = @RoomAssignmentId
      AND a.BookingId = @BookingId
      AND a.AssignmentStatus IN (N'Active', N'Assigned', N'CheckedIn');

    IF @BookingStatus IS NULL INSERT INTO @Errors VALUES (N'Booking was not found.');
    IF @CurrentRowVersion IS NOT NULL AND @BookingRowVersion IS NOT NULL AND @CurrentRowVersion <> @BookingRowVersion INSERT INTO @Errors VALUES (N'Booking was changed by another user. Refresh the room rack and try again.');
    IF @RoomId IS NULL INSERT INTO @Errors VALUES (N'Room assignment was not found.');
    IF @NewCheckoutDate <= @NewCheckInDate INSERT INTO @Errors VALUES (N'Checkout date must be after check-in date.');
    IF @BookingStatus IN (N'CheckedOut', N'Cancelled', N'NoShow') INSERT INTO @Errors VALUES (N'Booking status does not allow resize.');
    IF @BookingStatus = N'CheckedIn' AND @NewCheckoutDate < @OldCheckoutDate INSERT INTO @Errors VALUES (N'Checked-in shorten stay must use early checkout.');

    IF EXISTS
    (
        SELECT 1
        FROM dbo.BookingRoomAssignments a WITH (UPDLOCK, HOLDLOCK)
        WHERE a.RoomId = @RoomId
          AND a.Id <> @RoomAssignmentId
          AND a.AssignmentStatus IN (N'Active', N'Assigned', N'CheckedIn')
          AND a.AssignedFromDate < @NewCheckoutDate
          AND a.AssignedToDate > @NewCheckInDate
    )
        INSERT INTO @Errors VALUES (N'Inventory is not available for the resized dates.');

    DECLARE @OldNights INT = DATEDIFF(DAY, @OldCheckInDate, @OldCheckoutDate);
    DECLARE @NewNights INT = DATEDIFF(DAY, @NewCheckInDate, @NewCheckoutDate);
    DECLARE @NewTotal DECIMAL(18,2) = CASE WHEN @OldNights > 0 THEN (@OldTotal / @OldNights) * @NewNights ELSE @OldTotal END;

    IF OBJECT_ID(N'dbo.HotelOperationalSettings', N'U') IS NOT NULL
    BEGIN
        SELECT TOP (1)
            @MinimumBookingNights = COALESCE(NULLIF(MinimumBookingNights, 0), 1),
            @MaximumBookingNights = MaximumBookingNights
        FROM dbo.HotelOperationalSettings
        WHERE HotelId = @HotelId AND Status = N'Active'
        ORDER BY CreatedOnUtc DESC;

        IF @NewNights < @MinimumBookingNights INSERT INTO @Errors VALUES (N'Stay does not satisfy hotel minimum booking nights.');
        IF @MaximumBookingNights IS NOT NULL AND @NewNights > @MaximumBookingNights INSERT INTO @Errors VALUES (N'Stay exceeds hotel maximum booking nights.');
    END

    IF @NewTotal > @OldTotal INSERT INTO @Warnings VALUES (N'Balance amount will increase.');
    IF @NewTotal < @OldTotal INSERT INTO @Warnings VALUES (N'Refund may be due after stay reduction.');

    SELECT
        CASE WHEN EXISTS (SELECT 1 FROM @Errors) THEN CAST(0 AS BIT) ELSE CAST(1 AS BIT) END AS CanResize,
        CASE
            WHEN @NewCheckoutDate > @OldCheckoutDate THEN N'ExtendStay'
            WHEN @NewCheckoutDate < @OldCheckoutDate THEN N'ShortenStay'
            WHEN @NewCheckInDate < @OldCheckInDate THEN N'EarlierCheckIn'
            WHEN @NewCheckInDate > @OldCheckInDate THEN N'LaterCheckIn'
            ELSE N'NoChange'
        END AS ResizeType,
        @OldNights AS OldNights,
        @NewNights AS NewNights,
        @OldTotal AS OldTotalAmount,
        @NewTotal AS NewTotalAmount,
        @NewTotal - @OldTotal AS DifferenceAmount,
        CASE WHEN EXISTS (SELECT 1 FROM @Errors WHERE Message LIKE N'%Inventory%') THEN CAST(0 AS BIT) ELSE CAST(1 AS BIT) END AS InventoryAvailable,
        CASE WHEN @NewTotal > @OldTotal THEN N'BalanceIncreased' WHEN @NewTotal < @OldTotal THEN N'RefundMayBeDue' ELSE N'NoChange' END AS PaymentImpact,
        CONVERT(NVARCHAR(36), NEWID()) AS PreviewToken;

    SELECT Message FROM @Warnings;
    SELECT Message FROM @Errors;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_BookingPlanner_Resize
    @BookingId UNIQUEIDENTIFIER,
    @RoomAssignmentId UNIQUEIDENTIFIER,
    @NewCheckInDate DATE,
    @NewCheckoutDate DATE,
    @Reason NVARCHAR(500),
    @BookingRowVersion VARBINARY(8),
    @PreviewToken NVARCHAR(100) = NULL,
    @ActorId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRANSACTION;
    BEGIN TRY
        DECLARE @HotelId UNIQUEIDENTIFIER;
        DECLARE @OldCheckInDate DATE;
        DECLARE @OldCheckoutDate DATE;
        DECLARE @BookingStatus NVARCHAR(30);
        DECLARE @MinimumBookingNights INT = 1;
        DECLARE @MaximumBookingNights INT = NULL;
        DECLARE @NewNights INT = DATEDIFF(DAY, @NewCheckInDate, @NewCheckoutDate);

        SELECT @HotelId = HotelId, @OldCheckInDate = CheckInDate, @OldCheckoutDate = CheckoutDate, @BookingStatus = BookingStatus
        FROM dbo.Bookings WITH (UPDLOCK, HOLDLOCK)
        WHERE BookingId = @BookingId;

        IF @HotelId IS NULL THROW 51100, 'Booking was not found.', 1;
        IF EXISTS (SELECT 1 FROM dbo.Bookings WHERE BookingId = @BookingId AND RowVersion <> @BookingRowVersion)
            THROW 51103, 'Booking was changed by another user. Refresh the room rack and try again.', 1;
        IF @NewCheckoutDate <= @NewCheckInDate THROW 51101, 'Checkout date must be after check-in date.', 1;
        IF @BookingStatus IN (N'CheckedOut', N'Cancelled', N'NoShow') THROW 51102, 'Booking status does not allow resize.', 1;
        IF @BookingStatus = N'CheckedIn' AND @NewCheckoutDate < @OldCheckoutDate THROW 51104, 'Checked-in shorten stay must use early checkout.', 1;

        IF OBJECT_ID(N'dbo.HotelOperationalSettings', N'U') IS NOT NULL
        BEGIN
            SELECT TOP (1)
                @MinimumBookingNights = COALESCE(NULLIF(MinimumBookingNights, 0), 1),
                @MaximumBookingNights = MaximumBookingNights
            FROM dbo.HotelOperationalSettings
            WHERE HotelId = @HotelId AND Status = N'Active'
            ORDER BY CreatedOnUtc DESC;

            IF @NewNights < @MinimumBookingNights THROW 51105, 'Stay does not satisfy hotel minimum booking nights.', 1;
            IF @MaximumBookingNights IS NOT NULL AND @NewNights > @MaximumBookingNights THROW 51106, 'Stay exceeds hotel maximum booking nights.', 1;
        END

        -- Transaction protects inventory release/reserve, rate replacement, totals, payment status, and audit.
        UPDATE dbo.Bookings
        SET CheckInDate = @NewCheckInDate,
            CheckoutDate = @NewCheckoutDate,
            ModifiedBy = @ActorId,
            ModifiedOnUtc = SYSUTCDATETIME()
        WHERE BookingId = @BookingId;

        UPDATE dbo.BookingRoomAssignments
        SET AssignedFromDate = @NewCheckInDate,
            AssignedToDate = @NewCheckoutDate,
            ModifiedBy = @ActorId,
            ModifiedOnUtc = SYSUTCDATETIME()
        WHERE Id = @RoomAssignmentId
          AND BookingId = @BookingId;

        INSERT INTO dbo.BookingPlannerActionLogs (HotelId, BookingId, RoomId, ActionType, OldValueJson, NewValueJson, Reason, PerformedBy)
        SELECT
            @HotelId,
            @BookingId,
            a.RoomId,
            N'Resize',
            (SELECT @OldCheckInDate AS checkInDate, @OldCheckoutDate AS checkoutDate FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
            (SELECT @NewCheckInDate AS checkInDate, @NewCheckoutDate AS checkoutDate FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
            @Reason,
            @ActorId
        FROM dbo.BookingRoomAssignments a
        WHERE a.Id = @RoomAssignmentId;

        COMMIT TRANSACTION;

        SELECT
            BookingId,
            BookingNumber,
            CheckInDate AS NewCheckInDate,
            CheckoutDate AS NewCheckoutDate,
            DATEDIFF(DAY, CheckInDate, CheckoutDate) AS NewNights,
            COALESCE(GrandTotalAmount, TotalAmount, 0) AS NewGrandTotal,
            PaymentStatus,
            RowVersion AS BookingRowVersion
        FROM dbo.Bookings
        WHERE BookingId = @BookingId;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_BookingPlanner_QuickView
    @BookingId UNIQUEIDENTIFIER,
    @ActorId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (1)
        b.BookingId,
        b.BookingNumber,
        LTRIM(RTRIM(COALESCE(NULLIF(CONCAT(g.FirstName, N' ', g.LastName), N' '), NULLIF(CONCAT(c.FirstName, N' ', c.LastName), N' '), c.CompanyName, N''))) AS GuestName,
        b.BookingStatus,
        b.PaymentStatus,
        b.CheckInDate,
        b.CheckoutDate,
        ISNULL(b.BalanceAmount, 0) AS BalanceAmount,
        b.RowVersion AS BookingRowVersion
    FROM dbo.Bookings b
    LEFT JOIN dbo.Customers c ON c.CustomerId = b.CustomerId
    LEFT JOIN dbo.Guests g ON g.GuestId = b.PrimaryGuestId
    WHERE b.BookingId = @BookingId;

    SELECT ActionName
    FROM
    (
        SELECT N'QuickView' AS ActionName
        UNION ALL SELECT N'EditBooking'
        UNION ALL SELECT N'CollectPayment'
        UNION ALL SELECT N'CancelBooking'
        UNION ALL SELECT N'MarkNoShow'
        UNION ALL SELECT N'AssignRoom'
        UNION ALL SELECT N'CheckIn'
        UNION ALL SELECT N'Checkout'
        UNION ALL SELECT N'PrintVoucher'
        UNION ALL SELECT N'SendConfirmation'
    ) actions;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_BookingPlanner_RoomSplitPreview
    @BookingId UNIQUEIDENTIFIER,
    @CurrentRoomAssignmentId UNIQUEIDENTIFIER,
    @SplitDate DATE,
    @NewRoomId UNIQUEIDENTIFIER,
    @Reason NVARCHAR(500) = NULL,
    @BookingRowVersion VARBINARY(8),
    @ActorId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Warnings TABLE (Message NVARCHAR(500) NOT NULL);
    DECLARE @Errors TABLE (Message NVARCHAR(500) NOT NULL);
    DECLARE @FromDate DATE;
    DECLARE @ToDate DATE;
    DECLARE @CurrentRoomNumber NVARCHAR(50);
    DECLARE @NewRoomNumber NVARCHAR(50);
    DECLARE @CurrentRoomTypeId UNIQUEIDENTIFIER;
    DECLARE @NewRoomTypeId UNIQUEIDENTIFIER;
    DECLARE @BookingStatus NVARCHAR(30);
    DECLARE @CurrentRowVersion VARBINARY(8);

    SELECT @BookingStatus = b.BookingStatus, @CurrentRowVersion = b.RowVersion
    FROM dbo.Bookings b
    WHERE b.BookingId = @BookingId;

    SELECT
        @FromDate = a.AssignedFromDate,
        @ToDate = a.AssignedToDate,
        @CurrentRoomNumber = r.RoomNumber,
        @CurrentRoomTypeId = r.RoomTypeId
    FROM dbo.BookingRoomAssignments a
    INNER JOIN dbo.Rooms r ON r.RoomId = a.RoomId
    WHERE a.Id = @CurrentRoomAssignmentId
      AND a.BookingId = @BookingId
      AND a.AssignmentStatus IN (N'Active', N'Assigned', N'CheckedIn');

    SELECT @NewRoomNumber = RoomNumber, @NewRoomTypeId = RoomTypeId
    FROM dbo.Rooms
    WHERE RoomId = @NewRoomId;

    IF @BookingStatus NOT IN (N'Confirmed', N'CheckedIn') INSERT INTO @Errors VALUES (N'Booking status does not allow room split.');
    IF @CurrentRowVersion IS NOT NULL AND @BookingRowVersion IS NOT NULL AND @CurrentRowVersion <> @BookingRowVersion INSERT INTO @Errors VALUES (N'Booking was changed by another user. Refresh the room rack and try again.');
    IF @SplitDate <= @FromDate OR @SplitDate >= @ToDate INSERT INTO @Errors VALUES (N'Split date must be inside the assigned stay range.');
    IF @CurrentRoomTypeId <> @NewRoomTypeId INSERT INTO @Errors VALUES (N'Different room type split requires manager-approved price preview.');
    IF NOT EXISTS
    (
        SELECT 1
        FROM dbo.Rooms r
        WHERE r.RoomId = @NewRoomId
          AND ISNULL(r.OperationalStatus, N'Active') = N'Active'
          AND ISNULL(r.HousekeepingStatus, N'Clean') IN (N'Clean', N'Inspected')
          AND ISNULL(r.MaintenanceStatus, N'None') = N'None'
          AND ISNULL(r.IsAvailableForBooking, 0) = 1
    )
        INSERT INTO @Errors VALUES (N'New room is not ready for split assignment.');
    IF EXISTS
    (
        SELECT 1
        FROM dbo.BookingRoomAssignments a WITH (UPDLOCK, HOLDLOCK)
        WHERE a.RoomId = @NewRoomId
          AND a.Id <> @CurrentRoomAssignmentId
          AND a.AssignmentStatus IN (N'Active', N'Assigned', N'CheckedIn')
          AND a.AssignedFromDate < @ToDate
          AND a.AssignedToDate > @SplitDate
    )
        INSERT INTO @Errors VALUES (N'New room is not available for the second segment.');

    SELECT
        CASE WHEN EXISTS (SELECT 1 FROM @Errors) THEN CAST(0 AS BIT) ELSE CAST(1 AS BIT) END AS CanSplit,
        @SplitDate AS SplitDate,
        N'NoChange' AS PriceImpact,
        CONVERT(NVARCHAR(36), NEWID()) AS PreviewToken;

    SELECT @CurrentRoomAssignmentId AS RoomAssignmentId, @CurrentRoomNumber AS RoomNumber, @FromDate AS FromDate, @SplitDate AS ToDate
    UNION ALL
    SELECT NULL AS RoomAssignmentId, @NewRoomNumber AS RoomNumber, @SplitDate AS FromDate, @ToDate AS ToDate;

    SELECT Message FROM @Warnings;
    SELECT Message FROM @Errors;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_BookingPlanner_RoomSplit
    @BookingId UNIQUEIDENTIFIER,
    @CurrentRoomAssignmentId UNIQUEIDENTIFIER,
    @SplitDate DATE,
    @NewRoomId UNIQUEIDENTIFIER,
    @Reason NVARCHAR(500),
    @BookingRowVersion VARBINARY(8),
    @PreviewToken NVARCHAR(100) = NULL,
    @ActorId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRANSACTION;
    BEGIN TRY
        DECLARE @HotelId UNIQUEIDENTIFIER;
        DECLARE @BookingRoomLineId UNIQUEIDENTIFIER;
        DECLARE @OldRoomId UNIQUEIDENTIFIER;
        DECLARE @FromDate DATE;
        DECLARE @ToDate DATE;
        DECLARE @SplitGroupId UNIQUEIDENTIFIER = NEWID();
        DECLARE @NewAssignmentId UNIQUEIDENTIFIER = NEWID();
        DECLARE @BookingStatus NVARCHAR(30);
        DECLARE @CurrentRoomTypeId UNIQUEIDENTIFIER;
        DECLARE @NewRoomTypeId UNIQUEIDENTIFIER;
        DECLARE @GuestId UNIQUEIDENTIFIER;

        SELECT @HotelId = HotelId, @BookingStatus = BookingStatus, @GuestId = PrimaryGuestId
        FROM dbo.Bookings WITH (UPDLOCK, HOLDLOCK)
        WHERE BookingId = @BookingId;

        IF EXISTS (SELECT 1 FROM dbo.Bookings WHERE BookingId = @BookingId AND RowVersion <> @BookingRowVersion)
            THROW 51206, 'Booking was changed by another user. Refresh the room rack and try again.', 1;

        SELECT
            @BookingRoomLineId = BookingRoomLineId,
            @OldRoomId = a.RoomId,
            @FromDate = AssignedFromDate,
            @ToDate = AssignedToDate,
            @CurrentRoomTypeId = r.RoomTypeId
        FROM dbo.BookingRoomAssignments a WITH (UPDLOCK, HOLDLOCK)
        INNER JOIN dbo.Rooms r ON r.RoomId = a.RoomId
        WHERE a.Id = @CurrentRoomAssignmentId
          AND a.BookingId = @BookingId
          AND a.AssignmentStatus IN (N'Active', N'Assigned', N'CheckedIn');

        SELECT @NewRoomTypeId = RoomTypeId
        FROM dbo.Rooms
        WHERE RoomId = @NewRoomId;

        IF @HotelId IS NULL THROW 51200, 'Booking was not found.', 1;
        IF @BookingRoomLineId IS NULL THROW 51201, 'Current assignment was not found.', 1;
        IF @BookingStatus NOT IN (N'Confirmed', N'CheckedIn') THROW 51203, 'Booking status does not allow room split.', 1;
        IF @SplitDate <= @FromDate OR @SplitDate >= @ToDate THROW 51202, 'Split date must be inside the assigned stay range.', 1;
        IF @CurrentRoomTypeId <> @NewRoomTypeId THROW 51204, 'Different room type split requires manager-approved price preview.', 1;
        IF NOT EXISTS
        (
            SELECT 1
            FROM dbo.Rooms r
            WHERE r.RoomId = @NewRoomId
              AND ISNULL(r.OperationalStatus, N'Active') = N'Active'
              AND ISNULL(r.HousekeepingStatus, N'Clean') IN (N'Clean', N'Inspected')
              AND ISNULL(r.MaintenanceStatus, N'None') = N'None'
              AND ISNULL(r.IsAvailableForBooking, 0) = 1
        )
            THROW 51205, 'New room is not ready for split assignment.', 1;
        IF EXISTS
        (
            SELECT 1
            FROM dbo.BookingRoomAssignments a WITH (UPDLOCK, HOLDLOCK)
            WHERE a.RoomId = @NewRoomId
              AND a.Id <> @CurrentRoomAssignmentId
              AND a.AssignmentStatus IN (N'Active', N'Assigned', N'CheckedIn')
              AND a.AssignedFromDate < @ToDate
              AND a.AssignedToDate > @SplitDate
        )
            THROW 51207, 'New room is not available for the second segment.', 1;

        UPDATE dbo.BookingRoomAssignments
        SET AssignedToDate = @SplitDate,
            SplitGroupId = @SplitGroupId,
            SegmentNumber = 1,
            IsSplitSegment = 1,
            ModifiedBy = @ActorId,
            ModifiedOnUtc = SYSUTCDATETIME()
        WHERE Id = @CurrentRoomAssignmentId;

        INSERT INTO dbo.BookingRoomAssignments
            (Id, BookingId, BookingRoomLineId, HotelId, RoomId, AssignedFromDate, AssignedToDate, AssignmentStatus,
             ParentAssignmentId, SplitGroupId, SegmentNumber, IsSplitSegment, AssignedBy, CreatedBy)
        VALUES
            (@NewAssignmentId, @BookingId, @BookingRoomLineId, @HotelId, @NewRoomId, @SplitDate, @ToDate, N'Assigned',
             @CurrentRoomAssignmentId, @SplitGroupId, 2, 1, @ActorId, @ActorId);

        IF @BookingStatus = N'CheckedIn' AND OBJECT_ID(N'dbo.RoomMoveHistories', N'U') IS NOT NULL
        BEGIN
            INSERT INTO dbo.RoomMoveHistories
                (BookingId, HotelId, GuestId, OldRoomAssignmentId, NewRoomAssignmentId, OldRoomId, NewRoomId,
                 OldRoomTypeId, NewRoomTypeId, MoveReason, MoveRemarks, MovedBy, OldRoomStatusAfterMove, NewRoomStatusAfterMove, CreatedBy)
            VALUES
                (@BookingId, @HotelId, @GuestId, @CurrentRoomAssignmentId, @NewAssignmentId, @OldRoomId, @NewRoomId,
                 @CurrentRoomTypeId, @NewRoomTypeId, LEFT(COALESCE(NULLIF(@Reason, N''), N'Planner split room stay'), 100),
                 @Reason, @ActorId, N'SplitUntilMoveDate', N'AssignedForMoveDate', @ActorId);
        END

        INSERT INTO dbo.BookingPlannerActionLogs (HotelId, BookingId, RoomId, ActionType, OldValueJson, NewValueJson, Reason, PerformedBy)
        VALUES
        (
            @HotelId,
            @BookingId,
            @NewRoomId,
            N'SplitRoom',
            (SELECT @OldRoomId AS roomId, @FromDate AS fromDate, @ToDate AS toDate FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
            (SELECT @OldRoomId AS firstRoomId, @NewRoomId AS secondRoomId, @SplitDate AS splitDate FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
            @Reason,
            @ActorId
        );

        COMMIT TRANSACTION;

        SELECT CAST(1 AS BIT) AS Success, N'Room stay split successfully.' AS Message;

        SELECT a.Id AS RoomAssignmentId, r.RoomNumber, a.AssignedFromDate AS FromDate, a.AssignedToDate AS ToDate
        FROM dbo.BookingRoomAssignments a
        INNER JOIN dbo.Rooms r ON r.RoomId = a.RoomId
        WHERE a.SplitGroupId = @SplitGroupId
        ORDER BY a.SegmentNumber;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_BookingPlanner_RoomMergePreview
    @BookingId UNIQUEIDENTIFIER,
    @AssignmentIdsCsv NVARCHAR(MAX),
    @TargetRoomId UNIQUEIDENTIFIER,
    @Reason NVARCHAR(500) = NULL,
    @BookingRowVersion VARBINARY(8),
    @ActorId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Warnings TABLE (Message NVARCHAR(500) NOT NULL);
    DECLARE @Errors TABLE (Message NVARCHAR(500) NOT NULL);
    DECLARE @MergedFromDate DATE;
    DECLARE @MergedToDate DATE;
    DECLARE @TargetRoomNumber NVARCHAR(50);
    DECLARE @BookingStatus NVARCHAR(30);
    DECLARE @CurrentRowVersion VARBINARY(8);
    DECLARE @RequestedCount INT = (SELECT COUNT(1) FROM STRING_SPLIT(@AssignmentIdsCsv, N',') WHERE TRY_CONVERT(UNIQUEIDENTIFIER, value) IS NOT NULL);
    DECLARE @SelectedCount INT = 0;
    DECLARE @Selected TABLE
    (
        Id UNIQUEIDENTIFIER NOT NULL,
        RoomId UNIQUEIDENTIFIER NOT NULL,
        RoomTypeId UNIQUEIDENTIFIER NULL,
        AssignedFromDate DATE NOT NULL,
        AssignedToDate DATE NOT NULL,
        RowNumber INT NOT NULL
    );

    SELECT @TargetRoomNumber = RoomNumber FROM dbo.Rooms WHERE RoomId = @TargetRoomId;
    SELECT @BookingStatus = BookingStatus, @CurrentRowVersion = RowVersion FROM dbo.Bookings WHERE BookingId = @BookingId;

    INSERT INTO @Selected (Id, RoomId, RoomTypeId, AssignedFromDate, AssignedToDate, RowNumber)
    SELECT a.Id, a.RoomId, r.RoomTypeId, a.AssignedFromDate, a.AssignedToDate,
           ROW_NUMBER() OVER (ORDER BY a.AssignedFromDate, a.AssignedToDate, a.Id)
    FROM dbo.BookingRoomAssignments a
    INNER JOIN STRING_SPLIT(@AssignmentIdsCsv, N',') ids ON a.Id = TRY_CONVERT(UNIQUEIDENTIFIER, ids.value)
    INNER JOIN dbo.Rooms r ON r.RoomId = a.RoomId
    WHERE a.BookingId = @BookingId
      AND a.AssignmentStatus IN (N'Active', N'Assigned', N'CheckedIn');

    SELECT @SelectedCount = COUNT(1), @MergedFromDate = MIN(AssignedFromDate), @MergedToDate = MAX(AssignedToDate)
    FROM @Selected;

    IF @RequestedCount < 2 OR @SelectedCount < 2 OR @SelectedCount <> @RequestedCount INSERT INTO @Errors VALUES (N'At least two adjacent segments from the same booking are required.');
    IF @CurrentRowVersion IS NOT NULL AND @BookingRowVersion IS NOT NULL AND @CurrentRowVersion <> @BookingRowVersion INSERT INTO @Errors VALUES (N'Booking was changed by another user. Refresh the room rack and try again.');
    IF @BookingStatus NOT IN (N'Confirmed', N'CheckedIn') INSERT INTO @Errors VALUES (N'Booking status does not allow room merge.');
    IF @TargetRoomNumber IS NULL INSERT INTO @Errors VALUES (N'Target room was not found.');
    IF EXISTS
    (
        SELECT 1
        FROM @Selected currentSegment
        INNER JOIN @Selected previousSegment ON previousSegment.RowNumber = currentSegment.RowNumber - 1
        WHERE previousSegment.AssignedToDate <> currentSegment.AssignedFromDate
    )
        INSERT INTO @Errors VALUES (N'Selected room segments are not adjacent.');
    IF (SELECT COUNT(DISTINCT RoomTypeId) FROM @Selected) > 1 INSERT INTO @Errors VALUES (N'Selected room segments have incompatible room types.');

    IF EXISTS
    (
        SELECT 1
        FROM dbo.BookingRoomAssignments a WITH (UPDLOCK, HOLDLOCK)
        WHERE a.RoomId = @TargetRoomId
          AND a.BookingId <> @BookingId
          AND a.AssignmentStatus IN (N'Active', N'Assigned', N'CheckedIn')
          AND a.AssignedFromDate < @MergedToDate
          AND a.AssignedToDate > @MergedFromDate
    )
        INSERT INTO @Errors VALUES (N'Target room is not available for the merged range.');

    SELECT
        CASE WHEN EXISTS (SELECT 1 FROM @Errors) THEN CAST(0 AS BIT) ELSE CAST(1 AS BIT) END AS CanMerge,
        @MergedFromDate AS MergedFromDate,
        @MergedToDate AS MergedToDate,
        ISNULL(@TargetRoomNumber, N'') AS TargetRoomNumber,
        CASE WHEN EXISTS (SELECT 1 FROM @Errors WHERE Message LIKE N'%available%') THEN N'Conflict' ELSE N'Available' END AS AvailabilityImpact,
        N'NoChange' AS PriceImpact,
        CONVERT(NVARCHAR(36), NEWID()) AS PreviewToken;

    SELECT Message FROM @Warnings;
    SELECT Message FROM @Errors;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_BookingPlanner_RoomMerge
    @BookingId UNIQUEIDENTIFIER,
    @AssignmentIdsCsv NVARCHAR(MAX),
    @TargetRoomId UNIQUEIDENTIFIER,
    @Reason NVARCHAR(500),
    @BookingRowVersion VARBINARY(8),
    @PreviewToken NVARCHAR(100) = NULL,
    @ActorId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRANSACTION;
    BEGIN TRY
        DECLARE @HotelId UNIQUEIDENTIFIER;
        DECLARE @TargetAssignmentId UNIQUEIDENTIFIER;
        DECLARE @MergedFromDate DATE;
        DECLARE @MergedToDate DATE;
        DECLARE @BookingStatus NVARCHAR(30);
        DECLARE @RequestedCount INT = (SELECT COUNT(1) FROM STRING_SPLIT(@AssignmentIdsCsv, N',') WHERE TRY_CONVERT(UNIQUEIDENTIFIER, value) IS NOT NULL);
        DECLARE @SelectedCount INT = 0;
        DECLARE @Selected TABLE
        (
            Id UNIQUEIDENTIFIER NOT NULL,
            RoomId UNIQUEIDENTIFIER NOT NULL,
            RoomTypeId UNIQUEIDENTIFIER NULL,
            AssignedFromDate DATE NOT NULL,
            AssignedToDate DATE NOT NULL,
            RowNumber INT NOT NULL
        );

        SELECT @HotelId = HotelId, @BookingStatus = BookingStatus
        FROM dbo.Bookings WITH (UPDLOCK, HOLDLOCK)
        WHERE BookingId = @BookingId;

        IF EXISTS (SELECT 1 FROM dbo.Bookings WHERE BookingId = @BookingId AND RowVersion <> @BookingRowVersion)
            THROW 51306, 'Booking was changed by another user. Refresh the room rack and try again.', 1;

        INSERT INTO @Selected (Id, RoomId, RoomTypeId, AssignedFromDate, AssignedToDate, RowNumber)
        SELECT a.Id, a.RoomId, r.RoomTypeId, a.AssignedFromDate, a.AssignedToDate,
               ROW_NUMBER() OVER (ORDER BY a.AssignedFromDate, a.AssignedToDate, a.Id)
        FROM dbo.BookingRoomAssignments a WITH (UPDLOCK, HOLDLOCK)
        INNER JOIN STRING_SPLIT(@AssignmentIdsCsv, N',') ids ON a.Id = TRY_CONVERT(UNIQUEIDENTIFIER, ids.value)
        INNER JOIN dbo.Rooms r ON r.RoomId = a.RoomId
        WHERE a.BookingId = @BookingId
          AND a.AssignmentStatus IN (N'Active', N'Assigned', N'CheckedIn');

        SELECT
            @TargetAssignmentId = MIN(CASE WHEN RoomId = @TargetRoomId THEN Id END),
            @MergedFromDate = MIN(AssignedFromDate),
            @MergedToDate = MAX(AssignedToDate),
            @SelectedCount = COUNT(1)
        FROM @Selected;

        IF @HotelId IS NULL THROW 51300, 'Booking was not found.', 1;
        IF @RequestedCount < 2 OR @SelectedCount < 2 OR @SelectedCount <> @RequestedCount THROW 51302, 'At least two adjacent segments from the same booking are required.', 1;
        IF @BookingStatus NOT IN (N'Confirmed', N'CheckedIn') THROW 51303, 'Booking status does not allow room merge.', 1;
        IF @TargetAssignmentId IS NULL THROW 51301, 'Selected segments cannot be merged into the target room.', 1;
        IF EXISTS
        (
            SELECT 1
            FROM @Selected currentSegment
            INNER JOIN @Selected previousSegment ON previousSegment.RowNumber = currentSegment.RowNumber - 1
            WHERE previousSegment.AssignedToDate <> currentSegment.AssignedFromDate
        )
            THROW 51304, 'Selected room segments are not adjacent.', 1;
        IF (SELECT COUNT(DISTINCT RoomTypeId) FROM @Selected) > 1 THROW 51305, 'Selected room segments have incompatible room types.', 1;

        IF EXISTS
        (
            SELECT 1
            FROM dbo.BookingRoomAssignments a WITH (UPDLOCK, HOLDLOCK)
            WHERE a.RoomId = @TargetRoomId
              AND a.BookingId <> @BookingId
              AND a.AssignmentStatus IN (N'Active', N'Assigned', N'CheckedIn')
              AND a.AssignedFromDate < @MergedToDate
              AND a.AssignedToDate > @MergedFromDate
        )
            THROW 51307, 'Target room is not available for the merged range.', 1;

        UPDATE dbo.BookingRoomAssignments
        SET AssignedFromDate = @MergedFromDate,
            AssignedToDate = @MergedToDate,
            IsSplitSegment = 0,
            SplitGroupId = NULL,
            SegmentNumber = NULL,
            ParentAssignmentId = NULL,
            ModifiedBy = @ActorId,
            ModifiedOnUtc = SYSUTCDATETIME()
        WHERE Id = @TargetAssignmentId;

        UPDATE dbo.BookingRoomAssignments
        SET AssignmentStatus = N'Changed',
            ModifiedBy = @ActorId,
            ModifiedOnUtc = SYSUTCDATETIME()
        WHERE BookingId = @BookingId
          AND Id <> @TargetAssignmentId
          AND Id IN (SELECT TRY_CONVERT(UNIQUEIDENTIFIER, value) FROM STRING_SPLIT(@AssignmentIdsCsv, N','));

        INSERT INTO dbo.BookingPlannerActionLogs (HotelId, BookingId, RoomId, ActionType, OldValueJson, NewValueJson, Reason, PerformedBy)
        VALUES
        (
            @HotelId,
            @BookingId,
            @TargetRoomId,
            N'MergeRoom',
            (SELECT @AssignmentIdsCsv AS assignmentIds FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
            (SELECT @TargetRoomId AS targetRoomId, @MergedFromDate AS fromDate, @MergedToDate AS toDate FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
            @Reason,
            @ActorId
        );

        COMMIT TRANSACTION;

        SELECT CAST(1 AS BIT) AS Success, N'Room segments merged successfully.' AS Message;
        SELECT a.Id AS RoomAssignmentId, r.RoomNumber, a.AssignedFromDate AS FromDate, a.AssignedToDate AS ToDate
        FROM dbo.BookingRoomAssignments a
        INNER JOIN dbo.Rooms r ON r.RoomId = a.RoomId
        WHERE a.Id = @TargetAssignmentId;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO
