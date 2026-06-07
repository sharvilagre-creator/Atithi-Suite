using System.Data;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;
using Microsoft.Data.SqlClient;
using Polly;

namespace AtithiSuite.Infrastructure.Repositories;

public sealed class MaintenanceRepository : IMaintenanceRepository
{
    private readonly IDbConnectionFactory _db;
    private readonly IAsyncPolicy _retry;

    public MaintenanceRepository(IDbConnectionFactory db, IAsyncPolicy retry)
    {
        _db = db;
        _retry = retry;
    }

    public async Task<MaintenanceRequestListResult> GetRequestsAsync(MaintenanceRequestListCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var where = new List<string> { "m.HotelId = @HotelId" };
        var parameters = new DynamicParameters(command);

        if (!string.IsNullOrWhiteSpace(command.RoomNumber))
        {
            where.Add("r.RoomNumber LIKE @RoomNumber");
            parameters.Add("RoomNumber", $"%{command.RoomNumber.Trim()}%");
        }
        if (!string.IsNullOrWhiteSpace(command.IssueType)) where.Add("m.IssueType = @IssueType");
        if (!string.IsNullOrWhiteSpace(command.Priority)) where.Add("m.Priority = @Priority");
        if (!string.IsNullOrWhiteSpace(command.RequestStatus)) where.Add("m.RequestStatus = @RequestStatus");
        if (command.AssignedTo.HasValue) where.Add("m.AssignedTo = @AssignedTo");
        if (command.ReportedFrom.HasValue) where.Add("CAST(m.ReportedOnUtc AS date) >= @ReportedFrom");
        if (command.ReportedTo.HasValue) where.Add("CAST(m.ReportedOnUtc AS date) <= @ReportedTo");
        if (command.ExpectedCompletionBeforeUtc.HasValue) where.Add("m.ExpectedCompletionOnUtc IS NOT NULL AND m.ExpectedCompletionOnUtc < @ExpectedCompletionBeforeUtc");

        parameters.Add("Offset", (command.PageNumber - 1) * command.PageSize);
        parameters.Add("PageSize", command.PageSize);

        var sql = $"""
            WITH RequestRows AS
            (
                SELECT
                    m.Id,
                    m.HotelId,
                    m.RoomId,
                    m.RequestNumber,
                    m.IssueType,
                    m.Priority,
                    m.Description,
                    m.ReportedBy,
                    m.ReportedOnUtc,
                    m.AssignedTo,
                    LTRIM(RTRIM(CONCAT(ISNULL(u.FirstName, ''), ' ', ISNULL(u.LastName, '')))) AS AssignedStaffName,
                    m.StartedOnUtc,
                    m.CompletedOnUtc,
                    m.ExpectedCompletionOnUtc,
                    m.ResolutionRemarks,
                    m.RequestStatus,
                    m.RowVersion,
                    r.RoomNumber,
                    COALESCE(NULLIF(rtt.RoomTypeName, N''), NULLIF(rt.RoomTypeName, N''), rt.Name) AS RoomTypeName,
                    COUNT(1) OVER() AS TotalCount
                FROM dbo.MaintenanceRequests m
                INNER JOIN dbo.Rooms r ON r.RoomId = m.RoomId
                INNER JOIN dbo.RoomTypes rt ON rt.RoomTypeId = r.RoomTypeId
                LEFT JOIN dbo.RoomTypeTranslations rtt
                    ON rtt.RoomTypeId = r.RoomTypeId
                   AND rtt.LanguageCode = @LanguageCode
                LEFT JOIN dbo.Users u ON u.UserId = m.AssignedTo
                WHERE {string.Join(" AND ", where)}
            )
            SELECT *
            FROM RequestRows
            ORDER BY ReportedOnUtc DESC, RequestNumber DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
            """;

        var rows = (await connection.QueryAsync<MaintenanceRequestSqlRow>(new CommandDefinition(sql, parameters, cancellationToken: cancellationToken))).ToList();
        return new MaintenanceRequestListResult
        {
            HotelId = command.HotelId,
            Items = rows.Select(MapRequest).ToList(),
            TotalCount = rows.FirstOrDefault()?.TotalCount ?? 0
        };
    }

    public async Task<MaintenanceRequestAccessRecord?> GetRequestAccessAsync(Guid requestId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<MaintenanceRequestAccessRecord>(new CommandDefinition(
            """
            SELECT
                r.Id AS RequestId,
                r.HotelId,
                r.AssignedTo
            FROM dbo.MaintenanceRequests r
            WHERE r.Id = @RequestId;
            """,
            new { RequestId = requestId },
            cancellationToken: cancellationToken));
    }

    public async Task<MaintenanceRequestResult?> CreateRequestAsync(CreateMaintenanceRequestCommand command, CancellationToken cancellationToken = default)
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

            var requestId = Guid.NewGuid();
            var assigned = command.AssignedTo.HasValue;
            await connection.ExecuteAsync(new CommandDefinition(
                """
                INSERT INTO dbo.MaintenanceRequests
                    (Id, HotelId, RoomId, RequestNumber, IssueType, Priority, Description, ReportedBy,
                     AssignedTo, AssignedBy, AssignedOnUtc, ExpectedCompletionOnUtc, RequestStatus, CreatedBy, CreatedOnUtc)
                VALUES
                    (@RequestId, @HotelId, @RoomId, @RequestNumber, @IssueType, @Priority, @Description, @ActorUserId,
                     @AssignedTo, @AssignedBy, @AssignedOnUtc, @ExpectedCompletionOnUtc, @RequestStatus, @ActorUserId, SYSUTCDATETIME());
                """,
                new
                {
                    RequestId = requestId,
                    command.HotelId,
                    command.RoomId,
                    RequestNumber = GenerateNumber("MR"),
                    command.IssueType,
                    command.Priority,
                    command.Description,
                    command.ActorUserId,
                    command.AssignedTo,
                    AssignedBy = assigned ? command.ActorUserId : (Guid?)null,
                    AssignedOnUtc = assigned ? DateTime.UtcNow : (DateTime?)null,
                    command.ExpectedCompletionOnUtc,
                    RequestStatus = assigned ? "Assigned" : "Open"
                },
                transaction,
                cancellationToken: cancellationToken));

            if (command.CreateRoomBlock)
            {
                await InsertLinkedRoomBlockAsync(connection, transaction, command, requestId, room, cancellationToken);
            }

            var result = await LoadRequestAsync(connection, transaction, requestId, command.LanguageCode, cancellationToken);
            transaction.Commit();
            return result;
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            RollbackQuietly(transaction);
            throw new HousekeepingRepositoryException("Maintenance request number already exists. Please retry.", isConflict: true, ex);
        }
        catch (SqlException ex)
        {
            RollbackQuietly(transaction);
            throw new HousekeepingRepositoryException("Maintenance request could not be created.", innerException: ex);
        }
        catch
        {
            RollbackQuietly(transaction);
            throw;
        }
    }

    public async Task<MaintenanceRequestResult?> AssignRequestAsync(AssignMaintenanceRequestCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);
        try
        {
            var request = await LoadRequestForUpdateAsync(connection, transaction, command.RequestId, cancellationToken);
            if (request is null)
            {
                transaction.Rollback();
                return null;
            }

            EnsureRowVersion(request.RowVersion, command.RequestRowVersion);
            EnsureStatus(request.RequestStatus, ["Open", "Assigned", "Reopened"]);

            await connection.ExecuteAsync(new CommandDefinition(
                """
                UPDATE dbo.MaintenanceRequests
                SET RequestStatus = 'Assigned',
                    AssignedTo = @AssignedTo,
                    AssignedBy = @ActorUserId,
                    AssignedOnUtc = SYSUTCDATETIME(),
                    ModifiedBy = @ActorUserId,
                    ModifiedOnUtc = SYSUTCDATETIME()
                WHERE Id = @RequestId;
                """,
                command,
                transaction,
                cancellationToken: cancellationToken));

            var result = await LoadRequestAsync(connection, transaction, command.RequestId, command.LanguageCode, cancellationToken);
            transaction.Commit();
            return result;
        }
        catch
        {
            RollbackQuietly(transaction);
            throw;
        }
    }

    public Task<MaintenanceRequestResult?> StartRequestAsync(MaintenanceRequestActionCommand command, CancellationToken cancellationToken = default) =>
        RunTransitionAsync(command, ["Open", "Assigned", "Reopened"], "InProgress", updateRoomMaintenance: true, completeRoom: false, cancellationToken);

    public Task<MaintenanceRequestResult?> CompleteRequestAsync(MaintenanceRequestActionCommand command, CancellationToken cancellationToken = default) =>
        RunTransitionAsync(command, ["InProgress", "Assigned"], "Completed", updateRoomMaintenance: true, completeRoom: true, cancellationToken);

    public Task<MaintenanceRequestResult?> ReopenRequestAsync(MaintenanceRequestActionCommand command, CancellationToken cancellationToken = default) =>
        RunTransitionAsync(command, ["Completed"], "Reopened", updateRoomMaintenance: false, completeRoom: false, cancellationToken);

    public Task<MaintenanceRequestResult?> CancelRequestAsync(MaintenanceRequestActionCommand command, CancellationToken cancellationToken = default) =>
        RunTransitionAsync(command, ["Open", "Assigned", "Reopened"], "Cancelled", updateRoomMaintenance: false, completeRoom: false, cancellationToken);

    private async Task<MaintenanceRequestResult?> RunTransitionAsync(
        MaintenanceRequestActionCommand command,
        IReadOnlyCollection<string> allowedStatuses,
        string nextStatus,
        bool updateRoomMaintenance,
        bool completeRoom,
        CancellationToken cancellationToken)
    {
        using var connection = _db.CreateConnection();
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);
        try
        {
            var request = await LoadRequestForUpdateAsync(connection, transaction, command.RequestId, cancellationToken);
            if (request is null)
            {
                transaction.Rollback();
                return null;
            }

            EnsureRowVersion(request.RowVersion, command.RequestRowVersion);
            EnsureStatus(request.RequestStatus, allowedStatuses);
            var room = await LoadRoomAsync(connection, transaction, request.RoomId, request.HotelId, cancellationToken);
            if (room is null)
            {
                throw new HousekeepingRepositoryException("Maintenance room could not be found.", isConflict: true);
            }

            await connection.ExecuteAsync(new CommandDefinition(
                """
                UPDATE dbo.MaintenanceRequests
                SET RequestStatus = @NextStatus,
                    StartedOnUtc = CASE WHEN @NextStatus = 'InProgress' THEN SYSUTCDATETIME() ELSE StartedOnUtc END,
                    CompletedOnUtc = CASE WHEN @NextStatus = 'Completed' THEN SYSUTCDATETIME() ELSE CompletedOnUtc END,
                    ResolutionRemarks = COALESCE(@ResolutionRemarks, ResolutionRemarks),
                    ModifiedBy = @ActorUserId,
                    ModifiedOnUtc = SYSUTCDATETIME()
                WHERE Id = @RequestId;
                """,
                new
                {
                    command.RequestId,
                    NextStatus = nextStatus,
                    command.ResolutionRemarks,
                    command.ActorUserId
                },
                transaction,
                cancellationToken: cancellationToken));

            if (updateRoomMaintenance && !completeRoom)
            {
                await UpdateRoomStatusAsync(connection, transaction, room, "UnderMaintenance", null, "Maintenance work started", command.Remarks, request.Id, command.ActorUserId, cancellationToken);
            }
            else if (updateRoomMaintenance && completeRoom)
            {
                await UpdateRoomStatusAsync(connection, transaction, room, "None", "Dirty", "Maintenance work completed", command.ResolutionRemarks ?? command.Remarks, request.Id, command.ActorUserId, cancellationToken);
            }

            var result = await LoadRequestAsync(connection, transaction, command.RequestId, command.LanguageCode, cancellationToken);
            transaction.Commit();
            return result;
        }
        catch
        {
            RollbackQuietly(transaction);
            throw;
        }
    }

    private static async Task InsertLinkedRoomBlockAsync(IDbConnection connection, IDbTransaction transaction, CreateMaintenanceRequestCommand command, Guid requestId, RoomStatusSqlRow room, CancellationToken cancellationToken)
    {
        if (!command.FromDate.HasValue || !command.ToDate.HasValue)
        {
            return;
        }

        var blockType = string.IsNullOrWhiteSpace(command.BlockType) ? "OutOfOrder" : command.BlockType!;
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.RoomMaintenanceBlocks
                (Id, HotelId, RoomId, MaintenanceRequestId, BlockType, Reason, FromDate, ToDate,
                 Description, BlockStatus, CreatedBy, CreatedOnUtc)
            VALUES
                (NEWID(), @HotelId, @RoomId, @RequestId, @BlockType, @Reason, @FromDate, @ToDate,
                 @Description, 'Active', @ActorUserId, SYSUTCDATETIME());
            """,
            new
            {
                command.HotelId,
                command.RoomId,
                RequestId = requestId,
                BlockType = blockType,
                Reason = command.IssueType,
                FromDate = command.FromDate.Value,
                ToDate = command.ToDate.Value,
                Description = command.Description,
                command.ActorUserId
            },
            transaction,
            cancellationToken: cancellationToken));

        await UpdateRoomStatusAsync(connection, transaction, room, blockType is "OutOfOrder" ? "OutOfOrder" : "OutOfService", null, "Maintenance room block created", command.Remarks, requestId, command.ActorUserId, cancellationToken);
    }

    private static async Task UpdateRoomStatusAsync(
        IDbConnection connection,
        IDbTransaction transaction,
        RoomStatusSqlRow room,
        string? maintenanceStatus,
        string? housekeepingStatus,
        string reason,
        string? remarks,
        Guid requestId,
        Guid actorUserId,
        CancellationToken cancellationToken)
    {
        await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE dbo.Rooms
            SET MaintenanceStatus = COALESCE(@MaintenanceStatus, MaintenanceStatus),
                HousekeepingStatus = COALESCE(@HousekeepingStatus, HousekeepingStatus),
                ModifiedBy = @ActorUserId,
                ModifiedOnUtc = SYSUTCDATETIME()
            WHERE RoomId = @RoomId;
            """,
            new
            {
                room.RoomId,
                maintenanceStatus,
                housekeepingStatus,
                actorUserId
            },
            transaction,
            cancellationToken: cancellationToken));

        if (maintenanceStatus is not null && !maintenanceStatus.Equals(room.MaintenanceStatus, StringComparison.OrdinalIgnoreCase))
        {
            await InsertHistoryAsync(connection, transaction, room.HotelId, room.RoomId, "MaintenanceStatus", room.MaintenanceStatus, maintenanceStatus, reason, remarks, requestId, actorUserId, cancellationToken);
        }

        if (housekeepingStatus is not null && !housekeepingStatus.Equals(room.HousekeepingStatus, StringComparison.OrdinalIgnoreCase))
        {
            await InsertHistoryAsync(connection, transaction, room.HotelId, room.RoomId, "HousekeepingStatus", room.HousekeepingStatus, housekeepingStatus, reason, remarks, requestId, actorUserId, cancellationToken);
        }
    }

    private static async Task InsertHistoryAsync(IDbConnection connection, IDbTransaction transaction, Guid hotelId, Guid roomId, string category, string? oldStatus, string? newStatus, string reason, string? remarks, Guid requestId, Guid actorUserId, CancellationToken cancellationToken) =>
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.RoomStatusHistory
                (Id, RoomId, HotelId, StatusCategory, OldStatus, NewStatus,
                 PreviousHousekeepingStatus, NewHousekeepingStatus, PreviousMaintenanceStatus, NewMaintenanceStatus,
                 Reason, Remarks, SourceTransactionType, SourceTransactionId, OverrideAllowed, CreatedBy, CreatedOnUtc, CorrelationId)
            VALUES
                (NEWID(), @RoomId, @HotelId, @Category, @OldStatus, @NewStatus,
                 @PreviousHousekeepingStatus, @NewHousekeepingStatus, @PreviousMaintenanceStatus, @NewMaintenanceStatus,
                 @Reason, @Remarks, 'MaintenanceRequest', @RequestId, 0, @ActorUserId, SYSUTCDATETIME(), CONVERT(nvarchar(36), @RequestId));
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
                requestId,
                actorUserId
            },
            transaction,
            cancellationToken: cancellationToken));

    private static async Task<RoomStatusSqlRow?> LoadRoomAsync(IDbConnection connection, IDbTransaction transaction, Guid roomId, Guid hotelId, CancellationToken cancellationToken) =>
        await connection.QuerySingleOrDefaultAsync<RoomStatusSqlRow>(new CommandDefinition(
            """
            SELECT RoomId, HotelId, ISNULL(HousekeepingStatus, 'Clean') AS HousekeepingStatus, ISNULL(MaintenanceStatus, 'None') AS MaintenanceStatus
            FROM dbo.Rooms WITH (UPDLOCK, HOLDLOCK)
            WHERE RoomId = @RoomId AND HotelId = @HotelId AND ISNULL(IsDeleted, 0) = 0;
            """,
            new { roomId, hotelId },
            transaction,
            cancellationToken: cancellationToken));

    private static async Task<MaintenanceRequestResult?> LoadRequestForUpdateAsync(IDbConnection connection, IDbTransaction transaction, Guid requestId, CancellationToken cancellationToken) =>
        await connection.QuerySingleOrDefaultAsync<MaintenanceRequestResult>(new CommandDefinition(
            """
            SELECT Id, HotelId, RoomId, RequestNumber, IssueType, Priority, Description, ReportedBy, ReportedOnUtc,
                   AssignedTo, StartedOnUtc, CompletedOnUtc, ExpectedCompletionOnUtc, ResolutionRemarks, RequestStatus, RowVersion
            FROM dbo.MaintenanceRequests WITH (UPDLOCK, HOLDLOCK)
            WHERE Id = @RequestId;
            """,
            new { requestId },
            transaction,
            cancellationToken: cancellationToken));

    private static async Task<MaintenanceRequestResult?> LoadRequestAsync(IDbConnection connection, IDbTransaction transaction, Guid requestId, string languageCode, CancellationToken cancellationToken)
    {
        var row = await connection.QuerySingleOrDefaultAsync<MaintenanceRequestSqlRow>(new CommandDefinition(
            """
            SELECT
                m.Id,
                m.HotelId,
                m.RoomId,
                m.RequestNumber,
                m.IssueType,
                m.Priority,
                m.Description,
                m.ReportedBy,
                m.ReportedOnUtc,
                m.AssignedTo,
                LTRIM(RTRIM(CONCAT(ISNULL(u.FirstName, ''), ' ', ISNULL(u.LastName, '')))) AS AssignedStaffName,
                m.StartedOnUtc,
                m.CompletedOnUtc,
                m.ExpectedCompletionOnUtc,
                m.ResolutionRemarks,
                m.RequestStatus,
                m.RowVersion,
                r.RoomNumber,
                COALESCE(NULLIF(rtt.RoomTypeName, N''), NULLIF(rt.RoomTypeName, N''), rt.Name) AS RoomTypeName,
                1 AS TotalCount
            FROM dbo.MaintenanceRequests m
            INNER JOIN dbo.Rooms r ON r.RoomId = m.RoomId
            INNER JOIN dbo.RoomTypes rt ON rt.RoomTypeId = r.RoomTypeId
            LEFT JOIN dbo.RoomTypeTranslations rtt
                ON rtt.RoomTypeId = r.RoomTypeId
               AND rtt.LanguageCode = @LanguageCode
            LEFT JOIN dbo.Users u ON u.UserId = m.AssignedTo
            WHERE m.Id = @RequestId;
            """,
            new { requestId, LanguageCode = languageCode },
            transaction,
            cancellationToken: cancellationToken));

        return row is null ? null : MapRequest(row);
    }

    private static MaintenanceRequestResult MapRequest(MaintenanceRequestSqlRow row) => new()
    {
        Id = row.Id,
        HotelId = row.HotelId,
        RoomId = row.RoomId,
        RequestNumber = row.RequestNumber,
        RoomNumber = row.RoomNumber,
        RoomTypeName = row.RoomTypeName,
        IssueType = row.IssueType,
        Priority = row.Priority,
        Description = row.Description,
        ReportedBy = row.ReportedBy,
        ReportedOnUtc = row.ReportedOnUtc,
        AssignedTo = row.AssignedTo,
        AssignedStaffName = string.IsNullOrWhiteSpace(row.AssignedStaffName) ? null : row.AssignedStaffName,
        StartedOnUtc = row.StartedOnUtc,
        CompletedOnUtc = row.CompletedOnUtc,
        ExpectedCompletionOnUtc = row.ExpectedCompletionOnUtc,
        ResolutionRemarks = row.ResolutionRemarks,
        RequestStatus = row.RequestStatus,
        RowVersion = row.RowVersion ?? [],
        Actions = BuildActions(row.RequestStatus)
    };

    private static RoomActionFlagsResult BuildActions(string status) => new()
    {
        CanStartCleaning = false,
        CanMarkClean = false,
        CanInspect = false,
        CanCreateMaintenanceRequest = false,
        CanBlockRoom = status is "Open" or "Assigned" or "InProgress" or "Reopened",
        CanReleaseRoom = false,
        CanViewHistory = true
    };

    private static void EnsureRowVersion(byte[] current, byte[]? expected)
    {
        if (expected is { Length: > 0 } && !current.SequenceEqual(expected))
        {
            throw new HousekeepingRepositoryException("The record was updated by another user.", isConflict: true);
        }
    }

    private static void EnsureStatus(string currentStatus, IReadOnlyCollection<string> allowedStatuses)
    {
        if (!allowedStatuses.Contains(currentStatus, StringComparer.OrdinalIgnoreCase))
        {
            throw new HousekeepingRepositoryException($"Request status {currentStatus} cannot perform this action.", isConflict: true);
        }
    }

    private static string GenerateNumber(string prefix) => $"{prefix}-{DateTime.UtcNow:yyyyMMddHHmmssfff}-{Random.Shared.Next(1000, 9999)}";

    private static void RollbackQuietly(IDbTransaction transaction)
    {
        try { transaction.Rollback(); } catch { }
    }

    private sealed class MaintenanceRequestSqlRow : MaintenanceRequestResult
    {
        public int TotalCount { get; set; }
    }

    private sealed class RoomStatusSqlRow
    {
        public Guid RoomId { get; set; }
        public Guid HotelId { get; set; }
        public string HousekeepingStatus { get; set; } = "Clean";
        public string MaintenanceStatus { get; set; } = "None";
    }
}
