using System.Data;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;
using Microsoft.Data.SqlClient;
using Polly;

namespace AtithiSuite.Infrastructure.Repositories;

public sealed class HousekeepingRepository : IHousekeepingRepository
{
    private static readonly HashSet<string> ClosedTaskStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Inspected", "FailedInspection", "Cancelled"
    };

    private readonly IDbConnectionFactory _db;
    private readonly IAsyncPolicy _retry;

    public HousekeepingRepository(IDbConnectionFactory db, IAsyncPolicy retry)
    {
        _db = db;
        _retry = retry;
    }

    public async Task<HousekeepingDashboardResult> GetDashboardAsync(HousekeepingDashboardCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var where = new List<string>
        {
            "r.HotelId = @HotelId",
            "ISNULL(r.IsDeleted, 0) = 0"
        };
        var parameters = new DynamicParameters(command);
        parameters.Add("TaskDate", command.Date);

        AddRoomFilters(where, parameters, command.BuildingId, command.FloorId, command.RoomTypeId, command.OccupancyStatus, command.HousekeepingStatus, command.MaintenanceStatus, operationalStatus: null);
        if (command.AssignedTo.HasValue)
        {
            where.Add("currentTask.AssignedTo = @AssignedTo");
            parameters.Add("AssignedTo", command.AssignedTo.Value);
        }

        var sql = $"""
            SELECT
                r.RoomId,
                r.RoomNumber,
                r.RoomTypeId,
                COALESCE(NULLIF(rtt.RoomTypeName, N''), NULLIF(rt.RoomTypeName, N''), rt.Name) AS RoomTypeName,
                r.BuildingId,
                COALESCE(NULLIF(buildingTranslation.TranslatedValue, N''), b.BuildingName) AS BuildingName,
                r.FloorId,
                COALESCE(NULLIF(floorTranslation.TranslatedValue, N''), f.FloorName) AS FloorName,
                ISNULL(r.OccupancyStatus, 'Vacant') AS OccupancyStatus,
                ISNULL(r.HousekeepingStatus, 'Clean') AS HousekeepingStatus,
                ISNULL(r.MaintenanceStatus, 'None') AS MaintenanceStatus,
                ISNULL(r.OperationalStatus, 'Active') AS OperationalStatus,
                currentTask.AssignedTo AS AssignedStaffId,
                currentTask.AssignedStaffName,
                currentTask.Id AS CurrentTaskId,
                currentTask.TaskStatus AS CurrentTaskStatus,
                COALESCE(currentTask.ModifiedOnUtc, currentTask.CreatedOnUtc, r.ModifiedOnUtc, r.CreatedOnUtc) AS LastUpdatedOnUtc
            FROM dbo.Rooms r
            INNER JOIN dbo.RoomTypes rt ON rt.RoomTypeId = r.RoomTypeId
            LEFT JOIN dbo.Buildings b ON b.Id = r.BuildingId
            LEFT JOIN dbo.Floors f ON f.Id = r.FloorId
            LEFT JOIN dbo.RoomTypeTranslations rtt
                ON rtt.RoomTypeId = r.RoomTypeId
               AND rtt.LanguageCode = @LanguageCode
            LEFT JOIN dbo.EntityTranslations buildingTranslation
                ON buildingTranslation.EntityType = N'Buildings'
               AND buildingTranslation.EntityId = CONVERT(NVARCHAR(100), b.Id)
               AND buildingTranslation.FieldName = N'BuildingName'
               AND buildingTranslation.LanguageCode = @LanguageCode
            LEFT JOIN dbo.EntityTranslations floorTranslation
                ON floorTranslation.EntityType = N'Floors'
               AND floorTranslation.EntityId = CONVERT(NVARCHAR(100), f.Id)
               AND floorTranslation.FieldName = N'FloorName'
               AND floorTranslation.LanguageCode = @LanguageCode
            OUTER APPLY ({CurrentTaskApplySql("r.RoomId")}) currentTask
            WHERE {string.Join(" AND ", where)}
            ORDER BY r.Floor, r.RoomNumber;
            """;

        var items = (await connection.QueryAsync<HousekeepingDashboardRoomResult>(new CommandDefinition(sql, parameters, cancellationToken: cancellationToken))).ToList();
        foreach (var item in items)
        {
            item.Actions = BuildActions(item.HousekeepingStatus, item.MaintenanceStatus, item.CurrentTaskStatus);
        }

        var pendingTasks = await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            """
            SELECT COUNT(1)
            FROM dbo.HousekeepingTasks
            WHERE HotelId = @HotelId
              AND TaskStatus IN ('Pending','Assigned','InProgress','InspectionPending','FailedInspection')
              AND (@TaskDate IS NULL OR ScheduledDate = @TaskDate);
            """,
            parameters,
            cancellationToken: cancellationToken));

        return new HousekeepingDashboardResult
        {
            HotelId = command.HotelId,
            Date = command.Date,
            Items = items,
            Summary = new HousekeepingDashboardSummaryResult
            {
                DirtyRooms = items.Count(x => x.HousekeepingStatus.Equals("Dirty", StringComparison.OrdinalIgnoreCase)),
                InCleaningRooms = items.Count(x => x.HousekeepingStatus.Equals("InCleaning", StringComparison.OrdinalIgnoreCase)),
                CleanRooms = items.Count(x => x.HousekeepingStatus.Equals("Clean", StringComparison.OrdinalIgnoreCase)),
                InspectedRooms = items.Count(x => x.HousekeepingStatus.Equals("Inspected", StringComparison.OrdinalIgnoreCase)),
                OccupiedRooms = items.Count(x => x.OccupancyStatus.Equals("Occupied", StringComparison.OrdinalIgnoreCase)),
                OutOfServiceRooms = items.Count(x => x.MaintenanceStatus.Equals("OutOfService", StringComparison.OrdinalIgnoreCase)),
                OutOfOrderRooms = items.Count(x => x.MaintenanceStatus.Equals("OutOfOrder", StringComparison.OrdinalIgnoreCase)),
                PendingCleaningTasks = pendingTasks
            }
        };
    }

    public async Task<HousekeepingTaskListResult> GetTasksAsync(HousekeepingTaskListCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var where = new List<string> { "t.HotelId = @HotelId" };
        var parameters = new DynamicParameters(command);

        if (command.TaskDate.HasValue) where.Add("t.ScheduledDate = @TaskDate");
        if (!string.IsNullOrWhiteSpace(command.TaskType)) where.Add("t.TaskType = @TaskType");
        if (!string.IsNullOrWhiteSpace(command.TaskStatus)) where.Add("t.TaskStatus = @TaskStatus");
        if (!string.IsNullOrWhiteSpace(command.Priority)) where.Add("t.Priority = @Priority");
        if (command.AssignedTo.HasValue) where.Add("t.AssignedTo = @AssignedTo");
        if (command.RoomId.HasValue) where.Add("t.RoomId = @RoomId");
        if (command.FloorId.HasValue) where.Add("r.FloorId = @FloorId");
        if (command.RoomTypeId.HasValue) where.Add("r.RoomTypeId = @RoomTypeId");
        if (command.OverdueOnly)
        {
            where.Add("t.ScheduledDate < @OverdueBeforeDate");
            where.Add("t.TaskStatus IN ('Pending','Assigned','InProgress','InspectionPending','FailedInspection')");
            parameters.Add("OverdueBeforeDate", DateTime.UtcNow.Date);
        }
        if (!string.IsNullOrWhiteSpace(command.Search))
        {
            where.Add("(r.RoomNumber LIKE @Search OR t.TaskNumber LIKE @Search)");
            parameters.Add("Search", $"%{command.Search.Trim()}%");
        }

        parameters.Add("Offset", (command.PageNumber - 1) * command.PageSize);
        parameters.Add("PageSize", command.PageSize);

        var sql = $"""
            WITH TaskRows AS
            (
                SELECT
                    t.Id,
                    t.HotelId,
                    t.RoomId,
                    t.BookingId,
                    t.CheckOutRecordId,
                    t.TaskNumber,
                    t.TaskType,
                    t.Priority,
                    t.TaskStatus,
                    t.AssignedTo,
                    LTRIM(RTRIM(CONCAT(ISNULL(u.FirstName, ''), ' ', ISNULL(u.LastName, '')))) AS AssignedStaffName,
                    t.ScheduledDate,
                    t.StartedOnUtc,
                    t.CompletedOnUtc,
                    t.InspectedBy,
                    t.InspectedOnUtc,
                    t.FailureReason,
                    t.Remarks,
                    t.RowVersion,
                    r.RoomNumber,
                    COALESCE(NULLIF(rtt.RoomTypeName, N''), NULLIF(rt.RoomTypeName, N''), rt.Name) AS RoomTypeName,
                    COALESCE(NULLIF(floorTranslation.TranslatedValue, N''), f.FloorName) AS FloorName,
                    COUNT(1) OVER() AS TotalCount
                FROM dbo.HousekeepingTasks t
                INNER JOIN dbo.Rooms r ON r.RoomId = t.RoomId
                INNER JOIN dbo.RoomTypes rt ON rt.RoomTypeId = r.RoomTypeId
                LEFT JOIN dbo.Floors f ON f.Id = r.FloorId
                LEFT JOIN dbo.RoomTypeTranslations rtt
                    ON rtt.RoomTypeId = r.RoomTypeId
                   AND rtt.LanguageCode = @LanguageCode
                LEFT JOIN dbo.EntityTranslations floorTranslation
                    ON floorTranslation.EntityType = N'Floors'
                   AND floorTranslation.EntityId = CONVERT(NVARCHAR(100), f.Id)
                   AND floorTranslation.FieldName = N'FloorName'
                   AND floorTranslation.LanguageCode = @LanguageCode
                LEFT JOIN dbo.Users u ON u.UserId = t.AssignedTo
                WHERE {string.Join(" AND ", where)}
            )
            SELECT *
            FROM TaskRows
            ORDER BY ScheduledDate DESC, TaskNumber DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
            """;

        var rows = (await connection.QueryAsync<HousekeepingTaskSqlRow>(new CommandDefinition(sql, parameters, cancellationToken: cancellationToken))).ToList();
        return new HousekeepingTaskListResult
        {
            HotelId = command.HotelId,
            Items = rows.Select(MapTask).ToList(),
            TotalCount = rows.FirstOrDefault()?.TotalCount ?? 0
        };
    }

    public async Task<HousekeepingTaskAccessRecord?> GetTaskAccessAsync(Guid taskId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<HousekeepingTaskAccessRecord>(new CommandDefinition(
            """
            SELECT
                t.Id AS TaskId,
                t.HotelId,
                t.AssignedTo
            FROM dbo.HousekeepingTasks t
            WHERE t.Id = @TaskId;
            """,
            new { TaskId = taskId },
            cancellationToken: cancellationToken));
    }

    public async Task<HousekeepingStaffWorkloadResult> GetStaffWorkloadAsync(HousekeepingStaffWorkloadCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = (await connection.QueryAsync<HousekeepingStaffWorkloadItemResult>(new CommandDefinition(
            """
            WITH StaffRows AS
            (
                SELECT
                    u.UserId AS StaffUserId,
                    COALESCE(
                        NULLIF(u.FullName, N''),
                        NULLIF(LTRIM(RTRIM(CONCAT(ISNULL(u.FirstName, N''), N' ', ISNULL(u.LastName, N'')))), N''),
                        NULLIF(u.UserName, N''),
                        NULLIF(u.Email, N''),
                        CONVERT(NVARCHAR(36), u.UserId)
                    ) AS StaffName,
                    u.Email,
                    COALESCE(NULLIF(u.UserType, N''), N'Staff') AS UserType,
                    hd.DepartmentName AS Department
                FROM dbo.Users u
                LEFT JOIN dbo.HotelStaffAssignments hsa
                    ON hsa.UserId = u.UserId
                   AND hsa.HotelId = @HotelId
                   AND hsa.CanAccessHotel = 1
                   AND hsa.Status = 'Active'
                LEFT JOIN dbo.HotelDepartments hd ON hd.Id = hsa.DepartmentId
                WHERE COALESCE(u.IsDeleted, 0) = 0
                  AND COALESCE(u.Status, 'Active') = 'Active'
                  AND COALESCE(NULLIF(u.UserType, N''), N'Staff') = 'Staff'
                  AND EXISTS
                  (
                      SELECT 1
                      FROM dbo.UserRoles ur
                      JOIN dbo.Roles role ON role.RoleId = ur.RoleId
                      JOIN dbo.RolePermissions rp ON rp.RoleId = role.RoleId AND rp.CanAccess = 1
                      JOIN dbo.Permissions permission ON permission.PermissionId = rp.PermissionId
                      WHERE ur.UserId = u.UserId
                        AND COALESCE(ur.Status, 'Active') = 'Active'
                        AND COALESCE(role.Status, 'Active') = 'Active'
                        AND COALESCE(role.IsDeleted, 0) = 0
                        AND permission.Status = 'Active'
                        AND permission.PermissionCode IN ('housekeeping.task.update','housekeeping.task.start','housekeeping.task.complete')
                  )
                  AND
                  (
                      hsa.UserId IS NOT NULL
                      OR NOT EXISTS
                      (
                          SELECT 1
                          FROM dbo.HotelStaffAssignments activeAccess
                          WHERE activeAccess.HotelId = @HotelId
                            AND activeAccess.CanAccessHotel = 1
                            AND activeAccess.Status = 'Active'
                      )
                  )
            ),
            WorkloadRows AS
            (
                SELECT
                    t.AssignedTo AS StaffUserId,
                    COUNT(1) AS ActiveTasks,
                    COUNT(DISTINCT t.RoomId) AS RoomCount,
                    SUM(CASE WHEN t.TaskStatus = 'Pending' THEN 1 ELSE 0 END) AS PendingTasks,
                    SUM(CASE WHEN t.TaskStatus = 'Assigned' THEN 1 ELSE 0 END) AS AssignedTasks,
                    SUM(CASE WHEN t.TaskStatus = 'InProgress' THEN 1 ELSE 0 END) AS InProgressTasks,
                    SUM(CASE WHEN t.TaskStatus = 'InspectionPending' THEN 1 ELSE 0 END) AS InspectionPendingTasks,
                    SUM(CASE WHEN t.TaskStatus = 'FailedInspection' THEN 1 ELSE 0 END) AS FailedInspectionTasks,
                    SUM(CASE WHEN t.Priority = 'Urgent' THEN 1 ELSE 0 END) AS UrgentTasks,
                    MAX(t.AssignedOnUtc) AS LastAssignedOnUtc
                FROM dbo.HousekeepingTasks t
                WHERE t.HotelId = @HotelId
                  AND t.AssignedTo IS NOT NULL
                  AND t.ScheduledDate = @Date
                  AND t.TaskStatus IN ('Pending','Assigned','InProgress','InspectionPending','FailedInspection')
                GROUP BY t.AssignedTo
            )
            SELECT
                s.StaffUserId,
                s.StaffName,
                s.Email,
                s.UserType,
                s.Department,
                COALESCE(w.ActiveTasks, 0) AS ActiveTasks,
                COALESCE(w.RoomCount, 0) AS RoomCount,
                COALESCE(w.PendingTasks, 0) AS PendingTasks,
                COALESCE(w.AssignedTasks, 0) AS AssignedTasks,
                COALESCE(w.InProgressTasks, 0) AS InProgressTasks,
                COALESCE(w.InspectionPendingTasks, 0) AS InspectionPendingTasks,
                COALESCE(w.FailedInspectionTasks, 0) AS FailedInspectionTasks,
                COALESCE(w.UrgentTasks, 0) AS UrgentTasks,
                w.LastAssignedOnUtc
            FROM StaffRows s
            LEFT JOIN WorkloadRows w ON w.StaffUserId = s.StaffUserId
            ORDER BY COALESCE(w.ActiveTasks, 0) ASC, COALESCE(w.InProgressTasks, 0) ASC, s.StaffName ASC;
            """,
            command,
            cancellationToken: cancellationToken))).ToList();

        return new HousekeepingStaffWorkloadResult
        {
            HotelId = command.HotelId,
            Date = command.Date,
            Items = rows
        };
    }

    public async Task<HousekeepingTaskResult?> CreateTaskAsync(CreateHousekeepingTaskCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);
        try
        {
            var roomExists = await connection.ExecuteScalarAsync<int>(new CommandDefinition(
                """
                SELECT COUNT(1)
                FROM dbo.Rooms WITH (UPDLOCK, HOLDLOCK)
                WHERE RoomId = @RoomId AND HotelId = @HotelId AND ISNULL(IsDeleted, 0) = 0;
                """,
                new { command.RoomId, command.HotelId },
                transaction,
                cancellationToken: cancellationToken));

            if (roomExists == 0)
            {
                transaction.Rollback();
                return null;
            }

            var taskId = Guid.NewGuid();
            var assigned = command.AssignedTo.HasValue;
            var taskStatus = assigned && command.TaskStatus.Equals("Pending", StringComparison.OrdinalIgnoreCase)
                ? "Assigned"
                : command.TaskStatus;
            await connection.ExecuteAsync(new CommandDefinition(
                """
                INSERT INTO dbo.HousekeepingTasks
                    (Id, HotelId, RoomId, BookingId, CheckOutRecordId, TaskNumber, TaskType, Priority, TaskStatus,
                     AssignedTo, AssignedBy, AssignedOnUtc, ScheduledDate, Remarks, CreatedBy, CreatedOnUtc)
                VALUES
                    (@TaskId, @HotelId, @RoomId, @BookingId, @CheckOutRecordId, @TaskNumber, @TaskType, @Priority, @TaskStatus,
                     @AssignedTo, @AssignedBy, @AssignedOnUtc, @ScheduledDate, @Remarks, @ActorUserId, SYSUTCDATETIME());
                """,
                new
                {
                    TaskId = taskId,
                    command.HotelId,
                    command.RoomId,
                    command.BookingId,
                    command.CheckOutRecordId,
                    TaskNumber = GenerateNumber("HK"),
                    command.TaskType,
                    command.Priority,
                    TaskStatus = taskStatus,
                    command.AssignedTo,
                    AssignedBy = assigned ? command.ActorUserId : (Guid?)null,
                    AssignedOnUtc = assigned ? DateTime.UtcNow : (DateTime?)null,
                    command.ScheduledDate,
                    command.Remarks,
                    command.ActorUserId
                },
                transaction,
                cancellationToken: cancellationToken));

            var result = await LoadTaskAsync(connection, transaction, taskId, command.LanguageCode, cancellationToken);
            transaction.Commit();
            return result;
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            RollbackQuietly(transaction);
            throw new HousekeepingRepositoryException("Housekeeping task number already exists. Please retry.", isConflict: true, ex);
        }
        catch (SqlException ex)
        {
            RollbackQuietly(transaction);
            throw new HousekeepingRepositoryException("Housekeeping task could not be created.", innerException: ex);
        }
        catch
        {
            RollbackQuietly(transaction);
            throw;
        }
    }

    public async Task<HousekeepingTaskResult?> AssignTaskAsync(AssignHousekeepingTaskCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);
        try
        {
            var task = await LoadTaskForUpdateAsync(connection, transaction, command.TaskId, cancellationToken);
            if (task is null)
            {
                transaction.Rollback();
                return null;
            }

            EnsureRowVersion(task.RowVersion, command.TaskRowVersion);
            if (ClosedTaskStatuses.Contains(task.TaskStatus))
            {
                throw new HousekeepingRepositoryException("Closed housekeeping tasks cannot be modified.", isConflict: true);
            }

            await connection.ExecuteAsync(new CommandDefinition(
                """
                UPDATE dbo.HousekeepingTasks
                SET TaskStatus = 'Assigned',
                    AssignedTo = @AssignedTo,
                    AssignedBy = @ActorUserId,
                    AssignedOnUtc = SYSUTCDATETIME(),
                    Remarks = COALESCE(@Remarks, Remarks),
                    ModifiedBy = @ActorUserId,
                    ModifiedOnUtc = SYSUTCDATETIME()
                WHERE Id = @TaskId;
                """,
                command,
                transaction,
                cancellationToken: cancellationToken));

            var result = await LoadTaskAsync(connection, transaction, command.TaskId, command.LanguageCode, cancellationToken);
            transaction.Commit();
            return result;
        }
        catch
        {
            RollbackQuietly(transaction);
            throw;
        }
    }

    public Task<HousekeepingTaskResult?> StartTaskAsync(HousekeepingTaskActionCommand command, CancellationToken cancellationToken = default) =>
        RunStatusTransitionAsync(command, ["Pending", "Assigned"], "InProgress", "InCleaning", "Cleaning started", setStarted: true, setCompleted: false, setInspected: false, cancellationToken);

    public Task<HousekeepingTaskResult?> CompleteTaskAsync(HousekeepingTaskActionCommand command, CancellationToken cancellationToken = default) =>
        RunStatusTransitionAsync(command, ["InProgress"], "InspectionPending", "Clean", "Cleaning completed", setStarted: false, setCompleted: true, setInspected: false, cancellationToken);

    public Task<HousekeepingTaskResult?> InspectTaskAsync(HousekeepingTaskActionCommand command, CancellationToken cancellationToken = default) =>
        RunStatusTransitionAsync(command, ["InspectionPending"], "Inspected", "Inspected", "Room inspected", setStarted: false, setCompleted: false, setInspected: true, cancellationToken);

    public async Task<HousekeepingTaskResult?> FailInspectionAsync(FailInspectionCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);
        try
        {
            var task = await LoadTaskForUpdateAsync(connection, transaction, command.TaskId, cancellationToken);
            if (task is null)
            {
                transaction.Rollback();
                return null;
            }

            EnsureRowVersion(task.RowVersion, command.TaskRowVersion);
            EnsureTaskStatus(task.TaskStatus, ["InspectionPending"]);

            var oldHousekeepingStatus = await LoadRoomHousekeepingStatusAsync(connection, transaction, task.RoomId, cancellationToken);
            await connection.ExecuteAsync(new CommandDefinition(
                """
                UPDATE dbo.HousekeepingTasks
                SET TaskStatus = 'FailedInspection',
                    FailureReason = @FailureReason,
                    Remarks = COALESCE(@Remarks, Remarks),
                    ModifiedBy = @ActorUserId,
                    ModifiedOnUtc = SYSUTCDATETIME()
                WHERE Id = @TaskId;

                UPDATE dbo.Rooms
                SET HousekeepingStatus = 'Dirty',
                    ModifiedBy = @ActorUserId,
                    ModifiedOnUtc = SYSUTCDATETIME()
                WHERE RoomId = @RoomId;
                """,
                new
                {
                    command.TaskId,
                    task.RoomId,
                    command.FailureReason,
                    command.Remarks,
                    command.ActorUserId
                },
                transaction,
                cancellationToken: cancellationToken));

            await InsertHistoryAsync(connection, transaction, task.HotelId, task.RoomId, "HousekeepingStatus", oldHousekeepingStatus, "Dirty", "Inspection failed", command.FailureReason, "HousekeepingTask", task.Id, command.ActorUserId, cancellationToken);

            if (command.CreateReCleaningTask)
            {
                await InsertReCleaningTaskAsync(connection, transaction, task, command, cancellationToken);
            }

            var result = await LoadTaskAsync(connection, transaction, command.TaskId, command.LanguageCode, cancellationToken);
            transaction.Commit();
            return result;
        }
        catch
        {
            RollbackQuietly(transaction);
            throw;
        }
    }

    public async Task<HousekeepingTaskResult?> CancelTaskAsync(HousekeepingTaskActionCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);
        try
        {
            var task = await LoadTaskForUpdateAsync(connection, transaction, command.TaskId, cancellationToken);
            if (task is null)
            {
                transaction.Rollback();
                return null;
            }

            EnsureRowVersion(task.RowVersion, command.TaskRowVersion);
            if (ClosedTaskStatuses.Contains(task.TaskStatus) || task.TaskStatus.Equals("InProgress", StringComparison.OrdinalIgnoreCase))
            {
                throw new HousekeepingRepositoryException("This housekeeping task cannot be cancelled.", isConflict: true);
            }

            await connection.ExecuteAsync(new CommandDefinition(
                """
                UPDATE dbo.HousekeepingTasks
                SET TaskStatus = 'Cancelled',
                    Remarks = COALESCE(@Remarks, Remarks),
                    ModifiedBy = @ActorUserId,
                    ModifiedOnUtc = SYSUTCDATETIME()
                WHERE Id = @TaskId;
                """,
                command,
                transaction,
                cancellationToken: cancellationToken));

            var result = await LoadTaskAsync(connection, transaction, command.TaskId, command.LanguageCode, cancellationToken);
            transaction.Commit();
            return result;
        }
        catch
        {
            RollbackQuietly(transaction);
            throw;
        }
    }

    private async Task<HousekeepingTaskResult?> RunStatusTransitionAsync(
        HousekeepingTaskActionCommand command,
        IReadOnlyCollection<string> allowedCurrentStatuses,
        string nextTaskStatus,
        string nextHousekeepingStatus,
        string reason,
        bool setStarted,
        bool setCompleted,
        bool setInspected,
        CancellationToken cancellationToken)
    {
        using var connection = _db.CreateConnection();
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);
        try
        {
            var task = await LoadTaskForUpdateAsync(connection, transaction, command.TaskId, cancellationToken);
            if (task is null)
            {
                transaction.Rollback();
                return null;
            }

            EnsureRowVersion(task.RowVersion, command.TaskRowVersion);
            EnsureTaskStatus(task.TaskStatus, allowedCurrentStatuses);
            EnsureAssignedActor(task, command);
            var oldHousekeepingStatus = await LoadRoomHousekeepingStatusAsync(connection, transaction, task.RoomId, cancellationToken);

            await connection.ExecuteAsync(new CommandDefinition(
                $"""
                UPDATE dbo.HousekeepingTasks
                SET TaskStatus = @NextTaskStatus,
                    StartedOnUtc = CASE WHEN @SetStarted = 1 THEN SYSUTCDATETIME() ELSE StartedOnUtc END,
                    CompletedOnUtc = CASE WHEN @SetCompleted = 1 THEN SYSUTCDATETIME() ELSE CompletedOnUtc END,
                    InspectedBy = CASE WHEN @SetInspected = 1 THEN @ActorUserId ELSE InspectedBy END,
                    InspectedOnUtc = CASE WHEN @SetInspected = 1 THEN SYSUTCDATETIME() ELSE InspectedOnUtc END,
                    Remarks = COALESCE(@Remarks, Remarks),
                    ModifiedBy = @ActorUserId,
                    ModifiedOnUtc = SYSUTCDATETIME()
                WHERE Id = @TaskId;

                UPDATE dbo.Rooms
                SET HousekeepingStatus = @NextHousekeepingStatus,
                    ModifiedBy = @ActorUserId,
                    ModifiedOnUtc = SYSUTCDATETIME()
                WHERE RoomId = @RoomId;
                """,
                new
                {
                    command.TaskId,
                    task.RoomId,
                    NextTaskStatus = nextTaskStatus,
                    NextHousekeepingStatus = nextHousekeepingStatus,
                    SetStarted = setStarted,
                    SetCompleted = setCompleted,
                    SetInspected = setInspected,
                    command.ActorUserId,
                    command.Remarks
                },
                transaction,
                cancellationToken: cancellationToken));

            await InsertHistoryAsync(connection, transaction, task.HotelId, task.RoomId, "HousekeepingStatus", oldHousekeepingStatus, nextHousekeepingStatus, reason, command.Remarks, "HousekeepingTask", task.Id, command.ActorUserId, cancellationToken);

            var result = await LoadTaskAsync(connection, transaction, command.TaskId, command.LanguageCode, cancellationToken);
            transaction.Commit();
            return result;
        }
        catch
        {
            RollbackQuietly(transaction);
            throw;
        }
    }

    private static async Task InsertReCleaningTaskAsync(IDbConnection connection, IDbTransaction transaction, HousekeepingTaskResult task, FailInspectionCommand command, CancellationToken cancellationToken) =>
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.HousekeepingTasks
                (Id, HotelId, RoomId, BookingId, CheckOutRecordId, TaskNumber, TaskType, Priority, TaskStatus,
                 AssignedTo, AssignedBy, AssignedOnUtc, ScheduledDate, FailureReason, Remarks, CreatedBy, CreatedOnUtc)
            VALUES
                (NEWID(), @HotelId, @RoomId, @BookingId, @CheckOutRecordId, @TaskNumber, 'ReCleaning', @Priority, @TaskStatus,
                 @AssignedTo, @AssignedBy, @AssignedOnUtc, @ScheduledDate, @FailureReason, @Remarks, @ActorUserId, SYSUTCDATETIME());
            """,
            new
            {
                task.HotelId,
                task.RoomId,
                task.BookingId,
                task.CheckOutRecordId,
                TaskNumber = GenerateNumber("HKR"),
                task.Priority,
                TaskStatus = command.ReCleaningAssignedTo.HasValue ? "Assigned" : "Pending",
                AssignedTo = command.ReCleaningAssignedTo,
                AssignedBy = command.ReCleaningAssignedTo.HasValue ? command.ActorUserId : (Guid?)null,
                AssignedOnUtc = command.ReCleaningAssignedTo.HasValue ? DateTime.UtcNow : (DateTime?)null,
                ScheduledDate = task.ScheduledDate ?? DateOnly.FromDateTime(DateTime.UtcNow),
                command.FailureReason,
                Remarks = command.Remarks ?? "Created after failed inspection.",
                command.ActorUserId
            },
            transaction,
            cancellationToken: cancellationToken));

    private static async Task<HousekeepingTaskResult?> LoadTaskAsync(IDbConnection connection, IDbTransaction? transaction, Guid taskId, string languageCode, CancellationToken cancellationToken)
    {
        var row = await connection.QuerySingleOrDefaultAsync<HousekeepingTaskSqlRow>(new CommandDefinition(
            """
            SELECT
                t.Id,
                t.HotelId,
                t.RoomId,
                t.BookingId,
                t.CheckOutRecordId,
                t.TaskNumber,
                t.TaskType,
                t.Priority,
                t.TaskStatus,
                t.AssignedTo,
                LTRIM(RTRIM(CONCAT(ISNULL(u.FirstName, ''), ' ', ISNULL(u.LastName, '')))) AS AssignedStaffName,
                t.ScheduledDate,
                t.StartedOnUtc,
                t.CompletedOnUtc,
                t.InspectedBy,
                t.InspectedOnUtc,
                t.FailureReason,
                t.Remarks,
                t.RowVersion,
                r.RoomNumber,
                COALESCE(NULLIF(rtt.RoomTypeName, N''), NULLIF(rt.RoomTypeName, N''), rt.Name) AS RoomTypeName,
                COALESCE(NULLIF(floorTranslation.TranslatedValue, N''), f.FloorName) AS FloorName,
                1 AS TotalCount
            FROM dbo.HousekeepingTasks t
            INNER JOIN dbo.Rooms r ON r.RoomId = t.RoomId
            INNER JOIN dbo.RoomTypes rt ON rt.RoomTypeId = r.RoomTypeId
            LEFT JOIN dbo.Floors f ON f.Id = r.FloorId
            LEFT JOIN dbo.RoomTypeTranslations rtt
                ON rtt.RoomTypeId = r.RoomTypeId
               AND rtt.LanguageCode = @LanguageCode
            LEFT JOIN dbo.EntityTranslations floorTranslation
                ON floorTranslation.EntityType = N'Floors'
               AND floorTranslation.EntityId = CONVERT(NVARCHAR(100), f.Id)
               AND floorTranslation.FieldName = N'FloorName'
               AND floorTranslation.LanguageCode = @LanguageCode
            LEFT JOIN dbo.Users u ON u.UserId = t.AssignedTo
            WHERE t.Id = @TaskId;
            """,
            new { TaskId = taskId, LanguageCode = languageCode },
            transaction,
            cancellationToken: cancellationToken));

        return row is null ? null : MapTask(row);
    }

    private static async Task<HousekeepingTaskResult?> LoadTaskForUpdateAsync(IDbConnection connection, IDbTransaction transaction, Guid taskId, CancellationToken cancellationToken)
    {
        var row = await connection.QuerySingleOrDefaultAsync<HousekeepingTaskResult>(new CommandDefinition(
            """
            SELECT Id, HotelId, RoomId, BookingId, CheckOutRecordId, TaskNumber, TaskType, Priority, TaskStatus,
                   AssignedTo, ScheduledDate, StartedOnUtc, CompletedOnUtc, InspectedBy, InspectedOnUtc,
                   FailureReason, Remarks, RowVersion
            FROM dbo.HousekeepingTasks WITH (UPDLOCK, HOLDLOCK)
            WHERE Id = @TaskId;
            """,
            new { TaskId = taskId },
            transaction,
            cancellationToken: cancellationToken));

        return row;
    }

    private static async Task<string> LoadRoomHousekeepingStatusAsync(IDbConnection connection, IDbTransaction transaction, Guid roomId, CancellationToken cancellationToken) =>
        await connection.ExecuteScalarAsync<string>(new CommandDefinition(
            "SELECT ISNULL(HousekeepingStatus, 'Clean') FROM dbo.Rooms WITH (UPDLOCK, HOLDLOCK) WHERE RoomId = @RoomId;",
            new { RoomId = roomId },
            transaction,
            cancellationToken: cancellationToken)) ?? "Clean";

    private static async Task InsertHistoryAsync(
        IDbConnection connection,
        IDbTransaction transaction,
        Guid hotelId,
        Guid roomId,
        string statusCategory,
        string? oldStatus,
        string? newStatus,
        string reason,
        string? remarks,
        string sourceTransactionType,
        Guid sourceTransactionId,
        Guid actorUserId,
        CancellationToken cancellationToken) =>
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.RoomStatusHistory
                (Id, RoomId, HotelId, StatusCategory, OldStatus, NewStatus,
                 PreviousHousekeepingStatus, NewHousekeepingStatus, Reason, Remarks,
                 SourceTransactionType, SourceTransactionId, OverrideAllowed, CreatedBy, CreatedOnUtc, CorrelationId)
            VALUES
                (NEWID(), @RoomId, @HotelId, @StatusCategory, @OldStatus, @NewStatus,
                 @OldStatus, @NewStatus, @Reason, @Remarks,
                 @SourceTransactionType, @SourceTransactionId, 0, @ActorUserId, SYSUTCDATETIME(), CONVERT(nvarchar(36), @SourceTransactionId));
            """,
            new
            {
                roomId,
                hotelId,
                statusCategory,
                oldStatus,
                newStatus,
                reason,
                remarks,
                sourceTransactionType,
                sourceTransactionId,
                actorUserId
            },
            transaction,
            cancellationToken: cancellationToken));

    private static HousekeepingTaskResult MapTask(HousekeepingTaskSqlRow row)
    {
        var actions = BuildTaskActions(row.TaskStatus);
        return new HousekeepingTaskResult
        {
            Id = row.Id,
            HotelId = row.HotelId,
            RoomId = row.RoomId,
            BookingId = row.BookingId,
            CheckOutRecordId = row.CheckOutRecordId,
            TaskNumber = row.TaskNumber,
            TaskType = row.TaskType,
            Priority = row.Priority,
            TaskStatus = row.TaskStatus,
            AssignedTo = row.AssignedTo,
            AssignedStaffName = string.IsNullOrWhiteSpace(row.AssignedStaffName) ? null : row.AssignedStaffName,
            ScheduledDate = row.ScheduledDate,
            StartedOnUtc = row.StartedOnUtc,
            CompletedOnUtc = row.CompletedOnUtc,
            InspectedBy = row.InspectedBy,
            InspectedOnUtc = row.InspectedOnUtc,
            FailureReason = row.FailureReason,
            Remarks = row.Remarks,
            RowVersion = row.RowVersion ?? [],
            RoomNumber = row.RoomNumber,
            RoomTypeName = row.RoomTypeName,
            FloorName = row.FloorName,
            Actions = actions
        };
    }

    private static void AddRoomFilters(List<string> where, DynamicParameters parameters, int? buildingId, int? floorId, Guid? roomTypeId, string? occupancyStatus, string? housekeepingStatus, string? maintenanceStatus, string? operationalStatus)
    {
        if (buildingId.HasValue) where.Add("r.BuildingId = @BuildingId");
        if (floorId.HasValue) where.Add("r.FloorId = @FloorId");
        if (roomTypeId.HasValue) where.Add("r.RoomTypeId = @RoomTypeId");
        if (!string.IsNullOrWhiteSpace(occupancyStatus)) where.Add("ISNULL(r.OccupancyStatus, 'Vacant') = @OccupancyStatus");
        if (!string.IsNullOrWhiteSpace(housekeepingStatus)) where.Add("ISNULL(r.HousekeepingStatus, 'Clean') = @HousekeepingStatus");
        if (!string.IsNullOrWhiteSpace(maintenanceStatus)) where.Add("ISNULL(r.MaintenanceStatus, 'None') = @MaintenanceStatus");
        if (!string.IsNullOrWhiteSpace(operationalStatus)) where.Add("ISNULL(r.OperationalStatus, 'Active') = @OperationalStatus");
    }

    private static string CurrentTaskApplySql(string roomAlias) =>
        $"""
        SELECT TOP (1)
            t.Id,
            t.AssignedTo,
            LTRIM(RTRIM(CONCAT(ISNULL(u.FirstName, ''), ' ', ISNULL(u.LastName, '')))) AS AssignedStaffName,
            t.TaskStatus,
            t.CreatedOnUtc,
            t.ModifiedOnUtc
        FROM dbo.HousekeepingTasks t
        LEFT JOIN dbo.Users u ON u.UserId = t.AssignedTo
        WHERE t.RoomId = {roomAlias}
          AND t.TaskStatus NOT IN ('Inspected','Cancelled')
          AND (@TaskDate IS NULL OR t.ScheduledDate = @TaskDate)
        ORDER BY CASE t.TaskStatus
            WHEN 'InProgress' THEN 0
            WHEN 'InspectionPending' THEN 1
            WHEN 'Assigned' THEN 2
            WHEN 'Pending' THEN 3
            ELSE 4
        END, t.CreatedOnUtc DESC
        """;

    private static RoomActionFlagsResult BuildActions(string housekeepingStatus, string maintenanceStatus, string? currentTaskStatus) => new()
    {
        CanStartCleaning = currentTaskStatus is "Pending" or "Assigned" || housekeepingStatus.Equals("Dirty", StringComparison.OrdinalIgnoreCase),
        CanMarkClean = currentTaskStatus is "InProgress" || housekeepingStatus.Equals("InCleaning", StringComparison.OrdinalIgnoreCase),
        CanInspect = currentTaskStatus is "InspectionPending" || housekeepingStatus.Equals("Clean", StringComparison.OrdinalIgnoreCase),
        CanFailInspection = currentTaskStatus is "InspectionPending",
        CanCreateMaintenanceRequest = true,
        CanBlockRoom = !maintenanceStatus.Equals("OutOfService", StringComparison.OrdinalIgnoreCase) && !maintenanceStatus.Equals("OutOfOrder", StringComparison.OrdinalIgnoreCase),
        CanReleaseRoom = maintenanceStatus.Equals("OutOfService", StringComparison.OrdinalIgnoreCase) || maintenanceStatus.Equals("OutOfOrder", StringComparison.OrdinalIgnoreCase),
        CanViewHistory = true
    };

    private static RoomActionFlagsResult BuildTaskActions(string taskStatus) => new()
    {
        CanStartCleaning = taskStatus is "Pending" or "Assigned",
        CanMarkClean = taskStatus is "InProgress",
        CanInspect = taskStatus is "InspectionPending",
        CanFailInspection = taskStatus is "InspectionPending",
        CanCreateMaintenanceRequest = true,
        CanBlockRoom = true,
        CanViewHistory = true
    };

    private static void EnsureRowVersion(byte[] current, byte[]? expected)
    {
        if (expected is { Length: > 0 } && !current.SequenceEqual(expected))
        {
            throw new HousekeepingRepositoryException("The record was updated by another user.", isConflict: true);
        }
    }

    private static void EnsureTaskStatus(string currentStatus, IReadOnlyCollection<string> allowedStatuses)
    {
        if (!allowedStatuses.Contains(currentStatus, StringComparer.OrdinalIgnoreCase))
        {
            throw new HousekeepingRepositoryException($"Task status {currentStatus} cannot perform this action.", isConflict: true);
        }
    }

    private static void EnsureAssignedActor(HousekeepingTaskResult task, HousekeepingTaskActionCommand command)
    {
        if (!command.RequireAssignedToActor) return;

        if (task.AssignedTo != command.ActorUserId)
        {
            throw new UnauthorizedAccessException("You can only update housekeeping tasks assigned to you.");
        }
    }

    private static string GenerateNumber(string prefix) => $"{prefix}-{DateTime.UtcNow:yyyyMMddHHmmssfff}-{Random.Shared.Next(1000, 9999)}";

    private static void RollbackQuietly(IDbTransaction transaction)
    {
        try { transaction.Rollback(); } catch { }
    }

    private sealed class HousekeepingTaskSqlRow : HousekeepingTaskResult
    {
        public int TotalCount { get; set; }
    }
}
