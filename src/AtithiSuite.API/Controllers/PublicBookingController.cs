using AtithiSuite.Application.DTOs.Customer;
using AtithiSuite.Application.Services;
using AtithiSuite.API.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/v1/public")]
[AllowAnonymous]
public sealed class PublicBookingController : ControllerBase
{
    private readonly ICustomerBookingService _service;

    public PublicBookingController(ICustomerBookingService service) => _service = service;

    [HttpGet("hotels")]
    [EnableRateLimiting(ProductionRatePolicies.PublicApi)]
    [ProducesResponseType(typeof(CustomerPagedResult<PublicHotelSummaryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SearchHotels([FromQuery] PublicHotelSearchQuery query, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.SearchPublicHotelsAsync(query, cancellationToken));
        }
        catch (CustomerApiValidationException ex)
        {
            return BadRequest(new CustomerApiErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
    }

    [HttpGet("hotels/{hotelId:guid}")]
    [EnableRateLimiting(ProductionRatePolicies.PublicApi)]
    [ProducesResponseType(typeof(PublicHotelDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetHotel(Guid hotelId, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.GetPublicHotelAsync(hotelId, cancellationToken));
        }
        catch (CustomerApiValidationException ex)
        {
            return BadRequest(new CustomerApiErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
        catch (CustomerApiNotFoundException ex)
        {
            return NotFound(new CustomerApiErrorResponse { Message = ex.Message });
        }
    }

    [HttpGet("hotels/{hotelId:guid}/rooms/{roomTypeId:guid}")]
    [EnableRateLimiting(ProductionRatePolicies.PublicApi)]
    [ProducesResponseType(typeof(PublicRoomTypeDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetRoom(Guid hotelId, Guid roomTypeId, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.GetPublicRoomTypeAsync(hotelId, roomTypeId, cancellationToken));
        }
        catch (CustomerApiValidationException ex)
        {
            return BadRequest(new CustomerApiErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
        catch (CustomerApiNotFoundException ex)
        {
            return NotFound(new CustomerApiErrorResponse { Message = ex.Message });
        }
    }

    [HttpPost("availability/search")]
    [EnableRateLimiting(ProductionRatePolicies.PublicApi)]
    [ProducesResponseType(typeof(CustomerAvailabilitySearchResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SearchAvailability([FromBody] CustomerAvailabilitySearchRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.SearchAvailabilityAsync(request, cancellationToken));
        }
        catch (CustomerApiValidationException ex)
        {
            return BadRequest(new CustomerApiErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
        catch (CustomerApiNotFoundException ex)
        {
            return NotFound(new CustomerApiErrorResponse { Message = ex.Message });
        }
    }

    [HttpPost("bookings/quote")]
    [EnableRateLimiting(ProductionRatePolicies.PublicApi)]
    [ProducesResponseType(typeof(CustomerAvailabilityOptionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Quote([FromBody] CustomerBookingQuoteRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.QuoteAsync(request, cancellationToken));
        }
        catch (CustomerApiValidationException ex)
        {
            return BadRequest(new CustomerApiErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
        catch (CustomerApiNotFoundException ex)
        {
            return NotFound(new CustomerApiErrorResponse { Message = ex.Message });
        }
    }
}
