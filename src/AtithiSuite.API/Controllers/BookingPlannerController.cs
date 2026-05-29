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

    [HttpPost("/api/v1/booking-planner/move-preview")]
    [RequirePermission(ProductionPermissions.PlannerDragMove)]
    [RequireHotelAccess]
    [EnableRateLimiting("BookingPolicy")]
    [ProducesResponseType(typeof(BookingPlannerMovePreviewResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BookingPlannerErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> MovePreview([FromBody] BookingPlannerMovePreviewRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.PreviewMoveAsync(request, CurrentUserId(), cancellationToken));
        }
        catch (BookingPlannerValidationException ex)
        {
            return BadRequest(new BookingPlannerErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
    }

    [HttpPost("/api/v1/booking-planner/move")]
    [RequirePermission(ProductionPermissions.PlannerDragMove)]
    [RequireHotelAccess]
    [EnableRateLimiting("BookingPolicy")]
    [ProducesResponseType(typeof(BookingPlannerMoveResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BookingPlannerErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Move([FromBody] BookingPlannerMoveRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.MoveAsync(request, CurrentUserId(), cancellationToken));
        }
        catch (BookingPlannerValidationException ex)
        {
            return BadRequest(new BookingPlannerErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
        catch (BookingPlannerConflictException ex)
        {
            return Conflict(new BookingPlannerErrorResponse { Message = ex.Message });
        }
    }

    [HttpPost("/api/v1/booking-planner/resize-preview")]
    [RequirePermission(ProductionPermissions.PlannerResizeBooking)]
    [RequireHotelAccess]
    [EnableRateLimiting("BookingPolicy")]
    [ProducesResponseType(typeof(BookingPlannerResizePreviewResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BookingPlannerErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ResizePreview([FromBody] BookingPlannerResizePreviewRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.PreviewResizeAsync(request, CurrentUserId(), cancellationToken));
        }
        catch (BookingPlannerValidationException ex)
        {
            return BadRequest(new BookingPlannerErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
    }

    [HttpPost("/api/v1/booking-planner/resize")]
    [RequirePermission(ProductionPermissions.PlannerResizeBooking)]
    [RequireHotelAccess]
    [EnableRateLimiting("BookingPolicy")]
    [ProducesResponseType(typeof(BookingPlannerResizeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BookingPlannerErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Resize([FromBody] BookingPlannerResizeRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.ResizeAsync(request, CurrentUserId(), cancellationToken));
        }
        catch (BookingPlannerValidationException ex)
        {
            return BadRequest(new BookingPlannerErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
        catch (BookingPlannerConflictException ex)
        {
            return Conflict(new BookingPlannerErrorResponse { Message = ex.Message });
        }
    }

    [HttpGet("/api/v1/bookings/{bookingId:guid}/quick-view")]
    [RequirePermission(ProductionPermissions.PlannerView)]
    [RequireHotelAccess]
    [EnableRateLimiting("SearchPolicy")]
    [ProducesResponseType(typeof(BookingPlannerQuickViewResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(BookingPlannerErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> QuickView(Guid bookingId, [FromQuery] Guid? hotelId, CancellationToken cancellationToken)
    {
        try
        {
            var response = await _service.GetQuickViewAsync(bookingId, CurrentUserId(), cancellationToken);
            return response is null ? NotFound() : Ok(response);
        }
        catch (BookingPlannerValidationException ex)
        {
            return BadRequest(new BookingPlannerErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
    }

    [HttpGet("/api/v1/bookings/{bookingId:guid}/modification-history")]
    [RequirePermission(ProductionPermissions.PlannerView)]
    [RequireHotelAccess]
    [EnableRateLimiting("SearchPolicy")]
    [ProducesResponseType(typeof(IReadOnlyList<BookingPlannerModificationHistoryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BookingPlannerErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ModificationHistory(Guid bookingId, [FromQuery] Guid? hotelId, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.GetModificationHistoryAsync(bookingId, hotelId, CurrentUserId(), cancellationToken));
        }
        catch (BookingPlannerValidationException ex)
        {
            return BadRequest(new BookingPlannerErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
    }

    [HttpPost("/api/v1/bookings/{bookingId:guid}/room-split-preview")]
    [RequirePermission(ProductionPermissions.PlannerSplitRoom)]
    [RequireHotelAccess]
    [EnableRateLimiting("BookingPolicy")]
    [ProducesResponseType(typeof(BookingPlannerRoomSplitPreviewResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BookingPlannerErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> RoomSplitPreview(Guid bookingId, [FromBody] BookingPlannerRoomSplitPreviewRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.PreviewSplitAsync(bookingId, request, CurrentUserId(), cancellationToken));
        }
        catch (BookingPlannerValidationException ex)
        {
            return BadRequest(new BookingPlannerErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
    }

    [HttpPost("/api/v1/bookings/{bookingId:guid}/room-split")]
    [RequirePermission(ProductionPermissions.PlannerSplitRoom)]
    [RequireHotelAccess]
    [EnableRateLimiting("BookingPolicy")]
    [ProducesResponseType(typeof(BookingPlannerRoomSplitResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BookingPlannerErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RoomSplit(Guid bookingId, [FromBody] BookingPlannerRoomSplitRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.SplitAsync(bookingId, request, CurrentUserId(), cancellationToken));
        }
        catch (BookingPlannerValidationException ex)
        {
            return BadRequest(new BookingPlannerErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
        catch (BookingPlannerConflictException ex)
        {
            return Conflict(new BookingPlannerErrorResponse { Message = ex.Message });
        }
    }

    [HttpPost("/api/v1/bookings/{bookingId:guid}/room-merge-preview")]
    [RequirePermission(ProductionPermissions.PlannerMergeRoom)]
    [RequireHotelAccess]
    [EnableRateLimiting("BookingPolicy")]
    [ProducesResponseType(typeof(BookingPlannerRoomMergePreviewResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BookingPlannerErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> RoomMergePreview(Guid bookingId, [FromBody] BookingPlannerRoomMergePreviewRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.PreviewMergeAsync(bookingId, request, CurrentUserId(), cancellationToken));
        }
        catch (BookingPlannerValidationException ex)
        {
            return BadRequest(new BookingPlannerErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
    }

    [HttpPost("/api/v1/bookings/{bookingId:guid}/room-merge")]
    [RequirePermission(ProductionPermissions.PlannerMergeRoom)]
    [RequireHotelAccess]
    [EnableRateLimiting("BookingPolicy")]
    [ProducesResponseType(typeof(BookingPlannerRoomMergeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BookingPlannerErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RoomMerge(Guid bookingId, [FromBody] BookingPlannerRoomMergeRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.MergeAsync(bookingId, request, CurrentUserId(), cancellationToken));
        }
        catch (BookingPlannerValidationException ex)
        {
            return BadRequest(new BookingPlannerErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
        catch (BookingPlannerConflictException ex)
        {
            return Conflict(new BookingPlannerErrorResponse { Message = ex.Message });
        }
    }

    private Guid CurrentUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(raw, out var id) ? id : Guid.Empty;
    }
}
