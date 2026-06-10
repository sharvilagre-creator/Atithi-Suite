using AtithiSuite.Application.DTOs.Housekeeping;
using AtithiSuite.Application.Services.Localization;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Logging;
using System.Globalization;

namespace AtithiSuite.Application.Services;

public interface IHousekeepingService
{
    Task<HousekeepingDashboardResponse> GetDashboardAsync(Guid hotelId, HousekeepingDashboardQuery query, Guid actorId, CancellationToken cancellationToken = default);
    Task<HousekeepingTaskListResponse> GetTasksAsync(Guid hotelId, HousekeepingTaskListQuery query, Guid actorId, CancellationToken cancellationToken = default);
    Task<HousekeepingStaffWorkloadResponse> GetStaffWorkloadAsync(Guid hotelId, HousekeepingStaffWorkloadQuery query, Guid actorId, CancellationToken cancellationToken = default);
    Task<HousekeepingApiResponse<HousekeepingTaskDto>> CreateTaskAsync(CreateHousekeepingTaskRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<HousekeepingApiResponse<HousekeepingTaskDto>> AssignTaskAsync(Guid taskId, AssignHousekeepingTaskRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<HousekeepingApiResponse<HousekeepingTaskDto>> StartTaskAsync(Guid taskId, HousekeepingTaskActionRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<HousekeepingApiResponse<HousekeepingTaskDto>> CompleteTaskAsync(Guid taskId, HousekeepingTaskActionRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<HousekeepingApiResponse<HousekeepingTaskDto>> InspectTaskAsync(Guid taskId, HousekeepingTaskActionRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<HousekeepingApiResponse<HousekeepingTaskDto>> FailInspectionAsync(Guid taskId, FailInspectionRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<HousekeepingApiResponse<HousekeepingTaskDto>> CancelTaskAsync(Guid taskId, HousekeepingTaskActionRequest request, Guid actorId, CancellationToken cancellationToken = default);
}

public sealed class HousekeepingService : IHousekeepingService
{
    private static readonly HashSet<string> OccupancyStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Vacant", "Occupied", "Reserved", "DueIn", "DueOut", "CheckedOut"
    };

    private static readonly HashSet<string> HousekeepingStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Clean", "Dirty", "InCleaning", "Inspected", "Blocked"
    };

    private static readonly HashSet<string> MaintenanceStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "None", "UnderMaintenance", "OutOfService", "OutOfOrder"
    };

    private static readonly HashSet<string> TaskTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "CheckoutCleaning", "StayoverCleaning", "DeepCleaning", "Inspection", "ReCleaning", "ManualCleaning"
    };

    private static readonly HashSet<string> TaskStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Pending", "Assigned", "InProgress", "Completed", "InspectionPending", "Inspected", "FailedInspection", "Cancelled"
    };

    private static readonly HashSet<string> Priorities = new(StringComparer.OrdinalIgnoreCase)
    {
        "Low", "Normal", "High", "Urgent"
    };

    private readonly IHousekeepingRepository _repository;
    private readonly IIdentityAccessRepository _identityRepository;
    private readonly ILogger<HousekeepingService> _logger;
    private readonly IReportLabelLocalizationService _labels;
    private readonly INotificationEventPublisher? _notificationPublisher;

    public HousekeepingService(
        IHousekeepingRepository repository,
        IIdentityAccessRepository identityRepository,
        ILogger<HousekeepingService> logger,
        IReportLabelLocalizationService? labels = null,
        INotificationEventPublisher? notificationPublisher = null)
    {
        _repository = repository;
        _identityRepository = identityRepository;
        _logger = logger;
        _labels = labels ?? new ReportLabelLocalizationService();
        _notificationPublisher = notificationPublisher;
    }

    public async Task<HousekeepingDashboardResponse> GetDashboardAsync(Guid hotelId, HousekeepingDashboardQuery query, Guid actorId, CancellationToken cancellationToken = default)
    {
        var errors = new Dictionary<string, string[]>();
        if (hotelId == Guid.Empty) errors["hotelId"] = ["Hotel is required."];
        ValidateOptional("occupancyStatus", query.OccupancyStatus, OccupancyStatuses, errors);
        ValidateOptional("housekeepingStatus", query.HousekeepingStatus, HousekeepingStatuses, errors);
        ValidateOptional("maintenanceStatus", query.MaintenanceStatus, MaintenanceStatuses, errors);
        ThrowIfInvalid("Housekeeping dashboard query is invalid.", errors);

        var actorAccess = await GetActorAccessAsync(actorId, cancellationToken);
        await EnsureHotelAccessAsync(actorAccess, hotelId, cancellationToken);

        var date = query.Date ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var result = await _repository.GetDashboardAsync(new HousekeepingDashboardCommand
        {
            HotelId = hotelId,
            LanguageCode = CurrentLanguageCode(),
            BuildingId = query.BuildingId,
            FloorId = query.FloorId,
            RoomTypeId = query.RoomTypeId,
            OccupancyStatus = NormalizeOptional(query.OccupancyStatus),
            HousekeepingStatus = NormalizeOptional(query.HousekeepingStatus),
            MaintenanceStatus = NormalizeOptional(query.MaintenanceStatus),
            AssignedTo = query.AssignedTo,
            Date = date
        }, cancellationToken);

        return new HousekeepingDashboardResponse
        {
            HotelId = result.HotelId,
            Date = result.Date,
            Summary = new HousekeepingDashboardSummaryDto
            {
                DirtyRooms = result.Summary.DirtyRooms,
                InCleaningRooms = result.Summary.InCleaningRooms,
                CleanRooms = result.Summary.CleanRooms,
                InspectedRooms = result.Summary.InspectedRooms,
                OccupiedRooms = result.Summary.OccupiedRooms,
                OutOfServiceRooms = result.Summary.OutOfServiceRooms,
                OutOfOrderRooms = result.Summary.OutOfOrderRooms,
                PendingCleaningTasks = result.Summary.PendingCleaningTasks
            },
            Items = result.Items.Select(MapDashboardRoom).ToList()
        };
    }

    public async Task<HousekeepingTaskListResponse> GetTasksAsync(Guid hotelId, HousekeepingTaskListQuery query, Guid actorId, CancellationToken cancellationToken = default)
    {
        var errors = new Dictionary<string, string[]>();
        if (hotelId == Guid.Empty) errors["hotelId"] = ["Hotel is required."];
        ValidateOptional("taskType", query.TaskType, TaskTypes, errors);
        ValidateOptional("taskStatus", query.TaskStatus, TaskStatuses, errors);
        ValidateOptional("priority", query.Priority, Priorities, errors);
        ThrowIfInvalid("Housekeeping task query is invalid.", errors);

        var actorAccess = await GetActorAccessAsync(actorId, cancellationToken);
        await EnsureHotelAccessAsync(actorAccess, hotelId, cancellationToken);

        var pageNumber = Page(query.PageNumber);
        var pageSize = PageSize(query.PageSize);
        var result = await _repository.GetTasksAsync(new HousekeepingTaskListCommand
        {
            HotelId = hotelId,
            LanguageCode = CurrentLanguageCode(),
            TaskDate = query.TaskDate,
            TaskType = NormalizeOptional(query.TaskType),
            TaskStatus = NormalizeOptional(query.TaskStatus),
            Priority = NormalizeOptional(query.Priority),
            AssignedTo = actorAccess.RestrictHousekeepingTasksToActor ? actorId : query.AssignedTo,
            RoomId = query.RoomId,
            FloorId = query.FloorId,
            RoomTypeId = query.RoomTypeId,
            Search = NormalizeOptional(query.Search),
            OverdueOnly = query.OverdueOnly,
            PageNumber = pageNumber,
            PageSize = pageSize
        }, cancellationToken);

        return new HousekeepingTaskListResponse
        {
            HotelId = result.HotelId,
            Items = result.Items.Select(MapTask).ToList(),
            TotalCount = result.TotalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
    }

    public async Task<HousekeepingStaffWorkloadResponse> GetStaffWorkloadAsync(Guid hotelId, HousekeepingStaffWorkloadQuery query, Guid actorId, CancellationToken cancellationToken = default)
    {
        var errors = new Dictionary<string, string[]>();
        if (hotelId == Guid.Empty) errors["hotelId"] = ["Hotel is required."];
        ThrowIfInvalid("Housekeeping staff workload query is invalid.", errors);

        var actorAccess = await GetActorAccessAsync(actorId, cancellationToken);
        await EnsureHotelAccessAsync(actorAccess, hotelId, cancellationToken);
        if (!actorAccess.CanManageHousekeeping)
        {
            throw new UnauthorizedAccessException("Only housekeeping supervisors or hotel administrators can view staff workload.");
        }

        var date = query.Date ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var result = await _repository.GetStaffWorkloadAsync(new HousekeepingStaffWorkloadCommand
        {
            HotelId = hotelId,
            Date = date
        }, cancellationToken);

        return new HousekeepingStaffWorkloadResponse
        {
            HotelId = result.HotelId,
            Date = result.Date,
            Items = result.Items.Select(item => new HousekeepingStaffWorkloadDto
            {
                StaffUserId = item.StaffUserId,
                StaffName = item.StaffName,
                Email = item.Email,
                UserType = item.UserType,
                Department = item.Department,
                ActiveTasks = item.ActiveTasks,
                RoomCount = item.RoomCount,
                PendingTasks = item.PendingTasks,
                AssignedTasks = item.AssignedTasks,
                InProgressTasks = item.InProgressTasks,
                InspectionPendingTasks = item.InspectionPendingTasks,
                FailedInspectionTasks = item.FailedInspectionTasks,
                UrgentTasks = item.UrgentTasks,
                LastAssignedOnUtc = item.LastAssignedOnUtc
            }).ToList()
        };
    }

    public async Task<HousekeepingApiResponse<HousekeepingTaskDto>> CreateTaskAsync(CreateHousekeepingTaskRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var errors = new Dictionary<string, string[]>();
        if (request.HotelId == Guid.Empty) errors["hotelId"] = ["Hotel is required."];
        if (request.RoomId == Guid.Empty) errors["roomId"] = ["Room is required."];
        ValidateRequired("taskType", request.TaskType, TaskTypes, errors);
        ValidateRequired("priority", request.Priority, Priorities, errors);
        ValidateRequired("status", request.TaskStatus, TaskStatuses, errors);
        ThrowIfInvalid("Housekeeping task request is invalid.", errors);

        var actorAccess = await GetActorAccessAsync(actorId, cancellationToken);
        await EnsureHotelAccessAsync(actorAccess, request.HotelId, cancellationToken);
        if (!actorAccess.CanManageHousekeeping)
        {
            throw new UnauthorizedAccessException("Only housekeeping supervisors or hotel administrators can create housekeeping tasks.");
        }

        var result = await _repository.CreateTaskAsync(new CreateHousekeepingTaskCommand
        {
            HotelId = request.HotelId,
            LanguageCode = CurrentLanguageCode(),
            RoomId = request.RoomId,
            TaskType = Normalize(request.TaskType, "ManualCleaning"),
            Priority = Normalize(request.Priority, "Normal"),
            TaskStatus = Normalize(request.TaskStatus, "Pending"),
            AssignedTo = request.AssignedTo,
            ScheduledDate = request.ScheduledDate,
            Remarks = NormalizeOptional(request.Remarks),
            ActorUserId = actorId
        }, cancellationToken);

        await PublishTaskNotificationAsync(result, actorId, "HOUSEKEEPING_TASK_ASSIGNED", cancellationToken);
        return CreatedOrNotFound(result, _labels.Message("housekeeping.taskCreated", "Housekeeping task created."));
    }

    public async Task<HousekeepingApiResponse<HousekeepingTaskDto>> AssignTaskAsync(Guid taskId, AssignHousekeepingTaskRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var errors = ValidateTaskId(taskId);
        if (request.AssignedTo == Guid.Empty) errors["assignedTo"] = ["Assigned staff is required."];
        var rowVersion = DecodeRowVersion(request.TaskRowVersion, "taskRowVersion", errors, required: false);
        ThrowIfInvalid("Housekeeping assignment request is invalid.", errors);

        await EnsureTaskAccessAsync(taskId, actorId, requireAssignedToActor: false, cancellationToken);

        var result = await _repository.AssignTaskAsync(new AssignHousekeepingTaskCommand
        {
            TaskId = taskId,
            LanguageCode = CurrentLanguageCode(),
            AssignedTo = request.AssignedTo,
            TaskRowVersion = rowVersion,
            ActorUserId = actorId,
            Remarks = NormalizeOptional(request.Remarks)
        }, cancellationToken);

        await PublishTaskNotificationAsync(result, actorId, "HOUSEKEEPING_TASK_ASSIGNED", cancellationToken);
        return CreatedOrNotFound(result, _labels.Message("housekeeping.assigned", "Housekeeping task assigned."));
    }

    public Task<HousekeepingApiResponse<HousekeepingTaskDto>> StartTaskAsync(Guid taskId, HousekeepingTaskActionRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        RunTaskActionAsync(taskId, request, actorId, _labels.Message("housekeeping.started", "Housekeeping task started."), _repository.StartTaskAsync, cancellationToken, requireAssignedToActor: true);

    public Task<HousekeepingApiResponse<HousekeepingTaskDto>> CompleteTaskAsync(Guid taskId, HousekeepingTaskActionRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        RunTaskActionAsync(taskId, request, actorId, _labels.Message("housekeeping.completed", "Housekeeping task completed."), _repository.CompleteTaskAsync, cancellationToken, requireAssignedToActor: true);

    public Task<HousekeepingApiResponse<HousekeepingTaskDto>> InspectTaskAsync(Guid taskId, HousekeepingTaskActionRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        RunTaskActionAsync(taskId, request, actorId, _labels.Message("housekeeping.inspected", "Housekeeping task inspected."), _repository.InspectTaskAsync, cancellationToken, publishEventCode: "ROOM_READY");

    public async Task<HousekeepingApiResponse<HousekeepingTaskDto>> FailInspectionAsync(Guid taskId, FailInspectionRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var errors = ValidateTaskId(taskId);
        if (string.IsNullOrWhiteSpace(request.FailureReason)) errors["failureReason"] = ["Failure reason is required."];
        if (request.ReCleaningAssignedTo.HasValue && request.ReCleaningAssignedTo.Value == Guid.Empty)
            errors["reCleaningAssignedTo"] = ["Select a valid staff user for re-cleaning."];
        var rowVersion = DecodeRowVersion(request.TaskRowVersion, "taskRowVersion", errors, required: false);
        ThrowIfInvalid("Fail-inspection request is invalid.", errors);

        await EnsureTaskAccessAsync(taskId, actorId, requireAssignedToActor: false, cancellationToken);

        var result = await _repository.FailInspectionAsync(new FailInspectionCommand
        {
            TaskId = taskId,
            LanguageCode = CurrentLanguageCode(),
            TaskRowVersion = rowVersion,
            ActorUserId = actorId,
            FailureReason = Normalize(request.FailureReason),
            CreateReCleaningTask = request.CreateReCleaningTask,
            ReCleaningAssignedTo = request.CreateReCleaningTask ? request.ReCleaningAssignedTo : null,
            Remarks = NormalizeOptional(request.Remarks)
        }, cancellationToken);

        return CreatedOrNotFound(result, _labels.Message("housekeeping.failed", "Housekeeping inspection failed."));
    }

    public Task<HousekeepingApiResponse<HousekeepingTaskDto>> CancelTaskAsync(Guid taskId, HousekeepingTaskActionRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        RunTaskActionAsync(taskId, request, actorId, _labels.Message("housekeeping.cancelled", "Housekeeping task cancelled."), _repository.CancelTaskAsync, cancellationToken);

    private async Task<HousekeepingApiResponse<HousekeepingTaskDto>> RunTaskActionAsync(
        Guid taskId,
        HousekeepingTaskActionRequest request,
        Guid actorId,
        string message,
        Func<HousekeepingTaskActionCommand, CancellationToken, Task<HousekeepingTaskResult?>> action,
        CancellationToken cancellationToken,
        bool requireAssignedToActor = false,
        string? publishEventCode = null)
    {
        var errors = ValidateTaskId(taskId);
        var rowVersion = DecodeRowVersion(request.TaskRowVersion, "taskRowVersion", errors, required: false);
        ThrowIfInvalid("Housekeeping task action is invalid.", errors);

        var actorAccess = await EnsureTaskAccessAsync(taskId, actorId, requireAssignedToActor, cancellationToken);

        var result = await action(new HousekeepingTaskActionCommand
        {
            TaskId = taskId,
            LanguageCode = CurrentLanguageCode(),
            TaskRowVersion = rowVersion,
            ActorUserId = actorId,
            Remarks = NormalizeOptional(request.Remarks),
            RequireAssignedToActor = requireAssignedToActor && actorAccess.RestrictHousekeepingTasksToActor
        }, cancellationToken);

        if (!string.IsNullOrWhiteSpace(publishEventCode))
        {
            await PublishTaskNotificationAsync(result, actorId, publishEventCode, cancellationToken);
        }

        return CreatedOrNotFound(result, message);
    }

    private async Task<HousekeepingActorAccess> EnsureTaskAccessAsync(Guid taskId, Guid actorId, bool requireAssignedToActor, CancellationToken cancellationToken)
    {
        var taskAccess = await _repository.GetTaskAccessAsync(taskId, cancellationToken)
            ?? throw new HousekeepingNotFoundException("Housekeeping task was not found.");
        var actorAccess = await GetActorAccessAsync(actorId, cancellationToken);
        await EnsureHotelAccessAsync(actorAccess, taskAccess.HotelId, cancellationToken);

        if (requireAssignedToActor &&
            actorAccess.RestrictHousekeepingTasksToActor &&
            taskAccess.AssignedTo != actorId)
        {
            throw new UnauthorizedAccessException("You can only update housekeeping tasks assigned to you.");
        }

        return actorAccess;
    }

    private async Task<HousekeepingActorAccess> GetActorAccessAsync(Guid actorId, CancellationToken cancellationToken)
    {
        if (actorId == Guid.Empty)
        {
            throw new UnauthorizedAccessException("A signed-in user is required.");
        }

        var context = await _identityRepository.GetContextAsync(actorId, cancellationToken)
            ?? throw new UnauthorizedAccessException("A signed-in user is required.");

        var roleCodes = context.Roles.Select(role => role.RoleCode).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var permissions = context.Permissions.Select(permission => permission.PermissionCode).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var canManageHousekeeping =
            roleCodes.Overlaps(["SUPER_ADMIN", "OWNER", "HOTEL_ADMIN", "GENERAL_MANAGER", "HOUSEKEEPING_SUPERVISOR"]) ||
            permissions.Overlaps([HousekeepingPermissions.TaskAssign, HousekeepingPermissions.TaskInspect, HousekeepingPermissions.TaskFailInspection, "admin.manage"]);

        return new HousekeepingActorAccess(
            ActorId: actorId,
            IsGlobalAdmin: roleCodes.Contains("SUPER_ADMIN"),
            CanManageHousekeeping: canManageHousekeeping,
            RestrictHousekeepingTasksToActor: !canManageHousekeeping);
    }

    private async Task EnsureHotelAccessAsync(HousekeepingActorAccess actorAccess, Guid hotelId, CancellationToken cancellationToken)
    {
        if (actorAccess.IsGlobalAdmin) return;
        if (await _identityRepository.HasHotelAccessAsync(actorAccess.ActorId, hotelId, cancellationToken)) return;
        throw new UnauthorizedAccessException("You do not have access to this hotel.");
    }

    private async Task PublishTaskNotificationAsync(HousekeepingTaskResult? result, Guid actorId, string eventCode, CancellationToken cancellationToken)
    {
        if (_notificationPublisher is null || result?.AssignedTo is null)
        {
            return;
        }

        var roomReady = eventCode.Equals("ROOM_READY", StringComparison.OrdinalIgnoreCase);

        await _notificationPublisher.PublishAsync(new NotificationEventPayload
        {
            EventCode = eventCode,
            HotelId = result.HotelId,
            Channel = "InApp",
            RecipientType = "User",
            RecipientUserId = result.AssignedTo.Value,
            RecipientName = result.AssignedStaffName,
            Subject = roomReady ? "Room ready" : "Housekeeping task assigned",
            Body = roomReady ? $"Room {result.RoomNumber} is ready." : $"Task {result.TaskNumber} assigned for room {result.RoomNumber}.",
            RelatedEntityType = "HousekeepingTask",
            RelatedEntityId = result.Id,
            Priority = result.Priority,
            Severity = roomReady ? "Info" : result.Priority.Equals("Urgent", StringComparison.OrdinalIgnoreCase) ? "Critical" : "Info",
            DeepLink = $"/admin/housekeeping/tasks/{result.Id:D}",
            ActorId = actorId == Guid.Empty ? null : actorId,
            IdempotencyKey = $"{eventCode}:{result.Id:N}:{result.AssignedTo.Value:N}".ToLowerInvariant(),
            Variables = new Dictionary<string, string?>
            {
                ["TaskNumber"] = result.TaskNumber,
                ["RoomNumber"] = result.RoomNumber
            }
        }, cancellationToken);
    }

    private HousekeepingApiResponse<HousekeepingTaskDto> CreatedOrNotFound(HousekeepingTaskResult? result, string message)
    {
        if (result is null)
        {
            throw new HousekeepingNotFoundException("Housekeeping task was not found.");
        }

        _logger.LogInformation("Housekeeping task {TaskId} changed to {Status}", result.Id, result.TaskStatus);
        return new HousekeepingApiResponse<HousekeepingTaskDto> { Message = message, Data = MapTask(result) };
    }

    private static Dictionary<string, string[]> ValidateTaskId(Guid taskId) =>
        taskId == Guid.Empty ? Error("taskId", "Task is required.") : new Dictionary<string, string[]>();

    private static HousekeepingDashboardRoomDto MapDashboardRoom(HousekeepingDashboardRoomResult row) => new()
    {
        RoomId = row.RoomId,
        RoomNumber = row.RoomNumber,
        RoomTypeId = row.RoomTypeId,
        RoomTypeName = row.RoomTypeName,
        BuildingId = row.BuildingId,
        BuildingName = row.BuildingName,
        FloorId = row.FloorId,
        FloorName = row.FloorName,
        OccupancyStatus = row.OccupancyStatus,
        HousekeepingStatus = row.HousekeepingStatus,
        MaintenanceStatus = row.MaintenanceStatus,
        OperationalStatus = row.OperationalStatus,
        AssignedStaffId = row.AssignedStaffId,
        AssignedStaffName = row.AssignedStaffName,
        CurrentTaskId = row.CurrentTaskId,
        CurrentTaskStatus = row.CurrentTaskStatus,
        LastUpdatedOnUtc = row.LastUpdatedOnUtc,
        Actions = MapActions(row.Actions)
    };

    internal static HousekeepingTaskDto MapTask(HousekeepingTaskResult task) => new()
    {
        Id = task.Id,
        HotelId = task.HotelId,
        RoomId = task.RoomId,
        TaskNumber = task.TaskNumber,
        RoomNumber = task.RoomNumber,
        RoomTypeName = task.RoomTypeName,
        FloorName = task.FloorName,
        BookingId = task.BookingId,
        CheckOutRecordId = task.CheckOutRecordId,
        TaskType = task.TaskType,
        Priority = task.Priority,
        TaskStatus = task.TaskStatus,
        AssignedTo = task.AssignedTo,
        AssignedStaffName = task.AssignedStaffName,
        ScheduledDate = task.ScheduledDate,
        StartedOnUtc = task.StartedOnUtc,
        CompletedOnUtc = task.CompletedOnUtc,
        InspectedBy = task.InspectedBy,
        InspectedOnUtc = task.InspectedOnUtc,
        FailureReason = task.FailureReason,
        Remarks = task.Remarks,
        RowVersion = EncodeRowVersion(task.RowVersion),
        Actions = MapActions(task.Actions)
    };

    internal static RoomActionFlagsDto MapActions(RoomActionFlagsResult actions) => new()
    {
        CanStartCleaning = actions.CanStartCleaning,
        CanMarkClean = actions.CanMarkClean,
        CanInspect = actions.CanInspect,
        CanFailInspection = actions.CanFailInspection,
        CanCreateMaintenanceRequest = actions.CanCreateMaintenanceRequest,
        CanBlockRoom = actions.CanBlockRoom,
        CanReleaseRoom = actions.CanReleaseRoom,
        CanViewHistory = actions.CanViewHistory
    };

    internal static void ValidateRequired(string field, string? value, HashSet<string> allowed, IDictionary<string, string[]> errors)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            errors[field] = ["Value is required."];
            return;
        }

        if (!allowed.Contains(value.Trim()))
        {
            errors[field] = ["Value is not supported."];
        }
    }

    internal static void ValidateOptional(string field, string? value, HashSet<string> allowed, IDictionary<string, string[]> errors)
    {
        if (!string.IsNullOrWhiteSpace(value) && !allowed.Contains(value.Trim()))
        {
            errors[field] = ["Value is not supported."];
        }
    }

    internal static byte[]? DecodeRowVersion(string? rowVersion, string field, IDictionary<string, string[]> errors, bool required)
    {
        if (string.IsNullOrWhiteSpace(rowVersion))
        {
            if (required) errors[field] = ["Row version is required."];
            return null;
        }

        try
        {
            return Convert.FromBase64String(rowVersion);
        }
        catch (FormatException)
        {
            errors[field] = ["Row version is not valid base64."];
            return null;
        }
    }

    internal static string EncodeRowVersion(byte[]? rowVersion) =>
        rowVersion is { Length: > 0 } ? Convert.ToBase64String(rowVersion) : string.Empty;

    internal static int Page(int value) => Math.Max(1, value);

    internal static int PageSize(int value) => value is < 1 or > 200 ? 50 : value;

    internal static string Normalize(string? value, string fallback = "") =>
        string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();

    internal static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    internal static string CurrentLanguageCode() =>
        LocalizationService.NormalizeLanguageCode(CultureInfo.CurrentUICulture.Name);

    internal static Dictionary<string, string[]> Error(string field, string message) => new() { [field] = [message] };

    internal static void ThrowIfInvalid(string message, IDictionary<string, string[]> errors)
    {
        if (errors.Count > 0)
        {
            throw new HousekeepingValidationException(message, errors);
        }
    }
}

public sealed class HousekeepingValidationException : Exception
{
    public HousekeepingValidationException(string message, IDictionary<string, string[]> errors)
        : base(message) => Errors = new Dictionary<string, string[]>(errors);

    public IReadOnlyDictionary<string, string[]> Errors { get; }
}

public sealed class HousekeepingNotFoundException : Exception
{
    public HousekeepingNotFoundException(string message) : base(message) { }
}

public sealed class HousekeepingConflictException : Exception
{
    public HousekeepingConflictException(string message) : base(message) { }
}

internal sealed record HousekeepingActorAccess(
    Guid ActorId,
    bool IsGlobalAdmin,
    bool CanManageHousekeeping,
    bool RestrictHousekeepingTasksToActor);
