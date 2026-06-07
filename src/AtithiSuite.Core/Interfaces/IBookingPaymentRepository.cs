namespace AtithiSuite.Core.Interfaces;

public interface IBookingPaymentRepository
{
    Task<BookingPaymentSummaryRecord?> GetPaymentSummaryAsync(Guid bookingId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BookingPaymentHistoryRecord>> GetBookingPaymentsAsync(Guid bookingId, CancellationToken cancellationToken = default);
    Task<CollectPaymentResult?> CollectPaymentAsync(CollectPaymentCommand command, CancellationToken cancellationToken = default);
    Task<PaymentReceiptRecord?> GetReceiptAsync(Guid paymentId, CancellationToken cancellationToken = default);
    Task<BookingPaymentDueResult> GetBookingsDueAsync(BookingPaymentDueCommand command, CancellationToken cancellationToken = default);
    Task<RefundDueResult> GetRefundsDueAsync(RefundDueCommand command, CancellationToken cancellationToken = default);
    Task<ProcessRefundResult?> ProcessRefundAsync(ProcessRefundCommand command, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BookingRefundHistoryRecord>> GetBookingRefundsAsync(Guid bookingId, CancellationToken cancellationToken = default);
    Task<HotelPaymentHistoryResult> GetPaymentHistoryAsync(PaymentHistoryCommand command, CancellationToken cancellationToken = default);
}

public sealed class BookingPaymentSummaryRecord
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
    public byte[] RowVersion { get; set; } = [];
}

public sealed class CollectPaymentCommand
{
    public Guid BookingId { get; set; }
    public Guid ActorId { get; set; }
    public byte[] RowVersion { get; set; } = [];
    public string PaymentType { get; set; } = string.Empty;
    public int PaymentMethodId { get; set; }
    public string PaymentMode { get; set; } = string.Empty;
    public decimal PaymentAmount { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public string LanguageCode { get; set; } = "en-IN";
    public string? TransactionReference { get; set; }
    public string? GatewayTransactionId { get; set; }
    public DateTime PaidOnUtc { get; set; }
    public string? Remarks { get; set; }
    public string? IdempotencyKey { get; set; }
}

public sealed class CollectPaymentResult
{
    public bool Conflict { get; set; }
    public string? Message { get; set; }
    public bool Replayed { get; set; }
    public Guid PaymentId { get; set; }
    public string ReceiptNumber { get; set; } = string.Empty;
    public string BookingNumber { get; set; } = string.Empty;
    public string LanguageCode { get; set; } = "en-IN";
    public decimal PaidAmount { get; set; }
    public decimal BalanceAmount { get; set; }
    public decimal RefundDueAmount { get; set; }
    public string PaymentStatus { get; set; } = string.Empty;
    public byte[] RowVersion { get; set; } = [];
}

public class BookingPaymentHistoryRecord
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

public sealed class PaymentReceiptRecord : BookingPaymentHistoryRecord
{
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public string GuestName { get; set; } = string.Empty;
    public string HotelName { get; set; } = string.Empty;
}

public class BookingPaymentDueCommand
{
    public Guid HotelId { get; set; }
    public string? BookingStatus { get; set; }
    public string? PaymentStatus { get; set; }
    public DateOnly? CheckInFrom { get; set; }
    public DateOnly? CheckInTo { get; set; }
    public string? Search { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 25;
}

public sealed class BookingPaymentDueResult
{
    public IReadOnlyList<BookingPaymentDueRecord> Items { get; set; } = Array.Empty<BookingPaymentDueRecord>();
    public int TotalCount { get; set; }
}

public sealed class BookingPaymentDueRecord
{
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public string GuestName { get; set; } = string.Empty;
    public string? EmailAddress { get; set; }
    public string? MobileNumber { get; set; }
    public DateOnly CheckInDate { get; set; }
    public DateOnly CheckoutDate { get; set; }
    public decimal GrandTotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal BalanceAmount { get; set; }
    public string BookingStatus { get; set; } = string.Empty;
    public string PaymentStatus { get; set; } = string.Empty;
    public byte[] RowVersion { get; set; } = [];
}

public sealed class RefundDueCommand : BookingPaymentDueCommand
{
    public DateOnly? CancellationFrom { get; set; }
    public DateOnly? CancellationTo { get; set; }
    public DateOnly? NoShowFrom { get; set; }
    public DateOnly? NoShowTo { get; set; }
}

public sealed class RefundDueResult
{
    public IReadOnlyList<RefundDueRecord> Items { get; set; } = Array.Empty<RefundDueRecord>();
    public int TotalCount { get; set; }
}

public sealed class RefundDueRecord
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
    public byte[] RowVersion { get; set; } = [];
}

public sealed class ProcessRefundCommand
{
    public Guid BookingId { get; set; }
    public Guid ActorId { get; set; }
    public byte[] RowVersion { get; set; } = [];
    public int RefundMethodId { get; set; }
    public string PaymentMode { get; set; } = string.Empty;
    public decimal RefundAmount { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public string? TransactionReference { get; set; }
    public string? GatewayTransactionId { get; set; }
    public string? Remarks { get; set; }
    public string? IdempotencyKey { get; set; }
}

public sealed class ProcessRefundResult
{
    public bool Conflict { get; set; }
    public string? Message { get; set; }
    public bool Replayed { get; set; }
    public Guid PaymentId { get; set; }
    public string RefundReceiptNumber { get; set; } = string.Empty;
    public string BookingNumber { get; set; } = string.Empty;
    public decimal RefundDueAmount { get; set; }
    public string PaymentStatus { get; set; } = string.Empty;
    public byte[] RowVersion { get; set; } = [];
}

public sealed class BookingRefundHistoryRecord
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

public sealed class PaymentHistoryCommand : BookingPaymentDueCommand
{
    public DateOnly? DateFrom { get; set; }
    public DateOnly? DateTo { get; set; }
    public string? PaymentType { get; set; }
    public int? PaymentMethodId { get; set; }
    public string? PaymentDirection { get; set; }
    public string? BookingNumber { get; set; }
    public string? GuestName { get; set; }
    public string? MobileNumber { get; set; }
    public string? ReceiptNumber { get; set; }
    public string? TransactionReference { get; set; }
}

public sealed class HotelPaymentHistoryResult
{
    public IReadOnlyList<HotelPaymentHistoryRecord> Items { get; set; } = Array.Empty<HotelPaymentHistoryRecord>();
    public int TotalCount { get; set; }
}

public sealed class HotelPaymentHistoryRecord : BookingPaymentHistoryRecord
{
    public string BookingNumber { get; set; } = string.Empty;
    public string GuestName { get; set; } = string.Empty;
}
