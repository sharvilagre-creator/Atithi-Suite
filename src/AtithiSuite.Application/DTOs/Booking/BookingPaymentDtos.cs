namespace AtithiSuite.Application.DTOs.Booking;

public static class PaymentPermissions
{
    public const string View = "payment.view";
    public const string Collect = "payment.collect";
    public const string Refund = "payment.refund";
    public const string PrintReceipt = "payment.print-receipt";
    public const string SendReceipt = "payment.send-receipt";
    public const string CancelPending = "payment.cancel-pending";
    public const string Adjust = "payment.adjust";
    public const string Export = "payment.export";
}

public static class PaymentPermissionRoleMaps
{
    public static readonly string[] FrontDesk =
    [
        PaymentPermissions.View,
        PaymentPermissions.Collect,
        PaymentPermissions.PrintReceipt
    ];

    public static readonly string[] Accountant =
    [
        PaymentPermissions.View,
        PaymentPermissions.Collect,
        PaymentPermissions.Refund,
        PaymentPermissions.Export
    ];

    public static readonly string[] Manager =
    [
        PaymentPermissions.Adjust,
        PaymentPermissions.Refund,
        PaymentPermissions.CancelPending
    ];
}

public sealed class BookingPaymentApiResponse<T>
{
    public bool Success { get; set; } = true;
    public string Message { get; set; } = string.Empty;
    public T? Data { get; set; }
}

public sealed class BookingPaymentErrorResponse
{
    public string Message { get; set; } = string.Empty;
    public IDictionary<string, string[]> Errors { get; set; } = new Dictionary<string, string[]>();
}

public sealed class PaymentSummaryResponse
{
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public Guid HotelId { get; set; }
    public string HotelName { get; set; } = string.Empty;
    public string GuestName { get; set; } = string.Empty;
    public string? MobileNumber { get; set; }
    public DateOnly CheckInDate { get; set; }
    public DateOnly CheckoutDate { get; set; }
    public string BookingStatus { get; set; } = string.Empty;
    public string PaymentStatus { get; set; } = "Unpaid";
    public string CurrencyCode { get; set; } = "INR";
    public decimal GrandTotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal BalanceAmount { get; set; }
    public decimal RefundDueAmount { get; set; }
    public string RowVersion { get; set; } = string.Empty;
}

public sealed class CollectPaymentRequest
{
    public string? PaymentType { get; set; }
    public int PaymentMethodId { get; set; }
    public string? PaymentMode { get; set; }
    public decimal PaymentAmount { get; set; }
    public string? CurrencyCode { get; set; }
    public string? TransactionReference { get; set; }
    public string? GatewayTransactionId { get; set; }
    public DateTime? PaidOnUtc { get; set; }
    public string? LanguageCode { get; set; }
    public string? Remarks { get; set; }
    public string? BookingRowVersion { get; set; }
    public string? IdempotencyKey { get; set; }
}

public sealed class CollectPaymentResponse
{
    public Guid PaymentId { get; set; }
    public string ReceiptNumber { get; set; } = string.Empty;
    public string BookingNumber { get; set; } = string.Empty;
    public string LanguageCode { get; set; } = "en-IN";
    public decimal PaidAmount { get; set; }
    public decimal BalanceAmount { get; set; }
    public decimal RefundDueAmount { get; set; }
    public string PaymentStatus { get; set; } = string.Empty;
    public string RowVersion { get; set; } = string.Empty;
}

public sealed class BookingPaymentsResponse
{
    public Guid BookingId { get; set; }
    public IReadOnlyList<BookingPaymentHistoryItem> Items { get; set; } = Array.Empty<BookingPaymentHistoryItem>();
}

public sealed class BookingPaymentHistoryItem
{
    public Guid PaymentId { get; set; }
    public string? ReceiptNumber { get; set; }
    public string PaymentType { get; set; } = string.Empty;
    public string PaymentDirection { get; set; } = "In";
    public int? PaymentMethodId { get; set; }
    public string? PaymentMethodName { get; set; }
    public string PaymentMode { get; set; } = string.Empty;
    public decimal PaymentAmount { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public string LanguageCode { get; set; } = "en-IN";
    public string PaymentStatus { get; set; } = string.Empty;
    public DateTime? PaidOnUtc { get; set; }
    public string? TransactionReference { get; set; }
    public string? GatewayTransactionId { get; set; }
    public string? Remarks { get; set; }
    public string? CreatedByName { get; set; }
}

public sealed class PaymentReceiptResponse
{
    public Guid PaymentId { get; set; }
    public string ReceiptNumber { get; set; } = string.Empty;
    public string ReceiptType { get; set; } = "PaymentReceipt";
    public string BookingNumber { get; set; } = string.Empty;
    public string GuestName { get; set; } = string.Empty;
    public string HotelName { get; set; } = string.Empty;
    public string LanguageCode { get; set; } = "en-IN";
    public IReadOnlyDictionary<string, string> Labels { get; set; } = new Dictionary<string, string>();
    public decimal Amount { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public string PaymentType { get; set; } = string.Empty;
    public string PaymentDirection { get; set; } = "In";
    public string PaymentMode { get; set; } = string.Empty;
    public string? PaymentMethodName { get; set; }
    public string? TransactionReference { get; set; }
    public string? GatewayTransactionId { get; set; }
    public DateTime? PaidOnUtc { get; set; }
    public string? Remarks { get; set; }
    public bool IsTaxInvoice { get; set; }
    public string? DownloadUrl { get; set; }
}

public sealed class BookingPaymentDueFilter
{
    public string? BookingStatus { get; set; }
    public string? PaymentStatus { get; set; }
    public DateOnly? CheckInFrom { get; set; }
    public DateOnly? CheckInTo { get; set; }
    public string? Search { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 25;
}

public sealed class BookingPaymentDueListResponse
{
    public Guid HotelId { get; set; }
    public IReadOnlyList<BookingPaymentDueItem> Items { get; set; } = Array.Empty<BookingPaymentDueItem>();
    public int TotalCount { get; set; }
}

public sealed class BookingPaymentDueItem
{
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public string GuestName { get; set; } = string.Empty;
    public string? MobileNumber { get; set; }
    public DateOnly CheckInDate { get; set; }
    public DateOnly CheckoutDate { get; set; }
    public decimal GrandTotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal BalanceAmount { get; set; }
    public string BookingStatus { get; set; } = string.Empty;
    public string PaymentStatus { get; set; } = string.Empty;
    public string RowVersion { get; set; } = string.Empty;
}

public sealed class PaymentHistoryFilter
{
    public DateOnly? DateFrom { get; set; }
    public DateOnly? DateTo { get; set; }
    public string? PaymentType { get; set; }
    public int? PaymentMethodId { get; set; }
    public string? PaymentStatus { get; set; }
    public string? PaymentDirection { get; set; }
    public string? BookingNumber { get; set; }
    public string? GuestName { get; set; }
    public string? MobileNumber { get; set; }
    public string? ReceiptNumber { get; set; }
    public string? TransactionReference { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 25;
}

public sealed class PaymentHistoryResponse
{
    public Guid HotelId { get; set; }
    public IReadOnlyList<HotelPaymentHistoryItem> Items { get; set; } = Array.Empty<HotelPaymentHistoryItem>();
    public int TotalCount { get; set; }
}

public sealed class HotelPaymentHistoryItem
{
    public Guid PaymentId { get; set; }
    public string? ReceiptNumber { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public string GuestName { get; set; } = string.Empty;
    public string PaymentType { get; set; } = string.Empty;
    public string PaymentDirection { get; set; } = string.Empty;
    public string? PaymentMethodName { get; set; }
    public decimal PaymentAmount { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public string LanguageCode { get; set; } = "en-IN";
    public string PaymentStatus { get; set; } = string.Empty;
    public DateTime? PaidOnUtc { get; set; }
    public string? TransactionReference { get; set; }
    public string? CreatedByName { get; set; }
}

public sealed class RefundDueFilter
{
    public DateOnly? CancellationFrom { get; set; }
    public DateOnly? CancellationTo { get; set; }
    public DateOnly? NoShowFrom { get; set; }
    public DateOnly? NoShowTo { get; set; }
    public string? BookingStatus { get; set; }
    public string? Search { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 25;
}

public sealed class RefundDueListResponse
{
    public Guid HotelId { get; set; }
    public IReadOnlyList<RefundDueBooking> Items { get; set; } = Array.Empty<RefundDueBooking>();
    public int TotalCount { get; set; }
}

public sealed class RefundDueBooking
{
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public string GuestName { get; set; } = string.Empty;
    public string? MobileNumber { get; set; }
    public string BookingStatus { get; set; } = string.Empty;
    public decimal PaidAmount { get; set; }
    public decimal ChargeAmount { get; set; }
    public decimal RefundDueAmount { get; set; }
    public string PaymentStatus { get; set; } = "RefundDue";
    public string RowVersion { get; set; } = string.Empty;
}

public sealed class ProcessRefundRequest
{
    public int RefundMethodId { get; set; }
    public string? PaymentMode { get; set; }
    public decimal RefundAmount { get; set; }
    public string? CurrencyCode { get; set; }
    public string? TransactionReference { get; set; }
    public string? GatewayTransactionId { get; set; }
    public string? Remarks { get; set; }
    public string? BookingRowVersion { get; set; }
    public string? IdempotencyKey { get; set; }
}

public sealed class ProcessRefundResponse
{
    public Guid PaymentId { get; set; }
    public string RefundReceiptNumber { get; set; } = string.Empty;
    public string BookingNumber { get; set; } = string.Empty;
    public decimal RefundDueAmount { get; set; }
    public string PaymentStatus { get; set; } = string.Empty;
    public string RowVersion { get; set; } = string.Empty;
}

public sealed class BookingRefundsResponse
{
    public Guid BookingId { get; set; }
    public IReadOnlyList<BookingRefundHistoryItem> Items { get; set; } = Array.Empty<BookingRefundHistoryItem>();
}

public sealed class BookingRefundHistoryItem
{
    public Guid PaymentId { get; set; }
    public string? RefundReceiptNumber { get; set; }
    public string PaymentMode { get; set; } = string.Empty;
    public decimal RefundAmount { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public string PaymentStatus { get; set; } = string.Empty;
    public DateTime? PaidOnUtc { get; set; }
    public string? TransactionReference { get; set; }
    public string? Remarks { get; set; }
}

public sealed class SendReceiptRequest
{
    public string? Channel { get; set; }
    public string? Recipient { get; set; }
}
