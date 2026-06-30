using System.Security.Claims;
using AtithiSuite.API.Auth;
using AtithiSuite.Application.DTOs.Booking;
using AtithiSuite.Application.DTOs.Reports;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/v1")]
[Authorize]
public sealed class ReportsDashboardController : ControllerBase
{
    private const int ClientClosedRequestStatusCode = 499;

    private readonly IReportsDashboardService _service;

    public ReportsDashboardController(IReportsDashboardService service) => _service = service;

    [HttpGet("hotels/{hotelId:guid}/dashboard/management")]
    [RequirePermission(ProductionPermissions.ReportView)]
    [RequireHotelAccess]
    [Authorize(Policy = DashboardPermissions.ManagementView)]
    [ProducesResponseType(typeof(ManagementDashboardResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetManagementDashboard(Guid hotelId, [FromQuery] DashboardDateRangeQuery query, CancellationToken cancellationToken) =>
        await Execute(() => _service.GetManagementDashboardAsync(hotelId, query, CurrentUserId(), cancellationToken));

    [HttpGet("hotels/{hotelId:guid}/dashboard/front-desk")]
    [RequirePermission(ProductionPermissions.ReportView)]
    [RequireHotelAccess]
    [Authorize(Policy = DashboardPermissions.FrontDeskView)]
    [ProducesResponseType(typeof(FrontDeskDashboardResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetFrontDeskDashboard(Guid hotelId, [FromQuery] FrontDeskDashboardQuery query, CancellationToken cancellationToken) =>
        await Execute(() => _service.GetFrontDeskDashboardAsync(hotelId, query, CurrentUserId(), cancellationToken));

    [HttpGet("hotels/{hotelId:guid}/dashboard/revenue")]
    [RequirePermission(ProductionPermissions.ReportView)]
    [RequireHotelAccess]
    [Authorize(Policy = DashboardPermissions.RevenueView)]
    [ProducesResponseType(typeof(RevenueDashboardResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetRevenueDashboard(Guid hotelId, [FromQuery] DashboardDateRangeQuery query, CancellationToken cancellationToken) =>
        await Execute(() => _service.GetRevenueDashboardAsync(hotelId, query, CurrentUserId(), cancellationToken));

    [HttpGet("hotels/{hotelId:guid}/dashboard/housekeeping-summary")]
    [RequirePermission(ProductionPermissions.ReportView)]
    [RequireHotelAccess]
    [Authorize(Policy = DashboardPermissions.HousekeepingView)]
    [ProducesResponseType(typeof(HousekeepingDashboardSummaryResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetHousekeepingSummary(Guid hotelId, [FromQuery] FrontDeskDashboardQuery query, CancellationToken cancellationToken) =>
        await Execute(() => _service.GetHousekeepingSummaryAsync(hotelId, query, CurrentUserId(), cancellationToken));

    [HttpGet("hotels/{hotelId:guid}/dashboard/maintenance-summary")]
    [RequirePermission(ProductionPermissions.ReportView)]
    [RequireHotelAccess]
    [Authorize(Policy = DashboardPermissions.MaintenanceView)]
    [ProducesResponseType(typeof(MaintenanceDashboardSummaryResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetMaintenanceSummary(Guid hotelId, [FromQuery] FrontDeskDashboardQuery query, CancellationToken cancellationToken) =>
        await Execute(() => _service.GetMaintenanceSummaryAsync(hotelId, query, CurrentUserId(), cancellationToken));

    [HttpGet("reports/definitions")]
    [RequirePermission(ProductionPermissions.ReportView)]
    [Authorize(Policy = ReportPermissions.DefinitionView)]
    [ProducesResponseType(typeof(IReadOnlyList<ReportDefinitionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetReportDefinitions([FromQuery] ReportDefinitionsQuery query, CancellationToken cancellationToken) =>
        await Execute(() => _service.GetReportDefinitionsAsync(query, CurrentUserId(), cancellationToken));

    [HttpGet("reports/{reportCode}")]
    [RequirePermission(ProductionPermissions.ReportView)]
    [Authorize(Policy = ReportPermissions.BookingView)]
    [ProducesResponseType(typeof(ReportResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ExecuteReport(string reportCode, [FromQuery] ReportQuery query, CancellationToken cancellationToken) =>
        await Execute(() => _service.ExecuteReportAsync(reportCode, query, CurrentUserId(), cancellationToken));

    [HttpPost("reports/{reportCode}/export")]
    [RequirePermission(ProductionPermissions.ReportView)]
    [Authorize(Policy = ReportPermissions.Export)]
    [ProducesResponseType(typeof(ReportExportResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(NewReservationErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ExportReport(string reportCode, [FromBody] ReportExportRequest request, CancellationToken cancellationToken) =>
        await Execute(() => _service.CreateExportAsync(reportCode, request, CurrentUserId(), cancellationToken));

    private async Task<IActionResult> Execute<T>(Func<Task<T>> action)
    {
        try
        {
            return Ok(await action());
        }
        catch (ReportsValidationException ex)
        {
            return BadRequest(new NewReservationErrorResponse { Message = ex.Message, Errors = new Dictionary<string, string[]>(ex.Errors) });
        }
        catch (ReportsNotFoundException ex)
        {
            return NotFound(new NewReservationErrorResponse { Message = ex.Message });
        }
        catch (OperationCanceledException) when (HttpContext.RequestAborted.IsCancellationRequested)
        {
            return StatusCode(ClientClosedRequestStatusCode);
        }
    }

    private Guid CurrentUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(raw, out var userId) ? userId : Guid.Empty;
    }
}
