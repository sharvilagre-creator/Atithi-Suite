using AtithiSuite.Application.DTOs.Reports;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AtithiSuite.Application.Tests.Reports;

public sealed class DemandCalendarReportFilterTests
{
    private static readonly Guid HotelId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid ActorId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    [Fact]
    public async Task ManagementDashboard_NormalizesDemandCalendarFiltersAndMapsWarnings()
    {
        var repository = new StubReportsDashboardRepository();
        var service = CreateService(repository);

        var response = await service.GetManagementDashboardAsync(HotelId, new DashboardDateRangeQuery
        {
            FromDate = new DateOnly(2026, 8, 1),
            ToDate = new DateOnly(2026, 8, 31),
            OverlayType = " season ",
            DemandLevel = "peak"
        }, ActorId);

        Assert.Equal("Season", repository.LastDateRangeCommand?.OverlayType);
        Assert.Equal("Peak", repository.LastDateRangeCommand?.DemandLevel);
        var warning = Assert.Single(response.DemandWarnings);
        Assert.Equal("MissingRateGuidance", warning.WarningType);
        Assert.Equal("Peak", warning.DemandLevel);
    }

    [Fact]
    public async Task ExecuteReport_RequiresHotelWhenDemandCalendarFiltersAreUsed()
    {
        var service = CreateService();

        var ex = await Assert.ThrowsAsync<ReportsValidationException>(() =>
            service.ExecuteReportAsync("daily-occupancy-report", new ReportQuery
            {
                FromDate = new DateOnly(2026, 8, 1),
                ToDate = new DateOnly(2026, 8, 31),
                OverlayType = "Holiday"
            }, ActorId));

        Assert.Contains("hotelId", ex.Errors.Keys);
    }

    [Fact]
    public async Task ExecuteReport_NormalizesOverlayTypeAndDemandLevel()
    {
        var repository = new StubReportsDashboardRepository();
        var service = CreateService(repository);

        await service.ExecuteReportAsync("daily-occupancy-report", new ReportQuery
        {
            HotelId = HotelId,
            FromDate = new DateOnly(2026, 8, 1),
            ToDate = new DateOnly(2026, 8, 31),
            OverlayType = "holiday",
            DemandLevel = "HIGH"
        }, ActorId);

        Assert.Equal("Holiday", repository.LastReportCommand?.OverlayType);
        Assert.Equal("High", repository.LastReportCommand?.DemandLevel);
    }

    [Fact]
    public async Task RevenueDashboard_RejectsUnsupportedDemandCalendarFilter()
    {
        var service = CreateService();

        var ex = await Assert.ThrowsAsync<ReportsValidationException>(() =>
            service.GetRevenueDashboardAsync(HotelId, new DashboardDateRangeQuery
            {
                FromDate = new DateOnly(2026, 8, 1),
                ToDate = new DateOnly(2026, 8, 31),
                OverlayType = "Blackout"
            }, ActorId));

        Assert.Contains("overlayType", ex.Errors.Keys);
    }

    private static ReportsDashboardService CreateService(StubReportsDashboardRepository? repository = null) =>
        new(repository ?? new StubReportsDashboardRepository(), NullLogger<ReportsDashboardService>.Instance);

    private sealed class StubReportsDashboardRepository : IReportsDashboardRepository
    {
        public DashboardDateRangeCommand? LastDateRangeCommand { get; private set; }
        public ReportCommand? LastReportCommand { get; private set; }

        public Task<ManagementDashboardResult> GetManagementDashboardAsync(DashboardDateRangeCommand command, CancellationToken cancellationToken = default)
        {
            LastDateRangeCommand = command;
            return Task.FromResult(new ManagementDashboardResult
            {
                HotelId = command.HotelId,
                FromDate = command.FromDate,
                ToDate = command.ToDate,
                Summary = new ManagementDashboardSummaryResult { TotalBookings = 3 },
                DemandWarnings =
                [
                    new DemandCalendarWarningResult
                    {
                        Date = new DateOnly(2026, 8, 15),
                        WarningType = "MissingRateGuidance",
                        Title = "Independence Day: missing rate guidance",
                        Message = "Review rates before inventory tightens.",
                        DemandLevel = "Peak",
                        OverlayType = "Season"
                    }
                ]
            });
        }

        public Task<RevenueDashboardResult> GetRevenueDashboardAsync(DashboardDateRangeCommand command, CancellationToken cancellationToken = default)
        {
            LastDateRangeCommand = command;
            return Task.FromResult(new RevenueDashboardResult
            {
                HotelId = command.HotelId,
                FromDate = command.FromDate,
                ToDate = command.ToDate,
                GroupBy = command.GroupBy
            });
        }

        public Task<ReportResult?> ExecuteReportAsync(ReportCommand command, CancellationToken cancellationToken = default)
        {
            LastReportCommand = command;
            return Task.FromResult<ReportResult?>(new ReportResult
            {
                ReportCode = command.ReportCode,
                ReportName = "Daily Occupancy",
                ReportCategory = "Occupancy",
                Summary = new ReportSummaryResult { TotalRecords = 1 },
                Rows =
                [
                    new Dictionary<string, object?> { ["reportDate"] = new DateOnly(2026, 8, 15) }
                ],
                TotalCount = 1,
                PageNumber = command.PageNumber,
                PageSize = command.PageSize
            });
        }

        public Task<FrontDeskDashboardResult> GetFrontDeskDashboardAsync(FrontDeskDashboardCommand command, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<ReportsHousekeepingDashboardSummaryResult> GetHousekeepingSummaryAsync(FrontDeskDashboardCommand command, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<MaintenanceDashboardSummaryResult> GetMaintenanceSummaryAsync(FrontDeskDashboardCommand command, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<ReportAggregationRunResult> AggregateDailyHotelStatisticsAsync(ReportAggregationCommand command, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<ReportDefinitionResult>> GetReportDefinitionsAsync(ReportDefinitionsCommand command, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<ReportExportResult?> CreateExportAsync(ReportExportCommand command, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    }
}
