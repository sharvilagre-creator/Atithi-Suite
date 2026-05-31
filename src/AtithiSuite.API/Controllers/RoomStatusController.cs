using System.Security.Claims;
using AtithiSuite.API.Auth;
using AtithiSuite.Application.DTOs.Booking;
using AtithiSuite.Application.DTOs.Housekeeping;
using AtithiSuite.Application.DTOs.RoomSetup;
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
    private readonly IRoomSetupService _roomSetupService;

    public RoomStatusController(IRoomStatusService service, IRoomSetupService roomSetupService)
    {
        _service = service;
        _roomSetupService = roomSetupService;
    }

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
    public async Task<IActionResult> GetHistory(Guid roomId, [FromQuery] RoomStatusHistoryQuery query, CancellationToken cancellationToken)
    {
        var result = await _roomSetupService.GetRoomStatusHistoryAsync(roomId, new RoomStatusHistoryListQuery
        {
            Page = query.PageNumber,
            Size = query.PageSize
        }, cancellationToken);
        if (result is null)
        {
            return NotFound(new NewReservationErrorResponse { Message = "Room was not found." });
        }

        return Ok(new RoomStatusHistoryResponse
        {
            RoomId = result.RoomId,
            TotalCount = result.TotalCount,
            PageNumber = result.Page,
            PageSize = result.PageSize,
            Items = result.Items.Select(item => new RoomStatusHistoryDto
            {
                Id = item.Id,
                RoomId = item.RoomId,
                StatusCategory = "RoomStatusUpdate",
                OldStatus = FormatStatus(item.PreviousOccupancyStatus, item.PreviousHousekeepingStatus, item.PreviousMaintenanceStatus, item.PreviousOperationalStatus, item.PreviousIsAvailableForBooking),
                NewStatus = FormatStatus(item.NewOccupancyStatus, item.NewHousekeepingStatus, item.NewMaintenanceStatus, item.NewOperationalStatus, item.NewIsAvailableForBooking),
                Reason = item.Reason,
                Remarks = item.Reason,
                SourceTransactionType = "RoomSetupStatusUpdate",
                ChangedBy = item.CreatedBy,
                ChangedOnUtc = item.CreatedOnUtc
            }).ToList()
        });
    }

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

    private static string FormatStatus(string? occupancy, string? housekeeping, string? maintenance, string? operational, bool? available) =>
        string.Join(" / ", new[]
        {
            occupancy ?? "-",
            housekeeping ?? "-",
            maintenance ?? "-",
            operational ?? "-",
            available == true ? "Available" : "NotAvailable"
        });
}
