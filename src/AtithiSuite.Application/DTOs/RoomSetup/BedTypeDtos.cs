namespace AtithiSuite.Application.DTOs.RoomSetup;

public sealed class BedTypeDto
{
    public long Id { get; set; }
    public string BedTypeCode { get; set; } = string.Empty;
    public string BedTypeName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
}

public sealed class UpsertBedTypeRequest
{
    public string BedTypeCode { get; set; } = string.Empty;
    public string BedTypeName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public string? Status { get; set; }
}
