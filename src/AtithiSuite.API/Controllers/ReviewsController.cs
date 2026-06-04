using System.Security.Claims;
using AtithiSuite.Application.DTOs.Review;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/reviews")]
public class ReviewsController : ControllerBase
{
    private readonly IReviewService _reviewService;

    public ReviewsController(IReviewService reviewService) => _reviewService = reviewService;

    private Guid CurrentUserId =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [Authorize(Policy = "customer.self-service")]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateReviewRequest request)
    {
        var (success, error) = await _reviewService.CreateAsync(request, CurrentUserId);
        if (!success) return BadRequest(new { error });
        return StatusCode(201, new { message = "Review submitted." });
    }

    [HttpGet("hotel/{hotelId:guid}")]
    public async Task<IActionResult> GetByHotel(Guid hotelId)
    {
        var reviews = await _reviewService.GetByHotelAsync(hotelId);
        return Ok(reviews);
    }
}
