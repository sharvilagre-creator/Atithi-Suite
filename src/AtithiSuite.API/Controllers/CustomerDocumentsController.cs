using System.Security.Claims;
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
    [EnableRateLimiting("SearchPolicy")]
    [ProducesResponseType(typeof(CustomerDocumentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Voucher(Guid bookingId, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.GetVoucherAsync(bookingId, CurrentUserId(), cancellationToken));
        }
        catch (CustomerApiNotFoundException ex)
        {
            return NotFound(new CustomerApiErrorResponse { Message = ex.Message });
        }
    }

    [HttpGet("bookings/{bookingId:guid}/invoices")]
    [EnableRateLimiting("SearchPolicy")]
    [ProducesResponseType(typeof(IReadOnlyList<CustomerInvoiceDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Invoices(Guid bookingId, CancellationToken cancellationToken) =>
        Ok(await _service.GetInvoicesAsync(bookingId, CurrentUserId(), cancellationToken));

    [HttpGet("invoices/{invoiceId:guid}")]
    [EnableRateLimiting("SearchPolicy")]
    [ProducesResponseType(typeof(CustomerInvoiceDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Invoice(Guid invoiceId, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.GetInvoiceAsync(invoiceId, CurrentUserId(), cancellationToken));
        }
        catch (CustomerApiNotFoundException ex)
        {
            return NotFound(new CustomerApiErrorResponse { Message = ex.Message });
        }
    }

    [HttpGet("invoices/{invoiceId:guid}/download")]
    [EnableRateLimiting("SearchPolicy")]
    [ProducesResponseType(typeof(CustomerInvoiceDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> InvoiceDownload(Guid invoiceId, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.GetInvoiceDownloadAsync(invoiceId, CurrentUserId(), cancellationToken));
        }
        catch (CustomerApiNotFoundException ex)
        {
            return NotFound(new CustomerApiErrorResponse { Message = ex.Message });
        }
    }

    [HttpGet("payments/{paymentId:guid}/receipt")]
    [EnableRateLimiting("SearchPolicy")]
    [ProducesResponseType(typeof(CustomerReceiptDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Receipt(Guid paymentId, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.GetReceiptAsync(paymentId, CurrentUserId(), cancellationToken));
        }
        catch (CustomerApiNotFoundException ex)
        {
            return NotFound(new CustomerApiErrorResponse { Message = ex.Message });
        }
    }

    [HttpGet("payments/{paymentId:guid}/receipt/download")]
    [EnableRateLimiting("SearchPolicy")]
    [ProducesResponseType(typeof(CustomerReceiptDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ReceiptDownload(Guid paymentId, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.GetReceiptDownloadAsync(paymentId, CurrentUserId(), cancellationToken));
        }
        catch (CustomerApiNotFoundException ex)
        {
            return NotFound(new CustomerApiErrorResponse { Message = ex.Message });
        }
    }

    [HttpPost("bookings/{bookingId:guid}/id-proof")]
    [EnableRateLimiting("BookingPolicy")]
    [RequestSizeLimit(5 * 1024 * 1024)]
    [ProducesResponseType(typeof(CustomerIdProofUploadResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status413PayloadTooLarge)]
    [ProducesResponseType(StatusCodes.Status415UnsupportedMediaType)]
    public async Task<IActionResult> UploadIdProof(
        Guid bookingId,
        [FromForm] int documentTypeId,
        [FromForm] string documentNumber,
        [FromForm] string? issuingCountry,
        [FromForm] IFormFile? file,
        CancellationToken cancellationToken)
    {
        var maxBytes = _configuration.GetValue<long?>("CustomerApi:MaxIdProofUploadBytes") ?? 5 * 1024 * 1024;
        try
        {
            var response = await _service.UploadIdProofAsync(new CustomerIdProofUploadCommand
            {
                BookingId = bookingId,
                DocumentTypeId = documentTypeId,
                DocumentNumber = documentNumber,
                IssuingCountry = issuingCountry,
                FileName = file?.FileName,
                ContentType = file?.ContentType,
                FileSizeInBytes = file?.Length ?? 0,
                MaxFileSizeBytes = maxBytes
            }, CurrentUserId(), cancellationToken);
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
    }

    private Guid CurrentUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(value, out var userId) ? userId : Guid.Empty;
    }
}
