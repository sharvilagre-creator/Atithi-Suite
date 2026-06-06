namespace AtithiSuite.Application.DTOs.RoomSetup;

public sealed class BulkRoomCreateRequest
{
    public Guid? HotelId { get; set; }
    public long BuildingId { get; set; }
    public long FloorId { get; set; }
    public Guid RoomTypeId { get; set; }
    public long? BedTypeId { get; set; }
    public long? RoomViewTypeId { get; set; }
    public string? RoomNumberPrefix { get; set; }
    public string? RoomNumberSuffix { get; set; }
    public int StartNumber { get; set; }
    public int EndNumber { get; set; }
    public int NumberPadding { get; set; }
    public string? RoomNamePrefix { get; set; }
    public string? RoomDisplayNamePrefix { get; set; }
    public string? RoomDescription { get; set; }
    public string? PhoneExtensionPrefix { get; set; }
    public string? KeyCardPrefix { get; set; }
    public decimal? AreaSqFt { get; set; }
    public decimal? AreaSqMtr { get; set; }
    public bool SmokingAllowed { get; set; }
    public bool ExtraBedAllowed { get; set; }
    public int MaxExtraBeds { get; set; }
    public string? OccupancyStatus { get; set; } = "Vacant";
    public string? HousekeepingStatus { get; set; } = "Clean";
    public string? MaintenanceStatus { get; set; } = "None";
    public string? OperationalStatus { get; set; } = "Active";
    public bool IsAvailableForBooking { get; set; } = true;
    public bool IsFeatured { get; set; }
    public int DisplayOrderStart { get; set; }
    public string? Remarks { get; set; }
}

public sealed class BulkRoomPreviewResultDto
{
    public Guid BatchId { get; set; }
    public int SuccessCount { get; set; }
    public int FailedCount { get; set; }
    public IReadOnlyList<BulkRoomPreviewRowDto> Rows { get; set; } = [];
}

public sealed class BulkRoomPreviewRowDto
{
    public int RowNumber { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? Message { get; set; }
    public Guid? RoomId { get; set; }
}

public sealed class BulkRoomCreateResultDto
{
    public int RequestedCount { get; set; }
    public int CreatedCount { get; set; }
    public int SkippedCount { get; set; }
    public IReadOnlyList<BulkRoomCreateCreatedDto> CreatedRooms { get; set; } = [];
    public IReadOnlyList<BulkRoomCreateSkippedDto> SkippedRooms { get; set; } = [];
}

public sealed class BulkRoomCreateCreatedDto
{
    public Guid RoomId { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
}

public sealed class BulkRoomCreateSkippedDto
{
    public string RoomNumber { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
}
