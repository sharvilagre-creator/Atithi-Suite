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
[Authorize(Roles = "Admin,Manager,Staff,Housekeeping Staff,Housekeeping Supervisor,Maintenance Staff,Maintenance Supervisor")]
public sealed class MaintenanceController : ControllerBase
{
    private readonly IMaintenanceService _service;

    public MaintenanceController(IMaintenanceService service) => _service = service;

    [HttpGet("hotels/{hotelId:guid}/maintenance/requests")]
    [RequirePermission(ProductionPermissions.MaintenanceRequestUpdate)]
    [RequireHotelAccess]
    [Authorize(Policy = MaintenancePermissions.RequestView)]
    [ProducesResponseType(typeof(MaintenanceRequestListResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetRequests(Guid hotelId, [FromQuery] MaintenanceRequestListQuery query, CancellationToken cancellationToken) =>
        await Execute(() => _service.GetRequestsAsync(hotelId, query, CurrentUserId(), cancellationToken));

    [HttpPost("maintenance/requests")]
    [RequirePermission(ProductionPermissions.MaintenanceRequestUpdate)]
    [Authorize(Policy = MaintenancePermissions.RequestCreate)]
    [ProducesResponseType(typeof(HousekeepingApiResponse<MaintenanceRequestDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateRequest([FromBody] CreateMaintenanceRequest request, CancellationToken cancellationToken) =>
        await Execute(() => _service.CreateRequestAsync(request, CurrentUserId(), cancellationToken));

    [HttpPost("maintenance/requests/{requestId:guid}/assign")]
    [RequirePermission(ProductionPermissions.MaintenanceRequestUpdate)]
    [Authorize(Policy = MaintenancePermissions.RequestAssign)]
    public async Task<IActionResult> AssignRequest(Guid requestId, [FromBody] AssignMaintenanceRequest request, CancellationToken cancellationToken) =>
        await Execute(() => _service.AssignRequestAsync(requestId, request, CurrentUserId(), cancellationToken));

    [HttpPost("maintenance/requests/{requestId:guid}/start")]
    [RequirePermission(ProductionPermissions.MaintenanceRequestUpdate)]
    [Authorize(Policy = MaintenancePermissions.RequestStart)]
    public async Task<IActionResult> StartRequest(Guid requestId, [FromBody] MaintenanceActionRequest request, CancellationToken cancellationToken) =>
        await Execute(() => _service.StartRequestAsync(requestId, request, CurrentUserId(), cancellationToken));

    [HttpPost("maintenance/requests/{requestId:guid}/complete")]
    [RequirePermission(ProductionPermissions.MaintenanceRequestUpdate)]
    [Authorize(Policy = MaintenancePermissions.RequestComplete)]
    public async Task<IActionResult> CompleteRequest(Guid requestId, [FromBody] MaintenanceActionRequest request, CancellationToken cancellationToken) =>
        await Execute(() => _service.CompleteRequestAsync(requestId, request, CurrentUserId(), cancellationToken));

    [HttpPost("maintenance/requests/{requestId:guid}/reopen")]
    [RequirePermission(ProductionPermissions.MaintenanceRequestUpdate)]
    [Authorize(Policy = MaintenancePermissions.RequestReopen)]
    public async Task<IActionResult> ReopenRequest(Guid requestId, [FromBody] MaintenanceActionRequest request, CancellationToken cancellationToken) =>
        await Execute(() => _service.ReopenRequestAsync(requestId, request, CurrentUserId(), cancellationToken));

    [HttpPost("maintenance/requests/{requestId:guid}/cancel")]
    [RequirePermission(ProductionPermissions.MaintenanceRequestUpdate)]
    [Authorize(Policy = MaintenancePermissions.RequestCancel)]
    public async Task<IActionResult> CancelRequest(Guid requestId, [FromBody] MaintenanceActionRequest request, CancellationToken cancellationToken) =>
        await Execute(() => _service.CancelRequestAsync(requestId, request, CurrentUserId(), cancellationToken));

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
    }

    private Guid CurrentUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(raw, out var userId) ? userId : Guid.Empty;
    }
}
