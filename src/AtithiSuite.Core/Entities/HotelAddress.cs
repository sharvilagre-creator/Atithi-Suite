namespace AtithiSuite.Core.Entities;

public class HotelAddress
{
    public Guid Id { get; set; }
    public Guid HotelId { get; set; }
    public string AddressType { get; set; } = "Physical";
    public string? AddressLine1 { get; set; }
    public string? AddressLine2 { get; set; }
    public string? Landmark { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? Country { get; set; }
    public string? PostalCode { get; set; }
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    public string? MapUrl { get; set; }
    public bool IsPrimary { get; set; } = true;
    public string Status { get; set; } = "Active";
    public Guid? CreatedBy { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public Guid? ModifiedBy { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }
    public bool IsDeleted { get; set; }

    public Hotel Hotel { get; set; } = null!;
}
