namespace AtithiSuite.Application.DTOs.Availability;

public sealed class AvailabilitySearchRequest
{
    public Guid HotelId { get; set; }
    public DateOnly CheckInDate { get; set; }
    public DateOnly CheckoutDate { get; set; }
    public int Adults { get; set; }
    public int Children { get; set; }
    public int Rooms { get; set; }
    public Guid? RoomTypeId { get; set; }
    public Guid? RatePlanId { get; set; }
    public string? PromoCode { get; set; }
}

public sealed class AvailabilitySearchResponse
{
    public Guid HotelId { get; set; }
    public DateOnly CheckInDate { get; set; }
    public DateOnly CheckoutDate { get; set; }
    public int Nights { get; set; }
    public int RoomsRequested { get; set; }
    public int Adults { get; set; }
    public int Children { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public PromoEvaluationSummary? Promo { get; set; }
    public IReadOnlyList<AvailabilitySearchResult> Items { get; set; } = Array.Empty<AvailabilitySearchResult>();
    public string Message { get; set; } = string.Empty;
}

public sealed class AvailabilitySearchResult
{
    public string OptionId { get; set; } = string.Empty;
    public Guid HotelId { get; set; }
    public Guid RoomTypeId { get; set; }
    public string RoomTypeName { get; set; } = string.Empty;
    public Guid RatePlanId { get; set; }
    public string RatePlanName { get; set; } = string.Empty;
    public int AvailableRooms { get; set; }
    public decimal BaseRate { get; set; }
    public decimal Tax { get; set; }
    public decimal Discount { get; set; }
    public decimal TotalAmount { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public CancellationPolicySummary? CancellationPolicy { get; set; }
    public PromoEvaluationSummary? Promo { get; set; }
    public IReadOnlyList<NightlyAvailabilityPrice> NightlyBreakdown { get; set; } = Array.Empty<NightlyAvailabilityPrice>();
    public AvailabilitySelectionPayload Selection { get; set; } = new();
}

public sealed class NightlyAvailabilityPrice
{
    public DateOnly Date { get; set; }
    public int AvailableRooms { get; set; }
    public decimal BaseRate { get; set; }
    public int? TaxProfileId { get; set; }
    public decimal Tax { get; set; }
}

public sealed class CancellationPolicySummary
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public bool RefundAllowed { get; set; }
}

public sealed class PromoEvaluationSummary
{
    public string Code { get; set; } = string.Empty;
    public bool Applied { get; set; }
    public string? DiscountType { get; set; }
    public decimal? DiscountValue { get; set; }
    public decimal DiscountAmount { get; set; }
    public string Message { get; set; } = string.Empty;
}

public sealed class AvailabilitySelectionPayload
{
    public string OptionId { get; set; } = string.Empty;
    public Guid HotelId { get; set; }
    public Guid RoomTypeId { get; set; }
    public Guid RatePlanId { get; set; }
    public DateOnly CheckInDate { get; set; }
    public DateOnly CheckoutDate { get; set; }
    public int Adults { get; set; }
    public int Children { get; set; }
    public int Rooms { get; set; }
    public decimal BaseRate { get; set; }
    public decimal Tax { get; set; }
    public decimal Discount { get; set; }
    public decimal TotalAmount { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public string? PromoCode { get; set; }
}

public sealed class AvailabilityErrorResponse
{
    public string Message { get; set; } = string.Empty;
    public Dictionary<string, string[]> Errors { get; set; } = new();
}
