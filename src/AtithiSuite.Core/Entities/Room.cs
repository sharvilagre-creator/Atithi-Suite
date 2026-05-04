namespace AtithiSuite.Core.Entities;

public class Room
{
    public Guid RoomId { get; set; }
    public Guid RoomTypeId { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public byte? Floor { get; set; }
    public bool IsActive { get; set; } = true;
    public Guid? HotelId { get; set; }
    public long? BuildingId { get; set; }
    public long? FloorId { get; set; }
    public string? RoomName { get; set; }
    public string? RoomDisplayName { get; set; }
    public string? RoomDescription { get; set; }
    public long? BedTypeId { get; set; }
    public long? RoomViewTypeId { get; set; }
    public string? PhoneExtension { get; set; }
    public string? KeyCardNumber { get; set; }
    public string? DoorLockReference { get; set; }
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
    public Guid? CreatedBy { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public Guid? ModifiedBy { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }
    public bool IsDeleted { get; set; }
    public Guid? DeletedBy { get; set; }
    public DateTime? DeletedOnUtc { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public Hotel? Hotel { get; set; }
    public Building? Building { get; set; }
    public Floor? FloorMaster { get; set; }
    public BedType? BedType { get; set; }
    public RoomViewType? RoomViewType { get; set; }
    public RoomType RoomType { get; set; } = null!;
    public ICollection<RoomAvailability> Availability { get; set; } = new List<RoomAvailability>();
    public ICollection<BookingRoom> BookingRooms { get; set; } = new List<BookingRoom>();
    public ICollection<RoomAmenity> RoomAmenities { get; set; } = new List<RoomAmenity>();
    public ICollection<RoomStatusHistory> StatusHistory { get; set; } = new List<RoomStatusHistory>();
    public ICollection<RoomMediaAsset> MediaAssets { get; set; } = new List<RoomMediaAsset>();
}
