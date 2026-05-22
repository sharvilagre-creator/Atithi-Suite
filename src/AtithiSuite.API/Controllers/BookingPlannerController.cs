using System.Security.Claims;
using AtithiSuite.API.Auth;
using AtithiSuite.Application.DTOs.Booking;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Authorize(Roles = "Admin,Manager,Staff")]
public sealed class BookingPlannerController : ControllerBase
{
    private readonly IBookingPlannerService _service;

    public BookingPlannerController(IBookingPlannerService service) => _service = service;

    [HttpGet("/api/v1/hotels/{hotelId:guid}/booking-planner")]
    [RequirePermission(ProductionPermissions.BookingView)]
    [RequireHotelAccess]
    [EnableRateLimiting("SearchPolicy")]
    [ProducesResponseType(typeof(BookingPlannerResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BookingPlannerErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetPlanner(Guid hotelId, [FromQuery] BookingPlannerQuery query, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.GetPlannerAsync(hotelId, query, CurrentUserId(), cancellationToken));
        }
        catch (BookingPlannerValidationException ex)
        {
            return BadRequest(new BookingPlannerErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
    }

    [HttpGet("/api/v1/hotels/{hotelId:guid}/booking-summary/day")]
    [RequirePermission(ProductionPermissions.BookingView)]
    [RequireHotelAccess]
    [EnableRateLimiting("SearchPolicy")]
    [ProducesResponseType(typeof(BookingPlannerDaySummaryResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BookingPlannerErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetDaySummary(Guid hotelId, [FromQuery] BookingPlannerDaySummaryQuery query, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.GetDaySummaryAsync(hotelId, query, CurrentUserId(), cancellationToken));
        }
        catch (BookingPlannerValidationException ex)
        {
            return BadRequest(new BookingPlannerErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
    }

    [HttpGet("/api/v1/hotels/{hotelId:guid}/booking-summary/month")]
    [RequirePermission(ProductionPermissions.BookingView)]
    [RequireHotelAccess]
    [EnableRateLimiting("SearchPolicy")]
    [ProducesResponseType(typeof(BookingPlannerMonthSummaryResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BookingPlannerErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetMonthSummary(Guid hotelId, [FromQuery] BookingPlannerMonthSummaryQuery query, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.GetMonthSummaryAsync(hotelId, query, CurrentUserId(), cancellationToken));
        }
        catch (BookingPlannerValidationException ex)
        {
            return BadRequest(new BookingPlannerErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
    }

    private Guid CurrentUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(raw, out var id) ? id : Guid.Empty;
    }
}
