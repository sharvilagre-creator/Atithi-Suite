using AtithiSuite.Application.DTOs.Hotel;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Core.Queries;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/search")]
public class SearchController : ControllerBase
{
    private readonly IHotelRepository _hotelRepo;

    public SearchController(IHotelRepository hotelRepo) => _hotelRepo = hotelRepo;

    [HttpGet("hotels")]
    [EnableRateLimiting("SearchPolicy")]
    public async Task<IActionResult> Search([FromQuery] HotelSearchRequestDto req)
    {
        if (req.CheckIn >= req.CheckOut)
            return BadRequest(new { error = "Check-out must be after check-in." });

        var searchReq = new HotelSearchRequest(
            City:     req.City,
            CheckIn:  DateOnly.FromDateTime(req.CheckIn),
            CheckOut: DateOnly.FromDateTime(req.CheckOut),
            Adults:   req.Adults,
            Rooms:    req.Rooms
        );

        var results = await _hotelRepo.SearchAsync(searchReq);
        return Ok(results);
    }
}
