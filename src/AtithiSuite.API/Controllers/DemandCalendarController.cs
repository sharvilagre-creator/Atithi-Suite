using System.Security.Claims;
using AtithiSuite.API.Auth;
using AtithiSuite.Application.DTOs.RateInventory;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Authorize(Roles = "Admin,Manager,Staff")]
public sealed class DemandCalendarController : ControllerBase
{
    private readonly IDemandCalendarService _service;

    public DemandCalendarController(IDemandCalendarService service) => _service = service;

    [HttpGet("/api/v1/hotels/{hotelId:guid}/planner-overlays")]
    [RequirePermission(ProductionPermissions.PlannerOverlayView)]
    [RequireHotelAccess]
    [EnableRateLimiting("SearchPolicy")]
    [ProducesResponseType(typeof(PlannerOverlayResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(DemandCalendarErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetPlannerOverlays(Guid hotelId, [FromQuery] PlannerOverlayQuery query, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.GetPlannerOverlaysAsync(hotelId, query, CurrentUserId(), cancellationToken));
        }
        catch (DemandCalendarValidationException ex)
        {
            return BadRequest(new DemandCalendarErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
    }

    [HttpGet("/api/v1/holiday-calendars")]
    [RequirePermission(ProductionPermissions.HolidayCalendarView)]
    [EnableRateLimiting("SearchPolicy")]
    [ProducesResponseType(typeof(IReadOnlyList<HolidayCalendarDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(DemandCalendarErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ListHolidayCalendars([FromQuery] HolidayCalendarListQuery query, CancellationToken cancellationToken) =>
        await DemandCalendarAction(() => _service.ListHolidayCalendarsAsync(query, cancellationToken));

    [HttpPost("/api/v1/holiday-calendars")]
    [RequirePermission(ProductionPermissions.HolidayCalendarCreate)]
    [ProducesResponseType(typeof(HolidayCalendarDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(DemandCalendarErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> CreateHolidayCalendar([FromBody] UpsertHolidayCalendarRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var created = await _service.CreateHolidayCalendarAsync(request, CurrentUserId(), cancellationToken);
            return Created($"/api/v1/holiday-calendars/{created.HolidayCalendarId}", created);
        }
        catch (DemandCalendarValidationException ex)
        {
            return BadRequest(new DemandCalendarErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
    }

    [HttpPut("/api/v1/holiday-calendars/{holidayCalendarId:guid}")]
    [RequirePermission(ProductionPermissions.HolidayCalendarEdit)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(DemandCalendarErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> UpdateHolidayCalendar(Guid holidayCalendarId, [FromBody] UpsertHolidayCalendarRequest request, CancellationToken cancellationToken) =>
        await DemandCalendarNoContent(() => _service.UpdateHolidayCalendarAsync(holidayCalendarId, request, CurrentUserId(), cancellationToken));

    [HttpDelete("/api/v1/holiday-calendars/{holidayCalendarId:guid}")]
    [RequirePermission(ProductionPermissions.HolidayCalendarDelete)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(DemandCalendarErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> DeleteHolidayCalendar(Guid holidayCalendarId, CancellationToken cancellationToken) =>
        await DemandCalendarNoContent(() => _service.DeleteHolidayCalendarAsync(holidayCalendarId, cancellationToken));

    [HttpGet("/api/v1/holiday-calendars/{holidayCalendarId:guid}/items")]
    [RequirePermission(ProductionPermissions.HolidayCalendarView)]
    [EnableRateLimiting("SearchPolicy")]
    [ProducesResponseType(typeof(IReadOnlyList<HolidayCalendarItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(DemandCalendarErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ListHolidayCalendarItems(Guid holidayCalendarId, [FromQuery] HolidayCalendarItemListQuery query, CancellationToken cancellationToken) =>
        await DemandCalendarAction(() => _service.ListHolidayCalendarItemsAsync(holidayCalendarId, query, cancellationToken));

    [HttpPost("/api/v1/holiday-calendars/{holidayCalendarId:guid}/items")]
    [RequirePermission(ProductionPermissions.HolidayCalendarEdit)]
    [ProducesResponseType(typeof(HolidayCalendarItemDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(DemandCalendarErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> CreateHolidayCalendarItem(Guid holidayCalendarId, [FromBody] UpsertHolidayCalendarItemRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var created = await _service.CreateHolidayCalendarItemAsync(holidayCalendarId, request, CurrentUserId(), cancellationToken);
            return Created($"/api/v1/holiday-calendar-items/{created.HolidayCalendarItemId}", created);
        }
        catch (DemandCalendarValidationException ex)
        {
            return BadRequest(new DemandCalendarErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
    }

    [HttpPut("/api/v1/holiday-calendar-items/{holidayCalendarItemId:guid}")]
    [RequirePermission(ProductionPermissions.HolidayCalendarEdit)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(DemandCalendarErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> UpdateHolidayCalendarItem(Guid holidayCalendarItemId, [FromBody] UpsertHolidayCalendarItemRequest request, CancellationToken cancellationToken) =>
        await DemandCalendarNoContent(() => _service.UpdateHolidayCalendarItemAsync(holidayCalendarItemId, request, CurrentUserId(), cancellationToken));

    [HttpDelete("/api/v1/holiday-calendar-items/{holidayCalendarItemId:guid}")]
    [RequirePermission(ProductionPermissions.HolidayCalendarDelete)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(DemandCalendarErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> DeleteHolidayCalendarItem(Guid holidayCalendarItemId, CancellationToken cancellationToken) =>
        await DemandCalendarNoContent(() => _service.DeleteHolidayCalendarItemAsync(holidayCalendarItemId, cancellationToken));

    [HttpGet("/api/v1/hotels/{hotelId:guid}/holiday-calendar-mappings")]
    [RequirePermission(ProductionPermissions.HolidayCalendarView)]
    [RequireHotelAccess]
    [EnableRateLimiting("SearchPolicy")]
    [ProducesResponseType(typeof(IReadOnlyList<HotelHolidayCalendarMappingDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(DemandCalendarErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ListHotelHolidayCalendarMappings(Guid hotelId, CancellationToken cancellationToken) =>
        await DemandCalendarAction(() => _service.ListHotelHolidayCalendarMappingsAsync(hotelId, cancellationToken));

    [HttpPost("/api/v1/hotels/{hotelId:guid}/holiday-calendar-mappings")]
    [RequirePermission(ProductionPermissions.HolidayCalendarEdit)]
    [RequireHotelAccess]
    [ProducesResponseType(typeof(HotelHolidayCalendarMappingDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(DemandCalendarErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> CreateHotelHolidayCalendarMapping(Guid hotelId, [FromBody] UpsertHotelHolidayCalendarMappingRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var created = await _service.CreateHotelHolidayCalendarMappingAsync(hotelId, request, CurrentUserId(), cancellationToken);
            return Created($"/api/v1/hotels/{hotelId}/holiday-calendar-mappings/{created.Id}", created);
        }
        catch (DemandCalendarValidationException ex)
        {
            return BadRequest(new DemandCalendarErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
    }

    [HttpPut("/api/v1/hotels/{hotelId:guid}/holiday-calendar-mappings/{mappingId:guid}")]
    [RequirePermission(ProductionPermissions.HolidayCalendarEdit)]
    [RequireHotelAccess]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(DemandCalendarErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> UpdateHotelHolidayCalendarMapping(Guid hotelId, Guid mappingId, [FromBody] UpsertHotelHolidayCalendarMappingRequest request, CancellationToken cancellationToken) =>
        await DemandCalendarNoContent(() => _service.UpdateHotelHolidayCalendarMappingAsync(hotelId, mappingId, request, CurrentUserId(), cancellationToken));

    [HttpDelete("/api/v1/holiday-calendar-mappings/{mappingId:guid}")]
    [RequirePermission(ProductionPermissions.HolidayCalendarDelete)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(DemandCalendarErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> DeleteHotelHolidayCalendarMapping(Guid mappingId, CancellationToken cancellationToken) =>
        await DemandCalendarNoContent(() => _service.DeleteHotelHolidayCalendarMappingAsync(mappingId, cancellationToken));

    [HttpPost("/api/v1/holiday-calendars/{holidayCalendarId:guid}/imports")]
    [RequirePermission(ProductionPermissions.HolidayCalendarImport)]
    [ProducesResponseType(typeof(HolidayImportBatchDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(DemandCalendarErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ImportHolidayCalendarItems(Guid holidayCalendarId, [FromBody] HolidayImportRequest request, CancellationToken cancellationToken) =>
        await DemandCalendarAction(() => _service.ImportHolidayCalendarItemsAsync(holidayCalendarId, request, CurrentUserId(), cancellationToken));

    [HttpGet("/api/v1/hotels/{hotelId:guid}/seasons")]
    [RequirePermission(ProductionPermissions.SeasonView)]
    [RequireHotelAccess]
    [EnableRateLimiting("SearchPolicy")]
    [ProducesResponseType(typeof(IReadOnlyList<SeasonDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(DemandCalendarErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ListSeasons(Guid hotelId, [FromQuery] SeasonListQuery query, CancellationToken cancellationToken) =>
        await DemandCalendarAction(() => _service.ListSeasonsAsync(hotelId, query, cancellationToken));

    [HttpPost("/api/v1/hotels/{hotelId:guid}/seasons")]
    [RequirePermission(ProductionPermissions.SeasonCreate)]
    [RequireHotelAccess]
    [ProducesResponseType(typeof(SeasonDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(DemandCalendarErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> CreateSeason(Guid hotelId, [FromBody] UpsertSeasonRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var created = await _service.CreateSeasonAsync(hotelId, request, CurrentUserId(), cancellationToken);
            return Created($"/api/v1/hotels/{hotelId}/seasons/{created.SeasonId}", created);
        }
        catch (DemandCalendarValidationException ex)
        {
            return BadRequest(new DemandCalendarErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
    }

    [HttpPut("/api/v1/hotels/{hotelId:guid}/seasons/{seasonId:guid}")]
    [RequirePermission(ProductionPermissions.SeasonEdit)]
    [RequireHotelAccess]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(DemandCalendarErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> UpdateSeason(Guid hotelId, Guid seasonId, [FromBody] UpsertSeasonRequest request, CancellationToken cancellationToken) =>
        await DemandCalendarNoContent(() => _service.UpdateSeasonAsync(hotelId, seasonId, request, CurrentUserId(), cancellationToken));

    [HttpDelete("/api/v1/seasons/{seasonId:guid}")]
    [RequirePermission(ProductionPermissions.SeasonEdit)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(DemandCalendarErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> DeleteSeason(Guid seasonId, CancellationToken cancellationToken) =>
        await DemandCalendarNoContent(() => _service.DeleteSeasonAsync(seasonId, cancellationToken));

    [HttpGet("/api/v1/seasons/{seasonId:guid}/date-ranges")]
    [RequirePermission(ProductionPermissions.SeasonView)]
    [EnableRateLimiting("SearchPolicy")]
    [ProducesResponseType(typeof(IReadOnlyList<SeasonDateRangeDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(DemandCalendarErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ListSeasonDateRanges(Guid seasonId, CancellationToken cancellationToken) =>
        await DemandCalendarAction(() => _service.ListSeasonDateRangesAsync(seasonId, cancellationToken));

    [HttpPost("/api/v1/seasons/{seasonId:guid}/date-ranges")]
    [RequirePermission(ProductionPermissions.SeasonEdit)]
    [ProducesResponseType(typeof(SeasonDateRangeDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(DemandCalendarErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> CreateSeasonDateRange(Guid seasonId, [FromBody] UpsertSeasonDateRangeRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var created = await _service.CreateSeasonDateRangeAsync(seasonId, request, CurrentUserId(), cancellationToken);
            return Created($"/api/v1/season-date-ranges/{created.SeasonDateRangeId}", created);
        }
        catch (DemandCalendarValidationException ex)
        {
            return BadRequest(new DemandCalendarErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
    }

    [HttpPut("/api/v1/season-date-ranges/{seasonDateRangeId:guid}")]
    [RequirePermission(ProductionPermissions.SeasonEdit)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(DemandCalendarErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> UpdateSeasonDateRange(Guid seasonDateRangeId, [FromBody] UpsertSeasonDateRangeRequest request, CancellationToken cancellationToken) =>
        await DemandCalendarNoContent(() => _service.UpdateSeasonDateRangeAsync(seasonDateRangeId, request, CurrentUserId(), cancellationToken));

    [HttpDelete("/api/v1/season-date-ranges/{seasonDateRangeId:guid}")]
    [RequirePermission(ProductionPermissions.SeasonEdit)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(DemandCalendarErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> DeleteSeasonDateRange(Guid seasonDateRangeId, CancellationToken cancellationToken) =>
        await DemandCalendarNoContent(() => _service.DeleteSeasonDateRangeAsync(seasonDateRangeId, cancellationToken));

    [HttpGet("/api/v1/seasons/{seasonId:guid}/rate-rules")]
    [RequirePermission(ProductionPermissions.SeasonRateRuleManage)]
    [EnableRateLimiting("SearchPolicy")]
    [ProducesResponseType(typeof(IReadOnlyList<SeasonRateRuleDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(DemandCalendarErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ListSeasonRateRules(Guid seasonId, CancellationToken cancellationToken) =>
        await DemandCalendarAction(() => _service.ListSeasonRateRulesAsync(seasonId, cancellationToken));

    [HttpPost("/api/v1/seasons/{seasonId:guid}/rate-rules")]
    [RequirePermission(ProductionPermissions.SeasonRateRuleManage)]
    [ProducesResponseType(typeof(SeasonRateRuleDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(DemandCalendarErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> CreateSeasonRateRule(Guid seasonId, [FromBody] UpsertSeasonRateRuleRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var created = await _service.CreateSeasonRateRuleAsync(seasonId, request, CurrentUserId(), cancellationToken);
            return Created($"/api/v1/season-rate-rules/{created.SeasonRateRuleId}", created);
        }
        catch (DemandCalendarValidationException ex)
        {
            return BadRequest(new DemandCalendarErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
    }

    [HttpPut("/api/v1/season-rate-rules/{seasonRateRuleId:guid}")]
    [RequirePermission(ProductionPermissions.SeasonRateRuleManage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(DemandCalendarErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> UpdateSeasonRateRule(Guid seasonRateRuleId, [FromBody] UpsertSeasonRateRuleRequest request, CancellationToken cancellationToken) =>
        await DemandCalendarNoContent(() => _service.UpdateSeasonRateRuleAsync(seasonRateRuleId, request, CurrentUserId(), cancellationToken));

    [HttpDelete("/api/v1/season-rate-rules/{seasonRateRuleId:guid}")]
    [RequirePermission(ProductionPermissions.SeasonRateRuleManage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(DemandCalendarErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> DeleteSeasonRateRule(Guid seasonRateRuleId, CancellationToken cancellationToken) =>
        await DemandCalendarNoContent(() => _service.DeleteSeasonRateRuleAsync(seasonRateRuleId, cancellationToken));

    [HttpPost("/api/v1/season-rate-rules/{seasonRateRuleId:guid}/submit-approval")]
    [RequirePermission(ProductionPermissions.SeasonRateRuleManage)]
    [ProducesResponseType(typeof(SeasonRateRuleDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(DemandCalendarErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> SubmitSeasonRateRuleForApproval(Guid seasonRateRuleId, CancellationToken cancellationToken) =>
        await DemandCalendarNullableAction(() => _service.SubmitSeasonRateRuleForApprovalAsync(seasonRateRuleId, CurrentUserId(), cancellationToken));

    [HttpPost("/api/v1/season-rate-rules/{seasonRateRuleId:guid}/approve")]
    [RequirePermission(ProductionPermissions.RateRuleApprove)]
    [ProducesResponseType(typeof(SeasonRateRuleDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(DemandCalendarErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ApproveSeasonRateRule(Guid seasonRateRuleId, CancellationToken cancellationToken) =>
        await DemandCalendarNullableAction(() => _service.ApproveSeasonRateRuleAsync(seasonRateRuleId, CurrentUserId(), cancellationToken));

    [HttpPost("/api/v1/season-rate-rules/{seasonRateRuleId:guid}/apply")]
    [RequirePermission(ProductionPermissions.RateRuleApply)]
    [ProducesResponseType(typeof(ApplySeasonRateRuleResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(DemandCalendarErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ApplySeasonRateRule(Guid seasonRateRuleId, CancellationToken cancellationToken) =>
        await DemandCalendarNullableAction(() => _service.ApplySeasonRateRuleAsync(seasonRateRuleId, CurrentUserId(), cancellationToken));

    private Guid CurrentUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(raw, out var id) ? id : Guid.Empty;
    }

    private async Task<IActionResult> DemandCalendarAction<T>(Func<Task<T>> action)
    {
        try
        {
            return Ok(await action());
        }
        catch (DemandCalendarValidationException ex)
        {
            return BadRequest(new DemandCalendarErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
    }

    private async Task<IActionResult> DemandCalendarNullableAction<T>(Func<Task<T?>> action)
    {
        try
        {
            var result = await action();
            return result is null ? NotFound() : Ok(result);
        }
        catch (DemandCalendarValidationException ex)
        {
            return BadRequest(new DemandCalendarErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
    }

    private async Task<IActionResult> DemandCalendarNoContent(Func<Task<bool>> action)
    {
        try
        {
            return await action() ? NoContent() : NotFound();
        }
        catch (DemandCalendarValidationException ex)
        {
            return BadRequest(new DemandCalendarErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
    }
}
