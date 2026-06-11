namespace AtithiSuite.Application.DTOs.Booking;

public sealed class BookingQuoteRequest
{
    public Guid HotelId { get; set; }
    public Guid RoomTypeId { get; set; }
    public Guid RatePlanId { get; set; }
    public DateOnly CheckInDate { get; set; }
    public DateOnly CheckoutDate { get; set; }
    public int Adults { get; set; }
    public int Children { get; set; }
    public int Rooms { get; set; }
    public int ExtraBeds { get; set; }
    public string? PromoCode { get; set; }
    public string? AvailabilityOptionId { get; set; }
    public List<BookingQuoteRoomLineRequest> RoomLines { get; set; } = new();
}

public sealed class BookingQuoteRoomLineRequest
{
    public int LineNumber { get; set; }
    public Guid RoomTypeId { get; set; }
    public Guid RatePlanId { get; set; }
    public int Rooms { get; set; } = 1;
    public int NumberOfRooms { get; set; }
    public int Adults { get; set; }
    public int Children { get; set; }
    public int ExtraBeds { get; set; }
    public string? AvailabilityOptionId { get; set; }
}

public sealed class BookingQuoteResponse
{
    public string QuoteId { get; set; } = string.Empty;
    public Guid HotelId { get; set; }
    public Guid RoomTypeId { get; set; }
    public Guid RatePlanId { get; set; }
    public DateOnly CheckInDate { get; set; }
    public DateOnly CheckoutDate { get; set; }
    public int Nights { get; set; }
    public int Rooms { get; set; }
    public int Adults { get; set; }
    public int Children { get; set; }
    public int ExtraBeds { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public decimal RoomCharges { get; set; }
    public decimal ExtraAdultAmount { get; set; }
    public decimal ExtraChildAmount { get; set; }
    public decimal ExtraBedAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal GrandTotalAmount { get; set; }
    public decimal AdvanceRequiredAmount { get; set; }
    public decimal BalanceAmount { get; set; }
    public QuotePromoEvaluationSummary? Promo { get; set; }
    public QuotePolicySummary? CancellationPolicy { get; set; }
    public QuotePolicySummary? NoShowPolicy { get; set; }
    public IReadOnlyList<NightlyQuoteBreakdown> NightlyBreakdown { get; set; } = Array.Empty<NightlyQuoteBreakdown>();
    public IReadOnlyList<BookingQuoteRoomLineResponse> RoomLines { get; set; } = Array.Empty<BookingQuoteRoomLineResponse>();
    public string Message { get; set; } = "Quote calculated successfully.";
}

public sealed class BookingQuoteRoomLineResponse
{
    public int LineIndex { get; set; }
    public int LineNumber { get; set; }
    public Guid RoomTypeId { get; set; }
    public Guid RatePlanId { get; set; }
    public int Rooms { get; set; }
    public int NumberOfRooms { get; set; }
    public int Adults { get; set; }
    public int Children { get; set; }
    public int ExtraBeds { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public decimal RoomCharges { get; set; }
    public decimal ExtraAdultAmount { get; set; }
    public decimal ExtraChildAmount { get; set; }
    public decimal ExtraBedAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal LineTotalAmount { get; set; }
    public QuotePolicySummary? CancellationPolicy { get; set; }
    public QuotePolicySummary? NoShowPolicy { get; set; }
    public IReadOnlyList<NightlyQuoteBreakdown> NightlyBreakdown { get; set; } = Array.Empty<NightlyQuoteBreakdown>();
}

public sealed class NightlyQuoteBreakdown
{
    public DateOnly Date { get; set; }
    public decimal BaseRate { get; set; }
    public int Rooms { get; set; }
    public decimal RoomCharge { get; set; }
    public int ExtraAdults { get; set; }
    public decimal ExtraAdultRate { get; set; }
    public decimal ExtraAdultAmount { get; set; }
    public int ExtraChildren { get; set; }
    public decimal ExtraChildRate { get; set; }
    public decimal ExtraChildAmount { get; set; }
    public int ExtraBeds { get; set; }
    public decimal ExtraBedRate { get; set; }
    public decimal ExtraBedAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public int? TaxProfileId { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal TotalAmount { get; set; }
}

public sealed class QuotePromoEvaluationSummary
{
    public string Code { get; set; } = string.Empty;
    public bool Applied { get; set; }
    public string? DiscountType { get; set; }
    public decimal? DiscountValue { get; set; }
    public decimal DiscountAmount { get; set; }
    public string Message { get; set; } = string.Empty;
}

public sealed class QuotePolicySummary
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? PolicyType { get; set; }
    public string Summary { get; set; } = string.Empty;
    public bool RefundAllowed { get; set; }
    public int FreeCancellationBeforeHours { get; set; }
    public string ChargeType { get; set; } = "None";
    public decimal ChargeValue { get; set; }
}

public sealed class BookingQuoteErrorResponse
{
    public string Message { get; set; } = string.Empty;
    public Dictionary<string, string[]> Errors { get; set; } = new();
}
