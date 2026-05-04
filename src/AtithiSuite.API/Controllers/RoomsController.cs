using System.Security.Claims;
using AtithiSuite.Application.DTOs.Room;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/rooms")]
public class RoomsController : ControllerBase
{
    private readonly IRoomService _roomService;

    public RoomsController(IRoomService roomService) => _roomService = roomService;

    private Guid CurrentUserId =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [Authorize(Roles = "Owner")]
    [HttpPost("types")]
    public async Task<IActionResult> CreateRoomType([FromBody] CreateRoomTypeRequest request)
    {
        var id = await _roomService.CreateRoomTypeAsync(request, CurrentUserId);
        return CreatedAtAction(null, new { id }, new { id });
    }

    [Authorize(Roles = "Owner")]
    [HttpPost]
    public async Task<IActionResult> CreateRoom([FromBody] CreateRoomRequest request)
    {
        var id = await _roomService.CreateRoomAsync(request, CurrentUserId);
        return CreatedAtAction(null, new { id }, new { id });
    }

    [Authorize(Roles = "Owner")]
    [HttpPut("{roomId:guid}/availability")]
    public async Task<IActionResult> BlockDates(Guid roomId, [FromBody] BlockDatesRequest request)
    {
        var ok = await _roomService.BlockDatesAsync(roomId, request, CurrentUserId);
        return ok ? NoContent() : NotFound();
    }
}
