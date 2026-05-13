using System.Security.Claims;
using AtithiSuite.Application.DTOs.Booking;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/v1/bookings")]
[Authorize(Roles = "Admin,Manager,Staff")]
public sealed class BookingsV1Controller : ControllerBase
{
    private readonly INewReservationService _service;
    private readonly IWalkInBookingService _walkInService;

    public BookingsV1Controller(INewReservationService service, IWalkInBookingService walkInService)
    {
        _service = service;
        _walkInService = walkInService;
    }

    [HttpPost]
    [EnableRateLimiting("BookingPolicy")]
    [ProducesResponseType(typeof(NewReservationResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status409Conflict)]
    /// <remarks>
    /// Example request:
    ///
    ///     POST /api/v1/bookings
    ///     {
    ///       "hotelId": "11111111-1111-1111-1111-111111111111",
    ///       "bookingType": "Phone",
    ///       "bookingSourceId": 3,
    ///       "checkInDate": "2026-06-01",
    ///       "checkoutDate": "2026-06-04",
    ///       "adults": 2,
    ///       "children": 1,
    ///       "infants": 0,
    ///       "totalRooms": 1,
    ///       "paymentOption": "PayAtHotel",
    ///       "bookingAction": "ConfirmBooking",
    ///       "customer": { "customerTypeId": 1, "firstName": "Asha", "mobileNumber": "+919876543210" },
    ///       "roomLines": [{ "lineNumber": 1, "roomTypeId": "22222222-2222-2222-2222-222222222222", "ratePlanId": "33333333-3333-3333-3333-333333333333", "numberOfRooms": 1, "adults": 2, "children": 1 }],
    ///       "guests": [{ "guestInputId": 1, "guestTypeId": 1, "isPrimaryGuest": true, "firstName": "Asha", "roomLineNumber": 1 }],
    ///       "payment": { "paymentStatus": "Unpaid", "paymentAmount": 0, "paymentMode": "PayAtHotel" }
    ///     }
    ///
    /// Example response:
    ///
    ///     201 Created
    ///     { "bookingId": "55555555-5555-5555-5555-555555555555", "bookingNumber": "BK-000123", "bookingStatus": "Confirmed", "paymentStatus": "Unpaid" }
    /// </remarks>
    public async Task<IActionResult> Create([FromBody] NewReservationRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var response = await _service.CreateAsync(request, CurrentUserId(), cancellationToken);
            return Created($"/api/v1/bookings/{response.BookingId}", response);
        }
        catch (NewReservationValidationException ex)
        {
            return BadRequest(new NewReservationErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
        catch (NewReservationNotFoundException ex)
        {
            return NotFound(new NewReservationErrorResponse { Message = ex.Message });
        }
        catch (NewReservationConflictException ex)
        {
            return Conflict(new NewReservationErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
    }

    [HttpPost("{bookingId:guid}/confirm")]
    [EnableRateLimiting("BookingPolicy")]
    [ProducesResponseType(typeof(ConfirmReservationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Confirm(Guid bookingId, [FromBody] ConfirmReservationRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.ConfirmAsync(bookingId, request, CurrentUserId(), cancellationToken));
        }
        catch (NewReservationValidationException ex)
        {
            return BadRequest(new NewReservationErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
        catch (NewReservationNotFoundException ex)
        {
            return NotFound(new NewReservationErrorResponse { Message = ex.Message });
        }
        catch (NewReservationConflictException ex)
        {
            return Conflict(new NewReservationErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
    }

    [HttpPost("walk-in/quote")]
    [EnableRateLimiting("BookingPolicy")]
    [ProducesResponseType(typeof(WalkInQuoteResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> QuoteWalkIn([FromBody] WalkInQuoteRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _walkInService.QuoteAsync(request, cancellationToken));
        }
        catch (WalkInBookingValidationException ex)
        {
            return BadRequest(new NewReservationErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
        catch (WalkInBookingNotFoundException ex)
        {
            return NotFound(new NewReservationErrorResponse { Message = ex.Message });
        }
    }

    [HttpPost("walk-in/check-availability")]
    [EnableRateLimiting("BookingPolicy")]
    [ProducesResponseType(typeof(WalkInAvailabilityResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CheckWalkInAvailability([FromBody] WalkInAvailabilityRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _walkInService.CheckAvailabilityAsync(request, cancellationToken));
        }
        catch (WalkInBookingValidationException ex)
        {
            return BadRequest(new NewReservationErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
        catch (WalkInBookingConflictException ex)
        {
            return Conflict(new NewReservationErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
    }

    [HttpPost("walk-in")]
    [EnableRateLimiting("BookingPolicy")]
    [ProducesResponseType(typeof(WalkInBookingResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateWalkIn([FromBody] WalkInBookingRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var response = await _walkInService.SubmitAsync(request, CurrentUserId(), cancellationToken);
            return Created($"/api/v1/bookings/{response.BookingId}", response);
        }
        catch (WalkInBookingValidationException ex)
        {
            return BadRequest(new NewReservationErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
        catch (WalkInBookingNotFoundException ex)
        {
            return NotFound(new NewReservationErrorResponse { Message = ex.Message });
        }
        catch (WalkInBookingConflictException ex)
        {
            return Conflict(new NewReservationErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
        catch (NewReservationValidationException ex)
        {
            return BadRequest(new NewReservationErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
        catch (NewReservationNotFoundException ex)
        {
            return NotFound(new NewReservationErrorResponse { Message = ex.Message });
        }
        catch (NewReservationConflictException ex)
        {
            return Conflict(new NewReservationErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
    }

    [HttpGet("/api/v1/guests/search")]
    [EnableRateLimiting("SearchPolicy")]
    [ProducesResponseType(typeof(IReadOnlyList<WalkInGuestSearchResult>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> SearchGuests([FromQuery] Guid? hotelId, [FromQuery] string? mobileNumber, [FromQuery] string? documentNumber, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _walkInService.SearchGuestsAsync(hotelId, mobileNumber, documentNumber, cancellationToken));
        }
        catch (WalkInBookingValidationException ex)
        {
            return BadRequest(new NewReservationErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
    }

    private Guid CurrentUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(raw, out var id) ? id : Guid.Empty;
    }
}
