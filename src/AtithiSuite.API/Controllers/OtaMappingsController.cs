using AtithiSuite.API.Auth;
using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Claims;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/v1/admin/ota/connections/{connectionId:guid}")]
[Authorize]
public sealed class OtaMappingsController : ControllerBase
{
    private readonly IOtaConnectionService _service;

    public OtaMappingsController(IOtaConnectionService service) => _service = service;

    [HttpGet("room-mappings")]
    [RequirePermission(ProductionPermissions.OtaMappingView)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    [ProducesResponseType(typeof(IReadOnlyList<OtaRoomTypeMappingDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> RoomMappings(Guid connectionId, CancellationToken cancellationToken) =>
        Ok(await _service.ListRoomTypeMappingsAsync(connectionId, cancellationToken));

    [HttpPut("room-mappings")]
    [RequirePermission(ProductionPermissions.OtaMappingManage)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    [ProducesResponseType(typeof(OtaApiResponse<IReadOnlyList<OtaRoomTypeMappingDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> SaveRoomMappings(Guid connectionId, [FromBody] OtaRoomMappingBatchRequest request, CancellationToken cancellationToken)
    {
        var result = await _service.UpsertRoomTypeMappingsAsync(connectionId, request, CurrentUserId(), cancellationToken);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpGet("rate-mappings")]
    [RequirePermission(ProductionPermissions.OtaMappingView)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    [ProducesResponseType(typeof(IReadOnlyList<OtaRatePlanMappingDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> RateMappings(Guid connectionId, CancellationToken cancellationToken) =>
        Ok(await _service.ListRatePlanMappingsAsync(connectionId, cancellationToken));

    [HttpPut("rate-mappings")]
    [RequirePermission(ProductionPermissions.OtaMappingManage)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    [ProducesResponseType(typeof(OtaApiResponse<IReadOnlyList<OtaRatePlanMappingDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> SaveRateMappings(Guid connectionId, [FromBody] OtaRateMappingBatchRequest request, CancellationToken cancellationToken)
    {
        var result = await _service.UpsertRatePlanMappingsAsync(connectionId, request, CurrentUserId(), cancellationToken);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    private Guid CurrentUserId()
    {
        var principal = HttpContext?.User;
        var value = principal?.FindFirstValue(ClaimTypes.NameIdentifier) ?? principal?.FindFirstValue("sub");
        return Guid.TryParse(value, out var id) ? id : Guid.Empty;
    }
}
