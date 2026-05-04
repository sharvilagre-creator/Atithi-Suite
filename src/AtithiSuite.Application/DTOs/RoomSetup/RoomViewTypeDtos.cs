namespace AtithiSuite.Application.DTOs.RoomSetup;

public sealed class RoomViewTypeDto
{
    public long Id { get; set; }
    public string ViewTypeCode { get; set; } = string.Empty;
    public string ViewTypeName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
}

public sealed class UpsertRoomViewTypeRequest
{
    public string ViewTypeCode { get; set; } = string.Empty;
    public string ViewTypeName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public string? Status { get; set; }
}
