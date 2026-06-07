using System.Data;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;
using Microsoft.Data.SqlClient;
using Polly;

namespace AtithiSuite.Infrastructure.Repositories;

public sealed class RoomBlockRepository : IRoomBlockRepository
{
    private readonly IDbConnectionFactory _db;
    private readonly IAsyncPolicy _retry;

    public RoomBlockRepository(IDbConnectionFactory db, IAsyncPolicy retry)
    {
        _db = db;
        _retry = retry;
    }

    public async Task<RoomBlockListResult> GetBlocksAsync(RoomBlockListCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var where = new List<string> { "b.HotelId = @HotelId" };
        var parameters = new DynamicParameters(command);

        if (!string.IsNullOrWhiteSpace(command.RoomNumber))
        {
            where.Add("r.RoomNumber LIKE @RoomNumber");
            parameters.Add("RoomNumber", $"%{command.RoomNumber.Trim()}%");
        }
        if (!string.IsNullOrWhiteSpace(command.BlockType)) where.Add("b.BlockType = @BlockType");
        if (!string.IsNullOrWhiteSpace(command.BlockStatus)) where.Add("b.BlockStatus = @BlockStatus");
        if (command.FromDate.HasValue) where.Add("b.ToDate > @FromDate");
        if (command.ToDate.HasValue) where.Add("b.FromDate < @ToDate");
        if (command.MaintenanceRequestId.HasValue) where.Add("b.MaintenanceRequestId = @MaintenanceRequestId");

        parameters.Add("Offset", (command.PageNumber - 1) * command.PageSize);
        parameters.Add("PageSize", command.PageSize);

        var sql = $"""
            WITH BlockRows AS
            (
                SELECT
                    b.Id,
                    b.HotelId,
                    b.RoomId,
                    b.MaintenanceRequestId,
                    b.BlockType,
                    b.Reason,
                    b.FromDate,
                    b.ToDate,
                    b.FromDateTime,
                    b.ToDateTime,
                    b.Description,
                    b.BlockStatus,
                    b.ReleasedOnUtc,
                    b.ReleasedBy,
                    b.ReleaseRemarks,
                    b.RowVersion,
                    r.RoomNumber,
                    COALESCE(NULLIF(rtt.RoomTypeName, N''), NULLIF(rt.RoomTypeName, N''), rt.Name) AS RoomTypeName,
                    COUNT(1) OVER() AS TotalCount
                FROM dbo.RoomMaintenanceBlocks b
                INNER JOIN dbo.Rooms r ON r.RoomId = b.RoomId
                INNER JOIN dbo.RoomTypes rt ON rt.RoomTypeId = r.RoomTypeId
                LEFT JOIN dbo.RoomTypeTranslations rtt
                    ON rtt.RoomTypeId = r.RoomTypeId
                   AND rtt.LanguageCode = @LanguageCode
                WHERE {string.Join(" AND ", where)}
            )
            SELECT *
            FROM BlockRows
            ORDER BY FromDate DESC, RoomNumber
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
            """;

        var rows = (await connection.QueryAsync<RoomBlockSqlRow>(new CommandDefinition(sql, parameters, cancellationToken: cancellationToken))).ToList();
        return new RoomBlockListResult
        {
            HotelId = command.HotelId,
            Items = rows.Select(MapBlock).ToList(),
            TotalCount = rows.FirstOrDefault()?.TotalCount ?? 0
        };
    }

    public async Task<RoomBlockAccessRecord?> GetBlockAccessAsync(Guid blockId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<RoomBlockAccessRecord>(new CommandDefinition(
            """
            SELECT
                b.Id AS BlockId,
                b.HotelId
            FROM dbo.RoomMaintenanceBlocks b
            WHERE b.Id = @BlockId;
            """,
            new { BlockId = blockId },
            cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<RoomBlockExpiryHotelContext>> ListActiveBlockExpiryHotelsAsync(string defaultTimeZoneId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<RoomBlockExpiryHotelContext>(new CommandDefinition(
            """
            SELECT DISTINCT
                b.HotelId,
                COALESCE(NULLIF(tz.TimeZoneCode, N''), @DefaultTimeZoneId) AS TimeZoneId
            FROM dbo.RoomMaintenanceBlocks b
            LEFT JOIN dbo.Hotels h ON h.HotelId = b.HotelId
            LEFT JOIN dbo.TimeZones tz ON tz.Id = h.TimeZoneId
            WHERE b.BlockStatus = 'Active'
            ORDER BY b.HotelId;
            """,
            new { DefaultTimeZoneId = defaultTimeZoneId },
            cancellationToken: cancellationToken));

        return rows.ToList();
    }

    public async Task<RoomMaintenanceBlockResult?> CreateBlockAsync(CreateRoomBlockCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);
        try
        {
            var room = await LoadRoomAsync(connection, transaction, command.RoomId, command.HotelId, cancellationToken);
            if (room is null)
            {
                transaction.Rollback();
                return null;
            }

            EnsureRowVersion(room.RowVersion, command.RoomRowVersion);
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            if (room.OccupancyStatus.Equals("Occupied", StringComparison.OrdinalIgnoreCase) &&
                command.FromDate <= today &&
                command.ToDate > today)
            {
                throw new HousekeepingRepositoryException("Occupied rooms cannot be blocked without manager override.", isConflict: true);
            }

            if (await HasActiveBlockOverlapAsync(connection, transaction, command.RoomId, command.FromDate, command.ToDate, cancellationToken))
            {
                throw new HousekeepingRepositoryException("Room already has an active block for the selected dates.", isConflict: true);
            }

            if (await HasAssignmentOverlapAsync(connection, transaction, command.RoomId, command.FromDate, command.ToDate, cancellationToken))
            {
                throw new HousekeepingRepositoryException("Room has an overlapping assignment or booking.", isConflict: true);
            }

            var blockId = Guid.NewGuid();
            await UpdateInventoryAsync(connection, transaction, command.HotelId, room.RoomTypeId, command.FromDate, command.ToDate, delta: 1, command.ActorUserId, cancellationToken);
            await connection.ExecuteAsync(new CommandDefinition(
                """
                INSERT INTO dbo.RoomMaintenanceBlocks
                    (Id, HotelId, RoomId, MaintenanceRequestId, BlockType, Reason, FromDate, ToDate, FromDateTime, ToDateTime,
                     Description, BlockStatus, CreatedBy, CreatedOnUtc)
                VALUES
                    (@BlockId, @HotelId, @RoomId, @MaintenanceRequestId, @BlockType, @Reason, @FromDate, @ToDate, @FromDateTime, @ToDateTime,
                     @Description, 'Active', @ActorUserId, SYSUTCDATETIME());
                """,
                new
                {
                    BlockId = blockId,
                    command.HotelId,
                    command.RoomId,
                    command.MaintenanceRequestId,
                    command.BlockType,
                    command.Reason,
                    command.FromDate,
                    command.ToDate,
                    command.FromDateTime,
                    command.ToDateTime,
                    command.Description,
                    command.ActorUserId
                },
                transaction,
                cancellationToken: cancellationToken));

            var newMaintenanceStatus = ToMaintenanceStatus(command.BlockType);
            await UpdateRoomStatusesAsync(connection, transaction, room, newMaintenanceStatus, "Blocked", "Room block created", command.Description, "RoomBlock", blockId, command.ActorUserId, cancellationToken);

            var result = await LoadBlockAsync(connection, transaction, blockId, command.LanguageCode, cancellationToken);
            transaction.Commit();
            return result;
        }
        catch (SqlException ex)
        {
            RollbackQuietly(transaction);
            throw new HousekeepingRepositoryException("Room block could not be created.", innerException: ex);
        }
        catch
        {
            RollbackQuietly(transaction);
            throw;
        }
    }

    public async Task<RoomMaintenanceBlockResult?> ReleaseBlockAsync(RoomBlockActionCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);
        try
        {
            var block = await LoadBlockForUpdateAsync(connection, transaction, command.BlockId, cancellationToken);
            if (block is null)
            {
                transaction.Rollback();
                return null;
            }

            EnsureRowVersion(block.RowVersion, command.BlockRowVersion);
            if (!block.BlockStatus.Equals("Active", StringComparison.OrdinalIgnoreCase))
            {
                throw new HousekeepingRepositoryException("Only active room blocks can be released.", isConflict: true);
            }

            var room = await LoadRoomAsync(connection, transaction, block.RoomId, block.HotelId, cancellationToken)
                ?? throw new HousekeepingRepositoryException("Blocked room could not be found.", isConflict: true);

            await UpdateInventoryAsync(connection, transaction, block.HotelId, room.RoomTypeId, block.FromDate, block.ToDate, delta: -1, command.ActorUserId, cancellationToken);
            await connection.ExecuteAsync(new CommandDefinition(
                """
                UPDATE dbo.RoomMaintenanceBlocks
                SET BlockStatus = 'Released',
                    ReleasedOnUtc = SYSUTCDATETIME(),
                    ReleasedBy = @ActorUserId,
                    ReleaseRemarks = @ReleaseRemarks,
                    ModifiedBy = @ActorUserId,
                    ModifiedOnUtc = SYSUTCDATETIME()
                WHERE Id = @BlockId;
                """,
                command,
                transaction,
                cancellationToken: cancellationToken));

            await UpdateRoomStatusesAsync(connection, transaction, room, "None", "Dirty", "Room block released", command.ReleaseRemarks ?? command.Remarks, "RoomBlock", block.Id, command.ActorUserId, cancellationToken);
            await InsertReleaseCleaningTaskAsync(connection, transaction, block, command, cancellationToken);

            var result = await LoadBlockAsync(connection, transaction, command.BlockId, command.LanguageCode, cancellationToken);
            transaction.Commit();
            return result;
        }
        catch
        {
            RollbackQuietly(transaction);
            throw;
        }
    }

    public async Task<RoomMaintenanceBlockResult?> CancelBlockAsync(RoomBlockActionCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);
        try
        {
            var block = await LoadBlockForUpdateAsync(connection, transaction, command.BlockId, cancellationToken);
            if (block is null)
            {
                transaction.Rollback();
                return null;
            }

            EnsureRowVersion(block.RowVersion, command.BlockRowVersion);
            if (!block.BlockStatus.Equals("Active", StringComparison.OrdinalIgnoreCase))
            {
                throw new HousekeepingRepositoryException("Only active room blocks can be cancelled.", isConflict: true);
            }

            var room = await LoadRoomAsync(connection, transaction, block.RoomId, block.HotelId, cancellationToken)
                ?? throw new HousekeepingRepositoryException("Blocked room could not be found.", isConflict: true);

            await UpdateInventoryAsync(connection, transaction, block.HotelId, room.RoomTypeId, block.FromDate, block.ToDate, delta: -1, command.ActorUserId, cancellationToken);
            await connection.ExecuteAsync(new CommandDefinition(
                """
                UPDATE dbo.RoomMaintenanceBlocks
                SET BlockStatus = 'Cancelled',
                    ReleaseRemarks = @Remarks,
                    ModifiedBy = @ActorUserId,
                    ModifiedOnUtc = SYSUTCDATETIME()
                WHERE Id = @BlockId;
                """,
                command,
                transaction,
                cancellationToken: cancellationToken));

            await UpdateRoomStatusesAsync(connection, transaction, room, "None", null, "Room block cancelled", command.Remarks, "RoomBlock", block.Id, command.ActorUserId, cancellationToken);

            var result = await LoadBlockAsync(connection, transaction, command.BlockId, command.LanguageCode, cancellationToken);
            transaction.Commit();
            return result;
        }
        catch
        {
            RollbackQuietly(transaction);
            throw;
        }
    }

    public Task<int> ExpireDueBlocksAsync(DateOnly businessDate, Guid actorUserId, CancellationToken cancellationToken = default) =>
        ExpireDueBlocksForScopeAsync(null, businessDate, actorUserId, cancellationToken);

    public Task<int> ExpireDueBlocksAsync(Guid hotelId, DateOnly businessDate, Guid actorUserId, CancellationToken cancellationToken = default) =>
        ExpireDueBlocksForScopeAsync(hotelId, businessDate, actorUserId, cancellationToken);

    private async Task<int> ExpireDueBlocksForScopeAsync(Guid? hotelId, DateOnly businessDate, Guid actorUserId, CancellationToken cancellationToken)
    {
        using var connection = _db.CreateConnection();
        var blockIds = (await connection.QueryAsync<Guid>(new CommandDefinition(
            """
            SELECT Id
            FROM dbo.RoomMaintenanceBlocks
            WHERE BlockStatus = 'Active'
              AND (@HotelId IS NULL OR HotelId = @HotelId)
              AND ToDate <= @BusinessDate
            ORDER BY ToDate, FromDate;
            """,
            new { HotelId = hotelId, BusinessDate = businessDate },
            cancellationToken: cancellationToken))).ToList();

        var expiredCount = 0;
        foreach (var blockId in blockIds)
        {
            using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);
            try
            {
                var block = await LoadBlockForUpdateAsync(connection, transaction, blockId, cancellationToken);
                if (block is null ||
                    (hotelId.HasValue && block.HotelId != hotelId.Value) ||
                    !block.BlockStatus.Equals("Active", StringComparison.OrdinalIgnoreCase) ||
                    block.ToDate > businessDate)
                {
                    transaction.Rollback();
                    continue;
                }

                var room = await LoadRoomAsync(connection, transaction, block.RoomId, block.HotelId, cancellationToken)
                    ?? throw new HousekeepingRepositoryException("Blocked room could not be found.", isConflict: true);

                await UpdateInventoryAsync(connection, transaction, block.HotelId, room.RoomTypeId, block.FromDate, block.ToDate, delta: -1, actorUserId, cancellationToken);
                await connection.ExecuteAsync(new CommandDefinition(
                    """
                    UPDATE dbo.RoomMaintenanceBlocks
                    SET BlockStatus = 'Expired',
                        ReleasedOnUtc = SYSUTCDATETIME(),
                        ReleasedBy = NULL,
                        ReleaseRemarks = COALESCE(ReleaseRemarks, @ReleaseRemarks),
                        ModifiedBy = @ActorUserId,
                        ModifiedOnUtc = SYSUTCDATETIME()
                    WHERE Id = @BlockId;
                    """,
                    new
                    {
                        BlockId = block.Id,
                        ReleaseRemarks = $"Automatically expired on business date {businessDate:yyyy-MM-dd}.",
                        ActorUserId = ToNullableActor(actorUserId)
                    },
                    transaction,
                    cancellationToken: cancellationToken));

                if (!await HasAnyOtherActiveBlockAsync(connection, transaction, block.RoomId, block.Id, businessDate, cancellationToken))
                {
                    await UpdateRoomStatusesAsync(
                        connection,
                        transaction,
                        room,
                        "None",
                        "Dirty",
                        "Room block expired automatically",
                        $"Block ended on {block.ToDate:yyyy-MM-dd}; room requires inspection or cleaning.",
                        "RoomBlock",
                        block.Id,
                        actorUserId,
                        cancellationToken);

                    await InsertReleaseCleaningTaskAsync(
                        connection,
                        transaction,
                        block,
                        new RoomBlockActionCommand
                        {
                            BlockId = block.Id,
                            ActorUserId = actorUserId,
                            ReleaseRemarks = "Created after automatic room block expiry."
                        },
                        cancellationToken);
                }

                transaction.Commit();
                expiredCount++;
            }
            catch
            {
                RollbackQuietly(transaction);
                throw;
            }
        }

        return expiredCount;
    }

    private static async Task UpdateInventoryAsync(IDbConnection connection, IDbTransaction transaction, Guid hotelId, Guid roomTypeId, DateOnly fromDate, DateOnly toDate, int delta, Guid actorUserId, CancellationToken cancellationToken)
    {
        for (var date = fromDate; date < toDate; date = date.AddDays(1))
        {
            if (delta > 0)
            {
                await connection.ExecuteAsync(new CommandDefinition(
                    """
                    IF NOT EXISTS
                    (
                        SELECT 1
                        FROM dbo.RoomInventories WITH (UPDLOCK, HOLDLOCK)
                        WHERE HotelId = @HotelId AND RoomTypeId = @RoomTypeId AND InventoryDate = @InventoryDate
                    )
                    BEGIN
                        INSERT INTO dbo.RoomInventories
                            (Id, HotelId, RoomTypeId, InventoryDate, TotalRooms, BookedRooms, BlockedRooms, StopSell, Status, CreatedBy, CreatedOnUtc)
                        SELECT NEWID(), @HotelId, @RoomTypeId, @InventoryDate,
                               COUNT(1), 0, 0, 0, 'Active', @ActorUserId, SYSUTCDATETIME()
                        FROM dbo.Rooms
                        WHERE HotelId = @HotelId
                          AND RoomTypeId = @RoomTypeId
                          AND ISNULL(IsDeleted, 0) = 0
                          AND ISNULL(OperationalStatus, 'Active') = 'Active';
                    END;
                    """,
                    new
                    {
                        hotelId,
                        roomTypeId,
                        InventoryDate = date,
                        ActorUserId = ToNullableActor(actorUserId)
                    },
                    transaction,
                    cancellationToken: cancellationToken));
            }

            var inventory = await connection.QuerySingleOrDefaultAsync<InventoryValidationSqlRow>(new CommandDefinition(
                """
                SELECT
                    ri.TotalRooms,
                    ri.BookedRooms,
                    ri.BlockedRooms,
                    ActiveRoomCount =
                    (
                        SELECT COUNT(1)
                        FROM dbo.Rooms r WITH (UPDLOCK, HOLDLOCK)
                        WHERE r.HotelId = @HotelId
                          AND r.RoomTypeId = @RoomTypeId
                          AND ISNULL(r.IsDeleted, 0) = 0
                          AND ISNULL(r.OperationalStatus, 'Active') = 'Active'
                    )
                FROM dbo.RoomInventories ri WITH (UPDLOCK, HOLDLOCK)
                WHERE ri.HotelId = @HotelId
                  AND ri.RoomTypeId = @RoomTypeId
                  AND ri.InventoryDate = @InventoryDate;
                """,
                new { hotelId, roomTypeId, InventoryDate = date },
                transaction,
                cancellationToken: cancellationToken));

            if (inventory is null)
            {
                if (delta < 0)
                {
                    continue;
                }

                throw new HousekeepingRepositoryException("Room inventory could not be prepared for the block.", isConflict: true);
            }

            var totalRooms = Math.Max(inventory.TotalRooms, inventory.ActiveRoomCount);
            var blockedRooms = delta < 0
                ? Math.Max(0, inventory.BlockedRooms + delta)
                : inventory.BlockedRooms + delta;

            if (delta > 0 && (blockedRooms < 0 || inventory.BookedRooms + blockedRooms > totalRooms))
            {
                throw new HousekeepingRepositoryException("Room block would make inventory unavailable count invalid.", isConflict: true);
            }

            await connection.ExecuteAsync(new CommandDefinition(
                """
                UPDATE dbo.RoomInventories WITH (UPDLOCK, HOLDLOCK)
                SET TotalRooms = @TotalRooms,
                    BlockedRooms = @BlockedRooms,
                    ModifiedBy = @ActorUserId,
                    ModifiedOnUtc = SYSUTCDATETIME()
                WHERE HotelId = @HotelId
                  AND RoomTypeId = @RoomTypeId
                  AND InventoryDate = @InventoryDate;
                """,
                new
                {
                    hotelId,
                    roomTypeId,
                    InventoryDate = date,
                    TotalRooms = totalRooms,
                    BlockedRooms = blockedRooms,
                    ActorUserId = ToNullableActor(actorUserId)
                },
                transaction,
                cancellationToken: cancellationToken));
        }
    }

    private static async Task<bool> HasActiveBlockOverlapAsync(IDbConnection connection, IDbTransaction transaction, Guid roomId, DateOnly fromDate, DateOnly toDate, CancellationToken cancellationToken) =>
        await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            """
            SELECT COUNT(1)
            FROM dbo.RoomMaintenanceBlocks WITH (UPDLOCK, HOLDLOCK)
            WHERE RoomId = @RoomId
              AND BlockStatus = 'Active'
              AND FromDate < @ToDate
              AND ToDate > @FromDate;
            """,
            new { roomId, fromDate, toDate },
            transaction,
            cancellationToken: cancellationToken)) > 0;

    private static async Task<bool> HasAssignmentOverlapAsync(IDbConnection connection, IDbTransaction transaction, Guid roomId, DateOnly fromDate, DateOnly toDate, CancellationToken cancellationToken) =>
        await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            """
            SELECT COUNT(1)
            FROM dbo.BookingRoomAssignments a WITH (UPDLOCK, HOLDLOCK)
            INNER JOIN dbo.Bookings b ON b.BookingId = a.BookingId
            WHERE a.RoomId = @RoomId
              AND a.AssignmentStatus IN ('Active','Assigned','CheckedIn')
              AND ISNULL(b.IsDeleted, 0) = 0
              AND b.BookingStatus IN ('PendingPayment','Hold','Confirmed','CheckedIn')
              AND b.CheckInDate < @ToDate
              AND b.CheckoutDate > @FromDate;
            """,
            new { roomId, fromDate, toDate },
            transaction,
            cancellationToken: cancellationToken)) > 0;

    private static async Task<bool> HasAnyOtherActiveBlockAsync(IDbConnection connection, IDbTransaction transaction, Guid roomId, Guid excludedBlockId, DateOnly businessDate, CancellationToken cancellationToken) =>
        await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            """
            SELECT COUNT(1)
            FROM dbo.RoomMaintenanceBlocks WITH (UPDLOCK, HOLDLOCK)
            WHERE RoomId = @RoomId
              AND Id <> @ExcludedBlockId
              AND BlockStatus = 'Active'
              AND FromDate <= @BusinessDate
              AND ToDate > @BusinessDate;
            """,
            new { roomId, excludedBlockId, BusinessDate = businessDate },
            transaction,
            cancellationToken: cancellationToken)) > 0;

    private static async Task InsertReleaseCleaningTaskAsync(IDbConnection connection, IDbTransaction transaction, RoomMaintenanceBlockResult block, RoomBlockActionCommand command, CancellationToken cancellationToken) =>
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.HousekeepingTasks
                (Id, HotelId, RoomId, TaskNumber, TaskType, Priority, TaskStatus, ScheduledDate, Remarks, CreatedBy, CreatedOnUtc)
            VALUES
                (NEWID(), @HotelId, @RoomId, @TaskNumber, 'ManualCleaning', 'Normal', 'Pending', CAST(SYSUTCDATETIME() AS date), @Remarks, @ActorUserId, SYSUTCDATETIME());
            """,
            new
            {
                block.HotelId,
                block.RoomId,
                TaskNumber = GenerateNumber("HKB"),
                Remarks = command.ReleaseRemarks ?? "Created after room block release.",
                ActorUserId = ToNullableActor(command.ActorUserId)
            },
            transaction,
            cancellationToken: cancellationToken));

    private static async Task UpdateRoomStatusesAsync(IDbConnection connection, IDbTransaction transaction, RoomSqlRow room, string? maintenanceStatus, string? housekeepingStatus, string reason, string? remarks, string sourceType, Guid sourceId, Guid actorUserId, CancellationToken cancellationToken)
    {
        await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE dbo.Rooms
            SET MaintenanceStatus = COALESCE(@MaintenanceStatus, MaintenanceStatus),
                HousekeepingStatus = COALESCE(@HousekeepingStatus, HousekeepingStatus),
                IsAvailableForBooking = CASE
                    WHEN @MaintenanceStatus IN ('OutOfService','OutOfOrder') THEN 0
                    WHEN @MaintenanceStatus = 'None' THEN 1
                    ELSE IsAvailableForBooking
                END,
                ModifiedBy = @ActorUserId,
                ModifiedOnUtc = SYSUTCDATETIME()
            WHERE RoomId = @RoomId;
            """,
            new
            {
                room.RoomId,
                maintenanceStatus,
                housekeepingStatus,
                ActorUserId = ToNullableActor(actorUserId)
            },
            transaction,
            cancellationToken: cancellationToken));

        if (maintenanceStatus is not null && !maintenanceStatus.Equals(room.MaintenanceStatus, StringComparison.OrdinalIgnoreCase))
        {
            await InsertHistoryAsync(connection, transaction, room.HotelId, room.RoomId, "MaintenanceStatus", room.MaintenanceStatus, maintenanceStatus, reason, remarks, sourceType, sourceId, actorUserId, cancellationToken);
        }

        if (housekeepingStatus is not null && !housekeepingStatus.Equals(room.HousekeepingStatus, StringComparison.OrdinalIgnoreCase))
        {
            await InsertHistoryAsync(connection, transaction, room.HotelId, room.RoomId, "HousekeepingStatus", room.HousekeepingStatus, housekeepingStatus, reason, remarks, sourceType, sourceId, actorUserId, cancellationToken);
        }
    }

    private static async Task InsertHistoryAsync(IDbConnection connection, IDbTransaction transaction, Guid hotelId, Guid roomId, string category, string? oldStatus, string? newStatus, string reason, string? remarks, string sourceType, Guid sourceId, Guid actorUserId, CancellationToken cancellationToken) =>
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.RoomStatusHistory
                (Id, RoomId, HotelId, StatusCategory, OldStatus, NewStatus,
                 PreviousHousekeepingStatus, NewHousekeepingStatus, PreviousMaintenanceStatus, NewMaintenanceStatus,
                 Reason, Remarks, SourceTransactionType, SourceTransactionId, OverrideAllowed, CreatedBy, CreatedOnUtc, CorrelationId)
            VALUES
                (NEWID(), @RoomId, @HotelId, @Category, @OldStatus, @NewStatus,
                 @PreviousHousekeepingStatus, @NewHousekeepingStatus, @PreviousMaintenanceStatus, @NewMaintenanceStatus,
                 @Reason, @Remarks, @SourceType, @SourceId, 0, @ActorUserId, SYSUTCDATETIME(), CONVERT(nvarchar(36), @SourceId));
            """,
            new
            {
                roomId,
                hotelId,
                category,
                oldStatus,
                newStatus,
                PreviousHousekeepingStatus = category == "HousekeepingStatus" ? oldStatus : null,
                NewHousekeepingStatus = category == "HousekeepingStatus" ? newStatus : null,
                PreviousMaintenanceStatus = category == "MaintenanceStatus" ? oldStatus : null,
                NewMaintenanceStatus = category == "MaintenanceStatus" ? newStatus : null,
                reason,
                remarks,
                sourceType,
                sourceId,
                ActorUserId = ToNullableActor(actorUserId)
            },
            transaction,
            cancellationToken: cancellationToken));

    private static async Task<RoomSqlRow?> LoadRoomAsync(IDbConnection connection, IDbTransaction transaction, Guid roomId, Guid hotelId, CancellationToken cancellationToken) =>
        await connection.QuerySingleOrDefaultAsync<RoomSqlRow>(new CommandDefinition(
            """
            SELECT RoomId, HotelId, RoomTypeId, OccupancyStatus, HousekeepingStatus, MaintenanceStatus, OperationalStatus, IsAvailableForBooking, RowVersion
            FROM dbo.Rooms WITH (UPDLOCK, HOLDLOCK)
            WHERE RoomId = @RoomId AND HotelId = @HotelId AND ISNULL(IsDeleted, 0) = 0;
            """,
            new { roomId, hotelId },
            transaction,
            cancellationToken: cancellationToken));

    private static async Task<RoomMaintenanceBlockResult?> LoadBlockForUpdateAsync(IDbConnection connection, IDbTransaction transaction, Guid blockId, CancellationToken cancellationToken) =>
        await connection.QuerySingleOrDefaultAsync<RoomMaintenanceBlockResult>(new CommandDefinition(
            """
            SELECT Id, HotelId, RoomId, MaintenanceRequestId, BlockType, Reason, FromDate, ToDate, FromDateTime,
                   ToDateTime, Description, BlockStatus, ReleasedOnUtc, ReleasedBy, ReleaseRemarks, RowVersion
            FROM dbo.RoomMaintenanceBlocks WITH (UPDLOCK, HOLDLOCK)
            WHERE Id = @BlockId;
            """,
            new { blockId },
            transaction,
            cancellationToken: cancellationToken));

    private static async Task<RoomMaintenanceBlockResult?> LoadBlockAsync(IDbConnection connection, IDbTransaction transaction, Guid blockId, string languageCode, CancellationToken cancellationToken)
    {
        var row = await connection.QuerySingleOrDefaultAsync<RoomBlockSqlRow>(new CommandDefinition(
            """
            SELECT
                b.Id,
                b.HotelId,
                b.RoomId,
                b.MaintenanceRequestId,
                b.BlockType,
                b.Reason,
                b.FromDate,
                b.ToDate,
                b.FromDateTime,
                b.ToDateTime,
                b.Description,
                b.BlockStatus,
                b.ReleasedOnUtc,
                b.ReleasedBy,
                b.ReleaseRemarks,
                b.RowVersion,
                r.RoomNumber,
                COALESCE(NULLIF(rtt.RoomTypeName, N''), NULLIF(rt.RoomTypeName, N''), rt.Name) AS RoomTypeName,
                1 AS TotalCount
            FROM dbo.RoomMaintenanceBlocks b
            INNER JOIN dbo.Rooms r ON r.RoomId = b.RoomId
            INNER JOIN dbo.RoomTypes rt ON rt.RoomTypeId = r.RoomTypeId
            LEFT JOIN dbo.RoomTypeTranslations rtt
                ON rtt.RoomTypeId = r.RoomTypeId
               AND rtt.LanguageCode = @LanguageCode
            WHERE b.Id = @BlockId;
            """,
            new { blockId, LanguageCode = languageCode },
            transaction,
            cancellationToken: cancellationToken));

        return row is null ? null : MapBlock(row);
    }

    private static RoomMaintenanceBlockResult MapBlock(RoomBlockSqlRow row) => new()
    {
        Id = row.Id,
        HotelId = row.HotelId,
        RoomId = row.RoomId,
        RoomNumber = row.RoomNumber,
        RoomTypeName = row.RoomTypeName,
        MaintenanceRequestId = row.MaintenanceRequestId,
        BlockType = row.BlockType,
        Reason = row.Reason,
        FromDate = row.FromDate,
        ToDate = row.ToDate,
        FromDateTime = row.FromDateTime,
        ToDateTime = row.ToDateTime,
        Description = row.Description,
        BlockStatus = row.BlockStatus,
        ReleasedOnUtc = row.ReleasedOnUtc,
        ReleasedBy = row.ReleasedBy,
        ReleaseRemarks = row.ReleaseRemarks,
        RowVersion = row.RowVersion ?? [],
        Actions = new RoomActionFlagsResult
        {
            CanReleaseRoom = row.BlockStatus.Equals("Active", StringComparison.OrdinalIgnoreCase),
            CanBlockRoom = false,
            CanViewHistory = true
        }
    };

    private static void EnsureRowVersion(byte[] current, byte[]? expected)
    {
        if (expected is { Length: > 0 } && !current.SequenceEqual(expected))
        {
            throw new HousekeepingRepositoryException("The record was updated by another user.", isConflict: true);
        }
    }

    private static string ToMaintenanceStatus(string blockType) =>
        blockType.Equals("OutOfOrder", StringComparison.OrdinalIgnoreCase) ||
        blockType.Equals("Renovation", StringComparison.OrdinalIgnoreCase) ||
        blockType.Equals("Maintenance", StringComparison.OrdinalIgnoreCase)
            ? "OutOfOrder"
            : "OutOfService";

    private static string GenerateNumber(string prefix) => $"{prefix}-{DateTime.UtcNow:yyyyMMddHHmmssfff}-{Random.Shared.Next(1000, 9999)}";

    private static Guid? ToNullableActor(Guid actorUserId) =>
        actorUserId == Guid.Empty ? null : actorUserId;

    private static void RollbackQuietly(IDbTransaction transaction)
    {
        try { transaction.Rollback(); } catch { }
    }

    private sealed class RoomBlockSqlRow : RoomMaintenanceBlockResult
    {
        public int TotalCount { get; set; }
    }

    private sealed class RoomSqlRow
    {
        public Guid RoomId { get; set; }
        public Guid HotelId { get; set; }
        public Guid RoomTypeId { get; set; }
        public string OccupancyStatus { get; set; } = "Vacant";
        public string HousekeepingStatus { get; set; } = "Clean";
        public string MaintenanceStatus { get; set; } = "None";
        public string OperationalStatus { get; set; } = "Active";
        public bool IsAvailableForBooking { get; set; }
        public byte[] RowVersion { get; set; } = [];
    }

    private sealed class InventoryValidationSqlRow
    {
        public int TotalRooms { get; set; }
        public int BookedRooms { get; set; }
        public int BlockedRooms { get; set; }
        public int ActiveRoomCount { get; set; }
    }
}
