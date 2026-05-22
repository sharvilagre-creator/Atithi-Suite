using System.Security.Claims;
using AtithiSuite.API.Auth;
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
    private readonly IRoomMoveService _roomMoveService;

    public CheckInController(ICheckInService service, IRoomMoveService roomMoveService)
    {
        _service = service;
        _roomMoveService = roomMoveService;
    }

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

    [HttpGet("hotels/{hotelId:guid}/arrivals")]
    [RequirePermission(ProductionPermissions.BookingView)]
    [RequireHotelAccess]
    [ProducesResponseType(typeof(ArrivalListResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetHotelArrivals(Guid hotelId, [FromQuery] CheckInListQuery query, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.GetHotelArrivalsAsync(hotelId, query, cancellationToken));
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
    [HttpPost("bookings/{bookingId:guid}/room-assignments")]
    [RequirePermission(ProductionPermissions.CheckInPerform)]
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

    [HttpGet("bookings/{bookingId:guid}/available-rooms")]
    [ProducesResponseType(typeof(IReadOnlyList<AssignableRoomDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAvailableRooms(Guid bookingId, [FromQuery] AvailableRoomsRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.GetAvailableRoomsAsync(bookingId, request, cancellationToken));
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

    [HttpPost("room-assignments/{assignmentId:guid}/release")]
    [EnableRateLimiting("BookingPolicy")]
    [ProducesResponseType(typeof(OperationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ReleaseRoomAssignment(Guid assignmentId, [FromBody] ReleaseRoomAssignmentRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.ReleaseRoomAssignmentAsync(assignmentId, request, CurrentUserId(), cancellationToken));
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

    [HttpGet("bookings/{bookingId:guid}/check-in-readiness")]
    [ProducesResponseType(typeof(CheckInReadinessDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCheckInReadiness(Guid bookingId, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.GetCheckInReadinessAsync(bookingId, cancellationToken));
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

    [HttpPost("bookings/{bookingId:guid}/check-in")]
    [RequirePermission(ProductionPermissions.CheckInPerform)]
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

    [HttpGet("hotels/{hotelId:guid}/in-house-guests")]
    [RequirePermission(ProductionPermissions.BookingView)]
    [RequireHotelAccess]
    [ProducesResponseType(typeof(InHouseGuestsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetInHouseGuests(Guid hotelId, [FromQuery] InHouseGuestsQuery query, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.GetInHouseGuestsAsync(hotelId, query, cancellationToken));
        }
        catch (CheckInValidationException ex)
        {
            return BadRequest(new NewReservationErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
    }

    [HttpGet("bookings/{bookingId:guid}/registration-card")]
    [ProducesResponseType(typeof(RegistrationCardDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> GetRegistrationCard(Guid bookingId, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.GetRegistrationCardAsync(bookingId, cancellationToken));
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

    [HttpGet("bookings/{bookingId:guid}/room-move-options")]
    [Authorize(Policy = "room.move.view")]
    [ProducesResponseType(typeof(RoomMoveOptionsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> GetRoomMoveOptions(Guid bookingId, [FromQuery] RoomMoveOptionsQuery query, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _roomMoveService.GetOptionsAsync(bookingId, query, cancellationToken));
        }
        catch (RoomMoveValidationException ex)
        {
            return BadRequest(new NewReservationErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
        catch (RoomMoveNotFoundException ex)
        {
            return NotFound(new NewReservationErrorResponse { Message = ex.Message });
        }
        catch (RoomMoveConflictException ex)
        {
            return Conflict(new NewReservationErrorResponse { Message = ex.Message });
        }
    }

    [HttpPost("bookings/{bookingId:guid}/room-move")]
    [Authorize(Policy = "room.move.create")]
    [EnableRateLimiting("BookingPolicy")]
    [ProducesResponseType(typeof(RoomMoveOperationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> MoveRoom(Guid bookingId, [FromBody] RoomMoveRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _roomMoveService.MoveRoomAsync(bookingId, request, CurrentUserId(), cancellationToken));
        }
        catch (RoomMoveValidationException ex)
        {
            return BadRequest(new NewReservationErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
        catch (RoomMoveNotFoundException ex)
        {
            return NotFound(new NewReservationErrorResponse { Message = ex.Message });
        }
        catch (RoomMoveConflictException ex)
        {
            return Conflict(new NewReservationErrorResponse { Message = ex.Message });
        }
    }

    [HttpGet("bookings/{bookingId:guid}/room-move-history")]
    [Authorize(Policy = "room.move.history.view")]
    [ProducesResponseType(typeof(RoomMoveHistoryResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetRoomMoveHistory(Guid bookingId, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _roomMoveService.GetHistoryAsync(bookingId, cancellationToken));
        }
        catch (RoomMoveValidationException ex)
        {
            return BadRequest(new NewReservationErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
        catch (RoomMoveNotFoundException ex)
        {
            return NotFound(new NewReservationErrorResponse { Message = ex.Message });
        }
    }

    private Guid CurrentUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(raw, out var id) ? id : Guid.Empty;
    }
}
