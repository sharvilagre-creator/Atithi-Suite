using System.Security.Claims;
using AtithiSuite.API.Auth;
using AtithiSuite.Application.DTOs.Booking;
using AtithiSuite.Application.DTOs.Housekeeping;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/v1")]
[Authorize]
public sealed class RoomBlocksController : ControllerBase
{
    private readonly IRoomBlockService _service;

    public RoomBlocksController(IRoomBlockService service) => _service = service;

    [HttpGet("hotels/{hotelId:guid}/room-blocks")]
    [RequireHotelAccess]
    [Authorize(Policy = RoomBlockPermissions.View)]
    [ProducesResponseType(typeof(RoomBlockListResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetBlocks(Guid hotelId, [FromQuery] RoomBlockListQuery query, CancellationToken cancellationToken) =>
        await Execute(() => _service.GetBlocksAsync(hotelId, query, CurrentUserId(), cancellationToken));

    [HttpPost("rooms/{roomId:guid}/blocks")]
    [RequireHotelAccess]
    [Authorize(Policy = RoomBlockPermissions.Create)]
    [ProducesResponseType(typeof(HousekeepingApiResponse<RoomMaintenanceBlockDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateBlock(Guid roomId, [FromBody] CreateRoomBlockRequest request, CancellationToken cancellationToken) =>
        await Execute(() => _service.CreateBlockAsync(roomId, request, CurrentUserId(), cancellationToken));

    [HttpPost("room-blocks/{blockId:guid}/release")]
    [Authorize(Policy = RoomBlockPermissions.Release)]
    [ProducesResponseType(typeof(HousekeepingApiResponse<RoomMaintenanceBlockDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ReleaseBlock(Guid blockId, [FromBody] ReleaseRoomBlockRequest request, CancellationToken cancellationToken) =>
        await Execute(() => _service.ReleaseBlockAsync(blockId, request, CurrentUserId(), cancellationToken));

    [HttpPost("room-blocks/{blockId:guid}/cancel")]
    [Authorize(Policy = RoomBlockPermissions.Release)]
    [ProducesResponseType(typeof(HousekeepingApiResponse<RoomMaintenanceBlockDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CancelBlock(Guid blockId, [FromBody] ReleaseRoomBlockRequest request, CancellationToken cancellationToken) =>
        await Execute(() => _service.CancelBlockAsync(blockId, request, CurrentUserId(), cancellationToken));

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
        catch (HousekeepingRepositoryException ex) when (ex.IsConflict)
        {
            return Conflict(new NewReservationErrorResponse { Message = ex.Message });
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    private Guid CurrentUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(raw, out var userId) ? userId : Guid.Empty;
    }
}
