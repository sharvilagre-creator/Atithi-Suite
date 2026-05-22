using System.Security.Claims;
using AtithiSuite.API.Auth;
using AtithiSuite.Application.DTOs.RoomSetup;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/v1")]
[Authorize(Roles = RoomSetupAuthorization.SetupRoles)]
[RequirePermission(ProductionPermissions.AdminManage)]
public class RoomSetupController : ControllerBase
{
    private readonly IRoomSetupService _roomSetupService;

    public RoomSetupController(IRoomSetupService roomSetupService) =>
        _roomSetupService = roomSetupService;

    [HttpGet("room-setup/health")]
    public async Task<IActionResult> GetHealth(CancellationToken cancellationToken)
    {
        var ready = await _roomSetupService.IsReadyAsync(cancellationToken);
        return Ok(new { ready });
    }

    [HttpGet("bed-types")]
    public async Task<IActionResult> GetBedTypes([FromQuery] RoomSetupListQuery query, CancellationToken cancellationToken) =>
        Ok(await _roomSetupService.GetBedTypesAsync(query, cancellationToken));

    [HttpPost("bed-types")]
    public async Task<IActionResult> CreateBedType([FromBody] UpsertBedTypeRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var created = await _roomSetupService.CreateBedTypeAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetBedTypes), new { id = created.Id }, created);
        }
        catch (RoomSetupConflictException ex)
        {
            return Conflict(ToError(ex));
        }
        catch (RoomSetupValidationException ex)
        {
            return BadRequest(ToError(ex));
        }
    }

    [HttpPut("bed-types/{id:long}")]
    public async Task<IActionResult> UpdateBedType(long id, [FromBody] UpsertBedTypeRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _roomSetupService.UpdateBedTypeAsync(id, request, cancellationToken);
            return updated ? NoContent() : NotFound();
        }
        catch (RoomSetupConflictException ex)
        {
            return Conflict(ToError(ex));
        }
        catch (RoomSetupValidationException ex)
        {
            return BadRequest(ToError(ex));
        }
    }

    [HttpDelete("bed-types/{id:long}")]
    public async Task<IActionResult> DeleteBedType(long id, CancellationToken cancellationToken)
    {
        var deleted = await _roomSetupService.SoftDeleteBedTypeAsync(id, cancellationToken);
        return deleted ? NoContent() : NotFound();
    }

    [HttpGet("room-view-types")]
    public async Task<IActionResult> GetRoomViewTypes([FromQuery] RoomSetupListQuery query, CancellationToken cancellationToken) =>
        Ok(await _roomSetupService.GetRoomViewTypesAsync(query, cancellationToken));

    [HttpPost("room-view-types")]
    public async Task<IActionResult> CreateRoomViewType([FromBody] UpsertRoomViewTypeRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var created = await _roomSetupService.CreateRoomViewTypeAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetRoomViewTypes), new { id = created.Id }, created);
        }
        catch (RoomSetupConflictException ex)
        {
            return Conflict(ToError(ex));
        }
        catch (RoomSetupValidationException ex)
        {
            return BadRequest(ToError(ex));
        }
    }

    [HttpPut("room-view-types/{id:long}")]
    public async Task<IActionResult> UpdateRoomViewType(long id, [FromBody] UpsertRoomViewTypeRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _roomSetupService.UpdateRoomViewTypeAsync(id, request, cancellationToken);
            return updated ? NoContent() : NotFound();
        }
        catch (RoomSetupConflictException ex)
        {
            return Conflict(ToError(ex));
        }
        catch (RoomSetupValidationException ex)
        {
            return BadRequest(ToError(ex));
        }
    }

    [HttpDelete("room-view-types/{id:long}")]
    public async Task<IActionResult> DeleteRoomViewType(long id, CancellationToken cancellationToken)
    {
        var deleted = await _roomSetupService.SoftDeleteRoomViewTypeAsync(id, cancellationToken);
        return deleted ? NoContent() : NotFound();
    }

    [HttpGet("hotels/{hotelId:guid}/buildings")]
    [RequireHotelAccess]
    public async Task<IActionResult> GetBuildings(Guid hotelId, CancellationToken cancellationToken) =>
        Ok(await _roomSetupService.GetBuildingsAsync(hotelId, cancellationToken));

    [HttpPost("hotels/{hotelId:guid}/buildings")]
    [RequireHotelAccess]
    public async Task<IActionResult> CreateBuilding(Guid hotelId, [FromBody] UpsertBuildingRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var created = await _roomSetupService.CreateBuildingAsync(hotelId, request, CurrentUserId(), cancellationToken);
            return CreatedAtAction(nameof(GetBuildings), new { hotelId, id = created.Id }, created);
        }
        catch (RoomSetupConflictException ex)
        {
            return Conflict(ToError(ex));
        }
        catch (RoomSetupValidationException ex)
        {
            return BadRequest(ToError(ex));
        }
    }

    [HttpPut("hotels/{hotelId:guid}/buildings/{id:long}")]
    [RequireHotelAccess]
    public async Task<IActionResult> UpdateBuilding(Guid hotelId, long id, [FromBody] UpsertBuildingRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _roomSetupService.UpdateBuildingAsync(hotelId, id, request, CurrentUserId(), cancellationToken);
            return updated ? NoContent() : NotFound();
        }
        catch (RoomSetupConflictException ex)
        {
            return Conflict(ToError(ex));
        }
        catch (RoomSetupValidationException ex)
        {
            return BadRequest(ToError(ex));
        }
    }

    [HttpDelete("hotels/{hotelId:guid}/buildings/{id:long}")]
    [RequireHotelAccess]
    public async Task<IActionResult> DeleteBuilding(Guid hotelId, long id, CancellationToken cancellationToken)
    {
        var deleted = await _roomSetupService.SoftDeleteBuildingAsync(hotelId, id, CurrentUserId(), cancellationToken);
        return deleted ? NoContent() : NotFound();
    }

    [HttpGet("hotels/{hotelId:guid}/floors")]
    [RequireHotelAccess]
    public async Task<IActionResult> GetFloors(Guid hotelId, [FromQuery] RoomSetupListQuery query, CancellationToken cancellationToken) =>
        Ok(await _roomSetupService.GetFloorsAsync(hotelId, query, cancellationToken));

    [HttpPost("hotels/{hotelId:guid}/floors")]
    [RequireHotelAccess]
    public async Task<IActionResult> CreateFloor(Guid hotelId, [FromBody] UpsertFloorRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var created = await _roomSetupService.CreateFloorAsync(hotelId, request, cancellationToken);
            return CreatedAtAction(nameof(GetFloors), new { hotelId, id = created.Id }, created);
        }
        catch (RoomSetupConflictException ex)
        {
            return Conflict(ToError(ex));
        }
        catch (RoomSetupValidationException ex)
        {
            return BadRequest(ToError(ex));
        }
    }

    [HttpPut("hotels/{hotelId:guid}/floors/{id:long}")]
    [RequireHotelAccess]
    public async Task<IActionResult> UpdateFloor(Guid hotelId, long id, [FromBody] UpsertFloorRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _roomSetupService.UpdateFloorAsync(hotelId, id, request, cancellationToken);
            return updated ? NoContent() : NotFound();
        }
        catch (RoomSetupConflictException ex)
        {
            return Conflict(ToError(ex));
        }
        catch (RoomSetupValidationException ex)
        {
            return BadRequest(ToError(ex));
        }
    }

    [HttpDelete("hotels/{hotelId:guid}/floors/{id:long}")]
    [RequireHotelAccess]
    public async Task<IActionResult> DeleteFloor(Guid hotelId, long id, CancellationToken cancellationToken)
    {
        var deleted = await _roomSetupService.SoftDeleteFloorAsync(hotelId, id, cancellationToken);
        return deleted ? NoContent() : NotFound();
    }

    [HttpGet("hotels/{hotelId:guid}/room-types")]
    [RequireHotelAccess]
    public async Task<IActionResult> GetRoomTypes(Guid hotelId, [FromQuery] RoomSetupListQuery query, CancellationToken cancellationToken) =>
        Ok(await _roomSetupService.GetRoomTypesAsync(hotelId, query, cancellationToken));

    [HttpPost("hotels/{hotelId:guid}/room-types")]
    [RequireHotelAccess]
    public async Task<IActionResult> CreateRoomType(Guid hotelId, [FromBody] UpsertRoomTypeMasterRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var created = await _roomSetupService.CreateRoomTypeAsync(hotelId, request, cancellationToken);
            return CreatedAtAction(nameof(GetRoomTypes), new { hotelId, roomTypeId = created.RoomTypeId }, created);
        }
        catch (RoomSetupConflictException ex)
        {
            return Conflict(ToError(ex));
        }
        catch (RoomSetupValidationException ex)
        {
            return BadRequest(ToError(ex));
        }
    }

    [HttpPut("hotels/{hotelId:guid}/room-types/{roomTypeId:guid}")]
    [RequireHotelAccess]
    public async Task<IActionResult> UpdateRoomType(Guid hotelId, Guid roomTypeId, [FromBody] UpsertRoomTypeMasterRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _roomSetupService.UpdateRoomTypeAsync(hotelId, roomTypeId, request, cancellationToken);
            return updated ? NoContent() : NotFound();
        }
        catch (RoomSetupConflictException ex)
        {
            return Conflict(ToError(ex));
        }
        catch (RoomSetupValidationException ex)
        {
            return BadRequest(ToError(ex));
        }
    }

    [HttpDelete("hotels/{hotelId:guid}/room-types/{roomTypeId:guid}")]
    [RequireHotelAccess]
    public async Task<IActionResult> DeleteRoomType(Guid hotelId, Guid roomTypeId, CancellationToken cancellationToken)
    {
        var deleted = await _roomSetupService.SoftDeleteRoomTypeAsync(hotelId, roomTypeId, cancellationToken);
        return deleted ? NoContent() : NotFound();
    }

    [HttpGet("hotels/{hotelId:guid}/rooms")]
    [RequireHotelAccess]
    public async Task<IActionResult> GetRooms(Guid hotelId, [FromQuery] RoomMasterListQuery query, CancellationToken cancellationToken) =>
        Ok(await _roomSetupService.GetRoomsAsync(hotelId, query, cancellationToken));

    [HttpGet("rooms/{roomId:guid}")]
    public async Task<IActionResult> GetRoom(Guid roomId, CancellationToken cancellationToken)
    {
        var room = await _roomSetupService.GetRoomAsync(roomId, cancellationToken);
        return room is null ? NotFound() : Ok(room);
    }

    [HttpPost("rooms")]
    public async Task<IActionResult> CreateRoom([FromBody] UpsertRoomMasterRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var created = await _roomSetupService.CreateRoomAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetRoom), new { roomId = created.RoomId }, created);
        }
        catch (RoomSetupConflictException ex)
        {
            return Conflict(ToError(ex));
        }
        catch (RoomSetupValidationException ex)
        {
            return BadRequest(ToError(ex));
        }
    }

    [HttpPost("hotels/{hotelId:guid}/rooms")]
    [RequireHotelAccess]
    public async Task<IActionResult> CreateHotelRoom(Guid hotelId, [FromBody] UpsertRoomMasterRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var created = await _roomSetupService.CreateRoomAsync(hotelId, request, cancellationToken);
            return CreatedAtAction(nameof(GetRoom), new { roomId = created.RoomId }, created);
        }
        catch (RoomSetupConflictException ex)
        {
            return Conflict(ToError(ex));
        }
        catch (RoomSetupValidationException ex)
        {
            return BadRequest(ToError(ex));
        }
    }

    [HttpPost("hotels/{hotelId:guid}/rooms/bulk-create")]
    [RequireHotelAccess]
    public async Task<IActionResult> BulkCreateHotelRooms(Guid hotelId, [FromBody] BulkRoomCreateRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _roomSetupService.BulkCreateRoomsAsync(hotelId, request, cancellationToken);
            return Ok(result);
        }
        catch (RoomSetupConflictException ex)
        {
            return Conflict(ToError(ex));
        }
        catch (RoomSetupValidationException ex)
        {
            return BadRequest(ToError(ex));
        }
    }

    [HttpPatch("hotels/{hotelId:guid}/rooms/statuses")]
    [RequireHotelAccess]
    public async Task<IActionResult> UpdateHotelRoomStatuses(Guid hotelId, [FromBody] RoomStatusUpdateRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _roomSetupService.UpdateRoomStatusesAsync(hotelId, request, CurrentUserId(), cancellationToken);
            return Ok(result);
        }
        catch (RoomSetupConflictException ex)
        {
            return Conflict(ToError(ex));
        }
        catch (RoomSetupValidationException ex)
        {
            return BadRequest(ToError(ex));
        }
    }

    [HttpPut("rooms/{roomId:guid}")]
    public async Task<IActionResult> UpdateRoom(Guid roomId, [FromBody] UpsertRoomMasterRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _roomSetupService.UpdateRoomAsync(roomId, request, cancellationToken);
            return updated ? NoContent() : NotFound();
        }
        catch (RoomSetupConflictException ex)
        {
            return Conflict(ToError(ex));
        }
        catch (RoomSetupValidationException ex)
        {
            return BadRequest(ToError(ex));
        }
    }

    [HttpPut("hotels/{hotelId:guid}/rooms/{roomId:guid}")]
    [RequireHotelAccess]
    public async Task<IActionResult> UpdateHotelRoom(Guid hotelId, Guid roomId, [FromBody] UpsertRoomMasterRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _roomSetupService.UpdateRoomAsync(hotelId, roomId, request, cancellationToken);
            return updated ? NoContent() : NotFound();
        }
        catch (RoomSetupConflictException ex)
        {
            return Conflict(ToError(ex));
        }
        catch (RoomSetupValidationException ex)
        {
            return BadRequest(ToError(ex));
        }
    }

    [HttpDelete("rooms/{roomId:guid}")]
    public async Task<IActionResult> DeleteRoom(Guid roomId, CancellationToken cancellationToken)
    {
        try
        {
            var deleted = await _roomSetupService.SoftDeleteRoomAsync(roomId, cancellationToken);
            return deleted ? NoContent() : NotFound();
        }
        catch (RoomSetupConflictException ex)
        {
            return Conflict(ToError(ex));
        }
        catch (RoomSetupValidationException ex)
        {
            return BadRequest(ToError(ex));
        }
    }

    [HttpDelete("hotels/{hotelId:guid}/rooms/{roomId:guid}")]
    [RequireHotelAccess]
    public async Task<IActionResult> DeleteHotelRoom(Guid hotelId, Guid roomId, CancellationToken cancellationToken)
    {
        try
        {
            var deleted = await _roomSetupService.SoftDeleteRoomAsync(hotelId, roomId, cancellationToken);
            return deleted ? NoContent() : NotFound();
        }
        catch (RoomSetupConflictException ex)
        {
            return Conflict(ToError(ex));
        }
        catch (RoomSetupValidationException ex)
        {
            return BadRequest(ToError(ex));
        }
    }

    private static RoomSetupErrorResponse ToError(RoomSetupValidationException exception) => new()
    {
        Message = exception.Message,
        Errors = exception.Errors
    };

    private Guid? CurrentUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(raw, out var userId) ? userId : null;
    }
}
