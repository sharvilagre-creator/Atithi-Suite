namespace AtithiSuite.Core.Entities;

public class MealPlan
{
    public int Id { get; set; }
    public string MealPlanCode { get; set; } = string.Empty;
    public string MealPlanName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
    public DateTime CreatedOnUtc { get; set; }
    public bool IsDeleted { get; set; }

    public ICollection<RatePlan> RatePlans { get; set; } = new List<RatePlan>();
}

public class RatePlan
{
    public Guid Id { get; set; }
    public Guid HotelId { get; set; }
    public string RatePlanCode { get; set; } = string.Empty;
    public string RatePlanName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int? MealPlanId { get; set; }
    public int? CancellationPolicyId { get; set; }
    public int? NoShowPolicyId { get; set; }
    public bool IsRefundable { get; set; } = true;
    public bool PayAtHotelAllowed { get; set; } = true;
    public bool OnlinePaymentRequired { get; set; }
    public int? MinimumStayNights { get; set; }
    public int? MaximumStayNights { get; set; }
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
    public Guid? CreatedBy { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public Guid? ModifiedBy { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }
    public bool IsDeleted { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public Hotel Hotel { get; set; } = null!;
    public MealPlan? MealPlan { get; set; }
    public CancellationPolicy? CancellationPolicy { get; set; }
    public CancellationPolicy? NoShowPolicy { get; set; }
    public ICollection<RoomRateCalendar> RoomRateCalendars { get; set; } = new List<RoomRateCalendar>();
}

public class RoomRateCalendar
{
    public Guid Id { get; set; }
    public Guid HotelId { get; set; }
    public Guid RoomTypeId { get; set; }
    public Guid RatePlanId { get; set; }
    public DateOnly RateDate { get; set; }
    public decimal BaseRate { get; set; }
    public decimal ExtraAdultRate { get; set; }
    public decimal ExtraChildRate { get; set; }
    public decimal ExtraBedRate { get; set; }
    public int? MinimumStayNights { get; set; }
    public int? MaximumStayNights { get; set; }
    public bool StopSell { get; set; }
    public int? TaxProfileId { get; set; }
    public string Status { get; set; } = "Active";
    public Guid? CreatedBy { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public Guid? ModifiedBy { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public Hotel Hotel { get; set; } = null!;
    public RoomType RoomType { get; set; } = null!;
    public RatePlan RatePlan { get; set; } = null!;
    public TaxProfile? TaxProfile { get; set; }
}

public class RoomInventory
{
    public Guid Id { get; set; }
    public Guid HotelId { get; set; }
    public Guid RoomTypeId { get; set; }
    public DateOnly InventoryDate { get; set; }
    public int TotalRooms { get; set; }
    public int BookedRooms { get; set; }
    public int BlockedRooms { get; set; }
    public int AvailableRooms { get; private set; }
    public bool StopSell { get; set; }
    public string Status { get; set; } = "Active";
    public string? Remarks { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public Guid? ModifiedBy { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public Hotel Hotel { get; set; } = null!;
    public RoomType RoomType { get; set; } = null!;
}
