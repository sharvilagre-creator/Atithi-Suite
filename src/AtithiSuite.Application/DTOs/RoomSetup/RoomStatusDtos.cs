namespace AtithiSuite.Application.DTOs.RoomSetup;

public sealed class RoomStatusUpdateRequest
{
    public Guid? HotelId { get; set; }
    public IReadOnlyList<Guid> RoomIds { get; set; } = [];
    public string? OccupancyStatus { get; set; }
    public string? HousekeepingStatus { get; set; }
    public string? MaintenanceStatus { get; set; }
    public string? OperationalStatus { get; set; }
    public bool? IsAvailableForBooking { get; set; }
    public string? Reason { get; set; }
    public bool OverrideAllowed { get; set; }
}

public sealed class RoomStatusUpdateResultDto
{
    public int RequestedCount { get; set; }
    public int UpdatedCount { get; set; }
    public int SkippedCount { get; set; }
    public IReadOnlyList<RoomStatusUpdateUpdatedDto> UpdatedRooms { get; set; } = [];
    public IReadOnlyList<RoomStatusUpdateSkippedDto> SkippedRooms { get; set; } = [];
}

public sealed class RoomStatusUpdateUpdatedDto
{
    public Guid RoomId { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
}

public sealed class RoomStatusUpdateSkippedDto
{
    public Guid? RoomId { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
}

public sealed class RoomStatusChangeRequest
{
    public string? OccupancyStatus { get; set; }
    public string? HousekeepingStatus { get; set; }
    public string? MaintenanceStatus { get; set; }
    public string? OperationalStatus { get; set; }
    public bool? IsAvailableForBooking { get; set; }
    public DateOnly? EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
    public string? Reason { get; set; }
    public bool AllowDirtyOverride { get; set; }
}

public sealed class RoomStatusChangeResultDto
{
    public Guid RoomId { get; set; }
    public Guid HotelId { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public string OccupancyStatus { get; set; } = string.Empty;
    public string HousekeepingStatus { get; set; } = string.Empty;
    public string MaintenanceStatus { get; set; } = string.Empty;
    public string OperationalStatus { get; set; } = string.Empty;
    public bool IsAvailableForBooking { get; set; }
    public bool IsAssignmentEligible { get; set; }
    public string? AssignmentEligibilityReason { get; set; }
}

public sealed class RoomAssignmentEligibilityRequest
{
    public bool AllowDirtyOverride { get; set; }
}

public sealed class RoomAssignmentEligibilityDto
{
    public bool CanAssign { get; set; }
    public string? Reason { get; set; }
    public bool RequiresManagerOverride { get; set; }
}

public sealed class RoomStatusHistoryListQuery
{
    public int Page { get; set; } = 1;
    public int Size { get; set; } = 50;
}

public sealed class RoomStatusHistoryResultDto
{
    public Guid RoomId { get; set; }
    public IReadOnlyList<RoomStatusHistoryEntryDto> Items { get; set; } = [];
    public int TotalCount { get; set; }
    public int Page { get; set; } = 1;
    public int Size { get; set; } = 50;
    public int PageSize { get; set; } = 50;
}

public sealed class RoomStatusHistoryEntryDto
{
    public Guid Id { get; set; }
    public Guid RoomId { get; set; }
    public string? PreviousOccupancyStatus { get; set; }
    public string? NewOccupancyStatus { get; set; }
    public string? PreviousHousekeepingStatus { get; set; }
    public string? NewHousekeepingStatus { get; set; }
    public string? PreviousMaintenanceStatus { get; set; }
    public string? NewMaintenanceStatus { get; set; }
    public string? PreviousOperationalStatus { get; set; }
    public string? NewOperationalStatus { get; set; }
    public bool? PreviousIsAvailableForBooking { get; set; }
    public bool? NewIsAvailableForBooking { get; set; }
    public DateOnly? EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
    public string? Reason { get; set; }
    public bool OverrideAllowed { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTime CreatedOnUtc { get; set; }
}
