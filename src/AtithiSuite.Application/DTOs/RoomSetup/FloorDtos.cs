namespace AtithiSuite.Application.DTOs.RoomSetup;

public sealed class BuildingSelectorDto
{
    public long Id { get; set; }
    public Guid HotelId { get; set; }
    public string BuildingCode { get; set; } = string.Empty;
    public string BuildingName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
}

public sealed class UpsertBuildingRequest
{
    public string BuildingCode { get; set; } = string.Empty;
    public string BuildingName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public string? Status { get; set; }
}

public sealed class FloorDto
{
    public long Id { get; set; }
    public Guid HotelId { get; set; }
    public long BuildingId { get; set; }
    public string? BuildingName { get; set; }
    public string FloorCode { get; set; } = string.Empty;
    public string FloorName { get; set; } = string.Empty;
    public int? FloorNumber { get; set; }
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
}

public sealed class UpsertFloorRequest
{
    public long BuildingId { get; set; }
    public string FloorCode { get; set; } = string.Empty;
    public string FloorName { get; set; } = string.Empty;
    public int? FloorNumber { get; set; }
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public string? Status { get; set; }
}
