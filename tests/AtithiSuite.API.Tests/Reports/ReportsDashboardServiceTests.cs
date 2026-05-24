using AtithiSuite.Application.DTOs.Reports;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AtithiSuite.API.Tests.Reports;

public sealed class ReportsDashboardServiceTests
{
    private static readonly Guid HotelId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid ActorId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    [Fact]
    public async Task FrontDeskDashboard_RejectsMissingHotel()
    {
        var service = CreateService();

        var ex = await Assert.ThrowsAsync<ReportsValidationException>(() =>
            service.GetFrontDeskDashboardAsync(Guid.Empty, new FrontDeskDashboardQuery(), ActorId));

        Assert.Contains("hotelId", ex.Errors.Keys);
    }

    [Fact]
    public async Task ManagementDashboard_RejectsInvalidDateRange()
    {
        var service = CreateService();

        var ex = await Assert.ThrowsAsync<ReportsValidationException>(() =>
            service.GetManagementDashboardAsync(HotelId, new DashboardDateRangeQuery
            {
                FromDate = new DateOnly(2026, 5, 31),
                ToDate = new DateOnly(2026, 5, 1)
            }, ActorId));

        Assert.Contains("toDate", ex.Errors.Keys);
    }

    [Fact]
    public async Task RevenueDashboard_RejectsUnsupportedGroupBy()
    {
        var service = CreateService();

        var ex = await Assert.ThrowsAsync<ReportsValidationException>(() =>
            service.GetRevenueDashboardAsync(HotelId, new DashboardDateRangeQuery
            {
                FromDate = new DateOnly(2026, 5, 1),
                ToDate = new DateOnly(2026, 5, 31),
                GroupBy = "quarter"
            }, ActorId));

        Assert.Contains("groupBy", ex.Errors.Keys);
    }

    [Fact]
    public async Task HousekeepingAndMaintenance_DefaultBusinessDateAndMapResults()
    {
        var repository = new StubReportsDashboardRepository();
        var service = CreateService(repository);

        var housekeeping = await service.GetHousekeepingSummaryAsync(HotelId, new FrontDeskDashboardQuery(), ActorId);
        var maintenance = await service.GetMaintenanceSummaryAsync(HotelId, new FrontDeskDashboardQuery(), ActorId);

        Assert.Equal(5, housekeeping.DirtyRooms);
        Assert.Equal(2, housekeeping.FailedInspections);
        Assert.Equal(4, maintenance.OpenRequests);
        Assert.Equal(6.5m, maintenance.AverageResolutionHours);
        Assert.Equal(HotelId, repository.LastFrontDeskCommand?.HotelId);
    }

    [Fact]
    public async Task ExecuteReport_NormalizesPagingSortingAndSearch()
    {
        var repository = new StubReportsDashboardRepository();
        var service = CreateService(repository);

        var result = await service.ExecuteReportAsync(" BOOKING-REPORT ", new ReportQuery
        {
            SearchText = "  Asha  ",
            PageNumber = -3,
            PageSize = 999,
            SortBy = "Grand Total!!!",
            SortDirection = "DESC"
        }, ActorId);

        Assert.Equal("booking-report", repository.LastReportCommand?.ReportCode);
        Assert.Equal("Asha", repository.LastReportCommand?.SearchText);
        Assert.Equal(1, repository.LastReportCommand?.PageNumber);
        Assert.Equal(25, repository.LastReportCommand?.PageSize);
        Assert.Equal("GrandTotal", repository.LastReportCommand?.SortBy);
        Assert.Equal("desc", repository.LastReportCommand?.SortDirection);
        Assert.Equal("booking-report", result.ReportCode);
        Assert.Single(result.Rows);
    }

    [Fact]
    public async Task ExecuteReport_RejectsInvalidDateRange()
    {
        var service = CreateService();

        var ex = await Assert.ThrowsAsync<ReportsValidationException>(() =>
            service.ExecuteReportAsync("booking-report", new ReportQuery
            {
                FromDate = new DateOnly(2026, 5, 31),
                ToDate = new DateOnly(2026, 5, 1)
            }, ActorId));

        Assert.Contains("toDate", ex.Errors.Keys);
    }

    [Fact]
    public async Task CreateExport_RejectsInvalidFormat()
    {
        var service = CreateService();

        var ex = await Assert.ThrowsAsync<ReportsValidationException>(() =>
            service.CreateExportAsync("booking-report", new ReportExportRequest
            {
                ExportFormat = "Xml"
            }, ActorId));

        Assert.Contains("exportFormat", ex.Errors.Keys);
    }

    [Fact]
    public async Task CreateExport_UsesRequestHotelAndBuildsFileName()
    {
        var repository = new StubReportsDashboardRepository();
        var service = CreateService(repository);

        var response = await service.CreateExportAsync(" booking-report ", new ReportExportRequest
        {
            HotelId = HotelId,
            ExportFormat = "Pdf",
            Filters = new ReportQuery { SearchText = " paid " }
        }, ActorId);

        Assert.Equal(HotelId, repository.LastExportCommand?.HotelId);
        Assert.Equal("booking-report", repository.LastExportCommand?.ReportCode);
        Assert.Equal("Pdf", repository.LastExportCommand?.ExportFormat);
        Assert.EndsWith(".pdf", repository.LastExportCommand?.FileName);
        Assert.Contains("\"SearchText\":\" paid \"", repository.LastExportCommand?.FilterJson);
        Assert.Equal("Completed", response.ExportStatus);
    }

    private static ReportsDashboardService CreateService(StubReportsDashboardRepository? repository = null) =>
        new(repository ?? new StubReportsDashboardRepository(), NullLogger<ReportsDashboardService>.Instance);

    private sealed class StubReportsDashboardRepository : IReportsDashboardRepository
    {
        public FrontDeskDashboardCommand? LastFrontDeskCommand { get; private set; }
        public DashboardDateRangeCommand? LastDateRangeCommand { get; private set; }
        public ReportCommand? LastReportCommand { get; private set; }
        public ReportExportCommand? LastExportCommand { get; private set; }

        public Task<ManagementDashboardResult> GetManagementDashboardAsync(DashboardDateRangeCommand command, CancellationToken cancellationToken = default)
        {
            LastDateRangeCommand = command;
            return Task.FromResult(new ManagementDashboardResult
            {
                HotelId = command.HotelId,
                FromDate = command.FromDate,
                ToDate = command.ToDate,
                Summary = new ManagementDashboardSummaryResult { TotalBookings = 12, OccupancyPercentage = 75 }
            });
        }

        public Task<FrontDeskDashboardResult> GetFrontDeskDashboardAsync(FrontDeskDashboardCommand command, CancellationToken cancellationToken = default)
        {
            LastFrontDeskCommand = command;
            return Task.FromResult(new FrontDeskDashboardResult
            {
                HotelId = command.HotelId,
                BusinessDate = command.BusinessDate,
                Summary = new FrontDeskDashboardSummaryResult { Arrivals = 3, AvailableRooms = 8 },
                Arrivals =
                [
                    new DashboardPanelItemResult { PrimaryText = "BK-1001", SecondaryText = "Asha Patel" }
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
                GroupBy = command.GroupBy,
                Summary = new RevenueDashboardSummaryResult { InvoiceRevenue = 1500, PaymentCollection = 1000 }
            });
        }

        public Task<ReportsHousekeepingDashboardSummaryResult> GetHousekeepingSummaryAsync(FrontDeskDashboardCommand command, CancellationToken cancellationToken = default)
        {
            LastFrontDeskCommand = command;
            return Task.FromResult(new ReportsHousekeepingDashboardSummaryResult
            {
                HotelId = command.HotelId,
                BusinessDate = command.BusinessDate,
                DirtyRooms = 5,
                FailedInspections = 2
            });
        }

        public Task<MaintenanceDashboardSummaryResult> GetMaintenanceSummaryAsync(FrontDeskDashboardCommand command, CancellationToken cancellationToken = default)
        {
            LastFrontDeskCommand = command;
            return Task.FromResult(new MaintenanceDashboardSummaryResult
            {
                HotelId = command.HotelId,
                BusinessDate = command.BusinessDate,
                OpenRequests = 4,
                AverageResolutionHours = 6.5m
            });
        }

        public Task<ReportAggregationRunResult> AggregateDailyHotelStatisticsAsync(ReportAggregationCommand command, CancellationToken cancellationToken = default) =>
            Task.FromResult(new ReportAggregationRunResult { BusinessDate = command.BusinessDate, AggregatedCount = 1 });

        public Task<IReadOnlyList<ReportDefinitionResult>> GetReportDefinitionsAsync(ReportDefinitionsCommand command, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<ReportDefinitionResult>>(
            [
                new ReportDefinitionResult
                {
                    Id = 1,
                    ReportCode = "booking-report",
                    ReportName = "Booking Report",
                    ReportCategory = "Reservation",
                    Status = "Active"
                }
            ]);

        public Task<ReportResult?> ExecuteReportAsync(ReportCommand command, CancellationToken cancellationToken = default)
        {
            LastReportCommand = command;
            return Task.FromResult<ReportResult?>(new ReportResult
            {
                ReportCode = command.ReportCode,
                ReportName = "Booking Report",
                ReportCategory = "Reservation",
                Summary = new ReportSummaryResult { TotalRecords = 1, TotalAmount = 1000, TotalPaid = 500, TotalBalance = 500 },
                Columns =
                [
                    new ReportColumnResult { Key = "bookingNumber", Label = "Booking Number" }
                ],
                Rows =
                [
                    new Dictionary<string, object?> { ["bookingNumber"] = "BK-1001" }
                ],
                TotalCount = 1,
                PageNumber = command.PageNumber,
                PageSize = command.PageSize,
                SortBy = command.SortBy,
                SortDirection = command.SortDirection
            });
        }

        public Task<ReportExportResult?> CreateExportAsync(ReportExportCommand command, CancellationToken cancellationToken = default)
        {
            LastExportCommand = command;
            return Task.FromResult<ReportExportResult?>(new ReportExportResult
            {
                ExportId = Guid.NewGuid(),
                ReportCode = command.ReportCode,
                ExportFormat = command.ExportFormat,
                ExportStatus = "Completed",
                FileName = command.FileName,
                RequestedOnUtc = DateTime.UtcNow
            });
        }
    }
}
