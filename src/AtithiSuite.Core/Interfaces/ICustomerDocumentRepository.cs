namespace AtithiSuite.Core.Interfaces;

public interface ICustomerDocumentRepository
{
    Task<CustomerVoucherRecord?> GetVoucherAsync(Guid bookingId, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CustomerInvoiceRecord>> GetInvoicesAsync(Guid bookingId, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default);
    Task<CustomerInvoiceRecord?> GetInvoiceAsync(Guid invoiceId, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default);
    Task<CustomerReceiptRecord?> GetReceiptAsync(Guid paymentId, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default);
    Task<CustomerGuestDocumentRecord> AddIdProofAsync(CustomerGuestDocumentCommand command, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default);
}

public sealed class CustomerVoucherRecord
{
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public string DisplayName { get; set; } = "Booking voucher";
    public string Status { get; set; } = "Available";
}

public sealed class CustomerInvoiceRecord
{
    public Guid InvoiceId { get; set; }
    public Guid BookingId { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public DateTime InvoiceDateUtc { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public decimal GrandTotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal BalanceAmount { get; set; }
    public string InvoiceStatus { get; set; } = string.Empty;
}

public sealed class CustomerReceiptRecord
{
    public Guid PaymentId { get; set; }
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public string? ReceiptNumber { get; set; }
    public decimal Amount { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public string PaymentStatus { get; set; } = string.Empty;
    public DateTime? PaidOnUtc { get; set; }
}

public sealed class CustomerGuestDocumentCommand
{
    public Guid BookingId { get; set; }
    public Guid ActorUserId { get; set; }
    public int DocumentTypeId { get; set; }
    public string DocumentNumber { get; set; } = string.Empty;
    public string? IssuingCountry { get; set; }
    public string? FileName { get; set; }
    public string? FileUrl { get; set; }
    public string? FileStoragePath { get; set; }
    public string? ContentType { get; set; }
    public long FileSizeInBytes { get; set; }
}

public sealed class CustomerGuestDocumentRecord
{
    public Guid DocumentId { get; set; }
    public Guid BookingId { get; set; }
    public string DocumentType { get; set; } = "IdProof";
    public string MaskedDocumentNumber { get; set; } = string.Empty;
    public string Status { get; set; } = "PendingVerification";
    public DateTime UploadedOnUtc { get; set; }
}
