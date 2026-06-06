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
public sealed class OtaSyncController : ControllerBase
{
    private readonly IOtaAriSyncService _service;
    private readonly IGoMmtIntegrationService? _goMmtService;

    public OtaSyncController(IOtaAriSyncService service) : this(service, null)
    {
    }

    public OtaSyncController(IOtaAriSyncService service, IGoMmtIntegrationService? goMmtService)
    {
        _service = service;
        _goMmtService = goMmtService;
    }

    [HttpPost("connections/{connectionId:guid}/sync/ari")]
    [RequirePermission(ProductionPermissions.OtaSyncManage)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    [ProducesResponseType(typeof(OtaApiResponse<OtaAriSyncQueuedDto>), StatusCodes.Status202Accepted)]
    public async Task<IActionResult> QueueAri(Guid connectionId, [FromBody] OtaAriSyncRequest request, CancellationToken cancellationToken)
    {
        var result = await _service.QueueManualAriSyncAsync(connectionId, request, CurrentUserId(), cancellationToken);
        return result.Success ? Accepted(result) : BadRequest(result);
    }

    [HttpPost("connections/{connectionId:guid}/go-mmt-ari/sync")]
    [RequirePermission(ProductionPermissions.GoMmtConnectionManage)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    [ProducesResponseType(typeof(OtaApiResponse<GoMmtAriSyncResponse>), StatusCodes.Status202Accepted)]
    public async Task<IActionResult> QueueGoMmtAri(Guid connectionId, [FromBody] GoMmtAriSyncRequest request, CancellationToken cancellationToken)
    {
        if (_goMmtService is null) return StatusCode(StatusCodes.Status501NotImplemented);
        var result = await _goMmtService.QueueAriSyncAsync(connectionId, request, CurrentUserId(), cancellationToken);
        return result.Success ? Accepted(result) : BadRequest(result);
    }

    [HttpPost("connections/{connectionId:guid}/sync/full-refresh")]
    [RequirePermission(ProductionPermissions.OtaAriFullRefreshManage)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    [ProducesResponseType(typeof(OtaApiResponse<OtaAriSyncQueuedDto>), StatusCodes.Status202Accepted)]
    public async Task<IActionResult> QueueFullRefresh(Guid connectionId, [FromBody] OtaAriFullRefreshRequest request, CancellationToken cancellationToken)
    {
        var result = await _service.QueueFullRefreshAsync(connectionId, request, CurrentUserId(), cancellationToken);
        return result.Success ? Accepted(result) : BadRequest(result);
    }

    [HttpGet("sync-queue")]
    [RequirePermission(ProductionPermissions.OtaSyncView)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    [ProducesResponseType(typeof(OtaPagedResult<OtaSyncQueueItemDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> SyncQueue([FromQuery] OtaListQueryDto query, CancellationToken cancellationToken) =>
        Ok(await _service.ListQueueAsync(query, cancellationToken));

    [HttpPost("sync-queue/{queueId:guid}/retry")]
    [RequirePermission(ProductionPermissions.OtaSyncManage)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    [ProducesResponseType(typeof(OtaApiResponse<OtaSyncQueueItemDto>), StatusCodes.Status202Accepted)]
    public async Task<IActionResult> Retry(Guid queueId, CancellationToken cancellationToken)
    {
        var result = await _service.RetryQueueItemAsync(queueId, CurrentUserId(), cancellationToken);
        return result.Success ? Accepted(result) : NotFound(result);
    }

    [HttpGet("sync-logs")]
    [RequirePermission(ProductionPermissions.OtaSyncView)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    [ProducesResponseType(typeof(OtaPagedResult<OtaSyncLogDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> SyncLogs([FromQuery] OtaListQueryDto query, CancellationToken cancellationToken) =>
        Ok(await _service.ListSyncLogsAsync(query, cancellationToken));

    private Guid CurrentUserId()
    {
        var principal = HttpContext?.User;
        var value = principal?.FindFirstValue(ClaimTypes.NameIdentifier) ?? principal?.FindFirstValue("sub");
        return Guid.TryParse(value, out var id) ? id : Guid.Empty;
    }
}
