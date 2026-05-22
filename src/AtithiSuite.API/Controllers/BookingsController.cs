using System.Security.Claims;
using AtithiSuite.API.Auth;
using AtithiSuite.Application.DTOs.Booking;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/bookings")]
[Authorize]
public class BookingsController : ControllerBase
{
    private readonly IBookingService _bookingService;

    public BookingsController(IBookingService bookingService) => _bookingService = bookingService;

    private Guid CurrentUserId =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpPost]
    [EnableRateLimiting(ProductionRatePolicies.CustomerApi)]
    [Authorize(Policy = "customer.self-service")]
    public async Task<IActionResult> Create([FromBody] CreateBookingRequest request)
    {
        var booking = await _bookingService.CreateAsync(request, CurrentUserId);
        if (booking is null) return BadRequest(new { error = "No rooms available." });
        return CreatedAtAction(nameof(GetById), new { id = booking.BookingId }, booking);
    }

    [HttpGet("{id:guid}")]
    [EnableRateLimiting(ProductionRatePolicies.CustomerApi)]
    [Authorize(Policy = "customer.self-service")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var booking = await _bookingService.GetByIdAsync(id, CurrentUserId);
        return booking is null ? NotFound() : Ok(booking);
    }

    [HttpGet("my")]
    [EnableRateLimiting(ProductionRatePolicies.CustomerApi)]
    [Authorize(Policy = "customer.self-service")]
    public async Task<IActionResult> GetMy()
    {
        var bookings = await _bookingService.GetMyBookingsAsync(CurrentUserId);
        return Ok(bookings);
    }

    [HttpDelete("{id:guid}")]
    [EnableRateLimiting(ProductionRatePolicies.CustomerApi)]
    [Authorize(Policy = "customer.self-service")]
    public async Task<IActionResult> Cancel(Guid id)
    {
        var (success, error) = await _bookingService.CancelAsync(id, CurrentUserId);
        if (!success) return BadRequest(new { error });
        return NoContent();
    }

    [HttpPost("expire-pending")]
    [Authorize(Roles = "Admin")]
    [RequirePermission(ProductionPermissions.AdminManage)]
    public async Task<IActionResult> ExpirePending([FromQuery] int olderThanMinutes = 30)
    {
        var expiredCount = await _bookingService.ExpirePendingAsync(olderThanMinutes);
        return Ok(new { expiredCount });
    }

    [HttpGet("hotel/{hotelId:guid}")]
    [Authorize(Roles = "Owner,Admin")]
    [RequirePermission(ProductionPermissions.BookingView)]
    [RequireHotelAccess]
    public async Task<IActionResult> GetByHotel(Guid hotelId)
    {
        var bookings = await _bookingService.GetByHotelAsync(hotelId, CurrentUserId);
        return Ok(bookings);
    }
}
