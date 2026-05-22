using AtithiSuite.API.Auth;
using AtithiSuite.Application.DTOs.Booking;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/v1/bookings")]
[Authorize(Roles = "Admin,Manager,Staff")]
public sealed class BookingQuoteController : ControllerBase
{
    private readonly IBookingQuoteService _service;

    public BookingQuoteController(IBookingQuoteService service) => _service = service;

    [HttpPost("quote")]
    [RequirePermission(ProductionPermissions.BookingCreate)]
    [RequireHotelAccess]
    [EnableRateLimiting("BookingPolicy")]
    [ProducesResponseType(typeof(BookingQuoteResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BookingQuoteErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(BookingQuoteErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Quote([FromBody] BookingQuoteRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.QuoteAsync(request, cancellationToken));
        }
        catch (BookingQuoteValidationException ex)
        {
            return BadRequest(new BookingQuoteErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
        catch (BookingQuoteNotFoundException ex)
        {
            return NotFound(new BookingQuoteErrorResponse { Message = ex.Message });
        }
    }
}
