namespace AtithiSuite.Application.DTOs.RateInventory;

public sealed class RateInventoryListQuery
{
    public int Page { get; set; } = 1;
    public int Size { get; set; } = 20;
    public string? Sort { get; set; }
    public string? Search { get; set; }
    public string? Status { get; set; }
    public Guid? HotelId { get; set; }
    public Guid? RoomTypeId { get; set; }
    public Guid? RatePlanId { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public bool? StopSell { get; set; }
}

public sealed class RateInventoryPagedResult<T>
{
    public IReadOnlyList<T> Items { get; set; } = Array.Empty<T>();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int Size { get; set; }
    public int PageSize { get; set; }
}

public sealed class RateInventoryErrorResponse
{
    public string Message { get; set; } = string.Empty;
    public Dictionary<string, string[]> Errors { get; set; } = new();
}

public sealed class RateInventoryLookupDto
{
    public string Id { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Status { get; set; } = "Active";
    public string? ParentId { get; set; }
    public string? BedTypeName { get; set; }
}

public sealed class MealPlanDto
{
    public int Id { get; set; }
    public string MealPlanCode { get; set; } = string.Empty;
    public string MealPlanName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
}

public sealed class UpsertMealPlanRequest
{
    public string? MealPlanCode { get; set; }
    public string? MealPlanName { get; set; }
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public string? Status { get; set; }
}

public sealed class CancellationPolicyDto
{
    public int Id { get; set; }
    public string PolicyCode { get; set; } = string.Empty;
    public string PolicyName { get; set; } = string.Empty;
    public string PolicyType { get; set; } = "Both";
    public string? Description { get; set; }
    public int FreeCancellationBeforeHours { get; set; }
    public string CancellationChargeType { get; set; } = "None";
    public decimal CancellationChargeValue { get; set; }
    public string NoShowChargeType { get; set; } = "None";
    public decimal NoShowChargeValue { get; set; }
    public bool RefundAllowed { get; set; }
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
}

public sealed class UpsertCancellationPolicyRequest
{
    public string? PolicyCode { get; set; }
    public string? PolicyName { get; set; }
    public string? PolicyType { get; set; }
    public string? Description { get; set; }
    public int FreeCancellationBeforeHours { get; set; }
    public string? CancellationChargeType { get; set; }
    public decimal CancellationChargeValue { get; set; }
    public string? NoShowChargeType { get; set; }
    public decimal NoShowChargeValue { get; set; }
    public bool RefundAllowed { get; set; } = true;
    public int DisplayOrder { get; set; }
    public string? Status { get; set; }
}

public sealed class RatePlanDto
{
    public Guid Id { get; set; }
    public Guid HotelId { get; set; }
    public string HotelName { get; set; } = string.Empty;
    public string RatePlanCode { get; set; } = string.Empty;
    public string RatePlanName { get; set; } = string.Empty;
    public int? MealPlanId { get; set; }
    public string? MealPlanName { get; set; }
    public int? CancellationPolicyId { get; set; }
    public string? CancellationPolicyName { get; set; }
    public int? NoShowPolicyId { get; set; }
    public string? NoShowPolicyName { get; set; }
    public string? Description { get; set; }
    public bool IsRefundable { get; set; }
    public bool PayAtHotelAllowed { get; set; }
    public bool OnlinePaymentRequired { get; set; }
    public int? MinimumStayNights { get; set; }
    public int? MaximumStayNights { get; set; }
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
}

public sealed class UpsertRatePlanRequest
{
    public Guid HotelId { get; set; }
    public string? RatePlanCode { get; set; }
    public string? RatePlanName { get; set; }
    public int? MealPlanId { get; set; }
    public int? CancellationPolicyId { get; set; }
    public int? NoShowPolicyId { get; set; }
    public string? Description { get; set; }
    public bool IsRefundable { get; set; } = true;
    public bool PayAtHotelAllowed { get; set; } = true;
    public bool OnlinePaymentRequired { get; set; }
    public int? MinimumStayNights { get; set; }
    public int? MaximumStayNights { get; set; }
    public int DisplayOrder { get; set; }
    public string? Status { get; set; }
}

public sealed class TaxProfileDto
{
    public int Id { get; set; }
    public string TaxProfileCode { get; set; } = string.Empty;
    public string TaxProfileName { get; set; } = string.Empty;
    public string TaxType { get; set; } = string.Empty;
    public decimal TaxPercentage { get; set; }
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
    public string ApplicableOn { get; set; } = "RoomAmount";
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
}

public sealed class UpsertTaxProfileRequest
{
    public string? TaxProfileCode { get; set; }
    public string? TaxProfileName { get; set; }
    public string? TaxType { get; set; }
    public decimal TaxPercentage { get; set; }
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
    public string? ApplicableOn { get; set; }
    public int DisplayOrder { get; set; }
    public string? Status { get; set; }
}

public sealed class RoomRateCalendarDto
{
    public Guid Id { get; set; }
    public Guid HotelId { get; set; }
    public string HotelName { get; set; } = string.Empty;
    public Guid RoomTypeId { get; set; }
    public string RoomTypeName { get; set; } = string.Empty;
    public Guid RatePlanId { get; set; }
    public string RatePlanName { get; set; } = string.Empty;
    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; }
    public decimal BaseRate { get; set; }
    public decimal ExtraAdultRate { get; set; }
    public decimal ExtraChildRate { get; set; }
    public decimal ExtraBedRate { get; set; }
    public int? MinimumStayNights { get; set; }
    public int? MaximumStayNights { get; set; }
    public bool StopSell { get; set; }
    public string Status { get; set; } = "Active";
}

public sealed class UpsertRoomRateCalendarRequest
{
    public Guid HotelId { get; set; }
    public Guid RoomTypeId { get; set; }
    public Guid RatePlanId { get; set; }
    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; }
    public decimal BaseRate { get; set; }
    public decimal ExtraAdultRate { get; set; }
    public decimal ExtraChildRate { get; set; }
    public decimal ExtraBedRate { get; set; }
    public int? MinimumStayNights { get; set; }
    public int? MaximumStayNights { get; set; }
    public bool StopSell { get; set; }
    public string? Status { get; set; }
}

public sealed class RoomInventoryDto
{
    public Guid Id { get; set; }
    public Guid HotelId { get; set; }
    public string HotelName { get; set; } = string.Empty;
    public Guid RoomTypeId { get; set; }
    public string RoomTypeName { get; set; } = string.Empty;
    public DateOnly InventoryDate { get; set; }
    public int TotalRooms { get; set; }
    public int BookedRooms { get; set; }
    public int BlockedRooms { get; set; }
    public int AvailableRooms { get; set; }
    public bool StopSell { get; set; }
    public string Status { get; set; } = "Active";
    public string? Remarks { get; set; }
}

public sealed class UpsertRoomInventoryRequest
{
    public Guid HotelId { get; set; }
    public Guid RoomTypeId { get; set; }
    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; }
    public int TotalRooms { get; set; }
    public int BookedRooms { get; set; }
    public int BlockedRooms { get; set; }
    public bool StopSell { get; set; }
    public string? Status { get; set; }
    public string? Remarks { get; set; }
}
