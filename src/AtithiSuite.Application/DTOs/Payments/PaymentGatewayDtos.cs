namespace AtithiSuite.Application.DTOs.Payments;

public sealed class PaymentGatewayPagedResult<T>
{
    public IReadOnlyList<T> Items { get; set; } = Array.Empty<T>();
    public int TotalCount { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 25;
}

public sealed class PaymentGatewayProviderDto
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

public sealed class PaymentGatewaySettingDto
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

public sealed class SavePaymentGatewaySettingRequest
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
}

public sealed class PaymentSessionListQueryDto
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
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 25;
}

public sealed class PaymentSessionDto
{
    public Guid PaymentSessionId { get; set; }
    public Guid HotelId { get; set; }
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public string ProviderCode { get; set; } = string.Empty;
    public string ProviderName { get; set; } = string.Empty;
    public string SessionNumber { get; set; } = string.Empty;
    public string? GatewayOrderId { get; set; }
    public string? GatewayPaymentId { get; set; }
    public decimal Amount { get; set; }
    public long AmountInSubUnits { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public string PaymentPurpose { get; set; } = "BookingPayment";
    public string PaymentSessionStatus { get; set; } = "Created";
    public string? CustomerName { get; set; }
    public string? CustomerEmail { get; set; }
    public string? CustomerMobile { get; set; }
    public DateTime? ExpiresOnUtc { get; set; }
    public DateTime InitiatedOnUtc { get; set; }
    public string? FailureCode { get; set; }
    public string? FailureReason { get; set; }
    public PaymentCheckoutOptionsDto? CheckoutOptions { get; set; }
}

public sealed class PaymentCheckoutOptionsDto
{
    public string Key { get; set; } = string.Empty;
    public string OrderId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public long AmountInSubUnits { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public PaymentCheckoutPrefillDto Prefill { get; set; } = new();
}

public sealed class PaymentCheckoutPrefillDto
{
    public string? Name { get; set; }
    public string? Email { get; set; }
    public string? Contact { get; set; }
}

public sealed class CreateCustomerPaymentSessionRequest
{
    public string PaymentPurpose { get; set; } = "BookingPayment";
    public string? ProviderCode { get; set; }
    public string? ReturnUrl { get; set; }
    public string? CancelUrl { get; set; }
    public string? IdempotencyKey { get; set; }
}

public sealed class BookingPaymentStatusDto
{
    public Guid BookingId { get; set; }
    public string BookingStatus { get; set; } = string.Empty;
    public string PaymentStatus { get; set; } = string.Empty;
    public Guid? PaymentSessionId { get; set; }
    public string? PaymentSessionStatus { get; set; }
    public DateTime? HoldExpiresOnUtc { get; set; }
}

public sealed class PaymentGatewayEventListQueryDto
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
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 25;
}

public sealed class PaymentGatewayEventDto
{
    public Guid PaymentGatewayEventId { get; set; }
    public Guid? HotelId { get; set; }
    public string ProviderCode { get; set; } = string.Empty;
    public string ProviderName { get; set; } = string.Empty;
    public string? EventId { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string? GatewayOrderId { get; set; }
    public string? GatewayPaymentId { get; set; }
    public Guid? PaymentSessionId { get; set; }
    public Guid? BookingId { get; set; }
    public string? BookingNumber { get; set; }
    public string? RawPayload { get; set; }
    public string? HeadersJson { get; set; }
    public bool IsSignatureVerified { get; set; }
    public string ProcessingStatus { get; set; } = "Received";
    public DateTime? ProcessedOnUtc { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime ReceivedOnUtc { get; set; }
}

public sealed class PaymentReconcileResponse
{
    public Guid PaymentSessionId { get; set; }
    public string Status { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}

public sealed class CreatePaymentGatewayRefundRequest
{
    public Guid? PaymentSessionId { get; set; }
    public decimal RefundAmount { get; set; }
    public string? CurrencyCode { get; set; }
    public string? RefundReason { get; set; }
    public string? IdempotencyKey { get; set; }
}

public sealed class PaymentGatewayRefundDto
{
    public Guid PaymentGatewayRefundId { get; set; }
    public Guid HotelId { get; set; }
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public Guid? PaymentSessionId { get; set; }
    public Guid? BookingPaymentId { get; set; }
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

public sealed class PaymentGatewayApiResponse<T>
{
    public bool Success { get; set; } = true;
    public string Message { get; set; } = string.Empty;
    public T? Data { get; set; }
}
