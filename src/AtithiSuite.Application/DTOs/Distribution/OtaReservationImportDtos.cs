namespace AtithiSuite.Application.DTOs.Distribution;

public sealed class OtaWebhookReceiveResultDto
{
    public bool Accepted { get; set; }
    public bool Duplicate { get; set; }
    public string Status { get; set; } = "Received";
    public string Message { get; set; } = string.Empty;
    public Guid? WebhookEventId { get; set; }
    public Guid? ReservationImportId { get; set; }
    public Guid? NeedsReviewItemId { get; set; }
}

public sealed class OtaWebhookEventDto
{
    public Guid OtaWebhookEventId { get; set; }
    public Guid? OtaConnectionId { get; set; }
    public int OtaChannelId { get; set; }
    public Guid? HotelId { get; set; }
    public string? EventId { get; set; }
    public string EventType { get; set; } = "Unknown";
    public string? ExternalReservationId { get; set; }
    public string? RawPayload { get; set; }
    public string? HeadersJson { get; set; }
    public bool IsSignatureVerified { get; set; }
    public string ProcessingStatus { get; set; } = "Received";
    public DateTime ReceivedOnUtc { get; set; }
}

public sealed class OtaReservationImportDto
{
    public Guid OtaReservationImportId { get; set; }
    public Guid? OtaWebhookEventId { get; set; }
    public Guid OtaConnectionId { get; set; }
    public Guid HotelId { get; set; }
    public int OtaChannelId { get; set; }
    public string ChannelCode { get; set; } = string.Empty;
    public string ReservationAction { get; set; } = "Create";
    public string ExternalReservationId { get; set; } = string.Empty;
    public string? ExternalReservationCode { get; set; }
    public string? ExternalRoomTypeCode { get; set; }
    public string? ExternalRatePlanCode { get; set; }
    public string? ExternalPackageCode { get; set; }
    public DateOnly? CheckInDate { get; set; }
    public DateOnly? CheckoutDate { get; set; }
    public string? GuestName { get; set; }
    public string? GuestEmail { get; set; }
    public string? GuestMobile { get; set; }
    public int? Adults { get; set; }
    public int? Children { get; set; }
    public decimal? TotalAmount { get; set; }
    public decimal? CommissionAmount { get; set; }
    public decimal? ReferenceSellAmount { get; set; }
    public decimal? NetInclusiveAmount { get; set; }
    public string? AgodaPriceJson { get; set; }
    public decimal? GrossAmount { get; set; }
    public decimal? NetAmount { get; set; }
    public decimal? TaxOnCommissionAmount { get; set; }
    public string? ExpediaBusinessModel { get; set; }
    public string? VirtualCardStatus { get; set; }
    public string? VirtualCardTokenReference { get; set; }
    public string? MaskedCardNumber { get; set; }
    public DateTime? VirtualCardActivationDate { get; set; }
    public DateTime? VirtualCardExpiryDate { get; set; }
    public string ProviderConfirmationStatus { get; set; } = "NotRequired";
    public string? ProviderConfirmationNumber { get; set; }
    public DateTime? ProviderConfirmedOnUtc { get; set; }
    public string? ProviderConfirmationError { get; set; }
    public int? OtaBookingBrandId { get; set; }
    public string? OtaBookingBrandCode { get; set; }
    public string? OtaBookingBrandName { get; set; }
    public string? GoMmtBookingVoucherUrl { get; set; }
    public string? GoMmtPaymentStatus { get; set; }
    public string? GoMmtCustomerPaymentStatus { get; set; }
    public string? GoMmtInvoiceStatus { get; set; }
    public bool IsMyBizBooking { get; set; }
    public bool IsMyPartnerBooking { get; set; }
    public string? GoMmtRawPaymentJson { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public string? PaymentCollectType { get; set; }
    public string ImportStatus { get; set; } = "Received";
    public string? NeedsReviewReason { get; set; }
    public Guid? LinkedBookingId { get; set; }
    public DateTime? ProcessedOnUtc { get; set; }
    public string? RawPayloadJson { get; set; }
    public string? NormalizedPayloadJson { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime CreatedOnUtc { get; set; }
}

public sealed class OtaNormalizedReservationDto
{
    public string ReservationAction { get; set; } = "Create";
    public string ExternalReservationId { get; set; } = string.Empty;
    public string? ExternalReservationCode { get; set; }
    public string? ExternalRoomTypeCode { get; set; }
    public string? ExternalRatePlanCode { get; set; }
    public string? ExternalPackageCode { get; set; }
    public DateOnly? CheckInDate { get; set; }
    public DateOnly? CheckoutDate { get; set; }
    public string? GuestName { get; set; }
    public string? GuestEmail { get; set; }
    public string? GuestMobile { get; set; }
    public int Adults { get; set; } = 1;
    public int Children { get; set; }
    public decimal? TotalAmount { get; set; }
    public decimal? CommissionAmount { get; set; }
    public decimal? ReferenceSellAmount { get; set; }
    public decimal? NetInclusiveAmount { get; set; }
    public string? AgodaPriceJson { get; set; }
    public decimal? GrossAmount { get; set; }
    public decimal? NetAmount { get; set; }
    public decimal? TaxOnCommissionAmount { get; set; }
    public string? ExpediaBusinessModel { get; set; }
    public string? VirtualCardStatus { get; set; }
    public string? VirtualCardTokenReference { get; set; }
    public string? MaskedCardNumber { get; set; }
    public DateTime? VirtualCardActivationDate { get; set; }
    public DateTime? VirtualCardExpiryDate { get; set; }
    public string ProviderConfirmationStatus { get; set; } = "NotRequired";
    public string? ProviderConfirmationNumber { get; set; }
    public DateTime? ProviderConfirmedOnUtc { get; set; }
    public string? ProviderConfirmationError { get; set; }
    public int? OtaBookingBrandId { get; set; }
    public string? OtaBookingBrandCode { get; set; }
    public string? GoMmtBookingVoucherUrl { get; set; }
    public string? GoMmtPaymentStatus { get; set; }
    public string? GoMmtCustomerPaymentStatus { get; set; }
    public string? GoMmtInvoiceStatus { get; set; }
    public bool IsMyBizBooking { get; set; }
    public bool IsMyPartnerBooking { get; set; }
    public string? GoMmtRawPaymentJson { get; set; }
    public string? ExternalMessageId { get; set; }
    public DateTime? ExternalModifiedOnUtc { get; set; }
    public string? SpecialRequest { get; set; }
    public string? CancellationPolicyCode { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public string? PaymentCollectType { get; set; }
}

public sealed class OtaBookingReferenceDto
{
    public Guid OtaBookingReferenceId { get; set; }
    public Guid BookingId { get; set; }
    public Guid HotelId { get; set; }
    public Guid OtaConnectionId { get; set; }
    public int OtaChannelId { get; set; }
    public string ExternalReservationId { get; set; } = string.Empty;
    public string? ExternalReservationCode { get; set; }
    public int? OtaBookingBrandId { get; set; }
    public string? OtaBookingBrandCode { get; set; }
    public string? OtaBookingBrandName { get; set; }
    public DateTime CreatedOnUtc { get; set; }
}
