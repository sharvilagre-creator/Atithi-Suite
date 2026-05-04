namespace AtithiSuite.Core.Entities;

public class Amenity
{
    public int AmenityId { get; set; }
    public string AmenityCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int? AmenityCategoryId { get; set; }
    public string AmenityLevel { get; set; } = "Both";
    public string? Icon { get; set; }
    public string? Description { get; set; }
    public bool IsChargeable { get; set; }
    public decimal? DefaultChargeAmount { get; set; }
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
    public Guid? CreatedBy { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public Guid? ModifiedBy { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }
    public bool IsDeleted { get; set; }

    public AmenityCategory? AmenityCategory { get; set; }
    public ICollection<HotelAmenity> HotelAmenities { get; set; } = new List<HotelAmenity>();
    public ICollection<RoomTypeAmenity> RoomTypeAmenities { get; set; } = new List<RoomTypeAmenity>();
    public ICollection<RoomAmenity> RoomAmenities { get; set; } = new List<RoomAmenity>();
}
