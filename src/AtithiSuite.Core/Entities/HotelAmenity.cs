namespace AtithiSuite.Core.Entities;

public class HotelAmenity
{
    public Guid Id { get; set; }
    public Guid HotelId { get; set; }
    public int AmenityId { get; set; }
    public bool IsAvailable { get; set; } = true;
    public bool IsFree { get; set; } = true;
    public decimal? ChargeAmount { get; set; }
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
    public Guid? CreatedBy { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public Guid? ModifiedBy { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }
    public bool IsDeleted { get; set; }

    public Hotel Hotel { get; set; } = null!;
    public Amenity Amenity { get; set; } = null!;
}
