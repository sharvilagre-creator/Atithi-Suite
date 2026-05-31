using System.Reflection;
using System.Security.Claims;
using AtithiSuite.API.Controllers;
using AtithiSuite.Application.DTOs.Booking;
using AtithiSuite.Application.DTOs.Reports;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace AtithiSuite.API.Tests.Reports;

public sealed class DemandCalendarReportApiTests
{
    private static readonly Guid HotelId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    [Fact]
    public void DashboardAndReportQueriesExposeDemandCalendarFilters()
    {
        Assert.NotNull(typeof(DashboardDateRangeQuery).GetProperty(nameof(DashboardDateRangeQuery.OverlayType)));
        Assert.NotNull(typeof(DashboardDateRangeQuery).GetProperty(nameof(DashboardDateRangeQuery.DemandLevel)));
        Assert.NotNull(typeof(ReportQuery).GetProperty(nameof(ReportQuery.OverlayType)));
        Assert.NotNull(typeof(ReportQuery).GetProperty(nameof(ReportQuery.DemandLevel)));
    }

    [Fact]
    public void ManagementAndRevenueResponsesExposeDemandWarningMetadata()
    {
        Assert.NotNull(typeof(ManagementDashboardResponse).GetProperty(nameof(ManagementDashboardResponse.DemandWarnings)));
        Assert.NotNull(typeof(RevenueDashboardResponse).GetProperty(nameof(RevenueDashboardResponse.DemandWarnings)));

        var method = typeof(ReportsDashboardController).GetMethod(nameof(ReportsDashboardController.GetManagementDashboard))!;
        var responses = method.GetCustomAttributes<ProducesResponseTypeAttribute>().ToList();

        Assert.Contains(responses, response => response.StatusCode == StatusCodes.Status200OK && response.Type == typeof(ManagementDashboardResponse));
        Assert.Contains(responses, response => response.StatusCode == StatusCodes.Status400BadRequest && response.Type == typeof(NewReservationErrorResponse));
    }

    [Fact]
    public async Task ManagementDashboard_ReturnsDemandWarningsAndPassesOverlayFilters()
    {
        var service = new StubReportsDashboardService();
        var controller = ControllerWith(service);

        var result = await controller.GetManagementDashboard(HotelId, new DashboardDateRangeQuery
        {
            FromDate = new DateOnly(2026, 8, 1),
            ToDate = new DateOnly(2026, 8, 31),
            OverlayType = "Holiday",
            DemandLevel = "High"
        }, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var body = Assert.IsType<ManagementDashboardResponse>(ok.Value);
        var warning = Assert.Single(body.DemandWarnings);
        Assert.Equal("LowInventory", warning.WarningType);
        Assert.Equal("Holiday", service.LastDashboardQuery?.OverlayType);
        Assert.Equal("High", service.LastDashboardQuery?.DemandLevel);
    }

    [Fact]
    public async Task ReportEndpointPassesDemandCalendarFilters()
    {
        var service = new StubReportsDashboardService();
        var controller = ControllerWith(service);

        var result = await controller.ExecuteReport("daily-occupancy-report", new ReportQuery
        {
            HotelId = HotelId,
            FromDate = new DateOnly(2026, 8, 1),
            ToDate = new DateOnly(2026, 8, 31),
            OverlayType = "Season",
            DemandLevel = "Peak"
        }, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var body = Assert.IsType<ReportResultDto>(ok.Value);
        Assert.Equal("daily-occupancy-report", body.ReportCode);
        Assert.Equal("Season", service.LastReportQuery?.OverlayType);
        Assert.Equal("Peak", service.LastReportQuery?.DemandLevel);
    }

    private static ReportsDashboardController ControllerWith(IReportsDashboardService service)
    {
        var controller = new ReportsDashboardController(service)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(
                    [
                        new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString())
                    ], "Test"))
                }
            }
        };

        return controller;
    }

    private sealed class StubReportsDashboardService : IReportsDashboardService
    {
        public DashboardDateRangeQuery? LastDashboardQuery { get; private set; }
        public ReportQuery? LastReportQuery { get; private set; }

        public Task<ManagementDashboardResponse> GetManagementDashboardAsync(Guid hotelId, DashboardDateRangeQuery query, Guid actorId, CancellationToken cancellationToken = default)
        {
            LastDashboardQuery = query;
            return Task.FromResult(new ManagementDashboardResponse
            {
                HotelId = hotelId,
                FromDate = query.FromDate ?? new DateOnly(2026, 8, 1),
                ToDate = query.ToDate ?? new DateOnly(2026, 8, 31),
                DemandWarnings =
                [
                    new DemandCalendarWarningDto
                    {
                        Date = new DateOnly(2026, 8, 15),
                        WarningType = "LowInventory",
                        Title = "Independence Day: low inventory",
                        Message = "Available rooms are below threshold.",
                        DemandLevel = "High",
                        OverlayType = "Holiday",
                        AvailableRooms = 1,
                        TotalRooms = 12
                    }
                ]
            });
        }

        public Task<ReportResultDto> ExecuteReportAsync(string reportCode, ReportQuery query, Guid actorId, CancellationToken cancellationToken = default)
        {
            LastReportQuery = query;
            return Task.FromResult(new ReportResultDto { ReportCode = reportCode });
        }

        public Task<FrontDeskDashboardResponse> GetFrontDeskDashboardAsync(Guid hotelId, FrontDeskDashboardQuery query, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<RevenueDashboardResponse> GetRevenueDashboardAsync(Guid hotelId, DashboardDateRangeQuery query, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<HousekeepingDashboardSummaryResponse> GetHousekeepingSummaryAsync(Guid hotelId, FrontDeskDashboardQuery query, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<MaintenanceDashboardSummaryResponse> GetMaintenanceSummaryAsync(Guid hotelId, FrontDeskDashboardQuery query, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<ReportDefinitionDto>> GetReportDefinitionsAsync(ReportDefinitionsQuery query, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<ReportExportResponse> CreateExportAsync(string reportCode, ReportExportRequest request, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    }
}
