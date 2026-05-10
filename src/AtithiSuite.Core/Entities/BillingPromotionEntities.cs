namespace AtithiSuite.Core.Entities;

public class PromoCode
{
    public Guid Id { get; set; }
    public Guid HotelId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string PromoName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string DiscountType { get; set; } = "Percentage";
    public decimal DiscountValue { get; set; }
    public decimal? MinimumBookingAmount { get; set; }
    public decimal? MaximumDiscountAmount { get; set; }
    public DateTime ValidFrom { get; set; }
    public DateTime ValidTo { get; set; }
    public int? UsageLimit { get; set; }
    public int? PerCustomerLimit { get; set; }
    public int UsedCount { get; set; }
    public bool IsPublic { get; set; } = true;
    public string Status { get; set; } = "Active";
    public Guid? CreatedBy { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public Guid? ModifiedBy { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }
    public bool IsDeleted { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public Hotel Hotel { get; set; } = null!;
    public ICollection<PromoCodeRoomType> RoomTypes { get; set; } = new List<PromoCodeRoomType>();
    public ICollection<PromoCodeRatePlan> RatePlans { get; set; } = new List<PromoCodeRatePlan>();
}

public class PromoCodeRoomType
{
    public Guid PromoCodeId { get; set; }
    public Guid HotelId { get; set; }
    public Guid RoomTypeId { get; set; }

    public PromoCode PromoCode { get; set; } = null!;
    public RoomType RoomType { get; set; } = null!;
}

public class PromoCodeRatePlan
{
    public Guid PromoCodeId { get; set; }
    public Guid HotelId { get; set; }
    public Guid RatePlanId { get; set; }

    public PromoCode PromoCode { get; set; } = null!;
    public RatePlan RatePlan { get; set; } = null!;
}
