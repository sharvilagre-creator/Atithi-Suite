namespace AtithiSuite.Core.Entities;

public class Hotel
{
    public Guid HotelId { get; set; }
    public Guid OwnerId { get; set; }
    public string HotelCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string HotelName
    {
        get => Name;
        set => Name = value;
    }
    public string? LegalName { get; set; }
    public int? PropertyTypeId { get; set; }
    public string? Description { get; set; }
    public byte? StarRating { get; set; }
    public int? EstablishedYear { get; set; }
    public string DefaultCurrencyCode { get; set; } = "INR";
    public int? TimeZoneId { get; set; }
    public string DefaultLanguageCode { get; set; } = "en-IN";
    public string Status { get; set; } = "Active";
    public bool IsDefaultHotel { get; set; }
    public int DisplayOrder { get; set; }
    public string? Remarks { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public DateTime CreatedOnUtc
    {
        get => CreatedAt;
        set => CreatedAt = value;
    }
    public Guid? CreatedBy { get; set; }
    public Guid? ModifiedBy { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }
    public bool IsDeleted { get; set; }
    public Guid? DeletedBy { get; set; }
    public DateTime? DeletedOnUtc { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public User Owner { get; set; } = null!;
    public ICollection<HotelAddress> Addresses { get; set; } = new List<HotelAddress>();
    public ICollection<HotelContact> Contacts { get; set; } = new List<HotelContact>();
    public ICollection<HotelTaxRegistration> TaxRegistrations { get; set; } = new List<HotelTaxRegistration>();
    public HotelOperationalSettings? OperationalSettings { get; set; }
    public HotelBookingPolicySettings? BookingPolicySettings { get; set; }
    public HotelBillingSettings? BillingSettings { get; set; }
    public HotelNotificationSettings? NotificationSettings { get; set; }
    public ICollection<HotelNumberSequence> NumberSequences { get; set; } = new List<HotelNumberSequence>();
    public ICollection<Building> Buildings { get; set; } = new List<Building>();
    public ICollection<HotelMediaAsset> MediaAssets { get; set; } = new List<HotelMediaAsset>();
    public ICollection<HotelIntegrationSettings> IntegrationSettings { get; set; } = new List<HotelIntegrationSettings>();
    public ICollection<HotelDepartment> Departments { get; set; } = new List<HotelDepartment>();
    public ICollection<HotelStaffAssignment> StaffAssignments { get; set; } = new List<HotelStaffAssignment>();
    public ICollection<RoomType> RoomTypes { get; set; } = new List<RoomType>();
    public ICollection<HotelAmenity> HotelAmenities { get; set; } = new List<HotelAmenity>();
    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();

    public HotelAddress? PrimaryAddress => Addresses.FirstOrDefault(a => a.IsPrimary && !a.IsDeleted)
        ?? Addresses.FirstOrDefault(a => !a.IsDeleted);
    public TimeOnly CheckInTime => OperationalSettings?.DefaultCheckInTime ?? new TimeOnly(14, 0);
    public TimeOnly CheckOutTime => OperationalSettings?.DefaultCheckoutTime ?? new TimeOnly(11, 0);
}
