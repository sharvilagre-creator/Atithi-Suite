using AtithiSuite.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/amenities")]
public class AmenitiesController : ControllerBase
{
    private readonly AppDbContext _context;

    public AmenitiesController(AppDbContext context) => _context = context;

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var amenities = await _context.Amenities
            .Where(a => !a.IsDeleted && a.Status == "Active")
            .OrderBy(a => a.DisplayOrder)
            .ThenBy(a => a.Name)
            .Select(a => new { a.AmenityId, a.Name })
            .ToListAsync();

        return Ok(amenities);
    }
}
