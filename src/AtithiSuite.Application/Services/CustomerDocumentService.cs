using AtithiSuite.Application.DTOs.Customer;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Services;

public interface ICustomerDocumentService
{
    Task<CustomerDocumentDto> GetVoucherAsync(Guid bookingId, Guid actorUserId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CustomerInvoiceDto>> GetInvoicesAsync(Guid bookingId, Guid actorUserId, CancellationToken cancellationToken = default);
    Task<CustomerInvoiceDto> GetInvoiceAsync(Guid invoiceId, Guid actorUserId, CancellationToken cancellationToken = default);
    Task<CustomerInvoiceDto> GetInvoiceDownloadAsync(Guid invoiceId, Guid actorUserId, CancellationToken cancellationToken = default);
    Task<CustomerReceiptDto> GetReceiptAsync(Guid paymentId, Guid actorUserId, CancellationToken cancellationToken = default);
    Task<CustomerReceiptDto> GetReceiptDownloadAsync(Guid paymentId, Guid actorUserId, CancellationToken cancellationToken = default);
    Task<CustomerIdProofUploadResponse> UploadIdProofAsync(CustomerIdProofUploadCommand command, Guid actorUserId, CancellationToken cancellationToken = default);
}

public sealed class CustomerDocumentService : ICustomerDocumentService
{
    private static readonly HashSet<string> AllowedContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "application/pdf",
        "image/jpeg",
        "image/png"
    };
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf",
        ".jpg",
        ".jpeg",
        ".png"
    };

    private readonly ICustomerDocumentRepository _repository;
    private readonly ICustomerIdentityScopeService _scopeService;
    private readonly IFileAssetService? _fileAssets;

    public CustomerDocumentService(ICustomerDocumentRepository repository, ICustomerIdentityScopeService scopeService, IFileAssetService? fileAssets = null)
    {
        _repository = repository;
        _scopeService = scopeService;
        _fileAssets = fileAssets;
    }

    public async Task<CustomerDocumentDto> GetVoucherAsync(Guid bookingId, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        if (bookingId == Guid.Empty) throw Validation("bookingId", "Booking id is required.");
        var scope = await _scopeService.ResolveAsync(actorUserId, cancellationToken);
        var voucher = await _repository.GetVoucherAsync(bookingId, scope, cancellationToken);
        return voucher is null
            ? throw new CustomerApiNotFoundException("Voucher was not found.")
            : new CustomerDocumentDto
            {
                BookingId = voucher.BookingId,
                DocumentType = "Voucher",
                DisplayName = voucher.DisplayName,
                Status = voucher.Status,
                DownloadUrl = $"/api/v1/customer/bookings/{voucher.BookingId}/voucher"
            };
    }

    public async Task<IReadOnlyList<CustomerInvoiceDto>> GetInvoicesAsync(Guid bookingId, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        if (bookingId == Guid.Empty) throw Validation("bookingId", "Booking id is required.");
        var scope = await _scopeService.ResolveAsync(actorUserId, cancellationToken);
        var invoices = await _repository.GetInvoicesAsync(bookingId, scope, cancellationToken);
        return invoices.Select(Map).ToList();
    }

    public async Task<CustomerInvoiceDto> GetInvoiceAsync(Guid invoiceId, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        if (invoiceId == Guid.Empty) throw Validation("invoiceId", "Invoice id is required.");
        var scope = await _scopeService.ResolveAsync(actorUserId, cancellationToken);
        var invoice = await _repository.GetInvoiceAsync(invoiceId, scope, cancellationToken);
        return invoice is null ? throw new CustomerApiNotFoundException("Invoice was not found.") : Map(invoice);
    }

    public async Task<CustomerInvoiceDto> GetInvoiceDownloadAsync(Guid invoiceId, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        var invoice = await GetInvoiceAsync(invoiceId, actorUserId, cancellationToken);
        invoice.DownloadUrl = _fileAssets?.BuildSecureDownloadUrl(invoiceId, "Invoice") ?? $"/api/v1/customer/invoices/{invoiceId}/download";
        return invoice;
    }

    public async Task<CustomerReceiptDto> GetReceiptAsync(Guid paymentId, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        if (paymentId == Guid.Empty) throw Validation("paymentId", "Payment id is required.");
        var scope = await _scopeService.ResolveAsync(actorUserId, cancellationToken);
        var receipt = await _repository.GetReceiptAsync(paymentId, scope, cancellationToken);
        return receipt is null ? throw new CustomerApiNotFoundException("Receipt was not found.") : Map(receipt);
    }

    public async Task<CustomerReceiptDto> GetReceiptDownloadAsync(Guid paymentId, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        var receipt = await GetReceiptAsync(paymentId, actorUserId, cancellationToken);
        receipt.DownloadUrl = _fileAssets?.BuildSecureDownloadUrl(paymentId, "Receipt");
        return receipt;
    }

    public async Task<CustomerIdProofUploadResponse> UploadIdProofAsync(CustomerIdProofUploadCommand command, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        var errors = new Dictionary<string, string[]>();
        if (command.BookingId == Guid.Empty) errors["bookingId"] = ["Booking id is required."];
        if (command.DocumentTypeId <= 0) errors["documentTypeId"] = ["Document type is required."];
        if (string.IsNullOrWhiteSpace(command.DocumentNumber)) errors["documentNumber"] = ["Document number is required."];
        if (string.IsNullOrWhiteSpace(command.FileName)) errors["file"] = ["File is required."];
        if (!string.IsNullOrWhiteSpace(command.FileName) && !AllowedExtensions.Contains(Path.GetExtension(command.FileName))) errors["file"] = ["Only PDF, JPEG, and PNG file extensions are supported."];
        if (string.IsNullOrWhiteSpace(command.ContentType) || !AllowedContentTypes.Contains(command.ContentType)) errors["file"] = ["Only PDF, JPEG, and PNG files are supported."];
        if (command.FileSizeInBytes <= 0) errors["file"] = ["File is required."];
        if (command.FileSizeInBytes > command.MaxFileSizeBytes) errors["file"] = [$"File size must be {command.MaxFileSizeBytes} bytes or less."];
        if (!command.FileSignatureMatchesContentType) errors["file"] = ["File content does not match the declared type."];
        var policy = _fileAssets?.ValidateUpload("GuestIdProof", command.FileName ?? string.Empty, command.ContentType, command.FileSizeInBytes);
        if (policy is { IsAllowed: false }) errors["file"] = [policy.Message ?? "File upload is not allowed."];
        if (errors.Count > 0) throw new CustomerApiValidationException("ID proof upload is invalid.", errors);

        var scope = await _scopeService.ResolveAsync(actorUserId, cancellationToken);
        var record = await _repository.AddIdProofAsync(new CustomerGuestDocumentCommand
        {
            BookingId = command.BookingId,
            ActorUserId = actorUserId,
            DocumentTypeId = command.DocumentTypeId,
            DocumentNumber = command.DocumentNumber.Trim(),
            IssuingCountry = Normalize(command.IssuingCountry),
            FileName = Normalize(command.FileName),
            FileStoragePath = Normalize(command.FileStoragePath),
            FileUrl = Normalize(command.FileUrl),
            ContentType = command.ContentType,
            FileSizeInBytes = command.FileSizeInBytes
        }, scope, cancellationToken);

        return new CustomerIdProofUploadResponse
        {
            DocumentId = record.DocumentId,
            BookingId = record.BookingId,
            DocumentType = record.DocumentType,
            DisplayName = $"{record.DocumentType} ending {record.MaskedDocumentNumber[^Math.Min(4, record.MaskedDocumentNumber.Length)..]}",
            Status = record.Status,
            UploadedOnUtc = record.UploadedOnUtc
        };
    }

    private static CustomerInvoiceDto Map(CustomerInvoiceRecord record) => new()
    {
        InvoiceId = record.InvoiceId,
        BookingId = record.BookingId,
        InvoiceNumber = record.InvoiceNumber,
        InvoiceDateUtc = record.InvoiceDateUtc,
        CurrencyCode = record.CurrencyCode,
        GrandTotalAmount = record.GrandTotalAmount,
        PaidAmount = record.PaidAmount,
        BalanceAmount = record.BalanceAmount,
        InvoiceStatus = record.InvoiceStatus,
        DownloadUrl = $"/api/v1/customer/invoices/{record.InvoiceId}/download"
    };

    private static CustomerReceiptDto Map(CustomerReceiptRecord record) => new()
    {
        PaymentId = record.PaymentId,
        BookingId = record.BookingId,
        BookingNumber = record.BookingNumber,
        ReceiptNumber = record.ReceiptNumber,
        Amount = record.Amount,
        CurrencyCode = record.CurrencyCode,
        PaymentStatus = record.PaymentStatus,
        PaidOnUtc = record.PaidOnUtc
    };

    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static CustomerApiValidationException Validation(string field, string message) =>
        new("Request is invalid.", new Dictionary<string, string[]> { [field] = [message] });
}

public sealed class CustomerIdProofUploadCommand
{
    public Guid BookingId { get; set; }
    public int DocumentTypeId { get; set; }
    public string DocumentNumber { get; set; } = string.Empty;
    public string? IssuingCountry { get; set; }
    public string? FileName { get; set; }
    public string? FileUrl { get; set; }
    public string? FileStoragePath { get; set; }
    public string? ContentType { get; set; }
    public long FileSizeInBytes { get; set; }
    public long MaxFileSizeBytes { get; set; } = 5 * 1024 * 1024;
    public bool FileSignatureMatchesContentType { get; set; } = true;
}
