namespace AtithiSuite.Application.DTOs.RoomSetup;

public sealed class RoomPhotoDto
{
    public Guid Id { get; set; }
    public Guid RoomId { get; set; }
    public Guid HotelId { get; set; }
    public string AssetType { get; set; } = "Photo";
    public string? FileName { get; set; }
    public string? FileUrl { get; set; }
    public string? FileStoragePath { get; set; }
    public string? ContentType { get; set; }
    public long? FileSizeInBytes { get; set; }
    public string? AltText { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsPrimary { get; set; }
    public string Status { get; set; } = "Active";
    public DateTime CreatedOnUtc { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }
}

public sealed class RoomPhotoUploadRequest
{
    public Stream Content { get; set; } = Stream.Null;
    public string FileName { get; set; } = string.Empty;
    public string? ContentType { get; set; }
    public long FileSizeInBytes { get; set; }
    public string? AltText { get; set; }
    public int? DisplayOrder { get; set; }
    public string? Status { get; set; }
    public string? StorageRootPath { get; set; }
    public string? PublicBasePath { get; set; }
}

public sealed class UpdateRoomPhotoRequest
{
    public string? AltText { get; set; }
    public int? DisplayOrder { get; set; }
    public bool? IsPrimary { get; set; }
    public string? Status { get; set; }
}
