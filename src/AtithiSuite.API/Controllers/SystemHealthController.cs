using AtithiSuite.API.Middleware;
using AtithiSuite.Application.DTOs.SystemAdministration;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AtithiSuite.API.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/health")]
public sealed class SystemHealthController : ControllerBase
{
    private readonly ISystemHealthService _health;

    public SystemHealthController(ISystemHealthService health) => _health = health;

    [HttpGet("live")]
    public async Task<ActionResult<HealthCheckResponse>> Live(CancellationToken cancellationToken) =>
        Ok(await _health.GetLivenessAsync(ApiErrorResponseFactory.CurrentTraceId(HttpContext), cancellationToken));

    [HttpGet("ready")]
    public async Task<ActionResult<HealthCheckResponse>> Ready(CancellationToken cancellationToken) =>
        Ok(await _health.GetReadinessAsync(ApiErrorResponseFactory.CurrentTraceId(HttpContext), includeDiagnostics: false, cancellationToken: cancellationToken));

    [HttpGet]
    public async Task<ActionResult<HealthCheckResponse>> Health(CancellationToken cancellationToken) =>
        Ok(await _health.GetReadinessAsync(ApiErrorResponseFactory.CurrentTraceId(HttpContext), includeDiagnostics: false, cancellationToken: cancellationToken));
}
