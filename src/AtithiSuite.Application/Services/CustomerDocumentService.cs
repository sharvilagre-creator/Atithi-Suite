using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AtithiSuite.Application.DTOs.Customer;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Services;

public interface ICustomerDocumentService
{
    Task<CustomerDocumentDto> GetVoucherAsync(Guid bookingId, Guid actorUserId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CustomerDocumentDto>> GetDocumentsAsync(Guid bookingId, Guid actorUserId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CustomerInvoiceDto>> GetInvoicesAsync(Guid bookingId, Guid actorUserId, CancellationToken cancellationToken = default);
    Task<CustomerInvoiceDto> GetLatestInvoiceForBookingAsync(Guid bookingId, Guid actorUserId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CustomerReceiptDto>> GetReceiptsAsync(Guid bookingId, Guid actorUserId, CancellationToken cancellationToken = default);
    Task<CustomerInvoiceDto> GetInvoiceAsync(Guid invoiceId, Guid actorUserId, CancellationToken cancellationToken = default);
    Task<CustomerInvoiceDto> GetInvoiceDownloadAsync(Guid invoiceId, Guid actorUserId, CancellationToken cancellationToken = default);
    Task<CustomerReceiptDto> GetReceiptAsync(Guid paymentId, Guid actorUserId, CancellationToken cancellationToken = default);
    Task<CustomerReceiptDto> GetReceiptDownloadAsync(Guid paymentId, Guid actorUserId, CancellationToken cancellationToken = default);
    Task<CustomerIdProofUploadResponse> UploadIdProofAsync(CustomerIdProofUploadCommand command, Guid actorUserId, CancellationToken cancellationToken = default);
    Task<CustomerIdProofUploadResponse> UploadDocumentAsync(CustomerIdProofUploadCommand command, Guid actorUserId, CancellationToken cancellationToken = default);
    Task DeleteDocumentAsync(Guid bookingId, Guid documentId, Guid actorUserId, CancellationToken cancellationToken = default);
}

public sealed class CustomerDocumentService : ICustomerDocumentService
{
    private const int IdempotencyLockMinutes = 5;
    private static readonly JsonSerializerOptions IdempotencyJsonOptions = new(JsonSerializerDefaults.Web);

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
    private static readonly HashSet<string> UploadAllowedStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Draft",
        "Hold",
        "PendingPayment",
        "Confirmed"
    };

    private readonly ICustomerDocumentRepository _repository;
    private readonly ICustomerIdentityScopeService _scopeService;
    private readonly IFileAssetService? _fileAssets;
    private readonly IProductionReadinessRepository? _idempotencyRepository;

    public CustomerDocumentService(
        ICustomerDocumentRepository repository,
        ICustomerIdentityScopeService scopeService,
        IFileAssetService? fileAssets = null,
        IProductionReadinessRepository? idempotencyRepository = null)
    {
        _repository = repository;
        _scopeService = scopeService;
        _fileAssets = fileAssets;
        _idempotencyRepository = idempotencyRepository;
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

    public async Task<IReadOnlyList<CustomerDocumentDto>> GetDocumentsAsync(Guid bookingId, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        if (bookingId == Guid.Empty) throw Validation("bookingId", "Booking id is required.");
        var scope = await _scopeService.ResolveAsync(actorUserId, cancellationToken);
        var documents = new List<CustomerDocumentDto> { await GetVoucherAsync(bookingId, actorUserId, cancellationToken) };
        documents.AddRange((await _repository.GetDocumentsAsync(bookingId, scope, cancellationToken)).Select(Map));
        documents.AddRange((await _repository.GetInvoicesAsync(bookingId, scope, cancellationToken)).Select(invoice => new CustomerDocumentDto
        {
            DocumentId = invoice.InvoiceId,
            BookingId = invoice.BookingId,
            DocumentType = "Invoice",
            DisplayName = $"Invoice {invoice.InvoiceNumber}",
            Status = invoice.InvoiceStatus,
            DownloadUrl = $"/api/v1/customer/invoices/{invoice.InvoiceId}/download",
            UploadedOnUtc = invoice.InvoiceDateUtc
        }));
        documents.AddRange((await _repository.GetReceiptsAsync(bookingId, scope, cancellationToken)).Select(receipt => new CustomerDocumentDto
        {
            DocumentId = receipt.PaymentId,
            BookingId = receipt.BookingId,
            DocumentType = "Receipt",
            DisplayName = string.IsNullOrWhiteSpace(receipt.ReceiptNumber) ? "Payment receipt" : $"Receipt {receipt.ReceiptNumber}",
            Status = receipt.PaymentStatus,
            DownloadUrl = $"/api/v1/customer/payments/{receipt.PaymentId}/receipt/download",
            UploadedOnUtc = receipt.PaidOnUtc
        }));
        return documents;
    }

    public async Task<IReadOnlyList<CustomerInvoiceDto>> GetInvoicesAsync(Guid bookingId, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        if (bookingId == Guid.Empty) throw Validation("bookingId", "Booking id is required.");
        var scope = await _scopeService.ResolveAsync(actorUserId, cancellationToken);
        var invoices = await _repository.GetInvoicesAsync(bookingId, scope, cancellationToken);
        return invoices.Select(Map).ToList();
    }

    public async Task<CustomerInvoiceDto> GetLatestInvoiceForBookingAsync(Guid bookingId, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        if (bookingId == Guid.Empty) throw Validation("bookingId", "Booking id is required.");
        var scope = await _scopeService.ResolveAsync(actorUserId, cancellationToken);
        var invoice = await _repository.GetLatestInvoiceForBookingAsync(bookingId, scope, cancellationToken);
        return invoice is null ? throw new CustomerApiNotFoundException("Invoice was not found.") : Map(invoice);
    }

    public async Task<IReadOnlyList<CustomerReceiptDto>> GetReceiptsAsync(Guid bookingId, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        if (bookingId == Guid.Empty) throw Validation("bookingId", "Booking id is required.");
        var scope = await _scopeService.ResolveAsync(actorUserId, cancellationToken);
        var receipts = await _repository.GetReceiptsAsync(bookingId, scope, cancellationToken);
        return receipts.Select(Map).ToList();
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
        receipt.DownloadUrl = _fileAssets?.BuildSecureDownloadUrl(paymentId, "Receipt") ?? $"/api/v1/customer/payments/{paymentId}/receipt/download";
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
        if (AllowedContentTypes.Contains(command.ContentType ?? string.Empty) && !command.FileSignatureMatchesContentType)
        {
            errors["file"] = ["File content does not match the declared type."];
        }
        var policy = _fileAssets?.ValidateUpload("GuestIdProof", command.FileName ?? string.Empty, command.ContentType, command.FileSizeInBytes);
        if (policy is { IsAllowed: false }) errors["file"] = [policy.Message ?? "File upload is not allowed."];
        if (policy is { IsAllowed: true } && !policy.Visibility.Equals("Private", StringComparison.OrdinalIgnoreCase))
        {
            errors["file"] = ["ID proof files must use private storage."];
        }
        if (errors.Count > 0) throw new CustomerApiValidationException("ID proof upload is invalid.", errors);

        var scope = await _scopeService.ResolveAsync(actorUserId, cancellationToken);
        var booking = await _repository.GetDocumentBookingAsync(command.BookingId, scope, cancellationToken);
        if (booking is null) throw new CustomerApiNotFoundException("Booking was not found.");
        if (!UploadAllowedStatuses.Contains(booking.BookingStatus))
        {
            throw new CustomerApiConflictException("Documents cannot be uploaded for this booking status.", new Dictionary<string, string[]>
            {
                ["bookingStatus"] = ["Booking status does not allow document upload."]
            });
        }

        async Task<CustomerIdProofUploadResponse> ExecuteAsync()
        {
            var record = await _repository.AddIdProofAsync(new CustomerGuestDocumentCommand
            {
                BookingId = command.BookingId,
                ActorUserId = actorUserId,
                DocumentTypeId = command.DocumentTypeId,
                DocumentNumber = command.DocumentNumber.Trim(),
                IssuingCountry = Normalize(command.IssuingCountry),
                FileName = Normalize(command.FileName),
                FileStoragePath = Normalize(command.FileStoragePath) ?? BuildPrivateStoragePath(command),
                FileUrl = null,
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

        try
        {
            return await RunIdempotentAsync(
                BuildCustomerIdempotencyScope(actorUserId, $"booking-{command.BookingId:N}-document-upload"),
                command.IdempotencyKey,
                booking.HotelId,
                new
                {
                    command.BookingId,
                    command.DocumentTypeId,
                    DocumentNumber = command.DocumentNumber.Trim(),
                    command.IssuingCountry,
                    command.FileName,
                    command.ContentType,
                    command.FileSizeInBytes
                },
                ExecuteAsync,
                cancellationToken);
        }
        catch (InvalidOperationException)
        {
            throw new CustomerApiNotFoundException("Booking was not found.");
        }
    }

    public Task<CustomerIdProofUploadResponse> UploadDocumentAsync(CustomerIdProofUploadCommand command, Guid actorUserId, CancellationToken cancellationToken = default) =>
        UploadIdProofAsync(command, actorUserId, cancellationToken);

    public async Task DeleteDocumentAsync(Guid bookingId, Guid documentId, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        if (bookingId == Guid.Empty) throw Validation("bookingId", "Booking id is required.");
        if (documentId == Guid.Empty) throw Validation("documentId", "Document id is required.");
        var scope = await _scopeService.ResolveAsync(actorUserId, cancellationToken);
        var deleted = await _repository.DeleteDocumentAsync(bookingId, documentId, scope, actorUserId, cancellationToken);
        if (!deleted) throw new CustomerApiNotFoundException("Document was not found.");
    }

    private static CustomerDocumentDto Map(CustomerDocumentRecord record) => new()
    {
        DocumentId = record.DocumentId,
        BookingId = record.BookingId,
        DocumentType = record.DocumentType,
        DisplayName = record.DisplayName,
        Status = record.Status,
        DownloadUrl = record.DownloadUrl,
        UploadedOnUtc = record.UploadedOnUtc
    };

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
        PaidOnUtc = record.PaidOnUtc,
        DownloadUrl = $"/api/v1/customer/payments/{record.PaymentId}/receipt/download"
    };

    private async Task<T> RunIdempotentAsync<T>(
        string scope,
        string? idempotencyKey,
        Guid? hotelId,
        object request,
        Func<Task<T>> operation,
        CancellationToken cancellationToken)
    {
        var normalizedKey = NormalizeIdempotencyKey(idempotencyKey);
        if (normalizedKey is null || _idempotencyRepository is null)
        {
            return await operation();
        }

        var requestHash = ComputeRequestHash(scope, request);
        var record = await _idempotencyRepository.TryCreateIdempotencyRecordAsync(new IdempotencyRecord
        {
            Scope = scope,
            IdempotencyKey = normalizedKey,
            HotelId = hotelId,
            RequestHash = requestHash,
            LockedUntilUtc = DateTime.UtcNow.AddMinutes(IdempotencyLockMinutes)
        }, cancellationToken);

        if (record is null)
        {
            record = await _idempotencyRepository.GetIdempotencyRecordAsync(scope, normalizedKey, cancellationToken);
        }

        if (record is null)
        {
            throw new CustomerApiConflictException("Idempotency record could not be created.");
        }

        ValidateIdempotencyRecord(record, requestHash);
        if (!record.WasCreated)
        {
            return ReplayIdempotentResponse<T>(record);
        }

        var response = await operation();
        await _idempotencyRepository.CompleteIdempotencyRecordAsync(
            scope,
            normalizedKey,
            JsonSerializer.Serialize(response, IdempotencyJsonOptions),
            cancellationToken);
        return response;
    }

    private static void ValidateIdempotencyRecord(IdempotencyRecord record, string requestHash)
    {
        if (!string.IsNullOrWhiteSpace(record.RequestHash) &&
            !string.Equals(record.RequestHash, requestHash, StringComparison.Ordinal))
        {
            throw new CustomerApiConflictException("Idempotency key was reused with a different request.");
        }
    }

    private static T ReplayIdempotentResponse<T>(IdempotencyRecord record)
    {
        if (record.Status.Equals("Succeeded", StringComparison.OrdinalIgnoreCase) &&
            !string.IsNullOrWhiteSpace(record.ResponseJson))
        {
            var response = JsonSerializer.Deserialize<T>(record.ResponseJson, IdempotencyJsonOptions);
            return response is null
                ? throw new CustomerApiConflictException("Idempotent replay response was unavailable.")
                : response;
        }

        if (record.Status.Equals("Processing", StringComparison.OrdinalIgnoreCase))
        {
            throw new CustomerApiConflictException("Idempotency key is already processing.");
        }

        throw new CustomerApiConflictException("Idempotency key cannot be replayed.");
    }

    private static string? NormalizeIdempotencyKey(string? value)
    {
        var key = Normalize(value);
        if (key is null) return null;
        if (key.Length > 200 || key.Any(char.IsControl))
        {
            throw Validation("idempotencyKey", "Idempotency key must be 200 printable characters or less.");
        }

        return key;
    }

    private static string ComputeRequestHash(string scope, object request)
    {
        var payload = JsonSerializer.Serialize(new { Scope = scope, Request = request }, IdempotencyJsonOptions);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(payload)));
    }

    private static string BuildCustomerIdempotencyScope(Guid actorUserId, string operation) =>
        $"customer:{actorUserId:N}:{operation}";

    private static string BuildPrivateStoragePath(CustomerIdProofUploadCommand command)
    {
        var extension = Path.GetExtension(command.FileName ?? string.Empty);
        extension = AllowedExtensions.Contains(extension) ? extension.ToLowerInvariant() : ".bin";
        return $"private/customer-documents/{command.BookingId:N}/{Guid.NewGuid():N}{extension}";
    }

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
    public string? IdempotencyKey { get; set; }
}
