using System.Security.Claims;
using AtithiSuite.API.Auth;
using AtithiSuite.Application.DTOs.Customer;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/v1/customer/bookings")]
[Authorize(Policy = "customer.self-service")]
public sealed class CustomerBookingsController : ControllerBase
{
    private readonly ICustomerBookingService _service;

    public CustomerBookingsController(ICustomerBookingService service) => _service = service;

    [HttpGet]
    [EnableRateLimiting(ProductionRatePolicies.CustomerApi)]
    [ProducesResponseType(typeof(CustomerPagedResult<CustomerBookingSummaryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> List([FromQuery] CustomerBookingListQuery query, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.ListBookingsAsync(query, CurrentUserId(), cancellationToken));
        }
        catch (CustomerApiValidationException ex)
        {
            return BadRequest(new CustomerApiErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
    }

    [HttpPost]
    [EnableRateLimiting(ProductionRatePolicies.CustomerApi)]
    [ProducesResponseType(typeof(CustomerBookingResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] CustomerBookingCreateRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var response = await _service.CreateBookingAsync(request, CurrentUserId(), cancellationToken);
            return CreatedAtAction(nameof(Get), new { bookingId = response.BookingId }, response);
        }
        catch (CustomerApiValidationException ex)
        {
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

    [HttpGet("{bookingId:guid}")]
    [EnableRateLimiting(ProductionRatePolicies.CustomerApi)]
    [ProducesResponseType(typeof(CustomerBookingDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(Guid bookingId, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.GetBookingAsync(bookingId, CurrentUserId(), cancellationToken));
        }
        catch (CustomerApiValidationException ex)
        {
            return BadRequest(new CustomerApiErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
        catch (CustomerApiNotFoundException ex)
        {
            return NotFound(new CustomerApiErrorResponse { Message = ex.Message });
        }
    }

    [HttpGet("by-reference/{bookingNumber}")]
    [EnableRateLimiting(ProductionRatePolicies.CustomerApi)]
    [ProducesResponseType(typeof(CustomerBookingDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByReference(string bookingNumber, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.GetBookingByReferenceAsync(bookingNumber, CurrentUserId(), cancellationToken));
        }
        catch (CustomerApiValidationException ex)
        {
            return BadRequest(new CustomerApiErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
        catch (CustomerApiNotFoundException ex)
        {
            return NotFound(new CustomerApiErrorResponse { Message = ex.Message });
        }
    }

    [HttpPost("{bookingId:guid}/cancellation-quote")]
    [EnableRateLimiting(ProductionRatePolicies.CustomerApi)]
    [ProducesResponseType(typeof(CustomerCancellationQuoteDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> QuoteCancellation(Guid bookingId, [FromBody] CustomerCancellationQuoteRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.QuoteCancellationAsync(bookingId, request, CurrentUserId(), cancellationToken));
        }
        catch (CustomerApiValidationException ex)
        {
            return BadRequest(new CustomerApiErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
        catch (CustomerApiNotFoundException ex)
        {
            return NotFound(new CustomerApiErrorResponse { Message = ex.Message });
        }
    }

    [HttpPost("{bookingId:guid}/cancel")]
    [EnableRateLimiting(ProductionRatePolicies.CustomerApi)]
    [ProducesResponseType(typeof(CustomerBookingDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Cancel(Guid bookingId, [FromBody] CustomerCancelBookingRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.CancelAsync(bookingId, request, CurrentUserId(), cancellationToken));
        }
        catch (CustomerApiValidationException ex)
        {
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

    [HttpPost("{bookingId:guid}/payments/initiate")]
    [EnableRateLimiting(ProductionRatePolicies.CustomerApi)]
    [ProducesResponseType(typeof(CustomerPaymentSessionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> InitiatePayment(Guid bookingId, [FromBody] CustomerPaymentInitiateRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.InitiatePaymentAsync(bookingId, request, CurrentUserId(), cancellationToken));
        }
        catch (CustomerApiValidationException ex)
        {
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

    [HttpPost("{bookingId:guid}/payments/confirm")]
    [EnableRateLimiting(ProductionRatePolicies.CustomerApi)]
    [ProducesResponseType(typeof(CustomerPaymentSessionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ConfirmPayment(Guid bookingId, [FromBody] CustomerPaymentConfirmRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.ConfirmPaymentAsync(bookingId, request, CurrentUserId(), cancellationToken));
        }
        catch (CustomerApiValidationException ex)
        {
            return BadRequest(new CustomerApiErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
        catch (CustomerApiNotFoundException ex)
        {
            return NotFound(new CustomerApiErrorResponse { Message = ex.Message });
        }
    }

    [HttpGet("{bookingId:guid}/payments")]
    [EnableRateLimiting(ProductionRatePolicies.CustomerApi)]
    [ProducesResponseType(typeof(IReadOnlyList<CustomerPaymentHistoryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Payments(Guid bookingId, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.GetPaymentHistoryAsync(bookingId, CurrentUserId(), cancellationToken));
        }
        catch (CustomerApiNotFoundException ex)
        {
            return NotFound(new CustomerApiErrorResponse { Message = ex.Message });
        }
    }

    private Guid CurrentUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(value, out var userId) ? userId : Guid.Empty;
    }
}
