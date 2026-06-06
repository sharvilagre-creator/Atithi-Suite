using System.Security.Claims;
using AtithiSuite.API.Auth;
using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/v1/admin/ota/support")]
[Authorize]
public sealed class OtaSupportController : ControllerBase
{
    private readonly IOtaSupportActionService _supportActionService;

    public OtaSupportController(IOtaSupportActionService supportActionService) =>
        _supportActionService = supportActionService;

    [HttpPost("{connectionId:guid}/test-connection")]
    [RequirePermission(ProductionPermissions.OtaSupportTestConnection)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    public async Task<IActionResult> TestConnection(Guid connectionId, [FromBody] OtaSupportActionRequest? request, CancellationToken cancellationToken) =>
        Result(await _supportActionService.TestConnectionAsync(connectionId, request ?? new OtaSupportActionRequest(), CurrentUserId(), cancellationToken));

    [HttpPost("{connectionId:guid}/full-ari-refresh")]
    [RequirePermission(ProductionPermissions.OtaSupportFullRefresh)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    public async Task<IActionResult> FullAriRefresh(Guid connectionId, [FromBody] OtaSupportActionRequest? request, CancellationToken cancellationToken) =>
        Result(await _supportActionService.QueueFullAriRefreshAsync(connectionId, request ?? new OtaSupportActionRequest(), CurrentUserId(), cancellationToken));

    [HttpPost("{connectionId:guid}/retry-failed-syncs")]
    [RequirePermission(ProductionPermissions.OtaSupportRetrySync)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    public async Task<IActionResult> RetryFailedSyncs(Guid connectionId, [FromBody] OtaSupportActionRequest? request, CancellationToken cancellationToken) =>
        Result(await _supportActionService.RetryFailedSyncsAsync(connectionId, request ?? new OtaSupportActionRequest(), CurrentUserId(), cancellationToken));

    [HttpPost("{connectionId:guid}/run-reconciliation")]
    [RequirePermission(ProductionPermissions.OtaSupportReconciliation)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    public async Task<IActionResult> RunReconciliation(Guid connectionId, [FromBody] OtaSupportActionRequest? request, CancellationToken cancellationToken) =>
        Result(await _supportActionService.RunReconciliationAsync(connectionId, request ?? new OtaSupportActionRequest(), CurrentUserId(), cancellationToken));

    [HttpPost("{connectionId:guid}/refresh-token")]
    [RequirePermission(ProductionPermissions.OtaSupportRefreshToken)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    public async Task<IActionResult> RefreshToken(Guid connectionId, [FromBody] OtaSupportActionRequest? request, CancellationToken cancellationToken) =>
        Result(await _supportActionService.RefreshTokenAsync(connectionId, request ?? new OtaSupportActionRequest(), CurrentUserId(), cancellationToken));

    [HttpPost("{connectionId:guid}/retry-booking-import")]
    [RequirePermission(ProductionPermissions.OtaSupportRetrySync)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    public async Task<IActionResult> RetryBookingImport(Guid connectionId, [FromBody] OtaSupportActionRequest? request, CancellationToken cancellationToken) =>
        Result(await _supportActionService.RetryBookingImportAsync(connectionId, request ?? new OtaSupportActionRequest(), CurrentUserId(), cancellationToken));

    [HttpPost("{connectionId:guid}/retry-cancellation-import")]
    [RequirePermission(ProductionPermissions.OtaSupportRetrySync)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    public async Task<IActionResult> RetryCancellationImport(Guid connectionId, [FromBody] OtaSupportActionRequest? request, CancellationToken cancellationToken) =>
        Result(await _supportActionService.RetryCancellationImportAsync(connectionId, request ?? new OtaSupportActionRequest(), CurrentUserId(), cancellationToken));

    [HttpPost("{connectionId:guid}/retry-modification")]
    [RequirePermission(ProductionPermissions.OtaSupportRetrySync)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    public async Task<IActionResult> RetryModification(Guid connectionId, [FromBody] OtaSupportActionRequest? request, CancellationToken cancellationToken) =>
        Result(await _supportActionService.RetryModificationAsync(connectionId, request ?? new OtaSupportActionRequest(), CurrentUserId(), cancellationToken));

    [HttpPost("{connectionId:guid}/link-booking")]
    [RequirePermission(ProductionPermissions.OtaSupportRetrySync)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    public async Task<IActionResult> LinkBooking(Guid connectionId, [FromBody] OtaSupportActionRequest? request, CancellationToken cancellationToken) =>
        Result(await _supportActionService.LinkBookingAsync(connectionId, request ?? new OtaSupportActionRequest(), CurrentUserId(), cancellationToken));

    [HttpPost("{connectionId:guid}/mark-issue-resolved")]
    [RequirePermission(ProductionPermissions.OtaSupportRetrySync)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    public async Task<IActionResult> MarkIssueResolved(Guid connectionId, [FromBody] OtaSupportActionRequest? request, CancellationToken cancellationToken) =>
        Result(await _supportActionService.MarkIssueResolvedAsync(connectionId, request ?? new OtaSupportActionRequest(), CurrentUserId(), cancellationToken));

    [HttpPost("{connectionId:guid}/ignore-issue")]
    [RequirePermission(ProductionPermissions.OtaSupportRetrySync)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    public async Task<IActionResult> IgnoreIssue(Guid connectionId, [FromBody] OtaSupportActionRequest? request, CancellationToken cancellationToken) =>
        Result(await _supportActionService.IgnoreIssueAsync(connectionId, request ?? new OtaSupportActionRequest(), CurrentUserId(), cancellationToken));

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
