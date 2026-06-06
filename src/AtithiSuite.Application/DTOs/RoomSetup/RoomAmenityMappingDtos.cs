namespace AtithiSuite.Application.DTOs.RoomSetup;

public sealed class RoomAmenityMappingDto
{
    public Guid Id { get; set; }
    public int AmenityId { get; set; }
    public string AmenityCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int? AmenityCategoryId { get; set; }
    public string? AmenityCategoryName { get; set; }
    public string AmenityLevel { get; set; } = "Both";
    public string? Icon { get; set; }
    public bool IsAvailable { get; set; }
    public bool IsFree { get; set; }
    public decimal? ChargeAmount { get; set; }
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
}

public sealed class RoomAmenityMappingRequest
{
    public int AmenityId { get; set; }
    public bool IsAvailable { get; set; } = true;
    public bool IsFree { get; set; } = true;
    public decimal? ChargeAmount { get; set; }
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
}

public sealed class UpdateRoomAmenityMappingsRequest
{
    public IReadOnlyList<int> AmenityIds { get; set; } = [];
    public IReadOnlyList<RoomAmenityMappingRequest> Amenities { get; set; } = [];
}
