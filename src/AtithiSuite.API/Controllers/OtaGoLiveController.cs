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
public sealed class OtaGoLiveController : ControllerBase
{
    private readonly IOtaGoLiveReadinessService _readinessService;
    private readonly IOtaCertificationScenarioService _scenarioService;

    public OtaGoLiveController(IOtaGoLiveReadinessService readinessService, IOtaCertificationScenarioService scenarioService)
    {
        _readinessService = readinessService;
        _scenarioService = scenarioService;
    }

    [HttpGet("go-live/checklists")]
    [RequirePermission(ProductionPermissions.OtaGoLiveView)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    [ProducesResponseType(typeof(OtaPagedResult<OtaGoLiveChecklistDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Checklists([FromQuery] OtaListQueryDto query, CancellationToken cancellationToken) =>
        Ok(await _readinessService.ListChecklistsAsync(query, cancellationToken));

    [HttpGet("go-live/checklists/{checklistId:guid}")]
    [RequirePermission(ProductionPermissions.OtaGoLiveView)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    [ProducesResponseType(typeof(OtaGoLiveChecklistDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Checklist(Guid checklistId, CancellationToken cancellationToken)
    {
        var result = await _readinessService.GetChecklistAsync(checklistId, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPost("go-live/checklists")]
    [RequirePermission(ProductionPermissions.OtaGoLiveValidate)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    [ProducesResponseType(typeof(OtaApiResponse<OtaGoLiveChecklistDetailDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateChecklist([FromBody] CreateOtaGoLiveChecklistRequest request, CancellationToken cancellationToken)
    {
        var result = await _readinessService.CreateChecklistAsync(request, CurrentUserId(), cancellationToken);
        if (!result.Success || result.Data is null)
        {
            return BadRequest(result);
        }

        return CreatedAtAction(nameof(Checklist), new { checklistId = result.Data.ChecklistId }, result);
    }

    [HttpPost("go-live/checklists/{checklistId:guid}/run-validation")]
    [RequirePermission(ProductionPermissions.OtaGoLiveValidate)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    [ProducesResponseType(typeof(OtaApiResponse<OtaReadinessValidationResultDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> RunValidation(Guid checklistId, [FromBody] OtaReadinessActionRequest? request, CancellationToken cancellationToken)
    {
        var result = await _readinessService.RunValidationAsync(checklistId, request ?? new OtaReadinessActionRequest(), CurrentUserId(), cancellationToken);
        return Result(result);
    }

    [HttpPost("go-live/checklists/{checklistId:guid}/approve")]
    [RequirePermission(ProductionPermissions.OtaGoLiveApprove)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    public async Task<IActionResult> Approve(Guid checklistId, [FromBody] OtaReadinessActionRequest? request, CancellationToken cancellationToken) =>
        Result(await _readinessService.ApproveAsync(checklistId, request ?? new OtaReadinessActionRequest(), CurrentUserId(), cancellationToken));

    [HttpPost("go-live/checklists/{checklistId:guid}/mark-live")]
    [RequirePermission(ProductionPermissions.OtaGoLiveMarkLive)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    public async Task<IActionResult> MarkLive(Guid checklistId, [FromBody] OtaReadinessActionRequest? request, CancellationToken cancellationToken) =>
        Result(await _readinessService.MarkLiveAsync(checklistId, request ?? new OtaReadinessActionRequest(), CurrentUserId(), cancellationToken));

    [HttpPost("go-live/checklists/{checklistId:guid}/suspend")]
    [RequirePermission(ProductionPermissions.OtaGoLiveSuspend)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    public async Task<IActionResult> Suspend(Guid checklistId, [FromBody] OtaReadinessActionRequest? request, CancellationToken cancellationToken) =>
        Result(await _readinessService.SuspendAsync(checklistId, request ?? new OtaReadinessActionRequest(), CurrentUserId(), cancellationToken));

    [HttpPost("go-live/checklists/{checklistId:guid}/disable")]
    [RequirePermission(ProductionPermissions.OtaGoLiveSuspend)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    public async Task<IActionResult> Disable(Guid checklistId, [FromBody] OtaReadinessActionRequest? request, CancellationToken cancellationToken) =>
        Result(await _readinessService.DisableAsync(checklistId, request ?? new OtaReadinessActionRequest(), CurrentUserId(), cancellationToken));

    [HttpGet("test-scenarios")]
    [RequirePermission(ProductionPermissions.OtaTestScenarioView)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    [ProducesResponseType(typeof(IReadOnlyList<OtaTestScenarioDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> TestScenarios([FromQuery] string? channelCode, [FromQuery] string? category, CancellationToken cancellationToken) =>
        Ok(await _scenarioService.ListScenariosAsync(channelCode, category, cancellationToken));

    [HttpGet("test-scenario-runs")]
    [RequirePermission(ProductionPermissions.OtaTestScenarioView)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    [ProducesResponseType(typeof(OtaPagedResult<OtaTestScenarioRunDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> TestScenarioRuns([FromQuery] OtaListQueryDto query, CancellationToken cancellationToken) =>
        Ok(await _scenarioService.ListRunsAsync(query, cancellationToken));

    [HttpPost("test-scenarios/{scenarioId:guid}/run")]
    [RequirePermission(ProductionPermissions.OtaTestScenarioRun)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    [ProducesResponseType(typeof(OtaApiResponse<OtaTestScenarioRunDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> RunScenario(Guid scenarioId, [FromBody] RunOtaTestScenarioRequest request, CancellationToken cancellationToken)
    {
        var result = await _scenarioService.RunScenarioAsync(scenarioId, request, CurrentUserId(), cancellationToken);
        return Result(result);
    }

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
