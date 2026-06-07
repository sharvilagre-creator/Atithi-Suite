namespace AtithiSuite.Application.DTOs.Housekeeping;

public static class HousekeepingPermissions
{
    public const string DashboardView = "housekeeping.dashboard.view";
    public const string TaskView = "housekeeping.task.view";
    public const string TaskCreate = "housekeeping.task.create";
    public const string TaskAssign = "housekeeping.task.assign";
    public const string TaskStart = "housekeeping.task.start";
    public const string TaskComplete = "housekeeping.task.complete";
    public const string TaskInspect = "housekeeping.task.inspect";
    public const string TaskFailInspection = "housekeeping.task.fail-inspection";
}

public static class MaintenancePermissions
{
    public const string RequestView = "maintenance.request.view";
    public const string RequestCreate = "maintenance.request.create";
    public const string RequestAssign = "maintenance.request.assign";
    public const string RequestStart = "maintenance.request.start";
    public const string RequestComplete = "maintenance.request.complete";
    public const string RequestReopen = "maintenance.request.reopen";
    public const string RequestCancel = "maintenance.request.cancel";
}

public static class RoomBlockPermissions
{
    public const string View = "room.block.view";
    public const string Create = "room.block.create";
    public const string Release = "room.block.release";
}

public static class RoomStatusPermissions
{
    public const string Override = "room.status.override";
    public const string HistoryView = "room.status.history.view";
}

public static class LinenPermissions
{
    public const string DashboardView = "linen.dashboard.view";
    public const string ItemView = "linen.item.view";
    public const string ItemManage = "linen.item.manage";
    public const string LocationView = "linen.location.view";
    public const string LocationManage = "linen.location.manage";
    public const string StockView = "linen.stock.view";
    public const string StockAdjust = "linen.stock.adjust";
    public const string DirtyCollectionView = "linen.dirty-collection.view";
    public const string DirtyCollectionCreate = "linen.dirty-collection.create";
    public const string DirtyCollectionPost = "linen.dirty-collection.post";
    public const string LaundryOutwardView = "linen.laundry-outward.view";
    public const string LaundryOutwardCreate = "linen.laundry-outward.create";
    public const string LaundryOutwardPost = "linen.laundry-outward.post";
    public const string LaundryInwardView = "linen.laundry-inward.view";
    public const string LaundryInwardCreate = "linen.laundry-inward.create";
    public const string LaundryInwardPost = "linen.laundry-inward.post";
    public const string IssueView = "linen.issue.view";
    public const string IssueCreate = "linen.issue.create";
    public const string IssuePost = "linen.issue.post";
    public const string DamageLossView = "linen.damage-loss.view";
    public const string DamageLossCreate = "linen.damage-loss.create";
    public const string DamageLossApprove = "linen.damage-loss.approve";
    public const string DamageLossPost = "linen.damage-loss.post";
    public const string DamageLossCreateGuestCharge = "linen.damage-loss.create-guest-charge";
    public const string ReportView = "linen.report.view";
}

public sealed class HousekeepingApiResponse<T>
{
    public bool Success { get; set; } = true;
    public string Message { get; set; } = string.Empty;
    public T? Data { get; set; }
}

public sealed class HousekeepingDashboardQuery
{
    public int? BuildingId { get; set; }
    public int? FloorId { get; set; }
    public Guid? RoomTypeId { get; set; }
    public string? OccupancyStatus { get; set; }
    public string? HousekeepingStatus { get; set; }
    public string? MaintenanceStatus { get; set; }
    public Guid? AssignedTo { get; set; }
    public DateOnly? Date { get; set; }
}

public sealed class HousekeepingDashboardResponse
{
    public Guid HotelId { get; set; }
    public DateOnly Date { get; set; }
    public HousekeepingDashboardSummaryDto Summary { get; set; } = new();
    public IReadOnlyList<HousekeepingDashboardRoomDto> Items { get; set; } = Array.Empty<HousekeepingDashboardRoomDto>();
}

public sealed class HousekeepingDashboardSummaryDto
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

public sealed class HousekeepingDashboardRoomDto
{
    public Guid RoomId { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public Guid? RoomTypeId { get; set; }
    public string RoomTypeName { get; set; } = string.Empty;
    public int? BuildingId { get; set; }
    public string? BuildingName { get; set; }
    public int? FloorId { get; set; }
    public string? FloorName { get; set; }
    public string OccupancyStatus { get; set; } = string.Empty;
    public string HousekeepingStatus { get; set; } = string.Empty;
    public string MaintenanceStatus { get; set; } = string.Empty;
    public string OperationalStatus { get; set; } = string.Empty;
    public Guid? AssignedStaffId { get; set; }
    public string? AssignedStaffName { get; set; }
    public Guid? CurrentTaskId { get; set; }
    public string? CurrentTaskStatus { get; set; }
    public DateTime? LastUpdatedOnUtc { get; set; }
    public RoomActionFlagsDto Actions { get; set; } = new();
}

public sealed class RoomActionFlagsDto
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

public sealed class HousekeepingTaskListQuery
{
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

public sealed class HousekeepingTaskListResponse
{
    public Guid HotelId { get; set; }
    public IReadOnlyList<HousekeepingTaskDto> Items { get; set; } = Array.Empty<HousekeepingTaskDto>();
    public int TotalCount { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public sealed class HousekeepingStaffWorkloadQuery
{
    public DateOnly? Date { get; set; }
}

public sealed class HousekeepingStaffWorkloadResponse
{
    public Guid HotelId { get; set; }
    public DateOnly Date { get; set; }
    public IReadOnlyList<HousekeepingStaffWorkloadDto> Items { get; set; } = Array.Empty<HousekeepingStaffWorkloadDto>();
}

public sealed class HousekeepingStaffWorkloadDto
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

public sealed class HousekeepingTaskDto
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
    public string RowVersion { get; set; } = string.Empty;
    public RoomActionFlagsDto Actions { get; set; } = new();
}

public sealed class CreateHousekeepingTaskRequest
{
    public Guid HotelId { get; set; }
    public Guid RoomId { get; set; }
    public string TaskType { get; set; } = "ManualCleaning";
    public string Priority { get; set; } = "Normal";
    public Guid? AssignedTo { get; set; }
    public DateOnly? ScheduledDate { get; set; }
    public string? Remarks { get; set; }
    public string TaskStatus { get; set; } = "Pending";
}

public sealed class AssignHousekeepingTaskRequest
{
    public Guid AssignedTo { get; set; }
    public string? TaskRowVersion { get; set; }
    public string? Remarks { get; set; }
}

public sealed class HousekeepingTaskActionRequest
{
    public string? TaskRowVersion { get; set; }
    public string? Remarks { get; set; }
}

public sealed class FailInspectionRequest
{
    public string? TaskRowVersion { get; set; }
    public string FailureReason { get; set; } = string.Empty;
    public bool CreateReCleaningTask { get; set; }
    public Guid? ReCleaningAssignedTo { get; set; }
    public string? Remarks { get; set; }
}

public sealed class MaintenanceRequestListQuery
{
    public string? RoomNumber { get; set; }
    public string? IssueType { get; set; }
    public string? Priority { get; set; }
    public string? RequestStatus { get; set; }
    public Guid? AssignedTo { get; set; }
    public DateOnly? ReportedFrom { get; set; }
    public DateOnly? ReportedTo { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public sealed class MaintenanceRequestListResponse
{
    public Guid HotelId { get; set; }
    public IReadOnlyList<MaintenanceRequestDto> Items { get; set; } = Array.Empty<MaintenanceRequestDto>();
    public int TotalCount { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public sealed class MaintenanceRequestDto
{
    public Guid Id { get; set; }
    public Guid HotelId { get; set; }
    public Guid RoomId { get; set; }
    public string RequestNumber { get; set; } = string.Empty;
    public string RoomNumber { get; set; } = string.Empty;
    public string RoomTypeName { get; set; } = string.Empty;
    public string IssueType { get; set; } = string.Empty;
    public string Priority { get; set; } = "Normal";
    public string Description { get; set; } = string.Empty;
    public Guid? ReportedBy { get; set; }
    public DateTime ReportedOnUtc { get; set; }
    public Guid? AssignedTo { get; set; }
    public string? AssignedStaffName { get; set; }
    public DateTime? StartedOnUtc { get; set; }
    public DateTime? CompletedOnUtc { get; set; }
    public DateTime? ExpectedCompletionOnUtc { get; set; }
    public string? ResolutionRemarks { get; set; }
    public string RequestStatus { get; set; } = "Open";
    public string RowVersion { get; set; } = string.Empty;
    public RoomActionFlagsDto Actions { get; set; } = new();
}

public sealed class CreateMaintenanceRequest
{
    public Guid HotelId { get; set; }
    public Guid RoomId { get; set; }
    public string IssueType { get; set; } = string.Empty;
    public string Priority { get; set; } = "Normal";
    public string Description { get; set; } = string.Empty;
    public Guid? AssignedTo { get; set; }
    public DateTime? ExpectedCompletionOnUtc { get; set; }
    public bool CreateRoomBlock { get; set; }
    public string? BlockType { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public string? Remarks { get; set; }
}

public sealed class AssignMaintenanceRequest
{
    public Guid AssignedTo { get; set; }
    public string? RequestRowVersion { get; set; }
    public string? Remarks { get; set; }
}

public sealed class MaintenanceActionRequest
{
    public string? RequestRowVersion { get; set; }
    public string? Remarks { get; set; }
    public string? ResolutionRemarks { get; set; }
}

public sealed class RoomBlockListQuery
{
    public string? RoomNumber { get; set; }
    public string? BlockType { get; set; }
    public string? BlockStatus { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public Guid? MaintenanceRequestId { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public sealed class RoomBlockListResponse
{
    public Guid HotelId { get; set; }
    public IReadOnlyList<RoomMaintenanceBlockDto> Items { get; set; } = Array.Empty<RoomMaintenanceBlockDto>();
    public int TotalCount { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public sealed class RoomMaintenanceBlockDto
{
    public Guid Id { get; set; }
    public Guid HotelId { get; set; }
    public Guid RoomId { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public string RoomTypeName { get; set; } = string.Empty;
    public Guid? MaintenanceRequestId { get; set; }
    public string BlockType { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; }
    public DateTime? FromDateTime { get; set; }
    public DateTime? ToDateTime { get; set; }
    public string? Description { get; set; }
    public string BlockStatus { get; set; } = "Active";
    public DateTime? ReleasedOnUtc { get; set; }
    public Guid? ReleasedBy { get; set; }
    public string? ReleaseRemarks { get; set; }
    public string RowVersion { get; set; } = string.Empty;
    public RoomActionFlagsDto Actions { get; set; } = new();
}

public sealed class CreateRoomBlockRequest
{
    public Guid HotelId { get; set; }
    public string BlockType { get; set; } = "OutOfService";
    public string Reason { get; set; } = string.Empty;
    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; }
    public DateTime? FromDateTime { get; set; }
    public DateTime? ToDateTime { get; set; }
    public string? Description { get; set; }
    public Guid? MaintenanceRequestId { get; set; }
    public string? RoomRowVersion { get; set; }
}

public sealed class ReleaseRoomBlockRequest
{
    public string? BlockRowVersion { get; set; }
    public string? ReleaseRemarks { get; set; }
    public string? Remarks { get; set; }
}

public sealed class RoomStatusBoardQuery
{
    public int? BuildingId { get; set; }
    public int? FloorId { get; set; }
    public Guid? RoomTypeId { get; set; }
    public string? OccupancyStatus { get; set; }
    public string? HousekeepingStatus { get; set; }
    public string? MaintenanceStatus { get; set; }
    public string? OperationalStatus { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public sealed class RoomStatusBoardResponse
{
    public Guid HotelId { get; set; }
    public IReadOnlyList<RoomStatusBoardRowDto> Items { get; set; } = Array.Empty<RoomStatusBoardRowDto>();
    public int TotalCount { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public sealed class RoomStatusBoardRowDto
{
    public Guid RoomId { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public string RoomTypeName { get; set; } = string.Empty;
    public string? FloorName { get; set; }
    public string OccupancyStatus { get; set; } = string.Empty;
    public string HousekeepingStatus { get; set; } = string.Empty;
    public string MaintenanceStatus { get; set; } = string.Empty;
    public string OperationalStatus { get; set; } = string.Empty;
    public string? CurrentGuest { get; set; }
    public Guid? CurrentBookingId { get; set; }
    public DateOnly? NextArrivalDate { get; set; }
    public string? NextArrivalGuest { get; set; }
    public string RowVersion { get; set; } = string.Empty;
    public RoomActionFlagsDto Actions { get; set; } = new();
}

public sealed class RoomStatusHistoryQuery
{
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public string? StatusCategory { get; set; }
    public string? SourceTransactionType { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public sealed class RoomStatusHistoryResponse
{
    public Guid RoomId { get; set; }
    public IReadOnlyList<RoomStatusHistoryDto> Items { get; set; } = Array.Empty<RoomStatusHistoryDto>();
    public int TotalCount { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public sealed class RoomStatusHistoryDto
{
    public Guid Id { get; set; }
    public Guid RoomId { get; set; }
    public Guid? HotelId { get; set; }
    public string StatusCategory { get; set; } = string.Empty;
    public string? OldStatus { get; set; }
    public string? NewStatus { get; set; }
    public string? Reason { get; set; }
    public string? Remarks { get; set; }
    public string? SourceTransactionType { get; set; }
    public Guid? SourceTransactionId { get; set; }
    public Guid? ChangedBy { get; set; }
    public DateTime ChangedOnUtc { get; set; }
}
