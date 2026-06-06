using AtithiSuite.API.Auth;
using AtithiSuite.Application.DTOs.Localization;
using AtithiSuite.Application.DTOs.RateInventory;
using AtithiSuite.Application.Services;
using AtithiSuite.Application.Services.Localization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/v1/rate-inventory")]
[Authorize]
[RequirePermission(ProductionPermissions.AdminManage)]
public sealed class RateInventoryController : ControllerBase
{
    private readonly IRateInventoryService _service;
    private readonly ILocalizationService _localizationService;

    public RateInventoryController(IRateInventoryService service, ILocalizationService localizationService)
    {
        _service = service;
        _localizationService = localizationService;
    }

    [HttpGet("lookups/hotels")]
    public async Task<IActionResult> GetHotels(CancellationToken cancellationToken) =>
        await OkOrClientClosed(token => _service.GetHotelsAsync(CurrentUserId, CanManageAll, CurrentHotelAccessClaimIds(), token), cancellationToken);

    [HttpGet("lookups/room-types")]
    public async Task<IActionResult> GetRoomTypes([FromQuery] Guid? hotelId, CancellationToken cancellationToken) =>
        await OkOrClientClosed(token => _service.GetRoomTypesAsync(hotelId, CurrentUserId, CanManageAll, CurrentHotelAccessClaimIds(), token), cancellationToken);

    [HttpGet("lookups/rate-plans")]
    public async Task<IActionResult> GetRatePlanLookups([FromQuery] Guid? hotelId, CancellationToken cancellationToken) =>
        await OkOrClientClosed(token => _service.GetRatePlanLookupsAsync(hotelId, CurrentUserId, CanManageAll, CurrentHotelAccessClaimIds(), token), cancellationToken);

    [HttpGet("lookups/meal-plans")]
    public async Task<IActionResult> GetMealPlanLookups(CancellationToken cancellationToken) =>
        await OkOrClientClosed(token => _service.GetMealPlanLookupsAsync(token), cancellationToken);

    [HttpGet("lookups/cancellation-policies")]
    public async Task<IActionResult> GetCancellationPolicyLookups([FromQuery] string? policyType, CancellationToken cancellationToken) =>
        await OkOrClientClosed(token => _service.GetCancellationPolicyLookupsAsync(policyType, token), cancellationToken);

    [HttpGet("meal-plans")]
    public async Task<IActionResult> GetMealPlans([FromQuery] RateInventoryListQuery query, CancellationToken cancellationToken) =>
        await OkOrClientClosed(token => _service.GetMealPlansAsync(query, token), cancellationToken);

    [HttpPost("meal-plans")]
    public async Task<IActionResult> CreateMealPlan([FromBody] UpsertMealPlanRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var created = await _service.CreateMealPlanAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetMealPlans), new { id = created.Id }, created);
        }
        catch (RateInventoryConflictException ex)
        {
            return Conflict(ToError(ex));
        }
        catch (RateInventoryValidationException ex)
        {
            return BadRequest(ToError(ex));
        }
    }

    [HttpPut("meal-plans/{id:int}")]
    public async Task<IActionResult> UpdateMealPlan(int id, [FromBody] UpsertMealPlanRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _service.UpdateMealPlanAsync(id, request, cancellationToken);
            return updated ? NoContent() : NotFound();
        }
        catch (RateInventoryConflictException ex)
        {
            return Conflict(ToError(ex));
        }
        catch (RateInventoryValidationException ex)
        {
            return BadRequest(ToError(ex));
        }
    }

    [HttpDelete("meal-plans/{id:int}")]
    public async Task<IActionResult> DeleteMealPlan(int id, CancellationToken cancellationToken) =>
        await _service.DeleteMealPlanAsync(id, cancellationToken) ? NoContent() : NotFound();

    [HttpGet("meal-plans/{id:int}/translations")]
    [HttpGet("/api/v1/meal-plans/{id:int}/translations")]
    [ProducesResponseType(typeof(MealPlanTranslationDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMealPlanTranslation(int id, [FromQuery] string languageCode = "en-IN", CancellationToken cancellationToken = default)
    {
        var result = await _localizationService.GetMealPlanTranslationAsync(id, languageCode, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPut("meal-plans/{id:int}/translations")]
    [HttpPut("/api/v1/meal-plans/{id:int}/translations")]
    [ProducesResponseType(typeof(MealPlanTranslationDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> SaveMealPlanTranslation(int id, [FromBody] MealPlanTranslationUpsertRequest request, CancellationToken cancellationToken)
    {
        var result = await _localizationService.SaveMealPlanTranslationAsync(id, request, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpGet("cancellation-policies")]
    public async Task<IActionResult> GetCancellationPolicies([FromQuery] RateInventoryListQuery query, CancellationToken cancellationToken) =>
        await OkOrClientClosed(token => _service.GetCancellationPoliciesAsync(query, token), cancellationToken);

    [HttpPost("cancellation-policies")]
    public async Task<IActionResult> CreateCancellationPolicy([FromBody] UpsertCancellationPolicyRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var created = await _service.CreateCancellationPolicyAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetCancellationPolicies), new { id = created.Id }, created);
        }
        catch (RateInventoryConflictException ex)
        {
            return Conflict(ToError(ex));
        }
        catch (RateInventoryValidationException ex)
        {
            return BadRequest(ToError(ex));
        }
    }

    [HttpPut("cancellation-policies/{id:int}")]
    public async Task<IActionResult> UpdateCancellationPolicy(int id, [FromBody] UpsertCancellationPolicyRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _service.UpdateCancellationPolicyAsync(id, request, cancellationToken);
            return updated ? NoContent() : NotFound();
        }
        catch (RateInventoryConflictException ex)
        {
            return Conflict(ToError(ex));
        }
        catch (RateInventoryValidationException ex)
        {
            return BadRequest(ToError(ex));
        }
    }

    [HttpDelete("cancellation-policies/{id:int}")]
    public async Task<IActionResult> DeleteCancellationPolicy(int id, CancellationToken cancellationToken) =>
        await _service.DeleteCancellationPolicyAsync(id, cancellationToken) ? NoContent() : NotFound();

    [HttpGet("cancellation-policies/{id:int}/translations")]
    [HttpGet("/api/v1/cancellation-policies/{id:int}/translations")]
    [ProducesResponseType(typeof(CancellationPolicyTranslationDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCancellationPolicyTranslation(int id, [FromQuery] string languageCode = "en-IN", CancellationToken cancellationToken = default)
    {
        var result = await _localizationService.GetCancellationPolicyTranslationAsync(id, languageCode, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPut("cancellation-policies/{id:int}/translations")]
    [HttpPut("/api/v1/cancellation-policies/{id:int}/translations")]
    [ProducesResponseType(typeof(CancellationPolicyTranslationDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> SaveCancellationPolicyTranslation(int id, [FromBody] CancellationPolicyTranslationUpsertRequest request, CancellationToken cancellationToken)
    {
        var result = await _localizationService.SaveCancellationPolicyTranslationAsync(id, request, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpGet("rate-plans")]
    public async Task<IActionResult> GetRatePlans([FromQuery] RateInventoryListQuery query, CancellationToken cancellationToken) =>
        await OkOrClientClosed(token => _service.GetRatePlansAsync(query, CurrentUserId, CanManageAll, CurrentHotelAccessClaimIds(), token), cancellationToken);

    [HttpPost("rate-plans")]
    public async Task<IActionResult> CreateRatePlan([FromBody] UpsertRatePlanRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var created = await _service.CreateRatePlanAsync(request, CurrentUserId, CanManageAll, CurrentHotelAccessClaimIds(), cancellationToken);
            return CreatedAtAction(nameof(GetRatePlans), new { id = created.Id }, created);
        }
        catch (RateInventoryConflictException ex)
        {
            return Conflict(ToError(ex));
        }
        catch (RateInventoryValidationException ex)
        {
            return BadRequest(ToError(ex));
        }
    }

    [HttpPut("rate-plans/{id:guid}")]
    public async Task<IActionResult> UpdateRatePlan(Guid id, [FromBody] UpsertRatePlanRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _service.UpdateRatePlanAsync(id, request, CurrentUserId, CanManageAll, CurrentHotelAccessClaimIds(), cancellationToken);
            return updated ? NoContent() : NotFound();
        }
        catch (RateInventoryConflictException ex)
        {
            return Conflict(ToError(ex));
        }
        catch (RateInventoryValidationException ex)
        {
            return BadRequest(ToError(ex));
        }
    }

    [HttpDelete("rate-plans/{id:guid}")]
    public async Task<IActionResult> DeleteRatePlan(Guid id, CancellationToken cancellationToken) =>
        await _service.DeleteRatePlanAsync(id, CurrentUserId, CanManageAll, CurrentHotelAccessClaimIds(), cancellationToken) ? NoContent() : NotFound();

    [HttpGet("rate-plans/{id:guid}/translations")]
    [HttpGet("/api/v1/rate-plans/{id:guid}/translations")]
    [ProducesResponseType(typeof(RatePlanTranslationDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetRatePlanTranslation(Guid id, [FromQuery] string languageCode = "en-IN", CancellationToken cancellationToken = default)
    {
        var result = await _localizationService.GetRatePlanTranslationAsync(id, languageCode, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPut("rate-plans/{id:guid}/translations")]
    [HttpPut("/api/v1/rate-plans/{id:guid}/translations")]
    [ProducesResponseType(typeof(RatePlanTranslationDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> SaveRatePlanTranslation(Guid id, [FromBody] RatePlanTranslationUpsertRequest request, CancellationToken cancellationToken)
    {
        var result = await _localizationService.SaveRatePlanTranslationAsync(id, request, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpGet("tax-profiles")]
    public async Task<IActionResult> GetTaxProfiles([FromQuery] RateInventoryListQuery query, CancellationToken cancellationToken) =>
        await OkOrClientClosed(token => _service.GetTaxProfilesAsync(query, token), cancellationToken);

    [HttpPost("tax-profiles")]
    public async Task<IActionResult> CreateTaxProfile([FromBody] UpsertTaxProfileRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var created = await _service.CreateTaxProfileAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetTaxProfiles), new { id = created.Id }, created);
        }
        catch (RateInventoryConflictException ex)
        {
            return Conflict(ToError(ex));
        }
        catch (RateInventoryValidationException ex)
        {
            return BadRequest(ToError(ex));
        }
    }

    [HttpPut("tax-profiles/{id:int}")]
    public async Task<IActionResult> UpdateTaxProfile(int id, [FromBody] UpsertTaxProfileRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _service.UpdateTaxProfileAsync(id, request, cancellationToken);
            return updated ? NoContent() : NotFound();
        }
        catch (RateInventoryConflictException ex)
        {
            return Conflict(ToError(ex));
        }
        catch (RateInventoryValidationException ex)
        {
            return BadRequest(ToError(ex));
        }
    }

    [HttpDelete("tax-profiles/{id:int}")]
    public async Task<IActionResult> DeleteTaxProfile(int id, CancellationToken cancellationToken) =>
        await _service.DeleteTaxProfileAsync(id, cancellationToken) ? NoContent() : NotFound();

    [HttpGet("room-rate-calendars")]
    public async Task<IActionResult> GetRoomRateCalendars([FromQuery] RateInventoryListQuery query, CancellationToken cancellationToken) =>
        await OkOrClientClosed(token => _service.GetRoomRateCalendarsAsync(query, CurrentUserId, CanManageAll, CurrentHotelAccessClaimIds(), token), cancellationToken);

    [HttpPost("room-rate-calendars")]
    public async Task<IActionResult> UpsertRoomRateCalendar([FromBody] UpsertRoomRateCalendarRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.UpsertRoomRateCalendarRangeAsync(request, CurrentUserId, CanManageAll, CurrentHotelAccessClaimIds(), cancellationToken));
        }
        catch (RateInventoryValidationException ex)
        {
            return BadRequest(ToError(ex));
        }
    }

    [HttpPut("room-rate-calendars/{id:guid}")]
    public async Task<IActionResult> UpdateRoomRateCalendar(Guid id, [FromBody] UpsertRoomRateCalendarRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _service.UpdateRoomRateCalendarAsync(id, request, CurrentUserId, CanManageAll, CurrentHotelAccessClaimIds(), cancellationToken);
            return updated ? NoContent() : NotFound();
        }
        catch (RateInventoryValidationException ex)
        {
            return BadRequest(ToError(ex));
        }
    }

    [HttpDelete("room-rate-calendars/{id:guid}")]
    public async Task<IActionResult> DeleteRoomRateCalendar(Guid id, CancellationToken cancellationToken) =>
        await _service.DeleteRoomRateCalendarAsync(id, CurrentUserId, CanManageAll, CurrentHotelAccessClaimIds(), cancellationToken) ? NoContent() : NotFound();

    [HttpGet("room-inventories")]
    public async Task<IActionResult> GetRoomInventories([FromQuery] RateInventoryListQuery query, CancellationToken cancellationToken) =>
        await OkOrClientClosed(token => _service.GetRoomInventoriesAsync(query, CurrentUserId, CanManageAll, CurrentHotelAccessClaimIds(), token), cancellationToken);

    [HttpPost("room-inventories")]
    public async Task<IActionResult> UpsertRoomInventory([FromBody] UpsertRoomInventoryRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.UpsertRoomInventoryRangeAsync(request, CurrentUserId, CanManageAll, CurrentHotelAccessClaimIds(), cancellationToken));
        }
        catch (RateInventoryValidationException ex)
        {
            return BadRequest(ToError(ex));
        }
    }

    [HttpPut("room-inventories/{id:guid}")]
    public async Task<IActionResult> UpdateRoomInventory(Guid id, [FromBody] UpsertRoomInventoryRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _service.UpdateRoomInventoryAsync(id, request, CurrentUserId, CanManageAll, CurrentHotelAccessClaimIds(), cancellationToken);
            return updated ? NoContent() : NotFound();
        }
        catch (RateInventoryValidationException ex)
        {
            return BadRequest(ToError(ex));
        }
    }

    [HttpDelete("room-inventories/{id:guid}")]
    public async Task<IActionResult> DeleteRoomInventory(Guid id, CancellationToken cancellationToken) =>
        await _service.DeleteRoomInventoryAsync(id, CurrentUserId, CanManageAll, CurrentHotelAccessClaimIds(), cancellationToken) ? NoContent() : NotFound();

    private static RateInventoryErrorResponse ToError(RateInventoryValidationException exception) => new()
    {
        Message = exception.Message,
        Errors = exception.Errors
    };

    private Guid CurrentUserId =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var id) ? id : Guid.Empty;

    private bool CanManageAll => User.IsInRole("Admin");

    private Guid[] CurrentHotelAccessClaimIds() =>
        User.Claims
            .Where(claim => claim.Type is "hotel_id" or "hotel_access" or "hotel")
            .SelectMany(claim => claim.Value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .Select(value => Guid.TryParse(value, out var hotelId) ? hotelId : Guid.Empty)
            .Where(hotelId => hotelId != Guid.Empty)
            .Distinct()
            .ToArray();

    private async Task<IActionResult> OkOrClientClosed<T>(
        Func<CancellationToken, Task<T>> action,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await action(cancellationToken));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return StatusCode(499);
        }
    }
}
