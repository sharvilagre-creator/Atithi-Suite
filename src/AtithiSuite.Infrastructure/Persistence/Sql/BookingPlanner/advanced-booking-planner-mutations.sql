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

IF OBJECT_ID(N'dbo.BookingModificationHistory', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.BookingModificationHistory
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_BookingModificationHistory_Id DEFAULT NEWSEQUENTIALID(),
        HotelId UNIQUEIDENTIFIER NOT NULL,
        BookingId UNIQUEIDENTIFIER NOT NULL,
        ActionType NVARCHAR(50) NOT NULL,
        OldValueJson NVARCHAR(MAX) NULL,
        NewValueJson NVARCHAR(MAX) NULL,
        Reason NVARCHAR(500) NULL,
        ModifiedBy UNIQUEIDENTIFIER NULL,
        ModifiedOnUtc DATETIME2(7) NOT NULL CONSTRAINT DF_BookingModificationHistory_ModifiedOnUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_BookingModificationHistory PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_BookingModificationHistory_Hotels FOREIGN KEY (HotelId) REFERENCES dbo.Hotels (HotelId),
        CONSTRAINT FK_BookingModificationHistory_Bookings FOREIGN KEY (BookingId) REFERENCES dbo.Bookings (BookingId),
        CONSTRAINT FK_BookingModificationHistory_Users FOREIGN KEY (ModifiedBy) REFERENCES dbo.Users (UserId)
    );
END
GO

IF OBJECT_ID(N'dbo.BookingModificationHistory', N'U') IS NOT NULL
BEGIN
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BookingModificationHistory_Booking_Date' AND object_id = OBJECT_ID(N'dbo.BookingModificationHistory'))
        CREATE INDEX IX_BookingModificationHistory_Booking_Date ON dbo.BookingModificationHistory (BookingId, ModifiedOnUtc);

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BookingModificationHistory_Hotel_Date' AND object_id = OBJECT_ID(N'dbo.BookingModificationHistory'))
        CREATE INDEX IX_BookingModificationHistory_Hotel_Date ON dbo.BookingModificationHistory (HotelId, ModifiedOnUtc);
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
    @HotelId UNIQUEIDENTIFIER,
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
    DECLARE @BookingHotelId UNIQUEIDENTIFIER;
    DECLARE @OldTotal DECIMAL(18,2) = 0;
    DECLARE @PaidAmount DECIMAL(18,2) = 0;
    DECLARE @OldRoomTypeId UNIQUEIDENTIFIER;
    DECLARE @NewRoomTypeId UNIQUEIDENTIFIER;
    DECLARE @CurrentRowVersion VARBINARY(8);
    DECLARE @MinimumBookingNights INT = 1;
    DECLARE @MaximumBookingNights INT = NULL;

    SELECT
        @BookingHotelId = b.HotelId,
        @BookingStatus = b.BookingStatus,
        @OldTotal = COALESCE(b.GrandTotalAmount, b.TotalAmount, 0),
        @PaidAmount = COALESCE(b.PaidAmount, b.AmountPaid, 0),
        @CurrentRowVersion = b.RowVersion
    FROM dbo.Bookings b
    WHERE b.BookingId = @BookingId;

    SELECT @OldRoomTypeId = r.RoomTypeId
    FROM dbo.Rooms r
    WHERE r.RoomId = @FromRoomId
      AND r.HotelId = @HotelId;

    SELECT @NewRoomTypeId = r.RoomTypeId
    FROM dbo.Rooms r
    WHERE r.RoomId = @ToRoomId
      AND r.HotelId = @HotelId;

    IF @HotelId IS NULL OR @HotelId = '00000000-0000-0000-0000-000000000000' INSERT INTO @Errors VALUES (N'Hotel is required.');
    IF @BookingStatus IS NULL INSERT INTO @Errors VALUES (N'Booking was not found.');
    IF @BookingHotelId IS NOT NULL AND @BookingHotelId <> @HotelId INSERT INTO @Errors VALUES (N'Booking does not belong to the selected hotel.');
    IF @CurrentRowVersion IS NOT NULL AND @BookingRowVersion IS NOT NULL AND @CurrentRowVersion <> @BookingRowVersion INSERT INTO @Errors VALUES (N'Booking was changed by another user. Refresh the room rack and try again.');
    IF @NewCheckoutDate <= @NewCheckInDate INSERT INTO @Errors VALUES (N'Checkout date must be after check-in date.');
    IF @BookingStatus IN (N'Cancelled', N'NoShow', N'CheckedOut', N'Expired', N'Failed') INSERT INTO @Errors VALUES (N'Booking status does not allow planner movement.');
    IF @BookingStatus = N'CheckedIn' AND (@OldCheckInDate <> @NewCheckInDate OR @OldCheckoutDate <> @NewCheckoutDate) INSERT INTO @Errors VALUES (N'Checked-in date changes must use the stay modification or checkout workflow.');

    IF NOT EXISTS
    (
        SELECT 1
        FROM dbo.BookingRoomAssignments a
        WHERE a.Id = @RoomAssignmentId
          AND a.HotelId = @HotelId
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
          AND r.HotelId = @HotelId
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
          AND a.HotelId = @HotelId
          AND a.Id <> @RoomAssignmentId
          AND a.AssignmentStatus IN (N'Active', N'Assigned', N'CheckedIn')
          AND a.AssignedFromDate < @NewCheckoutDate
          AND a.AssignedToDate > @NewCheckInDate
    )
        INSERT INTO @Errors VALUES (N'Room is already assigned for the selected dates.');

    IF @OldRoomTypeId IS NOT NULL AND @NewRoomTypeId IS NOT NULL AND @OldRoomTypeId <> @NewRoomTypeId
        INSERT INTO @Errors VALUES (N'Different room type move requires the room-type change workflow.');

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
    @HotelId UNIQUEIDENTIFIER,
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
        DECLARE @BookingHotelId UNIQUEIDENTIFIER;
        DECLARE @BookingStatus NVARCHAR(30);
        DECLARE @OldRoomId UNIQUEIDENTIFIER;
        DECLARE @BookingRoomLineId UNIQUEIDENTIFIER;
        DECLARE @OldRoomTypeId UNIQUEIDENTIFIER;
        DECLARE @NewRoomTypeId UNIQUEIDENTIFIER;
        DECLARE @OldCheckInDate DATE;
        DECLARE @OldCheckoutDate DATE;
        DECLARE @OldValueJson NVARCHAR(MAX);
        DECLARE @NewValueJson NVARCHAR(MAX);
        DECLARE @NewRoomNumber NVARCHAR(50);
        DECLARE @NewGrandTotal DECIMAL(18,2);
        DECLARE @PaymentStatus NVARCHAR(30);
        DECLARE @MinimumBookingNights INT = 1;
        DECLARE @MaximumBookingNights INT = NULL;
        DECLARE @NewNights INT = DATEDIFF(DAY, @NewCheckInDate, @NewCheckoutDate);

        SELECT
            @BookingHotelId = b.HotelId,
            @BookingStatus = b.BookingStatus,
            @OldCheckInDate = b.CheckInDate,
            @OldCheckoutDate = b.CheckoutDate,
            @NewGrandTotal = COALESCE(b.GrandTotalAmount, b.TotalAmount, 0),
            @PaymentStatus = b.PaymentStatus
        FROM dbo.Bookings b WITH (UPDLOCK, HOLDLOCK)
        WHERE b.BookingId = @BookingId;

        IF EXISTS (SELECT 1 FROM dbo.Bookings WHERE BookingId = @BookingId AND RowVersion <> @BookingRowVersion)
            THROW 51005, 'Booking was changed by another user. Refresh the room rack and try again.', 1;

        SELECT
            @OldRoomId = a.RoomId,
            @BookingRoomLineId = a.BookingRoomLineId,
            @OldRoomTypeId = r.RoomTypeId
        FROM dbo.BookingRoomAssignments a WITH (UPDLOCK, HOLDLOCK)
        INNER JOIN dbo.Rooms r ON r.RoomId = a.RoomId AND r.HotelId = @HotelId
        WHERE a.Id = @RoomAssignmentId
          AND a.HotelId = @HotelId
          AND a.BookingId = @BookingId
          AND a.AssignmentStatus IN (N'Active', N'Assigned', N'CheckedIn');

        SELECT @NewRoomNumber = r.RoomNumber, @NewRoomTypeId = r.RoomTypeId
        FROM dbo.Rooms r
        WHERE r.RoomId = @ToRoomId
          AND r.HotelId = @HotelId;

        IF @HotelId IS NULL OR @HotelId = '00000000-0000-0000-0000-000000000000' THROW 51010, 'Hotel is required.', 1;
        IF @BookingHotelId IS NULL THROW 51000, 'Booking was not found.', 1;
        IF @BookingHotelId <> @HotelId THROW 51011, 'Booking does not belong to the selected hotel.', 1;
        IF @OldRoomId IS NULL THROW 51001, 'Current room assignment was not found.', 1;
        IF @NewRoomNumber IS NULL THROW 51007, 'Target room is not ready for booking assignment.', 1;
        IF @OldRoomTypeId IS NOT NULL AND @NewRoomTypeId IS NOT NULL AND @OldRoomTypeId <> @NewRoomTypeId
            THROW 51012, 'Different room type move requires the room-type change workflow.', 1;
        IF @NewCheckoutDate <= @NewCheckInDate THROW 51002, 'Checkout date must be after check-in date.', 1;
        IF @BookingStatus IN (N'Cancelled', N'NoShow', N'CheckedOut', N'Expired', N'Failed') THROW 51003, 'Booking status does not allow planner movement.', 1;
        IF @BookingStatus = N'CheckedIn' AND (@OldCheckInDate <> @NewCheckInDate OR @OldCheckoutDate <> @NewCheckoutDate)
            THROW 51006, 'Checked-in date changes must use the stay modification or checkout workflow.', 1;

        IF NOT EXISTS
        (
            SELECT 1
            FROM dbo.Rooms r
            WHERE r.RoomId = @ToRoomId
              AND r.HotelId = @HotelId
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
              AND a.HotelId = @HotelId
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

        SET @NewValueJson =
        (
            SELECT @ToRoomId AS roomId, @NewCheckInDate AS checkInDate, @NewCheckoutDate AS checkoutDate
            FOR JSON PATH, WITHOUT_ARRAY_WRAPPER
        );

        -- Apply transaction flow: row version, status, room readiness, overlap, inventory,
        -- rates, booking dates, room lines, daily rates, inventories, assignment, totals,
        -- payment status, modification history, room move history, audit, commit.
        IF @OldCheckInDate <> @NewCheckInDate OR @OldCheckoutDate <> @NewCheckoutDate
        BEGIN
            DECLARE @ResizeResult TABLE
            (
                BookingId UNIQUEIDENTIFIER,
                BookingNumber NVARCHAR(50),
                NewCheckInDate DATE,
                NewCheckoutDate DATE,
                NewNights INT,
                NewGrandTotal DECIMAL(18,2),
                PaymentStatus NVARCHAR(30),
                BookingRowVersion VARBINARY(8)
            );

            INSERT INTO @ResizeResult
            EXEC dbo.sp_BookingPlanner_Resize
                @HotelId = @HotelId,
                @BookingId = @BookingId,
                @RoomAssignmentId = @RoomAssignmentId,
                @NewCheckInDate = @NewCheckInDate,
                @NewCheckoutDate = @NewCheckoutDate,
                @Reason = @Reason,
                @BookingRowVersion = @BookingRowVersion,
                @PreviewToken = @PreviewToken,
                @ActorId = @ActorId;

            SELECT TOP (1)
                @NewGrandTotal = NewGrandTotal,
                @PaymentStatus = PaymentStatus
            FROM @ResizeResult;
        END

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
              @BookingRoomLineId;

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
            @NewValueJson,
            @Reason,
            @ActorId
        );

        INSERT INTO dbo.BookingModificationHistory (HotelId, BookingId, ActionType, OldValueJson, NewValueJson, Reason, ModifiedBy, ModifiedOnUtc)
        VALUES (@HotelId, @BookingId, N'DragMove', @OldValueJson, @NewValueJson, @Reason, @ActorId, SYSUTCDATETIME());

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
    @HotelId UNIQUEIDENTIFIER,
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
    DECLARE @BookingHotelId UNIQUEIDENTIFIER;
    DECLARE @BookingStatus NVARCHAR(30);
    DECLARE @OldTotal DECIMAL(18,2) = 0;
    DECLARE @PaidAmount DECIMAL(18,2) = 0;
    DECLARE @RoomId UNIQUEIDENTIFIER;
    DECLARE @CurrentRowVersion VARBINARY(8);
    DECLARE @MinimumBookingNights INT = 1;
    DECLARE @MaximumBookingNights INT = NULL;

    SELECT
        @BookingHotelId = b.HotelId,
        @BookingStatus = b.BookingStatus,
        @OldTotal = COALESCE(b.GrandTotalAmount, b.TotalAmount, 0),
        @PaidAmount = COALESCE(b.PaidAmount, b.AmountPaid, 0),
        @CurrentRowVersion = b.RowVersion
    FROM dbo.Bookings b
    WHERE b.BookingId = @BookingId;

    SELECT @RoomId = a.RoomId
    FROM dbo.BookingRoomAssignments a
    WHERE a.Id = @RoomAssignmentId
      AND a.HotelId = @HotelId
      AND a.BookingId = @BookingId
      AND a.AssignmentStatus IN (N'Active', N'Assigned', N'CheckedIn');

    IF @HotelId IS NULL OR @HotelId = '00000000-0000-0000-0000-000000000000' INSERT INTO @Errors VALUES (N'Hotel is required.');
    IF @BookingStatus IS NULL INSERT INTO @Errors VALUES (N'Booking was not found.');
    IF @BookingHotelId IS NOT NULL AND @BookingHotelId <> @HotelId INSERT INTO @Errors VALUES (N'Booking does not belong to the selected hotel.');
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
          AND a.HotelId = @HotelId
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
    @HotelId UNIQUEIDENTIFIER,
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

    SET TRANSACTION ISOLATION LEVEL SERIALIZABLE;

    BEGIN TRANSACTION;
    BEGIN TRY
        DECLARE @BookingHotelId UNIQUEIDENTIFIER;
        DECLARE @OldCheckInDate DATE;
        DECLARE @OldCheckoutDate DATE;
        DECLARE @BookingStatus NVARCHAR(30);
        DECLARE @BookingRoomLineId UNIQUEIDENTIFIER;
        DECLARE @RoomId UNIQUEIDENTIFIER;
        DECLARE @RoomTypeId UNIQUEIDENTIFIER;
        DECLARE @RatePlanId UNIQUEIDENTIFIER;
        DECLARE @NumberOfRooms INT = 1;
        DECLARE @OldGrandTotal DECIMAL(18,2) = 0;
        DECLARE @PaidAmount DECIMAL(18,2) = 0;
        DECLARE @NewRoomCharges DECIMAL(18,2) = 0;
        DECLARE @NewExtraAdultAmount DECIMAL(18,2) = 0;
        DECLARE @NewExtraChildAmount DECIMAL(18,2) = 0;
        DECLARE @NewExtraBedAmount DECIMAL(18,2) = 0;
        DECLARE @NewDiscountAmount DECIMAL(18,2) = 0;
        DECLARE @NewTaxAmount DECIMAL(18,2) = 0;
        DECLARE @NewGrandTotal DECIMAL(18,2) = 0;
        DECLARE @NewBalanceAmount DECIMAL(18,2) = 0;
        DECLARE @NewRefundDueAmount DECIMAL(18,2) = 0;
        DECLARE @NewPaymentStatus NVARCHAR(30) = N'Unpaid';
        DECLARE @OldValueJson NVARCHAR(MAX);
        DECLARE @NewValueJson NVARCHAR(MAX);
        DECLARE @NowUtc DATETIME2(7) = SYSUTCDATETIME();
        DECLARE @MinimumBookingNights INT = 1;
        DECLARE @MaximumBookingNights INT = NULL;
        DECLARE @NewNights INT = DATEDIFF(DAY, @NewCheckInDate, @NewCheckoutDate);
        DECLARE @OldNights INT;

        SELECT
            @BookingHotelId = HotelId,
            @OldCheckInDate = CheckInDate,
            @OldCheckoutDate = CheckoutDate,
            @BookingStatus = BookingStatus,
            @OldGrandTotal = COALESCE(GrandTotalAmount, TotalAmount, 0),
            @PaidAmount = COALESCE(PaidAmount, AmountPaid, 0)
        FROM dbo.Bookings WITH (UPDLOCK, HOLDLOCK)
        WHERE BookingId = @BookingId;

        IF @HotelId IS NULL OR @HotelId = '00000000-0000-0000-0000-000000000000' THROW 51114, 'Hotel is required.', 1;
        IF @BookingHotelId IS NULL THROW 51100, 'Booking was not found.', 1;
        IF @BookingHotelId <> @HotelId THROW 51115, 'Booking does not belong to the selected hotel.', 1;
        IF EXISTS (SELECT 1 FROM dbo.Bookings WHERE BookingId = @BookingId AND RowVersion <> @BookingRowVersion)
            THROW 51103, 'Booking was changed by another user. Refresh the room rack and try again.', 1;
        IF @NewCheckoutDate <= @NewCheckInDate THROW 51101, 'Checkout date must be after check-in date.', 1;
        IF @BookingStatus IN (N'CheckedOut', N'Cancelled', N'NoShow') THROW 51102, 'Booking status does not allow resize.', 1;
        IF @BookingStatus = N'CheckedIn' AND @NewCheckoutDate < @OldCheckoutDate THROW 51104, 'Checked-in shorten stay must use early checkout.', 1;

        SET @OldNights = DATEDIFF(DAY, @OldCheckInDate, @OldCheckoutDate);

        SELECT TOP (1)
            @BookingRoomLineId = a.BookingRoomLineId,
            @RoomId = a.RoomId
        FROM dbo.BookingRoomAssignments a WITH (UPDLOCK, HOLDLOCK)
        WHERE a.Id = @RoomAssignmentId
          AND a.HotelId = @HotelId
          AND a.BookingId = @BookingId
          AND a.AssignmentStatus IN (N'Active', N'Assigned', N'CheckedIn');

        IF @BookingRoomLineId IS NULL THROW 51107, 'Room assignment was not found.', 1;

        SELECT TOP (1)
            @RoomTypeId = brl.RoomTypeId,
            @RatePlanId = brl.RatePlanId,
            @NumberOfRooms = COALESCE(NULLIF(brl.NumberOfRooms, 0), 1)
        FROM dbo.BookingRoomLines brl WITH (UPDLOCK, HOLDLOCK)
        WHERE brl.BookingId = @BookingId
          AND COALESCE(brl.Id, brl.BookingRoomLineId) = @BookingRoomLineId
          AND COALESCE(brl.LineStatus, N'Active') = N'Active';

        IF @RoomTypeId IS NULL THROW 51108, 'Booking room line was not found.', 1;

        IF EXISTS
        (
            SELECT 1
            FROM dbo.BookingRoomAssignments a WITH (UPDLOCK, HOLDLOCK)
            WHERE a.RoomId = @RoomId
              AND a.HotelId = @HotelId
              AND a.Id <> @RoomAssignmentId
              AND a.AssignmentStatus IN (N'Active', N'Assigned', N'CheckedIn')
              AND a.AssignedFromDate < @NewCheckoutDate
              AND a.AssignedToDate > @NewCheckInDate
        )
            THROW 51109, 'Room is already assigned for the resized dates.', 1;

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

        DECLARE @OldDates TABLE (StayDate DATE NOT NULL PRIMARY KEY);
        DECLARE @NewDates TABLE (StayDate DATE NOT NULL PRIMARY KEY);
        DECLARE @AddedDates TABLE (StayDate DATE NOT NULL PRIMARY KEY);
        DECLARE @RemovedDates TABLE (StayDate DATE NOT NULL PRIMARY KEY);

        ;WITH OldDateRange AS
        (
            SELECT @OldCheckInDate AS StayDate
            UNION ALL
            SELECT DATEADD(DAY, 1, StayDate)
            FROM OldDateRange
            WHERE DATEADD(DAY, 1, StayDate) < @OldCheckoutDate
        )
        INSERT INTO @OldDates (StayDate)
        SELECT StayDate
        FROM OldDateRange
        OPTION (MAXRECURSION 32767);

        ;WITH NewDateRange AS
        (
            SELECT @NewCheckInDate AS StayDate
            UNION ALL
            SELECT DATEADD(DAY, 1, StayDate)
            FROM NewDateRange
            WHERE DATEADD(DAY, 1, StayDate) < @NewCheckoutDate
        )
        INSERT INTO @NewDates (StayDate)
        SELECT StayDate
        FROM NewDateRange
        OPTION (MAXRECURSION 32767);

        INSERT INTO @AddedDates (StayDate)
        SELECT StayDate FROM @NewDates
        EXCEPT
        SELECT StayDate FROM @OldDates;

        INSERT INTO @RemovedDates (StayDate)
        SELECT StayDate FROM @OldDates
        EXCEPT
        SELECT StayDate FROM @NewDates;

        IF @BookingStatus <> N'Draft'
        BEGIN
            UPDATE ri WITH (UPDLOCK, HOLDLOCK)
            SET BookedRooms = CASE WHEN ri.BookedRooms >= @NumberOfRooms THEN ri.BookedRooms - @NumberOfRooms ELSE 0 END,
                ModifiedBy = @ActorId,
                ModifiedOnUtc = @NowUtc
            FROM dbo.RoomInventories ri
            INNER JOIN @RemovedDates rd
                ON rd.StayDate = ri.InventoryDate
            WHERE ri.HotelId = @HotelId
              AND ri.RoomTypeId = @RoomTypeId;

            IF @@ROWCOUNT <> (SELECT COUNT(1) FROM @RemovedDates)
                THROW 51110, 'Failed to release inventory for removed dates.', 1;

            IF EXISTS
            (
                SELECT 1
                FROM @AddedDates ad
                LEFT JOIN dbo.RoomInventories ri WITH (UPDLOCK, HOLDLOCK)
                    ON ri.HotelId = @HotelId
                   AND ri.RoomTypeId = @RoomTypeId
                   AND ri.InventoryDate = ad.StayDate
                WHERE ri.Id IS NULL
                   OR ri.StopSell = 1
                   OR ri.Status <> N'Active'
                   OR (ri.TotalRooms - ri.BookedRooms - ri.BlockedRooms) < @NumberOfRooms
            )
                THROW 51111, 'Inventory is not available for the resized dates.', 1;

            UPDATE ri WITH (UPDLOCK, HOLDLOCK)
            SET BookedRooms = ri.BookedRooms + @NumberOfRooms,
                ModifiedBy = @ActorId,
                ModifiedOnUtc = @NowUtc
            FROM dbo.RoomInventories ri
            INNER JOIN @AddedDates ad
                ON ad.StayDate = ri.InventoryDate
            WHERE ri.HotelId = @HotelId
              AND ri.RoomTypeId = @RoomTypeId;

            IF @@ROWCOUNT <> (SELECT COUNT(1) FROM @AddedDates)
                THROW 51112, 'Failed to reserve inventory for added dates.', 1;
        END

        IF OBJECT_ID(N'dbo.RoomRateCalendars', N'U') IS NOT NULL
           AND EXISTS
           (
                SELECT 1
                FROM @AddedDates ad
                LEFT JOIN dbo.RoomRateCalendars rrc
                    ON rrc.HotelId = @HotelId
                   AND rrc.RoomTypeId = @RoomTypeId
                   AND rrc.RatePlanId = @RatePlanId
                   AND rrc.RateDate = ad.StayDate
                   AND rrc.Status = N'Active'
                   AND rrc.StopSell = 0
                WHERE rrc.Id IS NULL
           )
            THROW 51113, 'Rate calendar is missing or stopped for one or more added dates.', 1;

        DECLARE @TemplateRoomRate DECIMAL(18,2) = 0;
        DECLARE @TemplateExtraAdultAmount DECIMAL(18,2) = 0;
        DECLARE @TemplateExtraChildAmount DECIMAL(18,2) = 0;
        DECLARE @TemplateExtraBedAmount DECIMAL(18,2) = 0;
        DECLARE @TemplateDiscountAmount DECIMAL(18,2) = 0;
        DECLARE @TemplateTaxProfileId INT = NULL;
        DECLARE @TemplateTaxPercentage DECIMAL(7,4) = 0;

        SELECT
            @TemplateRoomRate = COALESCE(AVG(COALESCE(RoomRate, BaseRate, RoomCharge, 0)), 0),
            @TemplateExtraAdultAmount = COALESCE(AVG(COALESCE(ExtraAdultAmount, ExtraAdultRate, 0)), 0),
            @TemplateExtraChildAmount = COALESCE(AVG(COALESCE(ExtraChildAmount, ExtraChildRate, 0)), 0),
            @TemplateExtraBedAmount = COALESCE(AVG(COALESCE(ExtraBedAmount, ExtraBedRate, 0)), 0),
            @TemplateDiscountAmount = COALESCE(AVG(COALESCE(DiscountAmount, 0)), 0),
            @TemplateTaxPercentage = COALESCE(AVG(COALESCE(TaxPercentage, 0)), 0)
        FROM dbo.BookingDailyRates WITH (UPDLOCK, HOLDLOCK)
        WHERE BookingId = @BookingId
          AND BookingRoomLineId = @BookingRoomLineId;

        SELECT TOP (1)
            @TemplateTaxProfileId = TaxProfileId
        FROM dbo.BookingDailyRates WITH (UPDLOCK, HOLDLOCK)
        WHERE BookingId = @BookingId
          AND BookingRoomLineId = @BookingRoomLineId
          AND TaxProfileId IS NOT NULL
        ORDER BY StayDate DESC;

        IF @TemplateRoomRate = 0 AND @OldNights > 0
        BEGIN
            SELECT @TemplateRoomRate = COALESCE(LineTotalAmount, 0) / @OldNights
            FROM dbo.BookingRoomLines
            WHERE BookingId = @BookingId
              AND COALESCE(Id, BookingRoomLineId) = @BookingRoomLineId;
        END

        DELETE dbo.BookingDailyRates
        WHERE BookingId = @BookingId
          AND BookingRoomLineId = @BookingRoomLineId
          AND (StayDate < @NewCheckInDate OR StayDate >= @NewCheckoutDate);

        DECLARE @RatesToInsert TABLE
        (
            StayDate DATE NOT NULL PRIMARY KEY,
            RoomRate DECIMAL(18,2) NOT NULL,
            ExtraAdultAmount DECIMAL(18,2) NOT NULL,
            ExtraChildAmount DECIMAL(18,2) NOT NULL,
            ExtraBedAmount DECIMAL(18,2) NOT NULL,
            DiscountAmount DECIMAL(18,2) NOT NULL,
            TaxProfileId INT NULL,
            TaxPercentage DECIMAL(7,4) NOT NULL,
            TaxAmount DECIMAL(18,2) NOT NULL,
            TotalAmount DECIMAL(18,2) NOT NULL
        );

        INSERT INTO @RatesToInsert
            (StayDate, RoomRate, ExtraAdultAmount, ExtraChildAmount, ExtraBedAmount, DiscountAmount, TaxProfileId, TaxPercentage, TaxAmount, TotalAmount)
        SELECT
            nd.StayDate,
            COALESCE(rrc.BaseRate, @TemplateRoomRate) AS RoomRate,
            @TemplateExtraAdultAmount AS ExtraAdultAmount,
            @TemplateExtraChildAmount AS ExtraChildAmount,
            @TemplateExtraBedAmount AS ExtraBedAmount,
            @TemplateDiscountAmount AS DiscountAmount,
            COALESCE(rrc.TaxProfileId, @TemplateTaxProfileId) AS TaxProfileId,
            @TemplateTaxPercentage AS TaxPercentage,
            CAST(((COALESCE(rrc.BaseRate, @TemplateRoomRate) + @TemplateExtraAdultAmount + @TemplateExtraChildAmount + @TemplateExtraBedAmount - @TemplateDiscountAmount) * @TemplateTaxPercentage) / 100.0 AS DECIMAL(18,2)) AS TaxAmount,
            CAST((COALESCE(rrc.BaseRate, @TemplateRoomRate) + @TemplateExtraAdultAmount + @TemplateExtraChildAmount + @TemplateExtraBedAmount - @TemplateDiscountAmount)
                + (((COALESCE(rrc.BaseRate, @TemplateRoomRate) + @TemplateExtraAdultAmount + @TemplateExtraChildAmount + @TemplateExtraBedAmount - @TemplateDiscountAmount) * @TemplateTaxPercentage) / 100.0) AS DECIMAL(18,2)) AS TotalAmount
        FROM @NewDates nd
        LEFT JOIN dbo.BookingDailyRates existing
            ON existing.BookingId = @BookingId
           AND existing.BookingRoomLineId = @BookingRoomLineId
           AND existing.StayDate = nd.StayDate
        LEFT JOIN dbo.RoomRateCalendars rrc
            ON rrc.HotelId = @HotelId
           AND rrc.RoomTypeId = @RoomTypeId
           AND rrc.RatePlanId = @RatePlanId
           AND rrc.RateDate = nd.StayDate
           AND rrc.Status = N'Active'
           AND rrc.StopSell = 0
        WHERE existing.Id IS NULL;

        INSERT INTO dbo.BookingDailyRates
            (BookingDailyRateId, Id, BookingId, BookingRoomLineId, RateDate, StayDate,
             BaseRate, RoomCharge, RoomRate, ExtraAdultAmount, ExtraChildAmount, ExtraBedAmount,
             ExtraAdultRate, ExtraChildRate, ExtraBedRate, DiscountAmount, TaxProfileId,
             TaxPercentage, TaxAmount, TotalAmount, CreatedOnUtc)
        SELECT
            NEWID(), NEWID(), @BookingId, @BookingRoomLineId, StayDate, StayDate,
            RoomRate, RoomRate, RoomRate, ExtraAdultAmount, ExtraChildAmount, ExtraBedAmount,
            ExtraAdultAmount, ExtraChildAmount, ExtraBedAmount, DiscountAmount, TaxProfileId,
            TaxPercentage, TaxAmount, TotalAmount, @NowUtc
        FROM @RatesToInsert;

        SELECT
            @NewRoomCharges = COALESCE(SUM(COALESCE(RoomCharge, RoomRate, BaseRate, 0)), 0),
            @NewExtraAdultAmount = COALESCE(SUM(COALESCE(ExtraAdultAmount, ExtraAdultRate, 0)), 0),
            @NewExtraChildAmount = COALESCE(SUM(COALESCE(ExtraChildAmount, ExtraChildRate, 0)), 0),
            @NewExtraBedAmount = COALESCE(SUM(COALESCE(ExtraBedAmount, ExtraBedRate, 0)), 0),
            @NewDiscountAmount = COALESCE(SUM(COALESCE(DiscountAmount, 0)), 0),
            @NewTaxAmount = COALESCE(SUM(COALESCE(TaxAmount, 0)), 0),
            @NewGrandTotal = COALESCE(SUM(COALESCE(TotalAmount, 0)), 0)
        FROM dbo.BookingDailyRates WITH (UPDLOCK, HOLDLOCK)
        WHERE BookingId = @BookingId
          AND BookingRoomLineId = @BookingRoomLineId
          AND StayDate >= @NewCheckInDate
          AND StayDate < @NewCheckoutDate;

        UPDATE dbo.BookingRoomLines
        SET BaseAmount = @NewRoomCharges,
            ExtraAdultAmount = @NewExtraAdultAmount,
            ExtraChildAmount = @NewExtraChildAmount,
            ExtraBedAmount = @NewExtraBedAmount,
            DiscountAmount = @NewDiscountAmount,
            TaxAmount = @NewTaxAmount,
            LineTotalAmount = @NewGrandTotal,
            ModifiedBy = @ActorId,
            ModifiedOnUtc = @NowUtc
        WHERE BookingId = @BookingId
          AND COALESCE(Id, BookingRoomLineId) = @BookingRoomLineId;

        SELECT
            @NewRoomCharges = COALESCE(SUM(COALESCE(BaseAmount, 0)), 0),
            @NewExtraAdultAmount = COALESCE(SUM(COALESCE(ExtraAdultAmount, 0)), 0),
            @NewExtraChildAmount = COALESCE(SUM(COALESCE(ExtraChildAmount, 0)), 0),
            @NewExtraBedAmount = COALESCE(SUM(COALESCE(ExtraBedAmount, 0)), 0),
            @NewDiscountAmount = COALESCE(SUM(COALESCE(DiscountAmount, 0)), 0),
            @NewTaxAmount = COALESCE(SUM(COALESCE(TaxAmount, 0)), 0),
            @NewGrandTotal = COALESCE(SUM(COALESCE(LineTotalAmount, 0)), 0)
        FROM dbo.BookingRoomLines WITH (UPDLOCK, HOLDLOCK)
        WHERE BookingId = @BookingId
          AND COALESCE(LineStatus, N'Active') = N'Active';

        SET @NewBalanceAmount = CASE WHEN @NewGrandTotal > @PaidAmount THEN @NewGrandTotal - @PaidAmount ELSE 0 END;
        SET @NewRefundDueAmount = CASE WHEN @PaidAmount > @NewGrandTotal THEN @PaidAmount - @NewGrandTotal ELSE 0 END;
        SET @NewPaymentStatus =
            CASE
                WHEN @NewRefundDueAmount > 0 THEN N'RefundDue'
                WHEN @PaidAmount <= 0 THEN N'Unpaid'
                WHEN @PaidAmount < @NewGrandTotal THEN N'PartiallyPaid'
                ELSE N'Paid'
            END;

        SET @OldValueJson =
        (
            SELECT @OldCheckInDate AS checkInDate, @OldCheckoutDate AS checkoutDate, @OldGrandTotal AS grandTotalAmount
            FOR JSON PATH, WITHOUT_ARRAY_WRAPPER
        );

        SET @NewValueJson =
        (
            SELECT @NewCheckInDate AS checkInDate, @NewCheckoutDate AS checkoutDate, @NewGrandTotal AS grandTotalAmount, @NewPaymentStatus AS paymentStatus
            FOR JSON PATH, WITHOUT_ARRAY_WRAPPER
        );

        UPDATE dbo.Bookings
        SET CheckInDate = @NewCheckInDate,
            CheckoutDate = @NewCheckoutDate,
            RoomCharges = @NewRoomCharges,
            BaseAmount = @NewRoomCharges + @NewExtraAdultAmount + @NewExtraChildAmount + @NewExtraBedAmount,
            ExtraAdultAmount = @NewExtraAdultAmount,
            ExtraChildAmount = @NewExtraChildAmount,
            ExtraBedAmount = @NewExtraBedAmount,
            DiscountAmount = @NewDiscountAmount,
            TaxAmount = @NewTaxAmount,
            GstAmount = @NewTaxAmount,
            SubTotalAmount = @NewRoomCharges + @NewExtraAdultAmount + @NewExtraChildAmount + @NewExtraBedAmount,
            TotalAmount = @NewGrandTotal,
            GrandTotalAmount = @NewGrandTotal,
            BalanceAmount = @NewBalanceAmount,
            RefundDueAmount = @NewRefundDueAmount,
            PaymentStatus = @NewPaymentStatus,
            ModifiedBy = @ActorId,
            ModifiedOnUtc = @NowUtc
        WHERE BookingId = @BookingId;

        UPDATE dbo.BookingRoomAssignments
        SET AssignedFromDate = @NewCheckInDate,
            AssignedToDate = @NewCheckoutDate,
            ModifiedBy = @ActorId,
            ModifiedOnUtc = @NowUtc
        WHERE Id = @RoomAssignmentId
          AND BookingId = @BookingId;

        INSERT INTO dbo.BookingPlannerActionLogs (HotelId, BookingId, RoomId, ActionType, OldValueJson, NewValueJson, Reason, PerformedBy)
        SELECT
            @HotelId,
            @BookingId,
            a.RoomId,
            N'Resize',
            @OldValueJson,
            @NewValueJson,
            @Reason,
            @ActorId
        FROM dbo.BookingRoomAssignments a
        WHERE a.Id = @RoomAssignmentId;

        INSERT INTO dbo.BookingModificationHistory (HotelId, BookingId, ActionType, OldValueJson, NewValueJson, Reason, ModifiedBy, ModifiedOnUtc)
        VALUES (@HotelId, @BookingId, N'Resize', @OldValueJson, @NewValueJson, @Reason, @ActorId, @NowUtc);

        INSERT INTO dbo.BookingStatusHistories
            (BookingStatusHistoryId, Id, BookingId, FromStatus, ToStatus, ChangedOnUtc, ChangedBy, Remarks, Reason, SourceAction)
        VALUES
            (NEWID(), NEWID(), @BookingId, @BookingStatus, @BookingStatus, @NowUtc, @ActorId,
             N'Booking stay dates resized from planner.', @Reason, N'PlannerResize');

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
    @HotelId UNIQUEIDENTIFIER,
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
    WHERE b.BookingId = @BookingId
      AND b.HotelId = @HotelId;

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

CREATE OR ALTER PROCEDURE dbo.sp_BookingPlanner_ModificationHistory
    @BookingId UNIQUEIDENTIFIER,
    @HotelId UNIQUEIDENTIFIER = NULL,
    @ActorId UNIQUEIDENTIFIER = NULL,
    @PageSize INT = 20
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Take INT = CASE WHEN @PageSize IS NULL OR @PageSize <= 0 THEN 20 WHEN @PageSize > 100 THEN 100 ELSE @PageSize END;

    SELECT TOP (@Take)
        h.Id,
        h.HotelId,
        h.BookingId,
        h.ActionType,
        h.OldValueJson,
        h.NewValueJson,
        h.Reason,
        h.ModifiedBy,
        u.FullName AS ModifiedByName,
        h.ModifiedOnUtc
    FROM dbo.BookingModificationHistory h
    LEFT JOIN dbo.Users u ON u.UserId = h.ModifiedBy
    WHERE h.BookingId = @BookingId
      AND (@HotelId IS NULL OR h.HotelId = @HotelId)
    ORDER BY h.ModifiedOnUtc DESC, h.Id DESC;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_BookingPlanner_RoomSplitPreview
    @HotelId UNIQUEIDENTIFIER,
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
    DECLARE @BookingHotelId UNIQUEIDENTIFIER;

    SELECT @BookingHotelId = b.HotelId, @BookingStatus = b.BookingStatus, @CurrentRowVersion = b.RowVersion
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
      AND a.HotelId = @HotelId
      AND a.BookingId = @BookingId
      AND a.AssignmentStatus IN (N'Active', N'Assigned', N'CheckedIn');

    SELECT @NewRoomNumber = RoomNumber, @NewRoomTypeId = RoomTypeId
    FROM dbo.Rooms
    WHERE RoomId = @NewRoomId
      AND HotelId = @HotelId;

    IF @HotelId IS NULL OR @HotelId = '00000000-0000-0000-0000-000000000000' INSERT INTO @Errors VALUES (N'Hotel is required.');
    IF @BookingHotelId IS NULL INSERT INTO @Errors VALUES (N'Booking was not found.');
    IF @BookingHotelId IS NOT NULL AND @BookingHotelId <> @HotelId INSERT INTO @Errors VALUES (N'Booking does not belong to the selected hotel.');
    IF @BookingStatus NOT IN (N'Confirmed', N'CheckedIn') INSERT INTO @Errors VALUES (N'Booking status does not allow room split.');
    IF @CurrentRowVersion IS NOT NULL AND @BookingRowVersion IS NOT NULL AND @CurrentRowVersion <> @BookingRowVersion INSERT INTO @Errors VALUES (N'Booking was changed by another user. Refresh the room rack and try again.');
    IF @SplitDate <= @FromDate OR @SplitDate >= @ToDate INSERT INTO @Errors VALUES (N'Split date must be inside the assigned stay range.');
    IF @CurrentRoomTypeId <> @NewRoomTypeId INSERT INTO @Errors VALUES (N'Different room type split requires manager-approved price preview.');
    IF NOT EXISTS
    (
        SELECT 1
        FROM dbo.Rooms r
        WHERE r.RoomId = @NewRoomId
          AND r.HotelId = @HotelId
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
          AND a.HotelId = @HotelId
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
    @HotelId UNIQUEIDENTIFIER,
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
        DECLARE @BookingHotelId UNIQUEIDENTIFIER;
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

        SELECT @BookingHotelId = HotelId, @BookingStatus = BookingStatus, @GuestId = PrimaryGuestId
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
          AND a.HotelId = @HotelId
          AND a.BookingId = @BookingId
          AND a.AssignmentStatus IN (N'Active', N'Assigned', N'CheckedIn');

        SELECT @NewRoomTypeId = RoomTypeId
        FROM dbo.Rooms
        WHERE RoomId = @NewRoomId
          AND HotelId = @HotelId;

        IF @HotelId IS NULL OR @HotelId = '00000000-0000-0000-0000-000000000000' THROW 51208, 'Hotel is required.', 1;
        IF @BookingHotelId IS NULL THROW 51200, 'Booking was not found.', 1;
        IF @BookingHotelId <> @HotelId THROW 51209, 'Booking does not belong to the selected hotel.', 1;
        IF @BookingRoomLineId IS NULL THROW 51201, 'Current assignment was not found.', 1;
        IF @BookingStatus NOT IN (N'Confirmed', N'CheckedIn') THROW 51203, 'Booking status does not allow room split.', 1;
        IF @SplitDate <= @FromDate OR @SplitDate >= @ToDate THROW 51202, 'Split date must be inside the assigned stay range.', 1;
        IF @CurrentRoomTypeId <> @NewRoomTypeId THROW 51204, 'Different room type split requires manager-approved price preview.', 1;
        IF NOT EXISTS
        (
            SELECT 1
            FROM dbo.Rooms r
            WHERE r.RoomId = @NewRoomId
              AND r.HotelId = @HotelId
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
              AND a.HotelId = @HotelId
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

        INSERT INTO dbo.BookingModificationHistory (HotelId, BookingId, ActionType, OldValueJson, NewValueJson, Reason, ModifiedBy, ModifiedOnUtc)
        VALUES
        (
            @HotelId,
            @BookingId,
            N'SplitRoom',
            (SELECT @OldRoomId AS roomId, @FromDate AS fromDate, @ToDate AS toDate FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
            (SELECT @OldRoomId AS firstRoomId, @NewRoomId AS secondRoomId, @SplitDate AS splitDate FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
            @Reason,
            @ActorId,
            SYSUTCDATETIME()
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
    @HotelId UNIQUEIDENTIFIER,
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
    DECLARE @BookingHotelId UNIQUEIDENTIFIER;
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

    SELECT @TargetRoomNumber = RoomNumber FROM dbo.Rooms WHERE RoomId = @TargetRoomId AND HotelId = @HotelId;
    SELECT @BookingHotelId = HotelId, @BookingStatus = BookingStatus, @CurrentRowVersion = RowVersion FROM dbo.Bookings WHERE BookingId = @BookingId;

    INSERT INTO @Selected (Id, RoomId, RoomTypeId, AssignedFromDate, AssignedToDate, RowNumber)
    SELECT a.Id, a.RoomId, r.RoomTypeId, a.AssignedFromDate, a.AssignedToDate,
           ROW_NUMBER() OVER (ORDER BY a.AssignedFromDate, a.AssignedToDate, a.Id)
    FROM dbo.BookingRoomAssignments a
    INNER JOIN STRING_SPLIT(@AssignmentIdsCsv, N',') ids ON a.Id = TRY_CONVERT(UNIQUEIDENTIFIER, ids.value)
    INNER JOIN dbo.Rooms r ON r.RoomId = a.RoomId
    WHERE a.BookingId = @BookingId
      AND a.HotelId = @HotelId
      AND a.AssignmentStatus IN (N'Active', N'Assigned', N'CheckedIn');

    SELECT @SelectedCount = COUNT(1), @MergedFromDate = MIN(AssignedFromDate), @MergedToDate = MAX(AssignedToDate)
    FROM @Selected;

    IF @HotelId IS NULL OR @HotelId = '00000000-0000-0000-0000-000000000000' INSERT INTO @Errors VALUES (N'Hotel is required.');
    IF @BookingHotelId IS NULL INSERT INTO @Errors VALUES (N'Booking was not found.');
    IF @BookingHotelId IS NOT NULL AND @BookingHotelId <> @HotelId INSERT INTO @Errors VALUES (N'Booking does not belong to the selected hotel.');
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
          AND a.HotelId = @HotelId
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
    @HotelId UNIQUEIDENTIFIER,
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
        DECLARE @BookingHotelId UNIQUEIDENTIFIER;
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

        SELECT @BookingHotelId = HotelId, @BookingStatus = BookingStatus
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
          AND a.HotelId = @HotelId
          AND a.AssignmentStatus IN (N'Active', N'Assigned', N'CheckedIn');

        SELECT
            @TargetAssignmentId = MIN(CASE WHEN RoomId = @TargetRoomId THEN Id END),
            @MergedFromDate = MIN(AssignedFromDate),
            @MergedToDate = MAX(AssignedToDate),
            @SelectedCount = COUNT(1)
        FROM @Selected;

        IF @HotelId IS NULL OR @HotelId = '00000000-0000-0000-0000-000000000000' THROW 51308, 'Hotel is required.', 1;
        IF @BookingHotelId IS NULL THROW 51300, 'Booking was not found.', 1;
        IF @BookingHotelId <> @HotelId THROW 51309, 'Booking does not belong to the selected hotel.', 1;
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
              AND a.HotelId = @HotelId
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

        INSERT INTO dbo.BookingModificationHistory (HotelId, BookingId, ActionType, OldValueJson, NewValueJson, Reason, ModifiedBy, ModifiedOnUtc)
        VALUES
        (
            @HotelId,
            @BookingId,
            N'MergeRoom',
            (SELECT @AssignmentIdsCsv AS assignmentIds FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
            (SELECT @TargetRoomId AS targetRoomId, @MergedFromDate AS fromDate, @MergedToDate AS toDate FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
            @Reason,
            @ActorId,
            SYSUTCDATETIME()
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
