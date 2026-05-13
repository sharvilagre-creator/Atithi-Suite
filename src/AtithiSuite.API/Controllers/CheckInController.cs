using System.Security.Claims;
using AtithiSuite.Application.DTOs.Booking;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/v1")]
[Authorize(Roles = "Admin,Manager,Staff")]
public sealed class CheckInController : ControllerBase
{
    private readonly ICheckInService _service;

    public CheckInController(ICheckInService service) => _service = service;

    [HttpGet("check-in/arrivals")]
    [ProducesResponseType(typeof(IReadOnlyList<ArrivalBookingDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetArrivals([FromQuery] CheckInListQuery query, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.GetArrivalsAsync(query, cancellationToken));
        }
        catch (CheckInValidationException ex)
        {
            return BadRequest(new NewReservationErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
    }

    [HttpGet("bookings/{bookingId:guid}/room-assignment-options")]
    [ProducesResponseType(typeof(RoomAssignmentOptionsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetRoomAssignmentOptions(Guid bookingId, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.GetRoomAssignmentOptionsAsync(bookingId, cancellationToken));
        }
        catch (CheckInValidationException ex)
        {
            return BadRequest(new NewReservationErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
        catch (CheckInNotFoundException ex)
        {
            return NotFound(new NewReservationErrorResponse { Message = ex.Message });
        }
    }

    [HttpPost("bookings/{bookingId:guid}/assign-room")]
    [EnableRateLimiting("BookingPolicy")]
    [ProducesResponseType(typeof(RoomAssignmentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> AssignRoom(Guid bookingId, [FromBody] AssignRoomRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.AssignRoomAsync(bookingId, request, CurrentUserId(), cancellationToken));
        }
        catch (CheckInValidationException ex)
        {
            return BadRequest(new NewReservationErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
        catch (CheckInNotFoundException ex)
        {
            return NotFound(new NewReservationErrorResponse { Message = ex.Message });
        }
        catch (CheckInConflictException ex)
        {
            return Conflict(new NewReservationErrorResponse { Message = ex.Message });
        }
    }

    [HttpPost("bookings/{bookingId:guid}/check-in")]
    [EnableRateLimiting("BookingPolicy")]
    [ProducesResponseType(typeof(CheckInResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CheckIn(Guid bookingId, [FromBody] CheckInRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.CheckInAsync(bookingId, request, CurrentUserId(), cancellationToken));
        }
        catch (CheckInValidationException ex)
        {
            return BadRequest(new NewReservationErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
        catch (CheckInNotFoundException ex)
        {
            return NotFound(new NewReservationErrorResponse { Message = ex.Message });
        }
        catch (CheckInConflictException ex)
        {
            return Conflict(new NewReservationErrorResponse { Message = ex.Message });
        }
    }

    private Guid CurrentUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(raw, out var id) ? id : Guid.Empty;
    }
}
