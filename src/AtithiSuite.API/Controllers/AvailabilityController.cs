using AtithiSuite.API.Auth;
using AtithiSuite.Application.DTOs.Availability;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/v1/availability")]
[Authorize(Roles = "Admin,Manager,Staff")]
public sealed class AvailabilityController : ControllerBase
{
    private readonly IAvailabilitySearchService _service;

    public AvailabilityController(IAvailabilitySearchService service) => _service = service;

    [HttpPost("search")]
    [RequirePermission(ProductionPermissions.BookingView)]
    [RequireHotelAccess]
    [EnableRateLimiting("SearchPolicy")]
    [ProducesResponseType(typeof(AvailabilitySearchResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(AvailabilityErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Search([FromBody] AvailabilitySearchRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.SearchAsync(request, cancellationToken));
        }
        catch (AvailabilityValidationException ex)
        {
            return BadRequest(new AvailabilityErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
        catch (AvailabilityNotFoundException)
        {
            return NotFound();
        }
    }
}
