namespace AtithiSuite.Application.DTOs.BillingPromotions;

public sealed class BillingPromotionsListQuery
{
    public int Page { get; set; } = 1;
    public int Size { get; set; } = 20;
    public string? Sort { get; set; }
    public string? Search { get; set; }
    public string? Status { get; set; }
    public Guid? HotelId { get; set; }
    public string? DiscountType { get; set; }
}

public sealed class BillingPromotionsPagedResult<T>
{
    public IReadOnlyList<T> Items { get; set; } = Array.Empty<T>();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int Size { get; set; }
    public int PageSize { get; set; }
}

public sealed class BillingPromotionsErrorResponse
{
    public string Message { get; set; } = string.Empty;
    public Dictionary<string, string[]> Errors { get; set; } = new();
}

public sealed class BillingPromotionsLookupDto
{
    public string Id { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Status { get; set; } = "Active";
    public string? ParentId { get; set; }
}

public sealed class BillingPromotionsLookupsDto
{
    public IReadOnlyList<BillingPromotionsLookupDto> Hotels { get; set; } = Array.Empty<BillingPromotionsLookupDto>();
    public IReadOnlyList<BillingPromotionsLookupDto> RoomTypes { get; set; } = Array.Empty<BillingPromotionsLookupDto>();
    public IReadOnlyList<BillingPromotionsLookupDto> RatePlans { get; set; } = Array.Empty<BillingPromotionsLookupDto>();
    public IReadOnlyList<string> DiscountTypes { get; set; } = Array.Empty<string>();
    public IReadOnlyList<string> Statuses { get; set; } = Array.Empty<string>();
}

public sealed class PaymentMethodMasterDto
{
    public int Id { get; set; }
    public string PaymentMethodCode { get; set; } = string.Empty;
    public string PaymentMethodName { get; set; } = string.Empty;
    public bool RequiresReferenceNumber { get; set; }
    public bool IsOnline { get; set; }
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
}

public sealed class UpsertPaymentMethodRequest
{
    public string? PaymentMethodCode { get; set; }
    public string? PaymentMethodName { get; set; }
    public bool RequiresReferenceNumber { get; set; }
    public bool IsOnline { get; set; }
    public int DisplayOrder { get; set; }
    public string? Status { get; set; }
}

public sealed class PromoCodeMasterDto
{
    public Guid Id { get; set; }
    public Guid HotelId { get; set; }
    public string HotelName { get; set; } = string.Empty;
    public string PromoCode { get; set; } = string.Empty;
    public string PromoName { get; set; } = string.Empty;
    public string DiscountType { get; set; } = string.Empty;
    public decimal DiscountValue { get; set; }
    public decimal? MinimumBookingAmount { get; set; }
    public decimal? MaximumDiscountAmount { get; set; }
    public DateTime ValidFrom { get; set; }
    public DateTime ValidTo { get; set; }
    public int? UsageLimit { get; set; }
    public int? PerCustomerLimit { get; set; }
    public int UsedCount { get; set; }
    public IReadOnlyList<Guid> ApplicableRoomTypeIds { get; set; } = Array.Empty<Guid>();
    public IReadOnlyList<Guid> ApplicableRatePlanIds { get; set; } = Array.Empty<Guid>();
    public string Status { get; set; } = "Active";
    public string? Description { get; set; }
}

public sealed class UpsertPromoCodeRequest
{
    public Guid HotelId { get; set; }
    public string? PromoCode { get; set; }
    public string? PromoName { get; set; }
    public string? DiscountType { get; set; }
    public decimal DiscountValue { get; set; }
    public decimal? MinimumBookingAmount { get; set; }
    public decimal? MaximumDiscountAmount { get; set; }
    public DateTime ValidFrom { get; set; }
    public DateTime ValidTo { get; set; }
    public int? UsageLimit { get; set; }
    public int? PerCustomerLimit { get; set; }
    public IReadOnlyList<Guid> ApplicableRoomTypeIds { get; set; } = Array.Empty<Guid>();
    public IReadOnlyList<Guid> ApplicableRatePlanIds { get; set; } = Array.Empty<Guid>();
    public string? Status { get; set; }
    public string? Description { get; set; }
}
