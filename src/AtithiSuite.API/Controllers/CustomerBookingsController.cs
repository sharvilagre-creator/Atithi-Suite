using System.Security.Claims;
using AtithiSuite.API.Auth;
using AtithiSuite.Application.DTOs.Customer;
using AtithiSuite.Application.DTOs.Payments;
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
    public async Task<IActionResult> List([FromQuery] CustomerBookingListQuery query, CancellationToken cancellationToken)
    {
        try { return Ok(await _service.ListBookingsAsync(query, CurrentUserId(), cancellationToken)); }
        catch (Exception ex) when (IsCustomerHandled(ex)) { return CustomerError(ex); }
    }

    [HttpPost]
    [EnableRateLimiting(ProductionRatePolicies.CustomerApi)]
    [ProducesResponseType(typeof(CustomerBookingResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] CustomerBookingCreateRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var response = await _service.CreateBookingAsync(request, CurrentUserId(), cancellationToken);
            return CreatedAtAction(nameof(Get), new { bookingId = response.BookingId }, response);
        }
        catch (Exception ex) when (IsCustomerHandled(ex)) { return CustomerError(ex); }
    }

    [HttpPost("online")]
    [EnableRateLimiting(ProductionRatePolicies.CustomerApi)]
    [ProducesResponseType(typeof(CustomerBookingResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status409Conflict)]
    public Task<IActionResult> CreateOnline([FromBody] CustomerBookingCreateRequest request, CancellationToken cancellationToken)
    {
        request.PaymentOption = "PayNow";
        return Create(request, cancellationToken);
    }

    [HttpGet("{bookingId:guid}")]
    [EnableRateLimiting(ProductionRatePolicies.CustomerApi)]
    [ProducesResponseType(typeof(CustomerBookingDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(Guid bookingId, CancellationToken cancellationToken)
    {
        try { return Ok(await _service.GetBookingAsync(bookingId, CurrentUserId(), cancellationToken)); }
        catch (Exception ex) when (IsCustomerHandled(ex)) { return CustomerError(ex); }
    }

    [HttpGet("by-reference/{bookingNumber}")]
    [EnableRateLimiting(ProductionRatePolicies.CustomerApi)]
    [ProducesResponseType(typeof(CustomerBookingDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByReference(string bookingNumber, CancellationToken cancellationToken)
    {
        try { return Ok(await _service.GetBookingByReferenceAsync(bookingNumber, CurrentUserId(), cancellationToken)); }
        catch (Exception ex) when (IsCustomerHandled(ex)) { return CustomerError(ex); }
    }

    [HttpPost("{bookingId:guid}/cancellation-quote")]
    [EnableRateLimiting(ProductionRatePolicies.CustomerApi)]
    [ProducesResponseType(typeof(CustomerCancellationQuoteDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> QuoteCancellation(Guid bookingId, [FromBody] CustomerCancellationQuoteRequest request, CancellationToken cancellationToken)
    {
        try { return Ok(await _service.QuoteCancellationAsync(bookingId, request, CurrentUserId(), cancellationToken)); }
        catch (Exception ex) when (IsCustomerHandled(ex)) { return CustomerError(ex); }
    }

    [HttpPost("{bookingId:guid}/cancel")]
    [EnableRateLimiting(ProductionRatePolicies.CustomerApi)]
    [ProducesResponseType(typeof(CustomerBookingDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Cancel(Guid bookingId, [FromBody] CustomerCancelBookingRequest request, CancellationToken cancellationToken)
    {
        try { return Ok(await _service.CancelAsync(bookingId, request, CurrentUserId(), cancellationToken)); }
        catch (Exception ex) when (IsCustomerHandled(ex)) { return CustomerError(ex); }
    }

    [HttpPost("{bookingId:guid}/payments/initiate")]
    [EnableRateLimiting(ProductionRatePolicies.CustomerApi)]
    [ProducesResponseType(typeof(CustomerPaymentSessionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> InitiatePayment(Guid bookingId, [FromBody] CustomerPaymentInitiateRequest request, CancellationToken cancellationToken)
    {
        try { return Ok(await _service.InitiatePaymentAsync(bookingId, request, CurrentUserId(), cancellationToken)); }
        catch (Exception ex) when (IsCustomerHandled(ex)) { return CustomerError(ex); }
    }

    [HttpPost("{bookingId:guid}/payment-session")]
    [EnableRateLimiting(ProductionRatePolicies.CustomerApi)]
    [ProducesResponseType(typeof(CustomerPaymentSessionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status409Conflict)]
    public Task<IActionResult> CreatePaymentSession(Guid bookingId, [FromBody] CustomerPaymentInitiateRequest request, CancellationToken cancellationToken) =>
        InitiatePayment(bookingId, request, cancellationToken);

    [HttpPost("{bookingId:guid}/payments/confirm")]
    [EnableRateLimiting(ProductionRatePolicies.CustomerApi)]
    [ProducesResponseType(typeof(CustomerPaymentSessionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ConfirmPayment(Guid bookingId, [FromBody] CustomerPaymentConfirmRequest request, CancellationToken cancellationToken)
    {
        try { return Ok(await _service.ConfirmPaymentAsync(bookingId, request, CurrentUserId(), cancellationToken)); }
        catch (Exception ex) when (IsCustomerHandled(ex)) { return CustomerError(ex); }
    }

    [HttpGet("{bookingId:guid}/payments")]
    [EnableRateLimiting(ProductionRatePolicies.CustomerApi)]
    [ProducesResponseType(typeof(IReadOnlyList<CustomerPaymentHistoryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Payments(Guid bookingId, CancellationToken cancellationToken)
    {
        try { return Ok(await _service.GetPaymentHistoryAsync(bookingId, CurrentUserId(), cancellationToken)); }
        catch (Exception ex) when (IsCustomerHandled(ex)) { return CustomerError(ex); }
    }

    [HttpGet("{bookingId:guid}/payment-status")]
    [EnableRateLimiting(ProductionRatePolicies.CustomerApi)]
    [ProducesResponseType(typeof(BookingPaymentStatusDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> PaymentStatus(Guid bookingId, CancellationToken cancellationToken)
    {
        try { return Ok(await _service.GetPaymentStatusAsync(bookingId, CurrentUserId(), cancellationToken)); }
        catch (Exception ex) when (IsCustomerHandled(ex)) { return CustomerError(ex); }
    }

    [HttpGet("/api/v1/customer/payment-sessions/{paymentSessionId:guid}")]
    [EnableRateLimiting(ProductionRatePolicies.CustomerApi)]
    [ProducesResponseType(typeof(CustomerPaymentSessionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> PaymentSession(Guid paymentSessionId, CancellationToken cancellationToken)
    {
        try { return Ok(await _service.GetPaymentSessionAsync(paymentSessionId, CurrentUserId(), cancellationToken)); }
        catch (Exception ex) when (IsCustomerHandled(ex)) { return CustomerError(ex); }
    }

    private IActionResult CustomerError(Exception ex) => ex switch
    {
        CustomerApiValidationException validation => BadRequest(new CustomerApiErrorResponse { Message = validation.Message, Errors = validation.Errors }),
        PaymentGatewayValidationException validation => BadRequest(new CustomerApiErrorResponse { Message = validation.Message, Errors = validation.Errors }),
        CustomerApiNotFoundException => NotFound(new CustomerApiErrorResponse { Message = ex.Message }),
        PaymentGatewayNotFoundException => NotFound(new CustomerApiErrorResponse { Message = ex.Message }),
        CustomerApiConflictException conflict => Conflict(new CustomerApiErrorResponse { Message = conflict.Message, Errors = conflict.Errors }),
        PaymentGatewayConflictException => Conflict(new CustomerApiErrorResponse { Message = ex.Message }),
        PaymentGatewayForbiddenException => StatusCode(StatusCodes.Status403Forbidden, new CustomerApiErrorResponse { Message = ex.Message }),
        _ => throw ex
    };

    private static bool IsCustomerHandled(Exception ex) =>
        ex is CustomerApiValidationException or CustomerApiNotFoundException or CustomerApiConflictException or
            PaymentGatewayValidationException or PaymentGatewayConflictException or PaymentGatewayForbiddenException or PaymentGatewayNotFoundException;

    private Guid CurrentUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(value, out var userId) ? userId : Guid.Empty;
    }
}
