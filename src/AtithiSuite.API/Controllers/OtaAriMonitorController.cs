using System.Security.Claims;
using AtithiSuite.API.Auth;
using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/v1/admin/ota/ari-sync")]
[Authorize]
public sealed class OtaAriMonitorController : ControllerBase
{
    private readonly IOtaAriSyncService _syncService;
    private readonly IOtaAriValidationService _validationService;
    private readonly IOtaReconciliationService _reconciliationService;

    public OtaAriMonitorController(
        IOtaAriSyncService syncService,
        IOtaAriValidationService validationService,
        IOtaReconciliationService reconciliationService)
    {
        _syncService = syncService;
        _validationService = validationService;
        _reconciliationService = reconciliationService;
    }

    [HttpGet("queue")]
    [RequirePermission(ProductionPermissions.OtaAriMonitorView)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    [ProducesResponseType(typeof(OtaPagedResult<OtaSyncQueueItemDto>), StatusCodes.Status200OK)]
    public Task<OtaPagedResult<OtaSyncQueueItemDto>> Queue([FromQuery] OtaListQueryDto query, CancellationToken cancellationToken) =>
        _syncService.ListQueueAsync(query, cancellationToken);

    [HttpGet("queue/{queueId:guid}")]
    [RequirePermission(ProductionPermissions.OtaAriMonitorView)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    [ProducesResponseType(typeof(OtaSyncQueueItemDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> QueueItem(Guid queueId, CancellationToken cancellationToken)
    {
        var result = await _syncService.GetQueueItemAsync(queueId, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPost("queue/{queueId:guid}/retry")]
    [RequirePermission(ProductionPermissions.OtaAriMonitorManage)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    [ProducesResponseType(typeof(OtaApiResponse<OtaSyncQueueItemDto>), StatusCodes.Status202Accepted)]
    public async Task<IActionResult> Retry(Guid queueId, [FromBody] OtaAriRetryRequest? request, CancellationToken cancellationToken)
    {
        var result = await _syncService.RetryQueueItemAsync(queueId, CurrentUserId(), cancellationToken);
        return result.Success ? Accepted(result) : Conflict(result);
    }

    [HttpPost("queue/{queueId:guid}/cancel")]
    [RequirePermission(ProductionPermissions.OtaAriMonitorManage)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    [ProducesResponseType(typeof(OtaApiResponse<OtaSyncQueueItemDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Cancel(Guid queueId, CancellationToken cancellationToken)
    {
        var result = await _syncService.CancelQueueItemAsync(queueId, CurrentUserId(), cancellationToken);
        return result.Success ? Ok(result) : Conflict(result);
    }

    [HttpGet("logs")]
    [RequirePermission(ProductionPermissions.OtaAriMonitorView)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    [ProducesResponseType(typeof(OtaPagedResult<OtaSyncLogDto>), StatusCodes.Status200OK)]
    public Task<OtaPagedResult<OtaSyncLogDto>> Logs([FromQuery] OtaListQueryDto query, CancellationToken cancellationToken) =>
        _syncService.ListSyncLogsAsync(query, cancellationToken);

    [HttpGet("validation-errors")]
    [RequirePermission(ProductionPermissions.OtaAriMonitorView)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    [ProducesResponseType(typeof(OtaPagedResult<OtaAriValidationErrorDto>), StatusCodes.Status200OK)]
    public Task<OtaPagedResult<OtaAriValidationErrorDto>> ValidationErrors([FromQuery] OtaAriValidationErrorQuery query, CancellationToken cancellationToken) =>
        _validationService.ListValidationErrorsAsync(query, cancellationToken);

    [HttpPost("validation-errors/{validationErrorId:guid}/resolve")]
    [RequirePermission(ProductionPermissions.OtaAriMonitorManage)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    [ProducesResponseType(typeof(OtaAriValidationErrorDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> ResolveValidationError(Guid validationErrorId, [FromBody] OtaAriValidationResolutionRequest request, CancellationToken cancellationToken)
    {
        var result = await _validationService.ResolveAsync(validationErrorId, request, CurrentUserId(), cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpGet("matrix")]
    [RequirePermission(ProductionPermissions.OtaAriMatrixView)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    [ProducesResponseType(typeof(IReadOnlyList<OtaAriMatrixRowDto>), StatusCodes.Status200OK)]
    public Task<IReadOnlyList<OtaAriMatrixRowDto>> Matrix([FromQuery] OtaAriMatrixQueryDto query, CancellationToken cancellationToken) =>
        _reconciliationService.ListAriMatrixRowsAsync(query, cancellationToken);

    [HttpPost("reconciliation-runs")]
    [RequirePermission(ProductionPermissions.OtaAriMonitorManage)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    [ProducesResponseType(typeof(OtaApiResponse<OtaReconciliationRunDto>), StatusCodes.Status202Accepted)]
    public async Task<IActionResult> Reconcile([FromBody] OtaAriReconciliationRequest request, CancellationToken cancellationToken)
    {
        var result = await _reconciliationService.CreateAriRunAsync(request, CurrentUserId(), cancellationToken);
        return result.Success ? Accepted(result) : BadRequest(result);
    }

    private Guid CurrentUserId()
    {
        var principal = HttpContext?.User;
        var value = principal?.FindFirstValue(ClaimTypes.NameIdentifier) ?? principal?.FindFirstValue("sub");
        return Guid.TryParse(value, out var id) ? id : Guid.Empty;
    }
}
