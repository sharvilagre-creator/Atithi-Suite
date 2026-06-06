using System.Security.Claims;
using AtithiSuite.API.Auth;
using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/v1/admin/ota/modifications")]
[Authorize]
public sealed class OtaModificationsController : ControllerBase
{
    private readonly IOtaModificationReviewService _service;

    public OtaModificationsController(IOtaModificationReviewService service) => _service = service;

    [HttpGet]
    [RequirePermission(ProductionPermissions.OtaModificationView)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    [ProducesResponseType(typeof(OtaPagedResult<OtaModificationReviewSummaryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> List([FromQuery] OtaModificationQueryDto query, CancellationToken cancellationToken) =>
        Ok(await _service.ListAsync(query, cancellationToken));

    [HttpGet("{reviewId:guid}")]
    [RequirePermission(ProductionPermissions.OtaModificationCompare)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    [ProducesResponseType(typeof(OtaModificationReviewDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Detail(Guid reviewId, [FromQuery] bool includeRawPayload, CancellationToken cancellationToken)
    {
        var user = HttpContext?.User;
        var canViewRaw = user?.HasClaim("permission", ProductionPermissions.OtaModificationRawPayloadView) == true ||
            user?.HasClaim("permissions", ProductionPermissions.OtaModificationRawPayloadView) == true ||
            user?.IsInRole("Admin") == true ||
            user?.IsInRole("Owner") == true;
        var detail = await _service.GetAsync(reviewId, includeRawPayload && canViewRaw, cancellationToken);
        return detail is null ? NotFound() : Ok(detail);
    }

    [HttpPost("{reviewId:guid}/validate")]
    [RequirePermission(ProductionPermissions.OtaModificationValidate)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    [ProducesResponseType(typeof(OtaApiResponse<OtaModificationValidationResultDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Validate(Guid reviewId, CancellationToken cancellationToken)
    {
        var result = await _service.ValidateAsync(reviewId, CurrentUserId(), cancellationToken);
        return result.Success ? Ok(result) : Conflict(result);
    }

    [HttpPost("{reviewId:guid}/approve")]
    [RequirePermission(ProductionPermissions.OtaModificationApprove)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    [ProducesResponseType(typeof(OtaApiResponse<OtaModificationReviewDetailDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Approve(Guid reviewId, [FromBody] OtaModificationDecisionRequest? request, CancellationToken cancellationToken)
    {
        var result = await _service.ApproveAsync(reviewId, request ?? new OtaModificationDecisionRequest(), CurrentUserId(), cancellationToken);
        return result.Success ? Ok(result) : Conflict(result);
    }

    [HttpPost("{reviewId:guid}/apply")]
    [RequirePermission(ProductionPermissions.OtaModificationApply)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    [ProducesResponseType(typeof(OtaApiResponse<OtaModificationApplyResultDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Apply(Guid reviewId, [FromBody] OtaModificationApplyRequest? request, CancellationToken cancellationToken)
    {
        var result = await _service.ApplyAsync(reviewId, request ?? new OtaModificationApplyRequest(), CurrentUserId(), cancellationToken);
        return result.Success ? Ok(result) : Conflict(result);
    }

    [HttpPost("{reviewId:guid}/reject")]
    [RequirePermission(ProductionPermissions.OtaModificationReject)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    [ProducesResponseType(typeof(OtaApiResponse<OtaModificationReviewDetailDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Reject(Guid reviewId, [FromBody] OtaModificationDecisionRequest? request, CancellationToken cancellationToken)
    {
        var result = await _service.RejectAsync(reviewId, request ?? new OtaModificationDecisionRequest(), CurrentUserId(), cancellationToken);
        return result.Success ? Ok(result) : Conflict(result);
    }

    [HttpPost("{reviewId:guid}/ignore")]
    [RequirePermission(ProductionPermissions.OtaModificationReject)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    [ProducesResponseType(typeof(OtaApiResponse<OtaModificationReviewDetailDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Ignore(Guid reviewId, [FromBody] OtaModificationDecisionRequest? request, CancellationToken cancellationToken)
    {
        var result = await _service.IgnoreAsync(reviewId, request ?? new OtaModificationDecisionRequest(), CurrentUserId(), cancellationToken);
        return result.Success ? Ok(result) : Conflict(result);
    }

    [HttpPost("{reviewId:guid}/retry")]
    [RequirePermission(ProductionPermissions.OtaModificationRetry)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    [ProducesResponseType(typeof(OtaApiResponse<OtaModificationReviewDetailDto>), StatusCodes.Status202Accepted)]
    public async Task<IActionResult> Retry(Guid reviewId, CancellationToken cancellationToken)
    {
        var result = await _service.RetryAsync(reviewId, CurrentUserId(), cancellationToken);
        return result.Success ? Accepted(result) : Conflict(result);
    }

    private Guid CurrentUserId()
    {
        var principal = HttpContext?.User;
        var value = principal?.FindFirstValue(ClaimTypes.NameIdentifier) ?? principal?.FindFirstValue("sub");
        return Guid.TryParse(value, out var id) ? id : Guid.Empty;
    }
}
