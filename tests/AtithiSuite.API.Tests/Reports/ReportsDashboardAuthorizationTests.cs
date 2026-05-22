using System.Net;
using AtithiSuite.API.Auth;
using AtithiSuite.API.Tests.TestSupport;
using AtithiSuite.Application.DTOs.Reports;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace AtithiSuite.API.Tests.Reports;

public sealed class ReportsDashboardAuthorizationTests : IClassFixture<AtithiSuiteApiFactory>
{
    private static readonly Guid HotelId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private readonly AtithiSuiteApiFactory _factory;

    public ReportsDashboardAuthorizationTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task ManagementDashboard_ForOwnerRole_ReturnsOk()
    {
        var client = CreateClient("Owner")
            .WithPermissions(ProductionPermissions.ReportView)
            .WithHotelAccess(HotelId);

        var response = await client.GetAsync($"/api/v1/hotels/{HotelId}/dashboard/management?fromDate=2026-04-30&toDate=2026-05-18");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task ManagementDashboard_ForCustomerRole_ReturnsForbidden()
    {
        var client = CreateClient("Customer")
            .WithHotelAccess(HotelId);

        var response = await client.GetAsync($"/api/v1/hotels/{HotelId}/dashboard/management?fromDate=2026-04-30&toDate=2026-05-18");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private HttpClient CreateClient(params string[] roles)
    {
        var factory = _factory.WithWebHostBuilder(builder =>
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IReportsDashboardService>();
                services.AddSingleton<IReportsDashboardService, StubReportsDashboardService>();
            }));

        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthHandler.RolesHeader, string.Join(",", roles));
        return client;
    }

    private sealed class StubReportsDashboardService : IReportsDashboardService
    {
        public Task<ManagementDashboardResponse> GetManagementDashboardAsync(Guid hotelId, DashboardDateRangeQuery query, Guid actorId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new ManagementDashboardResponse
            {
                HotelId = hotelId,
                FromDate = query.FromDate ?? DateOnly.FromDateTime(DateTime.UtcNow.Date),
                ToDate = query.ToDate ?? DateOnly.FromDateTime(DateTime.UtcNow.Date),
                Summary = new ManagementDashboardSummaryDto { TotalBookings = 1 }
            });

        public Task<FrontDeskDashboardResponse> GetFrontDeskDashboardAsync(Guid hotelId, FrontDeskDashboardQuery query, Guid actorId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new FrontDeskDashboardResponse { HotelId = hotelId });

        public Task<RevenueDashboardResponse> GetRevenueDashboardAsync(Guid hotelId, DashboardDateRangeQuery query, Guid actorId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new RevenueDashboardResponse { HotelId = hotelId });

        public Task<HousekeepingDashboardSummaryResponse> GetHousekeepingSummaryAsync(Guid hotelId, FrontDeskDashboardQuery query, Guid actorId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new HousekeepingDashboardSummaryResponse { HotelId = hotelId });

        public Task<MaintenanceDashboardSummaryResponse> GetMaintenanceSummaryAsync(Guid hotelId, FrontDeskDashboardQuery query, Guid actorId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new MaintenanceDashboardSummaryResponse { HotelId = hotelId });

        public Task<IReadOnlyList<ReportDefinitionDto>> GetReportDefinitionsAsync(ReportDefinitionsQuery query, Guid actorId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<ReportDefinitionDto>>(Array.Empty<ReportDefinitionDto>());

        public Task<ReportResultDto> ExecuteReportAsync(string reportCode, ReportQuery query, Guid actorId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new ReportResultDto { ReportCode = reportCode });

        public Task<ReportExportResponse> CreateExportAsync(string reportCode, ReportExportRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new ReportExportResponse { ReportCode = reportCode, ExportStatus = "Queued" });
    }
}
