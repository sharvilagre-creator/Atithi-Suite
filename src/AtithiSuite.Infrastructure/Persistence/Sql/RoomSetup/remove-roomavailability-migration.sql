SET XACT_ABORT ON;

-- Migration order:
-- 1. Run with @CanDropRoomAvailability = 0 and inspect both result sets.
-- 2. If manual legacy booked rows should become physical blocks, set
--    @MigrateUnknownBookedRowsToMaintenanceBlocks = 1 and rerun.
-- 3. Set @CanDropRoomAvailability = 1 only after UnresolvedBookedRows is 0.
--
-- Rollback:
-- Restore dbo.RoomAvailability from the pre-migration database backup if the
-- final drop has already been executed. The audit table intentionally remains
-- so support can see the reconciliation result that allowed the drop.

DECLARE @CanDropRoomAvailability BIT = 0;
DECLARE @MigrateUnknownBookedRowsToMaintenanceBlocks BIT = 0;
DECLARE @NowUtc DATETIME2(7) = SYSUTCDATETIME();

IF OBJECT_ID(N'dbo.RoomAvailabilityRemovalAudit', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.RoomAvailabilityRemovalAudit
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_RoomAvailabilityRemovalAudit_Id DEFAULT NEWSEQUENTIALID(),
        RunOnUtc DATETIME2(7) NOT NULL,
        TotalRows INT NOT NULL,
        BookedRows INT NOT NULL,
        UnresolvedBookedRows INT NOT NULL,
        MigratedMaintenanceBlocks INT NOT NULL,
        CanDropRoomAvailability BIT NOT NULL,
        MigrationStatus NVARCHAR(40) NOT NULL,
        Notes NVARCHAR(1000) NULL,
        CONSTRAINT PK_RoomAvailabilityRemovalAudit PRIMARY KEY CLUSTERED (Id)
    );
END;

IF OBJECT_ID(N'dbo.RoomAvailability', N'U') IS NULL
BEGIN
    INSERT INTO dbo.RoomAvailabilityRemovalAudit
        (RunOnUtc, TotalRows, BookedRows, UnresolvedBookedRows, MigratedMaintenanceBlocks, CanDropRoomAvailability, MigrationStatus, Notes)
    VALUES
        (@NowUtc, 0, 0, 0, 0, @CanDropRoomAvailability, N'Skipped', N'dbo.RoomAvailability does not exist.');

    SELECT
        CAST(1 AS BIT) AS IsResolved,
        CAST(0 AS INT) AS TotalRows,
        CAST(0 AS INT) AS BookedRows,
        CAST(0 AS INT) AS UnresolvedBookedRows,
        CAST(0 AS INT) AS MigratedMaintenanceBlocks,
        @CanDropRoomAvailability AS CanDropRoomAvailability,
        N'dbo.RoomAvailability does not exist.' AS Message;
    RETURN;
END;

CREATE TABLE #RoomAvailabilityReconciliation
(
    RoomId UNIQUEIDENTIFIER NOT NULL,
    HotelId UNIQUEIDENTIFIER NULL,
    RoomTypeId UNIQUEIDENTIFIER NULL,
    AvailabilityDate DATE NOT NULL,
    IsBooked BIT NOT NULL,
    Classification NVARCHAR(60) NOT NULL,
    RequiresManualReview BIT NOT NULL,
    ActionTaken NVARCHAR(120) NOT NULL,
    Notes NVARCHAR(500) NULL
);

INSERT INTO #RoomAvailabilityReconciliation
    (RoomId, HotelId, RoomTypeId, AvailabilityDate, IsBooked, Classification, RequiresManualReview, ActionTaken, Notes)
SELECT
    ra.RoomId,
    r.HotelId,
    r.RoomTypeId,
    ra.[Date],
    ra.IsBooked,
    CASE
        WHEN r.RoomId IS NULL THEN N'MissingPhysicalRoom'
        WHEN ra.IsBooked = 0 THEN N'AvailableRow'
        WHEN EXISTS
        (
            SELECT 1
            FROM dbo.BookingRoomAssignments bra
            INNER JOIN dbo.Bookings b ON b.BookingId = bra.BookingId
            WHERE bra.RoomId = ra.RoomId
              AND ISNULL(b.IsDeleted, 0) = 0
              AND ISNULL(b.BookingStatus, N'') NOT IN (N'Cancelled', N'Expired', N'NoShow')
              AND ISNULL(bra.AssignmentStatus, N'Active') IN (N'Active', N'Assigned', N'CheckedIn', N'CheckedOut')
              AND ra.[Date] >= COALESCE(bra.AssignedFromDate, b.CheckInDate)
              AND ra.[Date] < COALESCE(bra.AssignedToDate, b.CheckOutDate)
        ) THEN N'BookedByAssignment'
        WHEN EXISTS
        (
            SELECT 1
            FROM dbo.BookingRooms br
            INNER JOIN dbo.Bookings b ON b.BookingId = br.BookingId
            WHERE br.RoomId = ra.RoomId
              AND ISNULL(b.IsDeleted, 0) = 0
              AND ISNULL(b.BookingStatus, N'') NOT IN (N'Cancelled', N'Expired', N'NoShow')
              AND ra.[Date] >= b.CheckInDate
              AND ra.[Date] < b.CheckOutDate
        ) THEN N'BookedByLegacyBookingRoom'
        WHEN EXISTS
        (
            SELECT 1
            FROM dbo.RoomMaintenanceBlocks rmb
            WHERE rmb.RoomId = ra.RoomId
              AND rmb.BlockStatus = N'Active'
              AND ra.[Date] >= rmb.FromDate
              AND ra.[Date] < rmb.ToDate
        ) THEN N'ExistingMaintenanceBlock'
        ELSE N'ManualOrUnknownBlock'
    END,
    CASE
        WHEN r.RoomId IS NULL THEN 1
        WHEN ra.IsBooked = 1
         AND NOT EXISTS
         (
             SELECT 1
             FROM dbo.BookingRoomAssignments bra
             INNER JOIN dbo.Bookings b ON b.BookingId = bra.BookingId
             WHERE bra.RoomId = ra.RoomId
               AND ISNULL(b.IsDeleted, 0) = 0
               AND ISNULL(b.BookingStatus, N'') NOT IN (N'Cancelled', N'Expired', N'NoShow')
               AND ISNULL(bra.AssignmentStatus, N'Active') IN (N'Active', N'Assigned', N'CheckedIn', N'CheckedOut')
               AND ra.[Date] >= COALESCE(bra.AssignedFromDate, b.CheckInDate)
               AND ra.[Date] < COALESCE(bra.AssignedToDate, b.CheckOutDate)
         )
         AND NOT EXISTS
         (
             SELECT 1
             FROM dbo.BookingRooms br
             INNER JOIN dbo.Bookings b ON b.BookingId = br.BookingId
             WHERE br.RoomId = ra.RoomId
               AND ISNULL(b.IsDeleted, 0) = 0
               AND ISNULL(b.BookingStatus, N'') NOT IN (N'Cancelled', N'Expired', N'NoShow')
               AND ra.[Date] >= b.CheckInDate
               AND ra.[Date] < b.CheckOutDate
         )
         AND NOT EXISTS
         (
             SELECT 1
             FROM dbo.RoomMaintenanceBlocks rmb
             WHERE rmb.RoomId = ra.RoomId
               AND rmb.BlockStatus = N'Active'
               AND ra.[Date] >= rmb.FromDate
               AND ra.[Date] < rmb.ToDate
         ) THEN 1
        ELSE 0
    END,
    N'ClassifiedOnly',
    NULL
FROM dbo.RoomAvailability ra
LEFT JOIN dbo.Rooms r ON r.RoomId = ra.RoomId;

IF @MigrateUnknownBookedRowsToMaintenanceBlocks = 1
BEGIN
    INSERT INTO dbo.RoomMaintenanceBlocks
        (Id, HotelId, RoomId, MaintenanceRequestId, BlockType, Reason, FromDate, ToDate, Description, BlockStatus, CreatedOnUtc)
    SELECT
        NEWID(),
        reconciliation.HotelId,
        reconciliation.RoomId,
        NULL,
        N'OwnerBlocked',
        N'Legacy RoomAvailability manual block',
        reconciliation.AvailabilityDate,
        DATEADD(DAY, 1, reconciliation.AvailabilityDate),
        N'Migrated from dbo.RoomAvailability before table removal.',
        N'Active',
        @NowUtc
    FROM #RoomAvailabilityReconciliation reconciliation
    WHERE reconciliation.Classification = N'ManualOrUnknownBlock'
      AND reconciliation.HotelId IS NOT NULL
      AND NOT EXISTS
      (
          SELECT 1
          FROM dbo.RoomMaintenanceBlocks existing
          WHERE existing.RoomId = reconciliation.RoomId
            AND existing.BlockStatus = N'Active'
            AND reconciliation.AvailabilityDate >= existing.FromDate
            AND reconciliation.AvailabilityDate < existing.ToDate
      );

    ;WITH MigratedBlocks AS
    (
        SELECT HotelId, RoomTypeId, AvailabilityDate, COUNT(1) AS BlockedRooms
        FROM #RoomAvailabilityReconciliation
        WHERE Classification = N'ManualOrUnknownBlock'
          AND HotelId IS NOT NULL
          AND RoomTypeId IS NOT NULL
        GROUP BY HotelId, RoomTypeId, AvailabilityDate
    )
    UPDATE ri
    SET BlockedRooms = CASE
            WHEN ri.BookedRooms + ri.BlockedRooms + mb.BlockedRooms > ri.TotalRooms THEN ri.TotalRooms - ri.BookedRooms
            ELSE ri.BlockedRooms + mb.BlockedRooms
        END,
        ModifiedOnUtc = @NowUtc
    FROM dbo.RoomInventories ri WITH (UPDLOCK, HOLDLOCK)
    INNER JOIN MigratedBlocks mb
        ON mb.HotelId = ri.HotelId
       AND mb.RoomTypeId = ri.RoomTypeId
       AND mb.AvailabilityDate = ri.InventoryDate;

    UPDATE #RoomAvailabilityReconciliation
    SET Classification = N'MigratedMaintenanceBlock',
        RequiresManualReview = 0,
        ActionTaken = N'Inserted RoomMaintenanceBlocks and adjusted RoomInventories.BlockedRooms'
    WHERE Classification = N'ManualOrUnknownBlock'
      AND HotelId IS NOT NULL
      AND RoomTypeId IS NOT NULL;
END;

DECLARE @TotalRows INT = (SELECT COUNT(1) FROM #RoomAvailabilityReconciliation);
DECLARE @BookedRows INT = (SELECT COUNT(1) FROM #RoomAvailabilityReconciliation WHERE IsBooked = 1);
DECLARE @UnresolvedBookedRows INT = (SELECT COUNT(1) FROM #RoomAvailabilityReconciliation WHERE RequiresManualReview = 1);
DECLARE @MigratedMaintenanceBlocks INT = (SELECT COUNT(1) FROM #RoomAvailabilityReconciliation WHERE Classification = N'MigratedMaintenanceBlock');

INSERT INTO dbo.RoomAvailabilityRemovalAudit
    (RunOnUtc, TotalRows, BookedRows, UnresolvedBookedRows, MigratedMaintenanceBlocks, CanDropRoomAvailability, MigrationStatus, Notes)
VALUES
    (
        @NowUtc,
        @TotalRows,
        @BookedRows,
        @UnresolvedBookedRows,
        @MigratedMaintenanceBlocks,
        @CanDropRoomAvailability,
        CASE
            WHEN @UnresolvedBookedRows > 0 THEN N'Unresolved'
            WHEN @CanDropRoomAvailability = 1 THEN N'ReadyToDrop'
            ELSE N'DryRun'
        END,
        N'RoomAvailability removal reconciliation completed.'
    );

SELECT
    CAST(CASE WHEN @UnresolvedBookedRows = 0 THEN 1 ELSE 0 END AS BIT) AS IsResolved,
    @TotalRows AS TotalRows,
    @BookedRows AS BookedRows,
    @UnresolvedBookedRows AS UnresolvedBookedRows,
    @MigratedMaintenanceBlocks AS MigratedMaintenanceBlocks,
    @CanDropRoomAvailability AS CanDropRoomAvailability,
    N'Inspect classification rows before enabling @CanDropRoomAvailability.' AS Message;

SELECT
    Classification,
    COUNT(1) AS [RowCount],
    SUM(CASE WHEN IsBooked = 1 THEN 1 ELSE 0 END) AS BookedRows,
    SUM(CASE WHEN RequiresManualReview = 1 THEN 1 ELSE 0 END) AS RequiresManualReviewRows,
    MAX(ActionTaken) AS ActionTaken
FROM #RoomAvailabilityReconciliation
GROUP BY Classification
ORDER BY Classification;

SELECT *
FROM #RoomAvailabilityReconciliation
WHERE RequiresManualReview = 1
ORDER BY HotelId, RoomTypeId, AvailabilityDate, RoomId;

IF @CanDropRoomAvailability = 1 AND @UnresolvedBookedRows > 0
BEGIN
    THROW 51190, 'RoomAvailability has booked rows that must be reconciled before the table can be dropped.', 1;
END;

IF @CanDropRoomAvailability = 0
BEGIN
    RETURN;
END;

DECLARE @DropConstraintSql NVARCHAR(MAX) = N'';

SELECT @DropConstraintSql = @DropConstraintSql +
    N'ALTER TABLE ' + QUOTENAME(SCHEMA_NAME(parent_object.schema_id)) + N'.' + QUOTENAME(parent_object.name) +
    N' DROP CONSTRAINT ' + QUOTENAME(foreign_key.name) + N';' + CHAR(13) + CHAR(10)
FROM sys.foreign_keys foreign_key
INNER JOIN sys.objects parent_object ON parent_object.object_id = foreign_key.parent_object_id
WHERE foreign_key.referenced_object_id = OBJECT_ID(N'dbo.RoomAvailability')
   OR foreign_key.parent_object_id = OBJECT_ID(N'dbo.RoomAvailability');

IF LEN(@DropConstraintSql) > 0
BEGIN
    EXEC sys.sp_executesql @DropConstraintSql;
END;

DROP TABLE dbo.RoomAvailability;

UPDATE dbo.RoomAvailabilityRemovalAudit
SET MigrationStatus = N'Dropped',
    Notes = N'dbo.RoomAvailability was dropped after successful reconciliation.'
WHERE RunOnUtc = @NowUtc;
