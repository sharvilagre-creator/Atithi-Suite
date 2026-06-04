namespace AtithiSuite.Core.Interfaces;

public interface IHousekeepingRepository
{
    Task<HousekeepingDashboardResult> GetDashboardAsync(HousekeepingDashboardCommand command, CancellationToken cancellationToken = default);
    Task<HousekeepingTaskListResult> GetTasksAsync(HousekeepingTaskListCommand command, CancellationToken cancellationToken = default);
    Task<HousekeepingStaffWorkloadResult> GetStaffWorkloadAsync(HousekeepingStaffWorkloadCommand command, CancellationToken cancellationToken = default);
    Task<HousekeepingTaskAccessRecord?> GetTaskAccessAsync(Guid taskId, CancellationToken cancellationToken = default);
    Task<HousekeepingTaskResult?> CreateTaskAsync(CreateHousekeepingTaskCommand command, CancellationToken cancellationToken = default);
    Task<HousekeepingTaskResult?> AssignTaskAsync(AssignHousekeepingTaskCommand command, CancellationToken cancellationToken = default);
    Task<HousekeepingTaskResult?> StartTaskAsync(HousekeepingTaskActionCommand command, CancellationToken cancellationToken = default);
    Task<HousekeepingTaskResult?> CompleteTaskAsync(HousekeepingTaskActionCommand command, CancellationToken cancellationToken = default);
    Task<HousekeepingTaskResult?> InspectTaskAsync(HousekeepingTaskActionCommand command, CancellationToken cancellationToken = default);
    Task<HousekeepingTaskResult?> FailInspectionAsync(FailInspectionCommand command, CancellationToken cancellationToken = default);
    Task<HousekeepingTaskResult?> CancelTaskAsync(HousekeepingTaskActionCommand command, CancellationToken cancellationToken = default);
}

public sealed class HousekeepingDashboardCommand
{
    public Guid HotelId { get; set; }
    public string LanguageCode { get; set; } = "en-IN";
    public int? BuildingId { get; set; }
    public int? FloorId { get; set; }
    public Guid? RoomTypeId { get; set; }
    public string? OccupancyStatus { get; set; }
    public string? HousekeepingStatus { get; set; }
    public string? MaintenanceStatus { get; set; }
    public Guid? AssignedTo { get; set; }
    public DateOnly Date { get; set; }
}

public sealed class HousekeepingDashboardResult
{
    public Guid HotelId { get; set; }
    public DateOnly Date { get; set; }
    public HousekeepingDashboardSummaryResult Summary { get; set; } = new();
    public IReadOnlyList<HousekeepingDashboardRoomResult> Items { get; set; } = Array.Empty<HousekeepingDashboardRoomResult>();
}

public sealed class HousekeepingDashboardSummaryResult
{
    public int DirtyRooms { get; set; }
    public int InCleaningRooms { get; set; }
    public int CleanRooms { get; set; }
    public int InspectedRooms { get; set; }
    public int OccupiedRooms { get; set; }
    public int OutOfServiceRooms { get; set; }
    public int OutOfOrderRooms { get; set; }
    public int PendingCleaningTasks { get; set; }
}

public sealed class HousekeepingDashboardRoomResult
{
    public Guid RoomId { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public Guid? RoomTypeId { get; set; }
    public string RoomTypeName { get; set; } = string.Empty;
    public int? BuildingId { get; set; }
    public string? BuildingName { get; set; }
    public int? FloorId { get; set; }
    public string? FloorName { get; set; }
    public string OccupancyStatus { get; set; } = "Vacant";
    public string HousekeepingStatus { get; set; } = "Clean";
    public string MaintenanceStatus { get; set; } = "None";
    public string OperationalStatus { get; set; } = "Active";
    public Guid? AssignedStaffId { get; set; }
    public string? AssignedStaffName { get; set; }
    public Guid? CurrentTaskId { get; set; }
    public string? CurrentTaskStatus { get; set; }
    public DateTime? LastUpdatedOnUtc { get; set; }
    public RoomActionFlagsResult Actions { get; set; } = new();
}

public sealed class HousekeepingTaskListCommand
{
    public Guid HotelId { get; set; }
    public string LanguageCode { get; set; } = "en-IN";
    public DateOnly? TaskDate { get; set; }
    public string? TaskType { get; set; }
    public string? TaskStatus { get; set; }
    public string? Priority { get; set; }
    public Guid? AssignedTo { get; set; }
    public Guid? RoomId { get; set; }
    public int? FloorId { get; set; }
    public Guid? RoomTypeId { get; set; }
    public string? Search { get; set; }
    public bool OverdueOnly { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public sealed class HousekeepingTaskAccessRecord
{
    public Guid TaskId { get; set; }
    public Guid HotelId { get; set; }
    public Guid? AssignedTo { get; set; }
}

public sealed class HousekeepingTaskListResult
{
    public Guid HotelId { get; set; }
    public IReadOnlyList<HousekeepingTaskResult> Items { get; set; } = Array.Empty<HousekeepingTaskResult>();
    public int TotalCount { get; set; }
}

public sealed class HousekeepingStaffWorkloadCommand
{
    public Guid HotelId { get; set; }
    public DateOnly Date { get; set; }
}

public sealed class HousekeepingStaffWorkloadResult
{
    public Guid HotelId { get; set; }
    public DateOnly Date { get; set; }
    public IReadOnlyList<HousekeepingStaffWorkloadItemResult> Items { get; set; } = Array.Empty<HousekeepingStaffWorkloadItemResult>();
}

public sealed class HousekeepingStaffWorkloadItemResult
{
    public Guid StaffUserId { get; set; }
    public string StaffName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string UserType { get; set; } = "Staff";
    public string? Department { get; set; }
    public int ActiveTasks { get; set; }
    public int RoomCount { get; set; }
    public int PendingTasks { get; set; }
    public int AssignedTasks { get; set; }
    public int InProgressTasks { get; set; }
    public int InspectionPendingTasks { get; set; }
    public int FailedInspectionTasks { get; set; }
    public int UrgentTasks { get; set; }
    public DateTime? LastAssignedOnUtc { get; set; }
}

public sealed class CreateHousekeepingTaskCommand
{
    public Guid HotelId { get; set; }
    public string LanguageCode { get; set; } = "en-IN";
    public Guid RoomId { get; set; }
    public Guid? BookingId { get; set; }
    public Guid? CheckOutRecordId { get; set; }
    public string TaskType { get; set; } = "ManualCleaning";
    public string Priority { get; set; } = "Normal";
    public string TaskStatus { get; set; } = "Pending";
    public Guid? AssignedTo { get; set; }
    public DateOnly? ScheduledDate { get; set; }
    public string? Remarks { get; set; }
    public Guid ActorUserId { get; set; }
}

public sealed class AssignHousekeepingTaskCommand
{
    public Guid TaskId { get; set; }
    public string LanguageCode { get; set; } = "en-IN";
    public Guid AssignedTo { get; set; }
    public byte[]? TaskRowVersion { get; set; }
    public Guid ActorUserId { get; set; }
    public string? Remarks { get; set; }
}

public class HousekeepingTaskActionCommand
{
    public Guid TaskId { get; set; }
    public string LanguageCode { get; set; } = "en-IN";
    public byte[]? TaskRowVersion { get; set; }
    public Guid ActorUserId { get; set; }
    public string? Remarks { get; set; }
    public bool RequireAssignedToActor { get; set; }
}

public sealed class FailInspectionCommand : HousekeepingTaskActionCommand
{
    public string FailureReason { get; set; } = string.Empty;
    public bool CreateReCleaningTask { get; set; }
    public Guid? ReCleaningAssignedTo { get; set; }
}

public class HousekeepingTaskResult
{
    public Guid Id { get; set; }
    public Guid HotelId { get; set; }
    public Guid RoomId { get; set; }
    public string TaskNumber { get; set; } = string.Empty;
    public string RoomNumber { get; set; } = string.Empty;
    public string RoomTypeName { get; set; } = string.Empty;
    public string? FloorName { get; set; }
    public Guid? BookingId { get; set; }
    public Guid? CheckOutRecordId { get; set; }
    public string TaskType { get; set; } = string.Empty;
    public string Priority { get; set; } = "Normal";
    public string TaskStatus { get; set; } = "Pending";
    public Guid? AssignedTo { get; set; }
    public string? AssignedStaffName { get; set; }
    public DateOnly? ScheduledDate { get; set; }
    public DateTime? StartedOnUtc { get; set; }
    public DateTime? CompletedOnUtc { get; set; }
    public Guid? InspectedBy { get; set; }
    public DateTime? InspectedOnUtc { get; set; }
    public string? FailureReason { get; set; }
    public string? Remarks { get; set; }
    public byte[] RowVersion { get; set; } = [];
    public RoomActionFlagsResult Actions { get; set; } = new();
}

public sealed class RoomActionFlagsResult
{
    public bool CanStartCleaning { get; set; }
    public bool CanMarkClean { get; set; }
    public bool CanInspect { get; set; }
    public bool CanFailInspection { get; set; }
    public bool CanCreateMaintenanceRequest { get; set; }
    public bool CanBlockRoom { get; set; }
    public bool CanReleaseRoom { get; set; }
    public bool CanViewHistory { get; set; }
}

public sealed class HousekeepingRepositoryException : Exception
{
    public HousekeepingRepositoryException(string message, bool isConflict = false, Exception? innerException = null)
        : base(message, innerException) => IsConflict = isConflict;

    public bool IsConflict { get; }
}
