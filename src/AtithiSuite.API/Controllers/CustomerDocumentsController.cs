using System.Security.Claims;
using AtithiSuite.API.Auth;
using AtithiSuite.Application.DTOs.Customer;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/v1/customer")]
[Authorize(Policy = "customer.self-service")]
public sealed class CustomerDocumentsController : ControllerBase
{
    private readonly ICustomerDocumentService _service;
    private readonly IConfiguration _configuration;

    public CustomerDocumentsController(ICustomerDocumentService service, IConfiguration configuration)
    {
        _service = service;
        _configuration = configuration;
    }

    [HttpGet("bookings/{bookingId:guid}/voucher")]
    [EnableRateLimiting(ProductionRatePolicies.CustomerApi)]
    [ProducesResponseType(typeof(CustomerDocumentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Voucher(Guid bookingId, CancellationToken cancellationToken)
    {
        try
        {
            ApplyPrivateDocumentCacheHeaders();
            return Ok(await _service.GetVoucherAsync(bookingId, CurrentUserId(), cancellationToken));
        }
        catch (CustomerApiNotFoundException ex)
        {
            return NotFound(new CustomerApiErrorResponse { Message = ex.Message });
        }
    }

    [HttpGet("bookings/{bookingId:guid}/documents")]
    [EnableRateLimiting(ProductionRatePolicies.CustomerApi)]
    [ProducesResponseType(typeof(IReadOnlyList<CustomerDocumentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Documents(Guid bookingId, CancellationToken cancellationToken)
    {
        try
        {
            ApplyPrivateDocumentCacheHeaders();
            return Ok(await _service.GetDocumentsAsync(bookingId, CurrentUserId(), cancellationToken));
        }
        catch (CustomerApiNotFoundException ex)
        {
            return NotFound(new CustomerApiErrorResponse { Message = ex.Message });
        }
    }

    [HttpPost("bookings/{bookingId:guid}/documents")]
    [EnableRateLimiting(ProductionRatePolicies.DocumentUpload)]
    [RequestSizeLimit(5 * 1024 * 1024)]
    [ProducesResponseType(typeof(CustomerIdProofUploadResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status413PayloadTooLarge)]
    [ProducesResponseType(StatusCodes.Status415UnsupportedMediaType)]
    public Task<IActionResult> UploadDocument(
        Guid bookingId,
        [FromForm] int? documentTypeId,
        [FromForm] string? documentType,
        [FromForm] string documentNumber,
        [FromForm] string? issuingCountry,
        [FromForm] IFormFile? file,
        CancellationToken cancellationToken,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey = null) =>
        UploadDocumentCore(bookingId, documentTypeId ?? (string.IsNullOrWhiteSpace(documentType) ? 0 : 1), documentNumber, issuingCountry, file, cancellationToken, useGenericEndpoint: true, idempotencyKey);

    [HttpDelete("bookings/{bookingId:guid}/documents/{documentId:guid}")]
    [EnableRateLimiting(ProductionRatePolicies.CustomerApi)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteDocument(Guid bookingId, Guid documentId, CancellationToken cancellationToken)
    {
        try
        {
            await _service.DeleteDocumentAsync(bookingId, documentId, CurrentUserId(), cancellationToken);
            return NoContent();
        }
        catch (CustomerApiNotFoundException ex)
        {
            return NotFound(new CustomerApiErrorResponse { Message = ex.Message });
        }
    }

    [HttpGet("bookings/{bookingId:guid}/invoices")]
    [EnableRateLimiting(ProductionRatePolicies.CustomerApi)]
    [ProducesResponseType(typeof(IReadOnlyList<CustomerInvoiceDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Invoices(Guid bookingId, CancellationToken cancellationToken)
    {
        ApplyPrivateDocumentCacheHeaders();
        return Ok(await _service.GetInvoicesAsync(bookingId, CurrentUserId(), cancellationToken));
    }

    [HttpGet("invoices/{invoiceId:guid}")]
    [EnableRateLimiting(ProductionRatePolicies.CustomerApi)]
    [ProducesResponseType(typeof(CustomerInvoiceDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Invoice(Guid invoiceId, CancellationToken cancellationToken)
    {
        try
        {
            ApplyPrivateDocumentCacheHeaders();
            return Ok(await _service.GetInvoiceAsync(invoiceId, CurrentUserId(), cancellationToken));
        }
        catch (CustomerApiNotFoundException ex)
        {
            return NotFound(new CustomerApiErrorResponse { Message = ex.Message });
        }
    }

    [HttpGet("bookings/{bookingId:guid}/invoice")]
    [EnableRateLimiting(ProductionRatePolicies.CustomerApi)]
    [ProducesResponseType(typeof(CustomerInvoiceDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> LatestInvoice(Guid bookingId, CancellationToken cancellationToken)
    {
        try
        {
            ApplyPrivateDocumentCacheHeaders();
            return Ok(await _service.GetLatestInvoiceForBookingAsync(bookingId, CurrentUserId(), cancellationToken));
        }
        catch (CustomerApiNotFoundException ex)
        {
            return NotFound(new CustomerApiErrorResponse { Message = ex.Message });
        }
    }

    [HttpGet("invoices/{invoiceId:guid}/download")]
    [EnableRateLimiting(ProductionRatePolicies.CustomerApi)]
    [ProducesResponseType(typeof(CustomerInvoiceDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> InvoiceDownload(Guid invoiceId, CancellationToken cancellationToken)
    {
        try
        {
            ApplyPrivateDocumentCacheHeaders();
            return Ok(await _service.GetInvoiceDownloadAsync(invoiceId, CurrentUserId(), cancellationToken));
        }
        catch (CustomerApiNotFoundException ex)
        {
            return NotFound(new CustomerApiErrorResponse { Message = ex.Message });
        }
    }

    [HttpGet("payments/{paymentId:guid}/receipt")]
    [EnableRateLimiting(ProductionRatePolicies.CustomerApi)]
    [ProducesResponseType(typeof(CustomerReceiptDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Receipt(Guid paymentId, CancellationToken cancellationToken)
    {
        try
        {
            ApplyPrivateDocumentCacheHeaders();
            return Ok(await _service.GetReceiptAsync(paymentId, CurrentUserId(), cancellationToken));
        }
        catch (CustomerApiNotFoundException ex)
        {
            return NotFound(new CustomerApiErrorResponse { Message = ex.Message });
        }
    }

    [HttpGet("bookings/{bookingId:guid}/receipts")]
    [EnableRateLimiting(ProductionRatePolicies.CustomerApi)]
    [ProducesResponseType(typeof(IReadOnlyList<CustomerReceiptDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Receipts(Guid bookingId, CancellationToken cancellationToken)
    {
        ApplyPrivateDocumentCacheHeaders();
        return Ok(await _service.GetReceiptsAsync(bookingId, CurrentUserId(), cancellationToken));
    }

    [HttpGet("payments/{paymentId:guid}/receipt/download")]
    [EnableRateLimiting(ProductionRatePolicies.CustomerApi)]
    [ProducesResponseType(typeof(CustomerReceiptDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ReceiptDownload(Guid paymentId, CancellationToken cancellationToken)
    {
        try
        {
            ApplyPrivateDocumentCacheHeaders();
            return Ok(await _service.GetReceiptDownloadAsync(paymentId, CurrentUserId(), cancellationToken));
        }
        catch (CustomerApiNotFoundException ex)
        {
            return NotFound(new CustomerApiErrorResponse { Message = ex.Message });
        }
    }

    [HttpPost("bookings/{bookingId:guid}/id-proof")]
    [EnableRateLimiting(ProductionRatePolicies.DocumentUpload)]
    [RequestSizeLimit(5 * 1024 * 1024)]
    [ProducesResponseType(typeof(CustomerIdProofUploadResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status413PayloadTooLarge)]
    [ProducesResponseType(StatusCodes.Status415UnsupportedMediaType)]
    public async Task<IActionResult> UploadIdProof(
        Guid bookingId,
        [FromForm] int documentTypeId,
        [FromForm] string documentNumber,
        [FromForm] string? issuingCountry,
        [FromForm] IFormFile? file,
        CancellationToken cancellationToken,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey = null)
        => await UploadDocumentCore(bookingId, documentTypeId, documentNumber, issuingCountry, file, cancellationToken, useGenericEndpoint: false, idempotencyKey);

    private async Task<IActionResult> UploadDocumentCore(
        Guid bookingId,
        int documentTypeId,
        string documentNumber,
        string? issuingCountry,
        IFormFile? file,
        CancellationToken cancellationToken,
        bool useGenericEndpoint,
        string? idempotencyKey)
    {
        var maxBytes = _configuration.GetValue<long?>("CustomerApi:MaxIdProofUploadBytes") ?? 5 * 1024 * 1024;
        try
        {
            var command = new CustomerIdProofUploadCommand
            {
                BookingId = bookingId,
                DocumentTypeId = documentTypeId,
                DocumentNumber = documentNumber,
                IssuingCountry = issuingCountry,
                FileName = file?.FileName,
                ContentType = file?.ContentType,
                FileSizeInBytes = file?.Length ?? 0,
                MaxFileSizeBytes = maxBytes,
                FileSignatureMatchesContentType = await FileSignatureMatchesContentTypeAsync(file, cancellationToken),
                IdempotencyKey = idempotencyKey?.Trim()
            };
            var response = useGenericEndpoint
                ? await _service.UploadDocumentAsync(command, CurrentUserId(), cancellationToken)
                : await _service.UploadIdProofAsync(command, CurrentUserId(), cancellationToken);
            return Ok(response);
        }
        catch (CustomerApiValidationException ex)
        {
            if (ex.Errors.TryGetValue("file", out var errors) && errors.Any(x => x.Contains("supported", StringComparison.OrdinalIgnoreCase)))
            {
                return StatusCode(StatusCodes.Status415UnsupportedMediaType, new CustomerApiErrorResponse { Message = ex.Message, Errors = ex.Errors });
            }

            if (ex.Errors.TryGetValue("file", out errors) && errors.Any(x => x.Contains("size", StringComparison.OrdinalIgnoreCase)))
            {
                return StatusCode(StatusCodes.Status413PayloadTooLarge, new CustomerApiErrorResponse { Message = ex.Message, Errors = ex.Errors });
            }

            return BadRequest(new CustomerApiErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
        catch (CustomerApiNotFoundException ex)
        {
            return NotFound(new CustomerApiErrorResponse { Message = ex.Message });
        }
        catch (CustomerApiConflictException ex)
        {
            return Conflict(new CustomerApiErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
    }

    private Guid CurrentUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(value, out var userId) ? userId : Guid.Empty;
    }

    private void ApplyPrivateDocumentCacheHeaders()
    {
        Response.Headers.CacheControl = "private, no-store, max-age=0";
        Response.Headers.Pragma = "no-cache";
        Response.Headers.Expires = "0";
    }

    private static async Task<bool> FileSignatureMatchesContentTypeAsync(IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0 || string.IsNullOrWhiteSpace(file.ContentType))
        {
            return true;
        }

        var buffer = new byte[Math.Min(file.ContentType.Equals("application/pdf", StringComparison.OrdinalIgnoreCase) ? 4 : 8, (int)Math.Min(file.Length, 8))];
        await using var stream = file.OpenReadStream();
        var read = await stream.ReadAsync(buffer, cancellationToken);

        return file.ContentType.ToLowerInvariant() switch
        {
            "application/pdf" => read >= 4 && buffer[0] == 0x25 && buffer[1] == 0x50 && buffer[2] == 0x44 && buffer[3] == 0x46,
            "image/jpeg" => read >= 3 && buffer[0] == 0xFF && buffer[1] == 0xD8 && buffer[2] == 0xFF,
            "image/png" => read >= 8 && buffer[0] == 0x89 && buffer[1] == 0x50 && buffer[2] == 0x4E && buffer[3] == 0x47 && buffer[4] == 0x0D && buffer[5] == 0x0A && buffer[6] == 0x1A && buffer[7] == 0x0A,
            _ => false
        };
    }
}
