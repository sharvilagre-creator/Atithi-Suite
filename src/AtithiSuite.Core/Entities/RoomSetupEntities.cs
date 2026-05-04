namespace AtithiSuite.Core.Entities;

public class BedType
{
    public long Id { get; set; }
    public string BedTypeCode { get; set; } = string.Empty;
    public string BedTypeName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
    public long? CreatedBy { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public long? ModifiedBy { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }
    public bool IsDeleted { get; set; }
    public long? DeletedBy { get; set; }
    public DateTime? DeletedOnUtc { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public ICollection<Room> Rooms { get; set; } = new List<Room>();
}

public class Building
{
    public long Id { get; set; }
    public Guid HotelId { get; set; }
    public string BuildingCode { get; set; } = string.Empty;
    public string BuildingName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
    public Guid? CreatedBy { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public Guid? ModifiedBy { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }
    public bool IsDeleted { get; set; }
    public Guid? DeletedBy { get; set; }
    public DateTime? DeletedOnUtc { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public Hotel Hotel { get; set; } = null!;
    public ICollection<Floor> Floors { get; set; } = new List<Floor>();
    public ICollection<Room> Rooms { get; set; } = new List<Room>();
}

public class Floor
{
    public long Id { get; set; }
    public Guid HotelId { get; set; }
    public long BuildingId { get; set; }
    public string FloorCode { get; set; } = string.Empty;
    public string FloorName { get; set; } = string.Empty;
    public int? FloorNumber { get; set; }
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
    public Guid? CreatedBy { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public Guid? ModifiedBy { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }
    public bool IsDeleted { get; set; }
    public Guid? DeletedBy { get; set; }
    public DateTime? DeletedOnUtc { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public Hotel Hotel { get; set; } = null!;
    public Building Building { get; set; } = null!;
    public ICollection<Room> Rooms { get; set; } = new List<Room>();
}

public class RoomViewType
{
    public long Id { get; set; }
    public string ViewTypeCode { get; set; } = string.Empty;
    public string ViewTypeName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
    public long? CreatedBy { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public long? ModifiedBy { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }
    public bool IsDeleted { get; set; }
    public long? DeletedBy { get; set; }
    public DateTime? DeletedOnUtc { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public ICollection<Room> Rooms { get; set; } = new List<Room>();
}

public class RoomStatusHistory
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
    public string? CorrelationId { get; set; }

    public Room Room { get; set; } = null!;
}

public class RoomMediaAsset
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
    public Guid? CreatedBy { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public Guid? ModifiedBy { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }
    public bool IsDeleted { get; set; }

    public Room Room { get; set; } = null!;
    public Hotel Hotel { get; set; } = null!;
}

public class RoomImportBatch
{
    public Guid Id { get; set; }
    public Guid HotelId { get; set; }
    public string SourceType { get; set; } = "BulkCreate";
    public string? FileName { get; set; }
    public string Status { get; set; } = "Draft";
    public int TotalRows { get; set; }
    public int ValidRows { get; set; }
    public int FailedRows { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public DateTime? CompletedOnUtc { get; set; }

    public Hotel Hotel { get; set; } = null!;
    public ICollection<RoomImportRow> Rows { get; set; } = new List<RoomImportRow>();
}

public class RoomImportRow
{
    public Guid Id { get; set; }
    public Guid BatchId { get; set; }
    public int RowNumber { get; set; }
    public string? HotelCode { get; set; }
    public string? BuildingCode { get; set; }
    public string? FloorCode { get; set; }
    public string? RoomTypeCode { get; set; }
    public string? RoomNumber { get; set; }
    public string? RoomName { get; set; }
    public string? BedTypeCode { get; set; }
    public string? RoomViewTypeCode { get; set; }
    public string ValidationStatus { get; set; } = "Valid";
    public string? Message { get; set; }
    public Guid? CreatedRoomId { get; set; }

    public RoomImportBatch Batch { get; set; } = null!;
}
