using AtithiSuite.API.Auth;
using AtithiSuite.Application.DTOs.SystemAdministration;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AtithiSuite.API.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/v1/public/payments/webhooks")]
[Route("api/v1/webhooks/payments")]
public sealed class PaymentWebhooksController : ControllerBase
{
    private readonly IPaymentGatewayApplicationService _paymentGatewayService;

    public PaymentWebhooksController(IPaymentGatewayApplicationService paymentGatewayService) => _paymentGatewayService = paymentGatewayService;

    [HttpPost("{providerCode}")]
    [EnableRateLimiting(ProductionRatePolicies.Webhook)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Receive(string providerCode, CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(Request.Body);
        var payload = await reader.ReadToEndAsync(cancellationToken);
        var headers = Request.Headers.ToDictionary(x => x.Key, x => x.Value.ToString(), StringComparer.OrdinalIgnoreCase);

        try
        {
            var result = await _paymentGatewayService.ProcessWebhookAsync(providerCode, payload, headers, cancellationToken);
            if (!result.Accepted)
            {
                return BadRequest(new ApiErrorResponse
                {
                    Success = false,
                    Message = result.Message,
                    Errors = [new ApiErrorDetail { Code = ProductionErrorCodes.Forbidden, Field = "signature" }],
                    TraceId = HttpContext.TraceIdentifier
                });
            }

            return Ok(new { status = result.Duplicate ? "Duplicate" : "Processed", provider = providerCode, message = result.Message });
        }
        catch (PaymentGatewayValidationException ex)
        {
            return BadRequest(new ApiErrorResponse
            {
                Success = false,
                Message = ex.Message,
                Errors = ex.Errors.SelectMany(x => x.Value.Select(_ => new ApiErrorDetail { Code = ProductionErrorCodes.ValidationError, Field = x.Key })).ToList(),
                TraceId = HttpContext.TraceIdentifier
            });
        }
    }
}
