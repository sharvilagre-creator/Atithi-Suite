using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/amenities")]
public class AmenitiesController : ControllerBase
{
    private readonly IAmenityLookupService _amenityLookupService;

    public AmenitiesController(IAmenityLookupService amenityLookupService) =>
        _amenityLookupService = amenityLookupService;

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        return Ok(await _amenityLookupService.ListActiveAmenitiesAsync(cancellationToken));
    }
}
