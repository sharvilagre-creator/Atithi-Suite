using System.Security.Claims;
using AtithiSuite.API.Auth;
using AtithiSuite.Application.DTOs.Hotel;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/hotels")]
public class HotelsController : ControllerBase
{
    private readonly IHotelService _hotelService;

    public HotelsController(IHotelService hotelService) => _hotelService = hotelService;

    private Guid CurrentUserId =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var hotel = await _hotelService.GetByIdAsync(id);
        return hotel is null ? NotFound() : Ok(hotel);
    }

    [Authorize]
    [RequirePermission(ProductionPermissions.AdminManage)]
    [HttpGet("my")]
    public async Task<IActionResult> GetMyHotels()
    {
        var hotels = await _hotelService.GetByOwnerAsync(CurrentUserId);
        return Ok(hotels);
    }

    [Authorize]
    [RequirePermission(ProductionPermissions.AdminManage)]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateHotelRequest request)
    {
        var id = await _hotelService.CreateAsync(request, CurrentUserId);
        return CreatedAtAction(nameof(GetById), new { id }, new { id });
    }

    [Authorize]
    [RequirePermission(ProductionPermissions.AdminManage)]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateHotelRequest request)
    {
        var ok = await _hotelService.UpdateAsync(id, request, CurrentUserId);
        return ok ? NoContent() : NotFound();
    }

    [Authorize]
    [RequirePermission(ProductionPermissions.AdminManage)]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Deactivate(Guid id)
    {
        var ok = await _hotelService.DeactivateAsync(id, CurrentUserId);
        return ok ? NoContent() : NotFound();
    }

    [Authorize]
    [RequirePermission(ProductionPermissions.AdminManage)]
    [HttpDelete("admin/{id:guid}")]
    public async Task<IActionResult> AdminDeactivate(Guid id)
    {
        var ok = await _hotelService.AdminDeactivateAsync(id);
        return ok ? NoContent() : NotFound();
    }
}
