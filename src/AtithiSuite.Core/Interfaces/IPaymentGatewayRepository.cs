using AtithiSuite.Core.Entities;

namespace AtithiSuite.Core.Interfaces;

public interface IPaymentGatewayRepository
{
    Task<IReadOnlyList<PaymentGatewayProviderRecord>> ListProvidersAsync(CancellationToken cancellationToken = default);
    Task<PaymentGatewayProviderRecord?> GetProviderAsync(string providerCode, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PaymentGatewaySettingRecord>> ListSettingsAsync(Guid? hotelId, CancellationToken cancellationToken = default);
    Task<PaymentGatewaySettingRecord?> GetDefaultSettingAsync(Guid hotelId, string? providerCode, CancellationToken cancellationToken = default);
    Task<PaymentGatewaySettingRecord> SaveSettingAsync(SavePaymentGatewaySettingCommand command, CancellationToken cancellationToken = default);
    Task<PaymentSessionRecord> CreatePaymentSessionAsync(CreatePaymentSessionCommand command, CancellationToken cancellationToken = default);
    Task UpdatePaymentSessionProviderAsync(UpdatePaymentSessionProviderCommand command, CancellationToken cancellationToken = default);
    Task<PaymentSessionRecord?> GetPaymentSessionAsync(Guid paymentSessionId, CancellationToken cancellationToken = default);
    Task<PaymentSessionRecord?> GetLatestPaymentSessionForBookingAsync(Guid bookingId, CancellationToken cancellationToken = default);
    Task<PaymentSessionRecord?> GetPaymentSessionByGatewayOrderAsync(int providerId, string gatewayOrderId, CancellationToken cancellationToken = default);
    Task<PaymentSessionRecord?> GetPaymentSessionByGatewayPaymentAsync(int providerId, string gatewayPaymentId, CancellationToken cancellationToken = default);
    Task<PagedResult<PaymentSessionListRecord>> ListPaymentSessionsAsync(PaymentSessionListQuery query, CancellationToken cancellationToken = default);
    Task<PaymentGatewayEventRecord> InsertGatewayEventAsync(RecordPaymentGatewayEventCommand command, CancellationToken cancellationToken = default);
    Task MarkGatewayEventAsync(Guid eventId, string processingStatus, string? errorMessage, CancellationToken cancellationToken = default);
    Task<PagedResult<PaymentGatewayEventRecord>> ListGatewayEventsAsync(PaymentGatewayEventListQuery query, CancellationToken cancellationToken = default);
    Task<PaymentGatewayEventRecord?> GetGatewayEventAsync(Guid eventId, CancellationToken cancellationToken = default);
    Task<PaymentSuccessProcessingResult> ProcessSuccessfulPaymentAsync(ProcessGatewayPaymentSuccessCommand command, CancellationToken cancellationToken = default);
    Task MarkPaymentFailedAsync(MarkGatewayPaymentFailedCommand command, CancellationToken cancellationToken = default);
    Task<int> ExpirePaymentHoldsAsync(DateTime utcNow, Guid actorId, CancellationToken cancellationToken = default);
    Task<GatewayRefundCandidateRecord?> GetRefundCandidateAsync(Guid bookingId, Guid? paymentSessionId, CancellationToken cancellationToken = default);
    Task<PaymentGatewayRefundRecord> CreateGatewayRefundAsync(CreateGatewayRefundCommand command, CancellationToken cancellationToken = default);
    Task<PaymentGatewayRefundRecord> CompleteGatewayRefundAsync(CompleteGatewayRefundCommand command, CancellationToken cancellationToken = default);
    Task<PaymentGatewayRefundRecord?> GetGatewayRefundAsync(Guid paymentGatewayRefundId, CancellationToken cancellationToken = default);
    Task<PaymentGatewayRefundRecord?> GetGatewayRefundByGatewayRefundIdAsync(int providerId, string gatewayRefundId, CancellationToken cancellationToken = default);
}

public sealed class PaymentGatewayProviderRecord
{
    public int Id { get; set; }
    public string ProviderCode { get; set; } = string.Empty;
    public string ProviderName { get; set; } = string.Empty;
    public bool SupportsRefund { get; set; }
    public bool SupportsWebhook { get; set; }
    public bool SupportsPartialPayment { get; set; }
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
}

public sealed class PaymentGatewaySettingRecord
{
    public Guid Id { get; set; }
    public Guid HotelId { get; set; }
    public int ProviderId { get; set; }
    public string ProviderCode { get; set; } = string.Empty;
    public string ProviderName { get; set; } = string.Empty;
    public string Environment { get; set; } = "Sandbox";
    public string? MerchantId { get; set; }
    public string? ApiKeyReference { get; set; }
    public string? SecretReference { get; set; }
    public string? WebhookSecretReference { get; set; }
    public string? WebhookUrl { get; set; }
    public string? SuccessRedirectUrl { get; set; }
    public string? FailureRedirectUrl { get; set; }
    public bool IsDefault { get; set; }
    public bool IsEnabled { get; set; }
    public string Status { get; set; } = "Active";
    public DateTime CreatedOnUtc { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }
}

public sealed class SavePaymentGatewaySettingCommand
{
    public Guid? Id { get; set; }
    public Guid HotelId { get; set; }
    public string ProviderCode { get; set; } = "RAZORPAY";
    public string Environment { get; set; } = "Sandbox";
    public string? MerchantId { get; set; }
    public string? ApiKeyReference { get; set; }
    public string? SecretReference { get; set; }
    public string? WebhookSecretReference { get; set; }
    public string? WebhookUrl { get; set; }
    public string? SuccessRedirectUrl { get; set; }
    public string? FailureRedirectUrl { get; set; }
    public bool IsDefault { get; set; }
    public bool IsEnabled { get; set; } = true;
    public string Status { get; set; } = "Active";
    public Guid? ActorId { get; set; }
}

public sealed class CreatePaymentSessionCommand
{
    public Guid HotelId { get; set; }
    public Guid BookingId { get; set; }
    public Guid PaymentGatewaySettingId { get; set; }
    public int ProviderId { get; set; }
    public string SessionNumber { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public long AmountInSubUnits { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public string PaymentPurpose { get; set; } = "BookingPayment";
    public string? CustomerName { get; set; }
    public string? CustomerEmail { get; set; }
    public string? CustomerMobile { get; set; }
    public string? ProviderRequestJson { get; set; }
    public string? ProviderResponseJson { get; set; }
    public string? ReturnUrl { get; set; }
    public string? CancelUrl { get; set; }
    public DateTime? ExpiresOnUtc { get; set; }
    public string? IdempotencyKey { get; set; }
    public Guid? CreatedBy { get; set; }
}

public sealed class UpdatePaymentSessionProviderCommand
{
    public Guid PaymentSessionId { get; set; }
    public string? GatewayOrderId { get; set; }
    public string? GatewayPaymentId { get; set; }
    public string? GatewaySignature { get; set; }
    public string PaymentSessionStatus { get; set; } = "Created";
    public string? ProviderRequestJson { get; set; }
    public string? ProviderResponseJson { get; set; }
    public string? FailureCode { get; set; }
    public string? FailureReason { get; set; }
    public Guid? ModifiedBy { get; set; }
}

public class PaymentSessionRecord
{
    public Guid PaymentSessionId { get; set; }
    public Guid HotelId { get; set; }
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public Guid PaymentGatewaySettingId { get; set; }
    public int ProviderId { get; set; }
    public string ProviderCode { get; set; } = string.Empty;
    public string ProviderName { get; set; } = string.Empty;
    public string SessionNumber { get; set; } = string.Empty;
    public string? GatewayOrderId { get; set; }
    public string? GatewayPaymentId { get; set; }
    public string? GatewaySignature { get; set; }
    public decimal Amount { get; set; }
    public long AmountInSubUnits { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public string PaymentPurpose { get; set; } = "BookingPayment";
    public string PaymentSessionStatus { get; set; } = "Created";
    public string? CustomerName { get; set; }
    public string? CustomerEmail { get; set; }
    public string? CustomerMobile { get; set; }
    public string? ReturnUrl { get; set; }
    public string? CancelUrl { get; set; }
    public DateTime? ExpiresOnUtc { get; set; }
    public DateTime InitiatedOnUtc { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public string? ApiKeyReference { get; set; }
    public string? SecretReference { get; set; }
    public string? WebhookSecretReference { get; set; }
    public string? FailureCode { get; set; }
    public string? FailureReason { get; set; }
}

public sealed class PaymentSessionListQuery : PagedQuery
{
    public Guid? HotelId { get; set; }
    public string? ProviderCode { get; set; }
    public string? PaymentSessionStatus { get; set; }
    public string? BookingNumber { get; set; }
    public string? GatewayOrderId { get; set; }
    public string? GatewayPaymentId { get; set; }
    public string? CustomerMobile { get; set; }
    public DateOnly? DateFrom { get; set; }
    public DateOnly? DateTo { get; set; }
}

public sealed class PaymentSessionListRecord : PaymentSessionRecord
{
}

public sealed class RecordPaymentGatewayEventCommand
{
    public Guid? HotelId { get; set; }
    public int ProviderId { get; set; }
    public string? EventId { get; set; }
    public string EventType { get; set; } = "unknown";
    public string? GatewayOrderId { get; set; }
    public string? GatewayPaymentId { get; set; }
    public Guid? PaymentSessionId { get; set; }
    public Guid? BookingId { get; set; }
    public string RawPayload { get; set; } = string.Empty;
    public string? HeadersJson { get; set; }
    public string? SignatureHeader { get; set; }
    public bool IsSignatureVerified { get; set; }
    public string ProcessingStatus { get; set; } = "Received";
    public string? ErrorMessage { get; set; }
}

public sealed class PaymentGatewayEventRecord
{
    public Guid PaymentGatewayEventId { get; set; }
    public Guid? HotelId { get; set; }
    public int ProviderId { get; set; }
    public string ProviderCode { get; set; } = string.Empty;
    public string ProviderName { get; set; } = string.Empty;
    public string? EventId { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string? GatewayOrderId { get; set; }
    public string? GatewayPaymentId { get; set; }
    public Guid? PaymentSessionId { get; set; }
    public Guid? BookingId { get; set; }
    public string? BookingNumber { get; set; }
    public string RawPayload { get; set; } = string.Empty;
    public string? HeadersJson { get; set; }
    public string? SignatureHeader { get; set; }
    public bool IsSignatureVerified { get; set; }
    public string ProcessingStatus { get; set; } = "Received";
    public DateTime? ProcessedOnUtc { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime ReceivedOnUtc { get; set; }
}

public sealed class PaymentGatewayEventListQuery : PagedQuery
{
    public Guid? HotelId { get; set; }
    public string? ProviderCode { get; set; }
    public string? EventType { get; set; }
    public string? ProcessingStatus { get; set; }
    public string? GatewayOrderId { get; set; }
    public string? GatewayPaymentId { get; set; }
    public string? BookingNumber { get; set; }
    public DateOnly? DateFrom { get; set; }
    public DateOnly? DateTo { get; set; }
}

public sealed class ProcessGatewayPaymentSuccessCommand
{
    public Guid PaymentSessionId { get; set; }
    public Guid? PaymentGatewayEventId { get; set; }
    public string GatewayPaymentId { get; set; } = string.Empty;
    public string? GatewaySignature { get; set; }
    public decimal Amount { get; set; }
    public long AmountInSubUnits { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public string? PaymentMethod { get; set; }
    public Guid ActorId { get; set; }
    public DateTime PaidOnUtc { get; set; }
}

public sealed class PaymentSuccessProcessingResult
{
    public bool Replayed { get; set; }
    public Guid PaymentSessionId { get; set; }
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public Guid? BookingPaymentId { get; set; }
    public string? ReceiptNumber { get; set; }
    public string BookingStatus { get; set; } = string.Empty;
    public string PaymentStatus { get; set; } = string.Empty;
}

public sealed class MarkGatewayPaymentFailedCommand
{
    public Guid PaymentSessionId { get; set; }
    public Guid? PaymentGatewayEventId { get; set; }
    public string? GatewayPaymentId { get; set; }
    public string? FailureCode { get; set; }
    public string? FailureReason { get; set; }
    public Guid ActorId { get; set; }
}

public sealed class GatewayRefundCandidateRecord
{
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public Guid HotelId { get; set; }
    public string PaymentStatus { get; set; } = string.Empty;
    public decimal RefundDueAmount { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public Guid PaymentSessionId { get; set; }
    public int ProviderId { get; set; }
    public string ProviderCode { get; set; } = string.Empty;
    public string ProviderName { get; set; } = string.Empty;
    public string GatewayPaymentId { get; set; } = string.Empty;
    public string? ApiKeyReference { get; set; }
    public string? SecretReference { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal GrandTotalAmount { get; set; }
}

public sealed class CreateGatewayRefundCommand
{
    public Guid PaymentGatewayRefundId { get; set; } = Guid.NewGuid();
    public Guid HotelId { get; set; }
    public Guid BookingId { get; set; }
    public Guid PaymentSessionId { get; set; }
    public int ProviderId { get; set; }
    public string GatewayPaymentId { get; set; } = string.Empty;
    public decimal RefundAmount { get; set; }
    public long RefundAmountInSubUnits { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public string? RefundReason { get; set; }
    public string? ProviderRequestJson { get; set; }
    public Guid? RequestedBy { get; set; }
}

public sealed class CompleteGatewayRefundCommand
{
    public Guid PaymentGatewayRefundId { get; set; }
    public string? GatewayRefundId { get; set; }
    public string RefundStatus { get; set; } = "Processing";
    public string? ProviderResponseJson { get; set; }
    public string? FailureReason { get; set; }
    public Guid? PaymentGatewayEventId { get; set; }
    public Guid ActorId { get; set; }
}

public sealed class PaymentGatewayRefundRecord
{
    public Guid PaymentGatewayRefundId { get; set; }
    public Guid HotelId { get; set; }
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public Guid? PaymentSessionId { get; set; }
    public Guid? BookingPaymentId { get; set; }
    public int ProviderId { get; set; }
    public string ProviderCode { get; set; } = string.Empty;
    public string ProviderName { get; set; } = string.Empty;
    public string GatewayPaymentId { get; set; } = string.Empty;
    public string? GatewayRefundId { get; set; }
    public decimal RefundAmount { get; set; }
    public long RefundAmountInSubUnits { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public string? RefundReason { get; set; }
    public string RefundStatus { get; set; } = "Requested";
    public DateTime RequestedOnUtc { get; set; }
    public DateTime? ProcessedOnUtc { get; set; }
    public DateTime? FailedOnUtc { get; set; }
    public string? FailureReason { get; set; }
    public string? RefundReceiptNumber { get; set; }
    public decimal RefundDueAmount { get; set; }
    public string PaymentStatus { get; set; } = string.Empty;
}
