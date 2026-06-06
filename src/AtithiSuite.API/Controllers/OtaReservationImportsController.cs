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
public sealed class OtaReservationImportsController : ControllerBase
{
    private readonly IOtaReservationImportService _service;
    private readonly IOtaNeedsReviewService _needsReviewService;

    public OtaReservationImportsController(IOtaReservationImportService service, IOtaNeedsReviewService needsReviewService)
    {
        _service = service;
        _needsReviewService = needsReviewService;
    }

    [HttpGet("reservation-imports")]
    [RequirePermission(ProductionPermissions.OtaImportView)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    [ProducesResponseType(typeof(OtaPagedResult<OtaReservationImportDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ReservationImports([FromQuery] OtaListQueryDto query, CancellationToken cancellationToken) =>
        Ok(await _service.ListImportsAsync(query, CanViewRawPayload(), cancellationToken));

    [HttpGet("reservation-imports/{importId:guid}")]
    [RequirePermission(ProductionPermissions.OtaImportView)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    [ProducesResponseType(typeof(OtaReservationImportDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ReservationImport(Guid importId, CancellationToken cancellationToken)
    {
        var result = await _service.GetImportAsync(importId, CanViewRawPayload(), cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPost("reservation-imports/{importId:guid}/retry")]
    [RequirePermission(ProductionPermissions.OtaImportManage)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    [ProducesResponseType(typeof(OtaApiResponse<OtaReservationImportDto>), StatusCodes.Status202Accepted)]
    public async Task<IActionResult> Retry(Guid importId, CancellationToken cancellationToken)
    {
        var result = await _service.RetryImportAsync(importId, CurrentUserId(), cancellationToken);
        return result.Success ? Accepted(result) : NotFound(result);
    }

    [HttpPost("reservation-imports/{importId:guid}/resolve")]
    [RequirePermission(ProductionPermissions.OtaImportManage)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    [ProducesResponseType(typeof(OtaApiResponse<OtaReservationImportDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Resolve(Guid importId, [FromBody] OtaNeedsReviewResolutionRequest request, CancellationToken cancellationToken) =>
        Ok(await _service.ResolveImportAsync(importId, request, CurrentUserId(), cancellationToken));

    [HttpGet("needs-review")]
    [RequirePermission(ProductionPermissions.OtaImportView)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    [ProducesResponseType(typeof(OtaPagedResult<OtaNeedsReviewItemDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> NeedsReview([FromQuery] OtaListQueryDto query, CancellationToken cancellationToken) =>
        Ok(await _needsReviewService.ListAsync(query, cancellationToken));

    [HttpPost("needs-review/{needsReviewItemId:guid}/resolve")]
    [RequirePermission(ProductionPermissions.OtaImportManage)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    [ProducesResponseType(typeof(OtaApiResponse<OtaNeedsReviewItemDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ResolveNeedsReview(Guid needsReviewItemId, [FromBody] OtaNeedsReviewResolutionRequest request, CancellationToken cancellationToken)
    {
        var result = await _needsReviewService.ResolveAsync(needsReviewItemId, request, CurrentUserId(), cancellationToken);
        return result.Success ? Ok(result) : NotFound(result);
    }

    private Guid CurrentUserId()
    {
        var principal = HttpContext?.User;
        var value = principal?.FindFirstValue(ClaimTypes.NameIdentifier) ?? principal?.FindFirstValue("sub");
        return Guid.TryParse(value, out var id) ? id : Guid.Empty;
    }

    private bool CanViewRawPayload()
    {
        var principal = HttpContext?.User;
        return principal?.IsInRole("Admin") == true ||
            principal?.HasClaim("permission", ProductionPermissions.OtaRawPayloadView) == true ||
            principal?.HasClaim("permission", ProductionPermissions.AdminManage) == true;
    }
}
