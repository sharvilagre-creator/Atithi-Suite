using System.Security.Claims;
using AtithiSuite.API.Auth;
using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/v1/admin/ota")]
[Authorize]
public sealed class OtaMonitoringController : ControllerBase
{
    private readonly IOtaConnectionHealthService _healthService;
    private readonly IOtaOperationalAlertService _alertService;

    public OtaMonitoringController(
        IOtaConnectionHealthService healthService,
        IOtaOperationalAlertService alertService)
    {
        _healthService = healthService;
        _alertService = alertService;
    }

    [HttpGet("health")]
    [RequirePermission(ProductionPermissions.OtaHealthView)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    [ProducesResponseType(typeof(OtaPagedResult<OtaConnectionHealthSnapshotDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Health([FromQuery] OtaListQueryDto query, CancellationToken cancellationToken) =>
        Ok(await _healthService.ListHealthAsync(query, cancellationToken));

    [HttpGet("health/{connectionId:guid}")]
    [RequirePermission(ProductionPermissions.OtaHealthView)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    [ProducesResponseType(typeof(OtaConnectionHealthSnapshotDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> HealthDetail(Guid connectionId, CancellationToken cancellationToken)
    {
        var result = await _healthService.GetLatestAsync(connectionId, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPost("health/{connectionId:guid}/capture")]
    [RequirePermission(ProductionPermissions.OtaHealthView)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    public async Task<IActionResult> CaptureHealth(Guid connectionId, CancellationToken cancellationToken)
    {
        var result = await _healthService.CaptureAsync(connectionId, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpGet("monitoring/dashboard")]
    [RequirePermission(ProductionPermissions.OtaMonitoringView)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    [ProducesResponseType(typeof(OtaMonitoringDashboardDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> Dashboard([FromQuery] Guid? hotelId, CancellationToken cancellationToken) =>
        Ok(await _healthService.GetDashboardAsync(hotelId, cancellationToken));

    [HttpGet("operational-alerts")]
    [RequirePermission(ProductionPermissions.OtaAlertView)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    [ProducesResponseType(typeof(OtaPagedResult<OtaOperationalAlertDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Alerts([FromQuery] OtaListQueryDto query, CancellationToken cancellationToken) =>
        Ok(await _alertService.ListAlertsAsync(query, cancellationToken));

    [HttpPost("operational-alerts/{alertId:guid}/acknowledge")]
    [RequirePermission(ProductionPermissions.OtaAlertAcknowledge)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    public async Task<IActionResult> AcknowledgeAlert(Guid alertId, [FromBody] OtaReadinessActionRequest? request, CancellationToken cancellationToken) =>
        Result(await _alertService.AcknowledgeAsync(alertId, request ?? new OtaReadinessActionRequest(), CurrentUserId(), cancellationToken));

    [HttpPost("operational-alerts/{alertId:guid}/resolve")]
    [RequirePermission(ProductionPermissions.OtaAlertResolve)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    public async Task<IActionResult> ResolveAlert(Guid alertId, [FromBody] OtaReadinessActionRequest? request, CancellationToken cancellationToken) =>
        Result(await _alertService.ResolveAsync(alertId, request ?? new OtaReadinessActionRequest(), CurrentUserId(), cancellationToken));

    [HttpPost("operational-alerts/{alertId:guid}/ignore")]
    [RequirePermission(ProductionPermissions.OtaAlertResolve)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    public async Task<IActionResult> IgnoreAlert(Guid alertId, [FromBody] OtaReadinessActionRequest? request, CancellationToken cancellationToken) =>
        Result(await _alertService.IgnoreAsync(alertId, request ?? new OtaReadinessActionRequest(), CurrentUserId(), cancellationToken));

    [HttpPost("operational-alerts/{alertId:guid}/escalate")]
    [RequirePermission(ProductionPermissions.OtaAlertAcknowledge)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    public async Task<IActionResult> EscalateAlert(Guid alertId, [FromBody] OtaReadinessActionRequest? request, CancellationToken cancellationToken) =>
        Result(await _alertService.EscalateAsync(alertId, request ?? new OtaReadinessActionRequest(), CurrentUserId(), cancellationToken));

    private IActionResult Result<T>(OtaApiResponse<T> result)
    {
        if (result.Success)
        {
            return Ok(result);
        }

        return result.Message.Contains("NOT_FOUND", StringComparison.OrdinalIgnoreCase) ? NotFound(result) : Conflict(result);
    }

    private Guid CurrentUserId()
    {
        var principal = HttpContext?.User;
        var value = principal?.FindFirstValue(ClaimTypes.NameIdentifier) ?? principal?.FindFirstValue("sub");
        return Guid.TryParse(value, out var id) ? id : Guid.Empty;
    }
}
