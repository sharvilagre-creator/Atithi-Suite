using AtithiSuite.API.Auth;
using AtithiSuite.Application.DTOs.RateInventory;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/v1/rate-inventory")]
[Authorize(Roles = RoomSetupAuthorization.SetupRoles)]
[RequirePermission(ProductionPermissions.AdminManage)]
public sealed class RateInventoryController : ControllerBase
{
    private readonly IRateInventoryService _service;

    public RateInventoryController(IRateInventoryService service) => _service = service;

    [HttpGet("lookups/hotels")]
    public async Task<IActionResult> GetHotels(CancellationToken cancellationToken) =>
        await OkOrClientClosed(token => _service.GetHotelsAsync(token), cancellationToken);

    [HttpGet("lookups/room-types")]
    public async Task<IActionResult> GetRoomTypes([FromQuery] Guid? hotelId, CancellationToken cancellationToken) =>
        await OkOrClientClosed(token => _service.GetRoomTypesAsync(hotelId, token), cancellationToken);

    [HttpGet("lookups/rate-plans")]
    public async Task<IActionResult> GetRatePlanLookups([FromQuery] Guid? hotelId, CancellationToken cancellationToken) =>
        await OkOrClientClosed(token => _service.GetRatePlanLookupsAsync(hotelId, token), cancellationToken);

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

    [HttpGet("rate-plans")]
    public async Task<IActionResult> GetRatePlans([FromQuery] RateInventoryListQuery query, CancellationToken cancellationToken) =>
        await OkOrClientClosed(token => _service.GetRatePlansAsync(query, token), cancellationToken);

    [HttpPost("rate-plans")]
    public async Task<IActionResult> CreateRatePlan([FromBody] UpsertRatePlanRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var created = await _service.CreateRatePlanAsync(request, cancellationToken);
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
            var updated = await _service.UpdateRatePlanAsync(id, request, cancellationToken);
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
        await _service.DeleteRatePlanAsync(id, cancellationToken) ? NoContent() : NotFound();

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
        await OkOrClientClosed(token => _service.GetRoomRateCalendarsAsync(query, token), cancellationToken);

    [HttpPost("room-rate-calendars")]
    public async Task<IActionResult> UpsertRoomRateCalendar([FromBody] UpsertRoomRateCalendarRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.UpsertRoomRateCalendarRangeAsync(request, cancellationToken));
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
            var updated = await _service.UpdateRoomRateCalendarAsync(id, request, cancellationToken);
            return updated ? NoContent() : NotFound();
        }
        catch (RateInventoryValidationException ex)
        {
            return BadRequest(ToError(ex));
        }
    }

    [HttpDelete("room-rate-calendars/{id:guid}")]
    public async Task<IActionResult> DeleteRoomRateCalendar(Guid id, CancellationToken cancellationToken) =>
        await _service.DeleteRoomRateCalendarAsync(id, cancellationToken) ? NoContent() : NotFound();

    [HttpGet("room-inventories")]
    public async Task<IActionResult> GetRoomInventories([FromQuery] RateInventoryListQuery query, CancellationToken cancellationToken) =>
        await OkOrClientClosed(token => _service.GetRoomInventoriesAsync(query, token), cancellationToken);

    [HttpPost("room-inventories")]
    public async Task<IActionResult> UpsertRoomInventory([FromBody] UpsertRoomInventoryRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.UpsertRoomInventoryRangeAsync(request, cancellationToken));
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
            var updated = await _service.UpdateRoomInventoryAsync(id, request, cancellationToken);
            return updated ? NoContent() : NotFound();
        }
        catch (RateInventoryValidationException ex)
        {
            return BadRequest(ToError(ex));
        }
    }

    [HttpDelete("room-inventories/{id:guid}")]
    public async Task<IActionResult> DeleteRoomInventory(Guid id, CancellationToken cancellationToken) =>
        await _service.DeleteRoomInventoryAsync(id, cancellationToken) ? NoContent() : NotFound();

    private static RateInventoryErrorResponse ToError(RateInventoryValidationException exception) => new()
    {
        Message = exception.Message,
        Errors = exception.Errors
    };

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
