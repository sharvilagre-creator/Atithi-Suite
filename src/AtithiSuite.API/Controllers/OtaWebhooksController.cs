using System.Text;
using AtithiSuite.API.Auth;
using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/v1/public/ota/webhooks")]
[AllowAnonymous]
public sealed class OtaWebhooksController : ControllerBase
{
    private readonly IOtaReservationImportService _service;

    public OtaWebhooksController(IOtaReservationImportService service) => _service = service;

    [HttpPost("{channelCode}")]
    [EnableRateLimiting(ProductionRatePolicies.Webhook)]
    [Consumes("application/json", "application/xml", "text/xml", "text/plain")]
    [ProducesResponseType(typeof(OtaWebhookReceiveResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Receive(string channelCode, CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(Request.Body, Encoding.UTF8);
        var rawPayload = await reader.ReadToEndAsync(cancellationToken);
        var headers = Request.Headers.ToDictionary(item => item.Key, item => item.Value.ToString(), StringComparer.OrdinalIgnoreCase);
        var result = await _service.ReceiveWebhookAsync(channelCode, rawPayload, headers, cancellationToken);
        return result.Accepted ? Ok(result) : BadRequest(result);
    }
}
