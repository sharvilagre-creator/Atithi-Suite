namespace AtithiSuite.Core.Interfaces;

public interface ICustomerDocumentRepository
{
    Task<CustomerDocumentBookingRecord?> GetDocumentBookingAsync(Guid bookingId, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default) =>
        Task.FromResult<CustomerDocumentBookingRecord?>(null);
    Task<CustomerVoucherRecord?> GetVoucherAsync(Guid bookingId, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CustomerDocumentRecord>> GetDocumentsAsync(Guid bookingId, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<CustomerDocumentRecord>>(Array.Empty<CustomerDocumentRecord>());
    Task<IReadOnlyList<CustomerInvoiceRecord>> GetInvoicesAsync(Guid bookingId, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default);
    Task<CustomerInvoiceRecord?> GetLatestInvoiceForBookingAsync(Guid bookingId, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default) =>
        Task.FromResult<CustomerInvoiceRecord?>(null);
    Task<CustomerInvoiceRecord?> GetInvoiceAsync(Guid invoiceId, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CustomerReceiptRecord>> GetReceiptsAsync(Guid bookingId, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<CustomerReceiptRecord>>(Array.Empty<CustomerReceiptRecord>());
    Task<CustomerReceiptRecord?> GetReceiptAsync(Guid paymentId, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default);
    Task<CustomerGuestDocumentRecord> AddIdProofAsync(CustomerGuestDocumentCommand command, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default);
    Task<bool> DeleteDocumentAsync(Guid bookingId, Guid documentId, CustomerIdentityScopeRecord scope, Guid actorUserId, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);
}

public sealed class CustomerDocumentBookingRecord
{
    public Guid BookingId { get; set; }
    public Guid HotelId { get; set; }
    public Guid? CustomerId { get; set; }
    public Guid? PrimaryGuestId { get; set; }
    public string BookingStatus { get; set; } = string.Empty;
    public DateOnly CheckInDate { get; set; }
    public DateOnly CheckoutDate { get; set; }
}

public sealed class CustomerVoucherRecord
{
    public Guid BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public string DisplayName { get; set; } = "Booking voucher";
    public string Status { get; set; } = "Available";
}

public sealed class CustomerDocumentRecord
{
    public Guid DocumentId { get; set; }
    public Guid BookingId { get; set; }
    public string DocumentType { get; set; } = "IdProof";
    public string DisplayName { get; set; } = string.Empty;
    public string Status { get; set; } = "PendingVerification";
    public DateTime? UploadedOnUtc { get; set; }
    public string? DownloadUrl { get; set; }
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
