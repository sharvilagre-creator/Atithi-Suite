using AtithiSuite.API.Auth;
using AtithiSuite.Application.DTOs.SystemAdministration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AtithiSuite.API.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/v1/webhooks/notifications")]
public sealed class NotificationWebhooksController : ControllerBase
{
    [HttpPost("{provider}")]
    [EnableRateLimiting(ProductionRatePolicies.Webhook)]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    public IActionResult Receive(string provider, [FromBody] object payload)
    {
        if (string.IsNullOrWhiteSpace(provider))
        {
            return BadRequest(new ApiErrorResponse
            {
                Success = false,
                Message = "Notification provider is required.",
                Errors = [new ApiErrorDetail { Code = ProductionErrorCodes.ValidationError, Field = "provider" }],
                TraceId = HttpContext.TraceIdentifier
            });
        }

        return Accepted(new { status = "Accepted", provider });
    }
}
