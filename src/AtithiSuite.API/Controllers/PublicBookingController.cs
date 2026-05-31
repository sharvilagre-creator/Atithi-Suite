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
[Produces("application/json")]
[ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status429TooManyRequests)]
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

    [HttpGet("hotels/{hotelId:guid}/rooms")]
    [EnableRateLimiting(ProductionRatePolicies.PublicApi)]
    [ProducesResponseType(typeof(IReadOnlyList<PublicRoomTypeDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetRooms(Guid hotelId, CancellationToken cancellationToken)
    {
        try { return Ok(await _service.GetPublicHotelRoomsAsync(hotelId, cancellationToken)); }
        catch (CustomerApiValidationException ex) { return BadRequest(new CustomerApiErrorResponse { Message = ex.Message, Errors = ex.Errors }); }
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

    [HttpGet("hotels/{hotelId:guid}/amenities")]
    [EnableRateLimiting(ProductionRatePolicies.PublicApi)]
    [ProducesResponseType(typeof(IReadOnlyList<string>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetAmenities(Guid hotelId, CancellationToken cancellationToken)
    {
        try { return Ok(await _service.GetPublicHotelAmenitiesAsync(hotelId, cancellationToken)); }
        catch (CustomerApiValidationException ex) { return BadRequest(new CustomerApiErrorResponse { Message = ex.Message, Errors = ex.Errors }); }
    }

    [HttpGet("hotels/{hotelId:guid}/policies")]
    [EnableRateLimiting(ProductionRatePolicies.PublicApi)]
    [ProducesResponseType(typeof(IReadOnlyList<string>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetPolicies(Guid hotelId, CancellationToken cancellationToken)
    {
        try { return Ok(await _service.GetPublicHotelPoliciesAsync(hotelId, cancellationToken)); }
        catch (CustomerApiValidationException ex) { return BadRequest(new CustomerApiErrorResponse { Message = ex.Message, Errors = ex.Errors }); }
    }

    [HttpGet("hotels/{hotelId:guid}/gallery")]
    [EnableRateLimiting(ProductionRatePolicies.PublicApi)]
    [ProducesResponseType(typeof(IReadOnlyList<string>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetGallery(Guid hotelId, CancellationToken cancellationToken)
    {
        try { return Ok(await _service.GetPublicHotelGalleryAsync(hotelId, cancellationToken)); }
        catch (CustomerApiValidationException ex) { return BadRequest(new CustomerApiErrorResponse { Message = ex.Message, Errors = ex.Errors }); }
    }

    [HttpGet("hotels/{hotelId:guid}/theme")]
    [EnableRateLimiting(ProductionRatePolicies.PublicApi)]
    [ProducesResponseType(typeof(PublicThemeDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetHotelTheme(Guid hotelId, CancellationToken cancellationToken)
    {
        try { return Ok(await _service.GetPublicThemeAsync(hotelId, cancellationToken)); }
        catch (CustomerApiValidationException ex) { return BadRequest(new CustomerApiErrorResponse { Message = ex.Message, Errors = ex.Errors }); }
        catch (CustomerApiNotFoundException ex) { return NotFound(new CustomerApiErrorResponse { Message = ex.Message }); }
    }

    [HttpGet("site-config")]
    [EnableRateLimiting(ProductionRatePolicies.PublicApi)]
    [ProducesResponseType(typeof(PublicSiteConfigDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSiteConfig(CancellationToken cancellationToken) =>
        Ok(await _service.GetPublicSiteConfigAsync(cancellationToken));

    [HttpGet("languages")]
    [EnableRateLimiting(ProductionRatePolicies.PublicApi)]
    [ProducesResponseType(typeof(IReadOnlyList<PublicLanguageDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetLanguages(CancellationToken cancellationToken) =>
        Ok(await _service.GetPublicLanguagesAsync(cancellationToken));

    [HttpGet("theme")]
    [EnableRateLimiting(ProductionRatePolicies.PublicApi)]
    [ProducesResponseType(typeof(PublicThemeDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTheme(CancellationToken cancellationToken) =>
        Ok(await _service.GetPublicThemeAsync(null, cancellationToken));

    [HttpGet("hotels/{hotelId:guid}/reviews")]
    [EnableRateLimiting(ProductionRatePolicies.PublicApi)]
    [ProducesResponseType(typeof(PublicReviewSummaryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetReviews(Guid hotelId, CancellationToken cancellationToken)
    {
        try { return Ok(await _service.GetPublicHotelReviewsAsync(hotelId, cancellationToken)); }
        catch (CustomerApiValidationException ex) { return BadRequest(new CustomerApiErrorResponse { Message = ex.Message, Errors = ex.Errors }); }
    }

    [HttpPost("availability/search")]
    [EnableRateLimiting(ProductionRatePolicies.PublicAvailability)]
    [ProducesResponseType(typeof(CustomerAvailabilitySearchResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SearchAvailability([FromBody] CustomerAvailabilitySearchRequest? request, CancellationToken cancellationToken)
    {
        if (request is null)
        {
            return BadRequest(BodyRequired());
        }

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
    [EnableRateLimiting(ProductionRatePolicies.PublicAvailability)]
    [ProducesResponseType(typeof(CustomerAvailabilityOptionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Quote([FromBody] CustomerBookingQuoteRequest? request, CancellationToken cancellationToken)
    {
        if (request is null)
        {
            return BadRequest(BodyRequired());
        }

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

    private static CustomerApiErrorResponse BodyRequired() => new()
    {
        Message = "Request body is required.",
        Errors = new Dictionary<string, string[]> { ["body"] = ["Request body is required."] }
    };
}
