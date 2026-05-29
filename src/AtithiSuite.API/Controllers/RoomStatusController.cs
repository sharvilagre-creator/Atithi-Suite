using System.Security.Claims;
using AtithiSuite.API.Auth;
using AtithiSuite.Application.DTOs.Booking;
using AtithiSuite.Application.DTOs.Housekeeping;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/v1")]
[Authorize(Roles = "Admin,Manager,Staff,Housekeeping Staff,Housekeeping Supervisor,Maintenance Staff,Maintenance Supervisor")]
public sealed class RoomStatusController : ControllerBase
{
    private readonly IRoomStatusService _service;

    public RoomStatusController(IRoomStatusService service) => _service = service;

    [HttpGet("hotels/{hotelId:guid}/housekeeping/room-status-board")]
    [RequirePermission(ProductionPermissions.HousekeepingTaskUpdate)]
    [RequireHotelAccess]
    [Authorize(Policy = HousekeepingPermissions.DashboardView)]
    [ProducesResponseType(typeof(RoomStatusBoardResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetBoard(Guid hotelId, [FromQuery] RoomStatusBoardQuery query, CancellationToken cancellationToken) =>
        await Execute(() => _service.GetBoardAsync(hotelId, query, CurrentUserId(), cancellationToken));

    [HttpGet("rooms/{roomId:guid}/status-history")]
    [Authorize(Policy = RoomStatusPermissions.HistoryView)]
    [ProducesResponseType(typeof(RoomStatusHistoryResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetHistory(Guid roomId, [FromQuery] RoomStatusHistoryQuery query, CancellationToken cancellationToken) =>
        await Execute(() => _service.GetHistoryAsync(roomId, query, CurrentUserId(), cancellationToken));

    private async Task<IActionResult> Execute<T>(Func<Task<T>> action)
    {
        try
        {
            return Ok(await action());
        }
        catch (HousekeepingValidationException ex)
        {
            return BadRequest(new NewReservationErrorResponse { Message = ex.Message, Errors = new Dictionary<string, string[]>(ex.Errors) });
        }
        catch (HousekeepingNotFoundException ex)
        {
            return NotFound(new NewReservationErrorResponse { Message = ex.Message });
        }
    }

    private Guid CurrentUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(raw, out var userId) ? userId : Guid.Empty;
    }
}
