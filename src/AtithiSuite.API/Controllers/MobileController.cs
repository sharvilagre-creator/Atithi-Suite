using System.Security.Claims;
using AtithiSuite.API.Auth;
using AtithiSuite.Application.DTOs.Customer;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/v1/mobile")]
[Authorize(Policy = "customer.self-service")]
public sealed class MobileController : ControllerBase
{
    private readonly ICustomerBookingService _service;

    public MobileController(ICustomerBookingService service) => _service = service;

    [AllowAnonymous]
    [HttpGet("app-config")]
    [EnableRateLimiting(ProductionRatePolicies.MobileApi)]
    [ProducesResponseType(typeof(MobileAppConfigDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> AppConfig(CancellationToken cancellationToken)
    {
        var headerError = ValidateMobileHeaders();
        return headerError ?? Ok(await _service.GetMobileAppConfigAsync(cancellationToken));
    }

    [HttpPost("devices/register")]
    [EnableRateLimiting(ProductionRatePolicies.MobileApi)]
    [ProducesResponseType(typeof(MobileDeviceRegistrationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RegisterDevice([FromBody] MobileDeviceRegistrationRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var headerError = ValidateMobileHeaders();
            if (headerError is not null) return headerError;
            return Ok(await _service.RegisterMobileDeviceAsync(request, CurrentUserId(), cancellationToken));
        }
        catch (CustomerApiValidationException ex)
        {
            return BadRequest(new CustomerApiErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
    }

    [HttpPost("devices/unregister")]
    [EnableRateLimiting(ProductionRatePolicies.MobileApi)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UnregisterDevice([FromBody] MobileDeviceUnregisterRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var headerError = ValidateMobileHeaders();
            if (headerError is not null) return headerError;
            await _service.UnregisterMobileDeviceAsync(request, CurrentUserId(), cancellationToken);
            return NoContent();
        }
        catch (CustomerApiValidationException ex)
        {
            return BadRequest(new CustomerApiErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
    }

    [HttpGet("notifications")]
    [EnableRateLimiting(ProductionRatePolicies.MobileApi)]
    [ProducesResponseType(typeof(CustomerPagedResult<CustomerNotificationDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Notifications([FromQuery] MobileNotificationsQuery query, CancellationToken cancellationToken)
    {
        var headerError = ValidateMobileHeaders();
        return headerError ?? Ok(await _service.ListNotificationsAsync(query, CurrentUserId(), cancellationToken));
    }

    [HttpPost("notifications/{notificationId:guid}/read")]
    [EnableRateLimiting(ProductionRatePolicies.MobileApi)]
    [ProducesResponseType(typeof(MobileNotificationReadResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MarkNotificationRead(Guid notificationId, CancellationToken cancellationToken)
    {
        try
        {
            var headerError = ValidateMobileHeaders();
            if (headerError is not null) return headerError;
            return Ok(await _service.MarkNotificationReadAsync(notificationId, CurrentUserId(), cancellationToken));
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

    private IActionResult? ValidateMobileHeaders()
    {
        if (!Request.Headers.TryGetValue("X-Platform", out var platformValues))
        {
            return null;
        }

        var platform = platformValues.ToString().Trim();
        if (string.IsNullOrWhiteSpace(platform) ||
            platform.Equals("Android", StringComparison.OrdinalIgnoreCase) ||
            platform.Equals("iOS", StringComparison.OrdinalIgnoreCase) ||
            platform.Equals("Web", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return BadRequest(new CustomerApiErrorResponse
        {
            Message = "Mobile platform header is invalid.",
            Errors = new Dictionary<string, string[]> { ["x-platform"] = ["X-Platform must be Android, iOS, or Web."] }
        });
    }
}
