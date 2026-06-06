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
public sealed class OtaErrorCenterController : ControllerBase
{
    private readonly IOtaErrorCenterService _service;
    private readonly IOtaReconciliationService _reconciliationService;
    private readonly IAgodaIntegrationService? _agodaService;
    private readonly IExpediaIntegrationService? _expediaService;

    public OtaErrorCenterController(IOtaErrorCenterService service, IOtaReconciliationService reconciliationService)
        : this(service, reconciliationService, null, null)
    {
    }

    public OtaErrorCenterController(IOtaErrorCenterService service, IOtaReconciliationService reconciliationService, IAgodaIntegrationService? agodaService)
        : this(service, reconciliationService, agodaService, null)
    {
    }

    public OtaErrorCenterController(IOtaErrorCenterService service, IOtaReconciliationService reconciliationService, IAgodaIntegrationService? agodaService, IExpediaIntegrationService? expediaService)
    {
        _service = service;
        _reconciliationService = reconciliationService;
        _agodaService = agodaService;
        _expediaService = expediaService;
    }

    [HttpGet("dashboard")]
    [RequirePermission(ProductionPermissions.OtaErrorView)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    [ProducesResponseType(typeof(OtaDashboardSummaryDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> Dashboard([FromQuery] Guid? hotelId, CancellationToken cancellationToken) =>
        Ok(await _service.GetDashboardAsync(hotelId, cancellationToken));

    [HttpGet("error-center")]
    [RequirePermission(ProductionPermissions.OtaErrorView)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    [ProducesResponseType(typeof(OtaPagedResult<OtaErrorLogDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Errors([FromQuery] OtaListQueryDto query, CancellationToken cancellationToken) =>
        Ok(await _service.ListErrorsAsync(query, cancellationToken));

    [HttpGet("error-center/ari")]
    [RequirePermission(ProductionPermissions.OtaAriMonitorView)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    [ProducesResponseType(typeof(OtaPagedResult<OtaErrorLogDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> AriErrors([FromQuery] OtaListQueryDto query, CancellationToken cancellationToken)
    {
        query.Search = string.IsNullOrWhiteSpace(query.Search) ? "Sync" : query.Search;
        return Ok(await _service.ListErrorsAsync(query, cancellationToken));
    }

    [HttpGet("agoda/health")]
    [RequirePermission(ProductionPermissions.AgodaHealthView)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    [ProducesResponseType(typeof(AgodaHealthPage), StatusCodes.Status200OK)]
    public async Task<IActionResult> AgodaHealth([FromQuery] OtaListQueryDto query, CancellationToken cancellationToken)
    {
        if (_agodaService is null) return StatusCode(StatusCodes.Status501NotImplemented);
        return Ok(await _agodaService.ListHealthAsync(query, cancellationToken));
    }

    [HttpGet("expedia/health")]
    [RequirePermission(ProductionPermissions.ExpediaHealthView)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    [ProducesResponseType(typeof(ExpediaHealthPage), StatusCodes.Status200OK)]
    public async Task<IActionResult> ExpediaHealth([FromQuery] OtaListQueryDto query, CancellationToken cancellationToken)
    {
        if (_expediaService is null) return StatusCode(StatusCodes.Status501NotImplemented);
        return Ok(await _expediaService.ListHealthAsync(query, cancellationToken));
    }

    [HttpGet("reports/ota-modifications")]
    [RequirePermission(ProductionPermissions.OtaModificationView)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    [ProducesResponseType(typeof(OtaPagedResult<OtaModificationReportRowDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ModificationReport([FromQuery] OtaModificationReportQueryDto query, CancellationToken cancellationToken) =>
        Ok(await _service.ListModificationReportAsync(query, cancellationToken));

    [HttpGet("errors/{errorId:guid}")]
    [RequirePermission(ProductionPermissions.OtaErrorView)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    [ProducesResponseType(typeof(OtaErrorLogDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Error(Guid errorId, CancellationToken cancellationToken)
    {
        var result = await _service.GetErrorAsync(errorId, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPost("errors/{errorId:guid}/resolve")]
    [RequirePermission(ProductionPermissions.OtaErrorManage)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    [ProducesResponseType(typeof(OtaApiResponse<OtaErrorLogDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Resolve(Guid errorId, [FromBody] OtaErrorResolutionRequest request, CancellationToken cancellationToken)
    {
        var result = await _service.ResolveErrorAsync(errorId, request, CurrentUserId(), cancellationToken);
        return result.Success ? Ok(result) : NotFound(result);
    }

    [HttpGet("reconciliation-runs")]
    [RequirePermission(ProductionPermissions.OtaErrorView)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    [ProducesResponseType(typeof(OtaPagedResult<OtaReconciliationRunDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ReconciliationRuns([FromQuery] OtaListQueryDto query, CancellationToken cancellationToken) =>
        Ok(await _reconciliationService.ListRunsAsync(query, cancellationToken));

    [HttpPost("reconciliation-runs")]
    [RequirePermission(ProductionPermissions.OtaErrorManage)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    [ProducesResponseType(typeof(OtaApiResponse<OtaReconciliationRunDto>), StatusCodes.Status202Accepted)]
    public async Task<IActionResult> CreateReconciliationRun([FromBody] OtaReconciliationRunRequest request, CancellationToken cancellationToken)
    {
        var result = await _reconciliationService.CreateRunAsync(request, CurrentUserId(), cancellationToken);
        return result.Success ? Accepted(result) : BadRequest(result);
    }

    private Guid CurrentUserId()
    {
        var principal = HttpContext?.User;
        var value = principal?.FindFirstValue(ClaimTypes.NameIdentifier) ?? principal?.FindFirstValue("sub");
        return Guid.TryParse(value, out var id) ? id : Guid.Empty;
    }
}
