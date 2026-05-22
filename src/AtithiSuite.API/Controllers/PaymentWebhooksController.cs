using AtithiSuite.API.Auth;
using AtithiSuite.Application.DTOs.SystemAdministration;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AtithiSuite.API.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/v1/webhooks/payments")]
public sealed class PaymentWebhooksController : ControllerBase
{
    private readonly IPaymentWebhookSignatureValidator _signatureValidator;

    public PaymentWebhooksController(IPaymentWebhookSignatureValidator signatureValidator) => _signatureValidator = signatureValidator;

    [HttpPost("{provider}")]
    [EnableRateLimiting(ProductionRatePolicies.Webhook)]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Receive(string provider, CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(Request.Body);
        var payload = await reader.ReadToEndAsync(cancellationToken);
        var timestamp = Request.Headers["X-Webhook-Timestamp"].FirstOrDefault() ?? Request.Headers["Stripe-Signature-Timestamp"].FirstOrDefault();
        var signature = Request.Headers["X-Webhook-Signature"].FirstOrDefault() ?? Request.Headers["Stripe-Signature"].FirstOrDefault();

        if (!_signatureValidator.IsValid(new PaymentWebhookSignatureValidationRequest
        {
            Provider = provider,
            Payload = payload,
            Timestamp = timestamp ?? string.Empty,
            Signature = signature ?? string.Empty
        }))
        {
            return BadRequest(new ApiErrorResponse
            {
                Success = false,
                Message = "Invalid payment webhook signature.",
                Errors = [new ApiErrorDetail { Code = ProductionErrorCodes.Forbidden, Field = "signature" }],
                TraceId = HttpContext.TraceIdentifier
            });
        }

        return Accepted(new { status = "Accepted", provider });
    }
}
