namespace AtithiSuite.Application.DTOs.Distribution;

public class OtaModificationSettingsRequest
{
    public bool AutoApplyLowRiskModifications { get; set; } = true;
    public bool AutoApplyMediumRiskModifications { get; set; }
    public bool AutoApplyHighRiskModifications { get; set; }
    public decimal? ModificationPriceToleranceAmount { get; set; }
    public decimal? ModificationPriceTolerancePercentage { get; set; }
    public bool RequireApprovalForDateChange { get; set; } = true;
    public bool RequireApprovalForRoomTypeChange { get; set; } = true;
    public bool RequireApprovalForPriceChange { get; set; } = true;
    public bool RequireApprovalForCheckedInBooking { get; set; } = true;
    public string? RowVersion { get; set; }
}

public sealed class OtaModificationSettingsResponse : OtaModificationSettingsRequest
{
    public Guid ConnectionId { get; set; }
    public Guid HotelId { get; set; }
    public int OtaChannelId { get; set; }
    public string ChannelCode { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
}

public sealed class OtaReservationModificationDto
{
    public string OtaCode { get; set; } = string.Empty;
    public Guid OtaConnectionId { get; set; }
    public string ExternalHotelCode { get; set; } = string.Empty;
    public string ExternalReservationId { get; set; } = string.Empty;
    public string? ExternalReservationCode { get; set; }
    public string? ExternalMessageId { get; set; }
    public DateTime? ExternalModifiedOnUtc { get; set; }
    public string? ExternalRoomTypeCode { get; set; }
    public string? ExternalRatePlanCode { get; set; }
    public DateOnly CheckInDate { get; set; }
    public DateOnly CheckoutDate { get; set; }
    public int Adults { get; set; }
    public int Children { get; set; }
    public string GuestName { get; set; } = string.Empty;
    public string? GuestEmail { get; set; }
    public string? GuestMobile { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal? TaxAmount { get; set; }
    public decimal? CommissionAmount { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public string? PaymentCollectType { get; set; }
    public string? ExpediaBusinessModel { get; set; }
    public string? VirtualCardStatus { get; set; }
    public string? ProviderConfirmationStatus { get; set; }
    public string? SpecialRequest { get; set; }
    public string RawPayloadJson { get; set; } = string.Empty;
}

public class OtaModificationReviewSummaryDto
{
    public Guid OtaModificationReviewId { get; set; }
    public Guid OtaReservationImportId { get; set; }
    public Guid OtaConnectionId { get; set; }
    public Guid HotelId { get; set; }
    public int OtaChannelId { get; set; }
    public string? OtaChannelName { get; set; }
    public Guid? BookingId { get; set; }
    public string? BookingNumber { get; set; }
    public string ExternalReservationId { get; set; } = string.Empty;
    public string? ExternalReservationCode { get; set; }
    public string? GuestName { get; set; }
    public DateOnly? CheckInDate { get; set; }
    public DateOnly? CheckoutDate { get; set; }
    public string ModificationType { get; set; } = "Unknown";
    public string RiskLevel { get; set; } = "Low";
    public string ReviewStatus { get; set; } = "Received";
    public string? ValidationStatus { get; set; }
    public DateTime? ExternalModifiedOnUtc { get; set; }
    public string? PaymentCollectType { get; set; }
    public string? ExpediaBusinessModel { get; set; }
    public string? VirtualCardStatus { get; set; }
    public string? ProviderConfirmationStatus { get; set; }
    public string? GoMmtPaymentStatus { get; set; }
    public string? GoMmtInvoiceStatus { get; set; }
    public bool? IsMyBizBooking { get; set; }
    public bool? IsMyPartnerBooking { get; set; }
    public DateTime CreatedOnUtc { get; set; }
}

public sealed class OtaModificationReviewDetailDto : OtaModificationReviewSummaryDto
{
    public string? ExternalMessageId { get; set; }
    public bool CanAutoApply { get; set; }
    public bool RequiresApproval { get; set; } = true;
    public OtaModificationBookingSnapshotDto? CurrentBookingSnapshot { get; set; }
    public OtaModificationBookingSnapshotDto? OtaModifiedSnapshot { get; set; }
    public OtaModificationImpactSummaryDto? ImpactSummary { get; set; }
    public IReadOnlyList<OtaModificationValidationErrorDto> ValidationErrors { get; set; } = Array.Empty<OtaModificationValidationErrorDto>();
    public IReadOnlyList<OtaModificationChangeDto> Changes { get; set; } = Array.Empty<OtaModificationChangeDto>();
    public IReadOnlyList<OtaModificationStatusHistoryDto> StatusHistory { get; set; } = Array.Empty<OtaModificationStatusHistoryDto>();
    public string? RowVersion { get; set; }
    public string? RawPayloadJson { get; set; }
}

public sealed class OtaModificationBookingSnapshotDto
{
    public DateOnly? CheckInDate { get; set; }
    public DateOnly? CheckoutDate { get; set; }
    public Guid? RoomTypeId { get; set; }
    public string? RoomTypeName { get; set; }
    public Guid? RatePlanId { get; set; }
    public string? RatePlanName { get; set; }
    public string? ExternalRoomTypeCode { get; set; }
    public string? ExternalRatePlanCode { get; set; }
    public string? ExternalPackageCode { get; set; }
    public int? Adults { get; set; }
    public int? Children { get; set; }
    public string? GuestName { get; set; }
    public string? GuestEmail { get; set; }
    public string? GuestMobile { get; set; }
    public decimal? TotalAmount { get; set; }
    public decimal? TaxAmount { get; set; }
    public decimal? CommissionAmount { get; set; }
    public string? CurrencyCode { get; set; }
    public string? PaymentCollectType { get; set; }
    public string? ExpediaBusinessModel { get; set; }
    public string? VirtualCardStatus { get; set; }
    public string? ProviderConfirmationStatus { get; set; }
    public string? GoMmtPaymentStatus { get; set; }
    public string? GoMmtInvoiceStatus { get; set; }
    public bool? IsMyBizBooking { get; set; }
    public bool? IsMyPartnerBooking { get; set; }
    public string? SpecialRequest { get; set; }
    public string? CancellationPolicyCode { get; set; }
    public string? BookingStatus { get; set; }
}

public sealed class OtaModificationImpactSummaryDto
{
    public bool InventoryImpact { get; set; }
    public bool RateImpact { get; set; }
    public bool PaymentImpact { get; set; }
    public bool AriImpact { get; set; }
    public Guid? OldRoomTypeId { get; set; }
    public Guid? NewRoomTypeId { get; set; }
    public DateOnly? OldFromDate { get; set; }
    public DateOnly? OldToDate { get; set; }
    public DateOnly? NewFromDate { get; set; }
    public DateOnly? NewToDate { get; set; }
    public decimal? AmountDifference { get; set; }
    public string? SummaryText { get; set; }
}

public sealed class OtaModificationChangeDto
{
    public Guid OtaModificationChangeId { get; set; }
    public Guid OtaModificationReviewId { get; set; }
    public string ChangeGroup { get; set; } = "Other";
    public string FieldName { get; set; } = string.Empty;
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }
    public string ChangeSeverity { get; set; } = "Low";
    public bool RequiresInventoryRecheck { get; set; }
    public bool RequiresRateRecalculation { get; set; }
    public bool RequiresPaymentUpdate { get; set; }
    public bool RequiresGuestReview { get; set; }
    public string ApplyStatus { get; set; } = "Pending";
    public string? ApplyMessage { get; set; }
    public DateTime CreatedOnUtc { get; set; }
}

public sealed class OtaModificationValidationErrorDto
{
    public string Code { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Severity { get; set; } = "Error";
    public string? FieldName { get; set; }
}

public sealed class OtaModificationValidationResultDto
{
    public Guid ReviewId { get; set; }
    public string ValidationStatus { get; set; } = "NotValidated";
    public IReadOnlyList<OtaModificationValidationErrorDto> Errors { get; set; } = Array.Empty<OtaModificationValidationErrorDto>();
}

public sealed class OtaModificationStatusHistoryDto
{
    public string? OldStatus { get; set; }
    public string NewStatus { get; set; } = string.Empty;
    public string? Reason { get; set; }
    public string? Remarks { get; set; }
    public Guid? ChangedBy { get; set; }
    public DateTime ChangedOnUtc { get; set; }
}

public sealed class OtaModificationDecisionRequest
{
    public string? Remarks { get; set; }
    public string? RowVersion { get; set; }
}

public sealed class OtaModificationApplyRequest
{
    public string? Remarks { get; set; }
    public string? RowVersion { get; set; }
}

public sealed class OtaModificationApplyResultDto
{
    public Guid ReviewId { get; set; }
    public Guid? BookingId { get; set; }
    public string ReviewStatus { get; set; } = "Applied";
    public DateTime? AppliedOnUtc { get; set; }
    public bool AriQueued { get; set; }
    public IReadOnlyList<Guid> AriQueueIds { get; set; } = Array.Empty<Guid>();
    public string? Message { get; set; }
}

public sealed class OtaModificationQueryDto : OtaListQueryDto
{
    public string? RiskLevel { get; set; }
    public string? ReviewStatus { get; set; }
    public DateOnly? CheckInDate { get; set; }
    public string? ExternalReservationId { get; set; }
    public string? GuestName { get; set; }
}
