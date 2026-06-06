using System.Security.Claims;
using System.Text;
using AtithiSuite.API.Auth;
using AtithiSuite.Application.DTOs.Localization;
using AtithiSuite.Application.DTOs.RoomSetup;
using AtithiSuite.Application.Services;
using AtithiSuite.Application.Services.Localization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/v1")]
[Authorize]
[RequirePermission(ProductionPermissions.AdminManage)]
public class RoomSetupController : ControllerBase
{
    private readonly IRoomSetupService _roomSetupService;
    private readonly ILocalizationService _localizationService;
    private readonly IConfiguration _configuration;

    public RoomSetupController(IRoomSetupService roomSetupService, ILocalizationService localizationService, IConfiguration configuration)
    {
        _roomSetupService = roomSetupService;
        _localizationService = localizationService;
        _configuration = configuration;
    }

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

    [HttpGet("room-types/{roomTypeId:guid}/translations")]
    public async Task<IActionResult> GetRoomTypeTranslation(Guid roomTypeId, [FromQuery] string languageCode = "en-IN", CancellationToken cancellationToken = default)
    {
        var result = await _localizationService.GetRoomTypeTranslationAsync(roomTypeId, languageCode, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPut("room-types/{roomTypeId:guid}/translations")]
    [ProducesResponseType(typeof(RoomTypeTranslationDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> SaveRoomTypeTranslation(Guid roomTypeId, [FromBody] RoomTypeTranslationUpsertRequest request, CancellationToken cancellationToken)
    {
        var result = await _localizationService.SaveRoomTypeTranslationAsync(roomTypeId, request, CurrentUserId(), cancellationToken);
        return result is null ? NotFound() : Ok(result);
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

    [HttpPost("rooms/{roomId:guid}/status")]
    public async Task<IActionResult> UpdateRoomStatus(Guid roomId, [FromBody] RoomStatusChangeRequest request, CancellationToken cancellationToken)
    {
        if (request.AllowDirtyOverride && !CanUseDirtyOverride())
        {
            return Forbid();
        }

        try
        {
            var result = await _roomSetupService.UpdateRoomStatusAsync(roomId, request, CurrentUserId(), cancellationToken);
            return result is null ? NotFound() : Ok(result);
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

    [HttpPost("rooms/{roomId:guid}/assignment-eligibility")]
    public async Task<IActionResult> CheckRoomAssignmentEligibility(Guid roomId, [FromBody] RoomAssignmentEligibilityRequest request, CancellationToken cancellationToken)
    {
        var result = await _roomSetupService.GetRoomAssignmentEligibilityAsync(roomId, request, CanUseDirtyOverride(), cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpGet("rooms/{roomId:guid}/photos")]
    public async Task<IActionResult> GetRoomPhotos(Guid roomId, CancellationToken cancellationToken)
    {
        var result = await _roomSetupService.GetRoomPhotosAsync(roomId, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPost("rooms/{roomId:guid}/photos")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> UploadRoomPhoto(Guid roomId, [FromForm] RoomPhotoUploadForm form, CancellationToken cancellationToken)
    {
        if (form.File is null)
        {
            return BadRequest(new RoomSetupErrorResponse
            {
                Message = "Photo file is required.",
                Errors = new Dictionary<string, string[]> { ["file"] = ["Photo file is required."] }
            });
        }

        await using var stream = form.File.OpenReadStream();
        try
        {
            var result = await _roomSetupService.UploadRoomPhotoAsync(roomId, new RoomPhotoUploadRequest
            {
                Content = stream,
                FileName = form.File.FileName,
                ContentType = form.File.ContentType,
                FileSizeInBytes = form.File.Length,
                AltText = form.AltText,
                DisplayOrder = form.DisplayOrder,
                Status = form.Status,
                StorageRootPath = RoomPhotoRootPath(),
                PublicBasePath = RoomPhotoRequestPath()
            }, CurrentUserId(), cancellationToken);
            return result is null ? NotFound() : CreatedAtAction(nameof(GetRoomPhotos), new { roomId }, result);
        }
        catch (RoomSetupValidationException ex)
        {
            return BadRequest(ToError(ex));
        }
    }

    [HttpPut("rooms/{roomId:guid}/photos/{photoId:guid}")]
    public async Task<IActionResult> UpdateRoomPhoto(Guid roomId, Guid photoId, [FromBody] UpdateRoomPhotoRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _roomSetupService.UpdateRoomPhotoAsync(roomId, photoId, request, CurrentUserId(), cancellationToken);
            return result is null ? NotFound() : Ok(result);
        }
        catch (RoomSetupValidationException ex)
        {
            return BadRequest(ToError(ex));
        }
    }

    [HttpDelete("rooms/{roomId:guid}/photos/{photoId:guid}")]
    public async Task<IActionResult> DeleteRoomPhoto(Guid roomId, Guid photoId, CancellationToken cancellationToken)
    {
        var result = await _roomSetupService.DeleteRoomPhotoAsync(roomId, photoId, CurrentUserId(), cancellationToken);
        return result == true ? NoContent() : NotFound();
    }

    [HttpPost("rooms/{roomId:guid}/photos/{photoId:guid}/primary")]
    public async Task<IActionResult> SetPrimaryRoomPhoto(Guid roomId, Guid photoId, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _roomSetupService.SetPrimaryRoomPhotoAsync(roomId, photoId, CurrentUserId(), cancellationToken);
            return result is null ? NotFound() : Ok(result);
        }
        catch (RoomSetupValidationException ex)
        {
            return BadRequest(ToError(ex));
        }
    }

    [HttpGet("rooms/{roomId:guid}/amenities")]
    public async Task<IActionResult> GetRoomAmenities(Guid roomId, [FromQuery] RoomSetupListQuery query, CancellationToken cancellationToken)
    {
        var result = await _roomSetupService.GetRoomAmenitiesAsync(
            roomId,
            query,
            CurrentUserId(),
            CanManageAll,
            CurrentHotelAccessClaimIds(),
            cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPut("rooms/{roomId:guid}/amenities")]
    public async Task<IActionResult> UpdateRoomAmenities(Guid roomId, [FromBody] UpdateRoomAmenityMappingsRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _roomSetupService.UpdateRoomAmenitiesAsync(
                roomId,
                request,
                CurrentUserId(),
                CanManageAll,
                CurrentHotelAccessClaimIds(),
                cancellationToken);
            return result == true ? NoContent() : NotFound();
        }
        catch (RoomSetupValidationException ex)
        {
            return BadRequest(ToError(ex));
        }
    }

    [HttpGet("room-reports/room-list")]
    [RequireHotelAccess]
    public async Task<IActionResult> GetRoomListReport([FromQuery] RoomReportQuery query, CancellationToken cancellationToken) =>
        await ExecuteRoomReport(() => _roomSetupService.GetRoomListReportAsync(query, cancellationToken));

    [HttpGet("room-reports/status")]
    [RequireHotelAccess]
    public async Task<IActionResult> GetRoomStatusReport([FromQuery] RoomReportQuery query, CancellationToken cancellationToken) =>
        await ExecuteRoomReport(() => _roomSetupService.GetRoomStatusReportAsync(query, cancellationToken));

    [HttpGet("room-reports/floor-wise")]
    [RequireHotelAccess]
    public async Task<IActionResult> GetFloorWiseRoomReport([FromQuery] RoomReportQuery query, CancellationToken cancellationToken) =>
        await ExecuteRoomReport(() => _roomSetupService.GetFloorWiseRoomReportAsync(query, cancellationToken));

    [HttpGet("room-reports/room-type-wise")]
    [RequireHotelAccess]
    public async Task<IActionResult> GetRoomTypeWiseReport([FromQuery] RoomReportQuery query, CancellationToken cancellationToken) =>
        await ExecuteRoomReport(() => _roomSetupService.GetRoomTypeWiseReportAsync(query, cancellationToken));

    [HttpGet("room-reports/housekeeping-status")]
    [RequireHotelAccess]
    public async Task<IActionResult> GetHousekeepingStatusReport([FromQuery] RoomReportQuery query, CancellationToken cancellationToken) =>
        await ExecuteRoomReport(() => _roomSetupService.GetHousekeepingStatusReportAsync(query, cancellationToken));

    [HttpGet("room-reports/out-of-order")]
    [RequireHotelAccess]
    public async Task<IActionResult> GetOutOfOrderRoomsReport([FromQuery] RoomReportQuery query, CancellationToken cancellationToken) =>
        await ExecuteRoomReport(() => _roomSetupService.GetOutOfOrderRoomsReportAsync(query, cancellationToken));

    [HttpGet("room-reports/out-of-service")]
    [RequireHotelAccess]
    public async Task<IActionResult> GetOutOfServiceRoomsReport([FromQuery] RoomReportQuery query, CancellationToken cancellationToken) =>
        await ExecuteRoomReport(() => _roomSetupService.GetOutOfServiceRoomsReportAsync(query, cancellationToken));

    [HttpGet("room-reports/maintenance-history")]
    [RequireHotelAccess]
    public async Task<IActionResult> GetRoomMaintenanceHistoryReport([FromQuery] RoomReportQuery query, CancellationToken cancellationToken) =>
        await ExecuteRoomReport(() => _roomSetupService.GetRoomMaintenanceHistoryReportAsync(query, cancellationToken));

    [HttpGet("room-reports/assignment-history")]
    [RequireHotelAccess]
    public async Task<IActionResult> GetRoomAssignmentHistoryReport([FromQuery] RoomReportQuery query, CancellationToken cancellationToken) =>
        await ExecuteRoomReport(() => _roomSetupService.GetRoomAssignmentHistoryReportAsync(query, cancellationToken));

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

    [HttpPost("hotels/{hotelId:guid}/rooms/bulk-preview")]
    [RequireHotelAccess]
    public async Task<IActionResult> PreviewHotelRooms(Guid hotelId, [FromBody] BulkRoomCreateRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _roomSetupService.PreviewBulkRoomsAsync(hotelId, request, cancellationToken);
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

    [HttpPost("rooms/bulk-preview")]
    [RequireHotelAccess]
    public async Task<IActionResult> PreviewRooms([FromBody] BulkRoomCreateRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _roomSetupService.PreviewBulkRoomsAsync(RequireHotelId(request.HotelId), request, cancellationToken);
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

    [HttpPost("rooms/bulk-create")]
    [RequireHotelAccess]
    public async Task<IActionResult> BulkCreateRooms([FromBody] BulkRoomCreateRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _roomSetupService.BulkCreateRoomsAsync(RequireHotelId(request.HotelId), request, cancellationToken);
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

    [HttpGet("rooms/import-template")]
    public IActionResult GetRoomImportTemplate()
    {
        var template = _roomSetupService.GetRoomImportTemplate();
        return File(Encoding.UTF8.GetBytes(template.Content), template.ContentType, template.FileName);
    }

    [HttpPost("rooms/import/validate")]
    public async Task<IActionResult> ValidateRoomImport([FromBody] RoomImportValidateRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _roomSetupService.ValidateRoomImportAsync(request, CurrentUserId(), cancellationToken);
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

    [HttpPost("rooms/import/{batchId:guid}/commit")]
    public async Task<IActionResult> CommitRoomImport(Guid batchId, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _roomSetupService.CommitRoomImportAsync(batchId, CurrentUserId(), cancellationToken);
            return result is null ? NotFound() : Ok(result);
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

    private async Task<IActionResult> ExecuteRoomReport<T>(Func<Task<T>> action)
    {
        try
        {
            return Ok(await action());
        }
        catch (RoomSetupValidationException ex)
        {
            return BadRequest(ToError(ex));
        }
    }

    private static Guid RequireHotelId(Guid? hotelId)
    {
        if (hotelId is not { } value || value == Guid.Empty)
        {
            throw RoomSetupValidationException.For("hotelId", "Hotel is required.");
        }

        return value;
    }

    private Guid? CurrentUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(raw, out var userId) ? userId : null;
    }

    private bool CanUseDirtyOverride() =>
        User.IsInRole(RoomSetupAuthorization.Admin) || User.IsInRole(RoomSetupAuthorization.Manager);

    private bool CanManageAll => User.IsInRole(RoomSetupAuthorization.Admin);

    private Guid[] CurrentHotelAccessClaimIds() =>
        User.Claims
            .Where(claim => claim.Type is "hotel_id" or "hotel_access" or "hotel")
            .SelectMany(claim => claim.Value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .Select(value => Guid.TryParse(value, out var hotelId) ? hotelId : Guid.Empty)
            .Where(hotelId => hotelId != Guid.Empty)
            .Distinct()
            .ToArray();

    private string RoomPhotoRootPath()
    {
        var root = _configuration["RoomPhotos:RootPath"];
        if (string.IsNullOrWhiteSpace(root))
        {
            root = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "room-photos");
        }

        return Path.IsPathRooted(root) ? root : Path.GetFullPath(root);
    }

    private string RoomPhotoRequestPath() =>
        string.IsNullOrWhiteSpace(_configuration["RoomPhotos:RequestPath"])
            ? "/room-photos"
            : _configuration["RoomPhotos:RequestPath"]!;
}

public sealed class RoomPhotoUploadForm
{
    public IFormFile? File { get; set; }
    public string? AltText { get; set; }
    public int? DisplayOrder { get; set; }
    public string? Status { get; set; }
}
