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
[Route("api/v1/admin")]
[Authorize(Roles = "Admin,Manager,Staff,Accounts,Accountant")]
public sealed class PaymentGatewayAdminController : ControllerBase
{
    private readonly IPaymentGatewayApplicationService _service;

    public PaymentGatewayAdminController(IPaymentGatewayApplicationService service) => _service = service;

    [HttpGet("payment-gateway-providers")]
    [RequirePermission(ProductionPermissions.PaymentGatewaySettingsView)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    [ProducesResponseType(typeof(IReadOnlyList<PaymentGatewayProviderDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Providers(CancellationToken cancellationToken) =>
        Ok(await _service.ListProvidersAsync(cancellationToken));

    [HttpGet("payment-gateway-settings")]
    [RequirePermission(ProductionPermissions.PaymentGatewaySettingsView)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    [ProducesResponseType(typeof(IReadOnlyList<PaymentGatewaySettingDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Settings([FromQuery] Guid? hotelId, CancellationToken cancellationToken) =>
        Ok(await _service.ListSettingsAsync(hotelId, cancellationToken));

    [HttpPost("payment-gateway-settings")]
    [RequirePermission(ProductionPermissions.PaymentGatewaySettingsManage)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    [ProducesResponseType(typeof(PaymentGatewayApiResponse<PaymentGatewaySettingDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SaveSetting([FromBody] SavePaymentGatewaySettingRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var saved = await _service.SaveSettingAsync(request, CurrentUserId(), cancellationToken);
            return Ok(new PaymentGatewayApiResponse<PaymentGatewaySettingDto> { Message = "Payment gateway setting saved.", Data = saved });
        }
        catch (PaymentGatewayValidationException ex)
        {
            return BadRequest(new CustomerApiErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
    }

    [HttpGet("payment-sessions")]
    [RequirePermission(ProductionPermissions.PaymentGatewaySessionView)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    [ProducesResponseType(typeof(PaymentGatewayPagedResult<PaymentSessionDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> PaymentSessions([FromQuery] PaymentSessionListQueryDto query, CancellationToken cancellationToken) =>
        Ok(await _service.ListSessionsAsync(query, cancellationToken));

    [HttpPost("payment-sessions/{paymentSessionId:guid}/reconcile")]
    [RequirePermission(ProductionPermissions.PaymentGatewaySessionReconcile)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    [ProducesResponseType(typeof(PaymentReconcileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Reconcile(Guid paymentSessionId, CancellationToken cancellationToken)
    {
        try { return Ok(await _service.ReconcileAsync(paymentSessionId, CurrentUserId(), cancellationToken)); }
        catch (PaymentGatewayNotFoundException ex) { return NotFound(new CustomerApiErrorResponse { Message = ex.Message }); }
    }

    [HttpGet("payment-gateway-events")]
    [RequirePermission(ProductionPermissions.PaymentGatewayEventView)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    [ProducesResponseType(typeof(PaymentGatewayPagedResult<PaymentGatewayEventDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Events([FromQuery] PaymentGatewayEventListQueryDto query, CancellationToken cancellationToken) =>
        Ok(await _service.ListEventsAsync(query, includePayload: false, cancellationToken));

    [HttpGet("payment-gateway-events/{eventId:guid}")]
    [RequirePermission(ProductionPermissions.PaymentGatewayEventView)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    [ProducesResponseType(typeof(PaymentGatewayEventDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Event(Guid eventId, CancellationToken cancellationToken)
    {
        var result = await _service.GetEventAsync(eventId, cancellationToken);
        return result is null ? NotFound(new CustomerApiErrorResponse { Message = "Payment gateway event was not found." }) : Ok(result);
    }

    [HttpPost("bookings/{bookingId:guid}/payment-gateway-refunds")]
    [RequirePermission(ProductionPermissions.PaymentGatewayRefundCreate)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    [ProducesResponseType(typeof(PaymentGatewayApiResponse<PaymentGatewayRefundDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateRefund(Guid bookingId, [FromBody] CreatePaymentGatewayRefundRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var refund = await _service.CreateRefundAsync(bookingId, request, CurrentUserId(), cancellationToken);
            return Ok(new PaymentGatewayApiResponse<PaymentGatewayRefundDto> { Message = "Payment gateway refund recorded.", Data = refund });
        }
        catch (PaymentGatewayValidationException ex)
        {
            return BadRequest(new CustomerApiErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
        catch (PaymentGatewayNotFoundException ex)
        {
            return NotFound(new CustomerApiErrorResponse { Message = ex.Message });
        }
        catch (PaymentGatewayConflictException ex)
        {
            return Conflict(new CustomerApiErrorResponse { Message = ex.Message });
        }
    }

    private Guid CurrentUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(value, out var id) ? id : Guid.Empty;
    }
}
