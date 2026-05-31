namespace AtithiSuite.Application.DTOs.RoomSetup;

public sealed class RoomMasterListQuery
{
    public int Page { get; set; } = 1;
    public int Size { get; set; } = 8;
    public string? Sort { get; set; }
    public string? Search { get; set; }
    public long? BuildingId { get; set; }
    public long? FloorId { get; set; }
    public Guid? RoomTypeId { get; set; }
    public string? OccupancyStatus { get; set; }
    public string? HousekeepingStatus { get; set; }
    public string? MaintenanceStatus { get; set; }
    public string? OperationalStatus { get; set; }
    public bool? IsAvailableForBooking { get; set; }
}

public sealed class RoomMasterDto
{
    public Guid RoomId { get; set; }
    public Guid HotelId { get; set; }
    public string HotelName { get; set; } = string.Empty;
    public long BuildingId { get; set; }
    public string BuildingName { get; set; } = string.Empty;
    public long FloorId { get; set; }
    public string FloorName { get; set; } = string.Empty;
    public Guid RoomTypeId { get; set; }
    public string RoomTypeName { get; set; } = string.Empty;
    public string RoomNumber { get; set; } = string.Empty;
    public string? RoomName { get; set; }
    public string? RoomDisplayName { get; set; }
    public string? RoomDescription { get; set; }
    public long? BedTypeId { get; set; }
    public string? BedTypeName { get; set; }
    public long? RoomViewTypeId { get; set; }
    public string? RoomViewTypeName { get; set; }
    public string? PhoneExtension { get; set; }
    public string? KeyCardNumber { get; set; }
    public decimal? AreaSqFt { get; set; }
    public decimal? AreaSqMtr { get; set; }
    public bool SmokingAllowed { get; set; }
    public bool ExtraBedAllowed { get; set; }
    public int MaxExtraBeds { get; set; }
    public string OccupancyStatus { get; set; } = "Vacant";
    public string HousekeepingStatus { get; set; } = "Clean";
    public string MaintenanceStatus { get; set; } = "None";
    public string OperationalStatus { get; set; } = "Active";
    public bool IsAvailableForBooking { get; set; } = true;
    public bool IsFeatured { get; set; }
    public int DisplayOrder { get; set; }
    public string? Remarks { get; set; }
}

public sealed class UpsertRoomMasterRequest
{
    public Guid? HotelId { get; set; }
    public long BuildingId { get; set; }
    public long FloorId { get; set; }
    public Guid RoomTypeId { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public string? RoomName { get; set; }
    public string? RoomDisplayName { get; set; }
    public string? RoomDescription { get; set; }
    public long? BedTypeId { get; set; }
    public long? RoomViewTypeId { get; set; }
    public string? PhoneExtension { get; set; }
    public string? KeyCardNumber { get; set; }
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
    public int DisplayOrder { get; set; }
    public string? Remarks { get; set; }
}
