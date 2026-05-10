namespace AtithiSuite.Application.DTOs.RoomSetup;

public sealed class RoomTypeMasterDto
{
    public Guid RoomTypeId { get; set; }
    public Guid HotelId { get; set; }
    public string RoomTypeCode { get; set; } = string.Empty;
    public string RoomTypeName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int BaseOccupancy { get; set; }
    public int MaxOccupancy { get; set; }
    public int MaxAdults { get; set; }
    public int MaxChildren { get; set; }
    public decimal? BaseRate { get; set; }
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
}

public sealed class UpsertRoomTypeMasterRequest
{
    public string RoomTypeCode { get; set; } = string.Empty;
    public string RoomTypeName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int BaseOccupancy { get; set; } = 1;
    public int MaxOccupancy { get; set; } = 1;
    public int MaxAdults { get; set; } = 1;
    public int MaxChildren { get; set; }
    public decimal? BaseRate { get; set; }
    public int DisplayOrder { get; set; }
    public string? Status { get; set; }
}
