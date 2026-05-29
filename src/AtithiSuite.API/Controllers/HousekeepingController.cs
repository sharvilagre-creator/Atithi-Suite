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
[Authorize(Roles = "Admin,Manager,Staff,Housekeeping Staff,Housekeeping Supervisor")]
public sealed class HousekeepingController : ControllerBase
{
    private readonly IHousekeepingService _service;

    public HousekeepingController(IHousekeepingService service) => _service = service;

    [HttpGet("hotels/{hotelId:guid}/housekeeping/dashboard")]
    [RequireHotelAccess]
    [Authorize(Policy = HousekeepingPermissions.DashboardView)]
    [ProducesResponseType(typeof(HousekeepingDashboardResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetDashboard(Guid hotelId, [FromQuery] HousekeepingDashboardQuery query, CancellationToken cancellationToken) =>
        await Execute(() => _service.GetDashboardAsync(hotelId, query, CurrentUserId(), cancellationToken));

    [HttpGet("hotels/{hotelId:guid}/housekeeping/tasks")]
    [RequirePermission(ProductionPermissions.HousekeepingTaskUpdate)]
    [RequireHotelAccess]
    [Authorize(Policy = HousekeepingPermissions.TaskView)]
    [ProducesResponseType(typeof(HousekeepingTaskListResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetTasks(Guid hotelId, [FromQuery] HousekeepingTaskListQuery query, CancellationToken cancellationToken) =>
        await Execute(() => _service.GetTasksAsync(hotelId, query, CurrentUserId(), cancellationToken));

    [HttpGet("hotels/{hotelId:guid}/housekeeping/staff-workload")]
    [RequirePermission(ProductionPermissions.HousekeepingTaskUpdate)]
    [RequireHotelAccess]
    [Authorize(Policy = HousekeepingPermissions.TaskView)]
    [ProducesResponseType(typeof(HousekeepingStaffWorkloadResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetStaffWorkload(Guid hotelId, [FromQuery] HousekeepingStaffWorkloadQuery query, CancellationToken cancellationToken) =>
        await Execute(() => _service.GetStaffWorkloadAsync(hotelId, query, CurrentUserId(), cancellationToken));

    [HttpPost("housekeeping/tasks")]
    [RequirePermission(ProductionPermissions.HousekeepingTaskUpdate)]
    [Authorize(Policy = HousekeepingPermissions.TaskCreate)]
    [ProducesResponseType(typeof(HousekeepingApiResponse<HousekeepingTaskDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateTask([FromBody] CreateHousekeepingTaskRequest request, CancellationToken cancellationToken) =>
        await Execute(() => _service.CreateTaskAsync(request, CurrentUserId(), cancellationToken));

    [HttpPost("housekeeping/tasks/{taskId:guid}/assign")]
    [RequirePermission(ProductionPermissions.HousekeepingTaskUpdate)]
    [Authorize(Policy = HousekeepingPermissions.TaskAssign)]
    public async Task<IActionResult> AssignTask(Guid taskId, [FromBody] AssignHousekeepingTaskRequest request, CancellationToken cancellationToken) =>
        await Execute(() => _service.AssignTaskAsync(taskId, request, CurrentUserId(), cancellationToken));

    [HttpPost("housekeeping/tasks/{taskId:guid}/start")]
    [RequirePermission(ProductionPermissions.HousekeepingTaskUpdate)]
    [Authorize(Policy = HousekeepingPermissions.TaskStart)]
    public async Task<IActionResult> StartTask(Guid taskId, [FromBody] HousekeepingTaskActionRequest request, CancellationToken cancellationToken) =>
        await Execute(() => _service.StartTaskAsync(taskId, request, CurrentUserId(), cancellationToken));

    [HttpPost("housekeeping/tasks/{taskId:guid}/complete")]
    [RequirePermission(ProductionPermissions.HousekeepingTaskUpdate)]
    [Authorize(Policy = HousekeepingPermissions.TaskComplete)]
    public async Task<IActionResult> CompleteTask(Guid taskId, [FromBody] HousekeepingTaskActionRequest request, CancellationToken cancellationToken) =>
        await Execute(() => _service.CompleteTaskAsync(taskId, request, CurrentUserId(), cancellationToken));

    [HttpPost("housekeeping/tasks/{taskId:guid}/inspect")]
    [RequirePermission(ProductionPermissions.HousekeepingTaskUpdate)]
    [Authorize(Policy = HousekeepingPermissions.TaskInspect)]
    public async Task<IActionResult> InspectTask(Guid taskId, [FromBody] HousekeepingTaskActionRequest request, CancellationToken cancellationToken) =>
        await Execute(() => _service.InspectTaskAsync(taskId, request, CurrentUserId(), cancellationToken));

    [HttpPost("housekeeping/tasks/{taskId:guid}/fail-inspection")]
    [RequirePermission(ProductionPermissions.HousekeepingTaskUpdate)]
    [Authorize(Policy = HousekeepingPermissions.TaskFailInspection)]
    public async Task<IActionResult> FailInspection(Guid taskId, [FromBody] FailInspectionRequest request, CancellationToken cancellationToken) =>
        await Execute(() => _service.FailInspectionAsync(taskId, request, CurrentUserId(), cancellationToken));

    [HttpPost("housekeeping/tasks/{taskId:guid}/cancel")]
    [RequirePermission(ProductionPermissions.HousekeepingTaskUpdate)]
    [Authorize(Policy = HousekeepingPermissions.TaskAssign)]
    public async Task<IActionResult> CancelTask(Guid taskId, [FromBody] HousekeepingTaskActionRequest request, CancellationToken cancellationToken) =>
        await Execute(() => _service.CancelTaskAsync(taskId, request, CurrentUserId(), cancellationToken));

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
        catch (HousekeepingConflictException ex)
        {
            return Conflict(new NewReservationErrorResponse { Message = ex.Message });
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
