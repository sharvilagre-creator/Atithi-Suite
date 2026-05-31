using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.Reports;

public sealed class ReportsDashboardOpenApiTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public ReportsDashboardOpenApiTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task SwaggerJson_ExposesReportsAndDashboardEndpoints()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/swagger/v1/swagger.json");
        var swagger = await response.Content.ReadAsStringAsync();

        response.EnsureSuccessStatusCode();
        Assert.Contains("/api/v1/hotels/{hotelId}/dashboard/management", swagger);
        Assert.Contains("/api/v1/hotels/{hotelId}/dashboard/front-desk", swagger);
        Assert.Contains("/api/v1/hotels/{hotelId}/dashboard/revenue", swagger);
        Assert.Contains("/api/v1/hotels/{hotelId}/dashboard/housekeeping-summary", swagger);
        Assert.Contains("/api/v1/hotels/{hotelId}/dashboard/maintenance-summary", swagger);
        Assert.Contains("/api/v1/reports/definitions", swagger);
        Assert.Contains("/api/v1/reports/{reportCode}", swagger);
        Assert.Contains("/api/v1/reports/{reportCode}/export", swagger);
        Assert.Contains("businessDate", swagger);
        Assert.Contains("fromDate", swagger);
        Assert.Contains("toDate", swagger);
        Assert.Contains("groupBy", swagger);
        Assert.Contains("overlayType", swagger);
        Assert.Contains("demandLevel", swagger);
        Assert.Contains("demandWarnings", swagger);
        Assert.Contains("DemandCalendarWarningDto", swagger);
        Assert.Contains("exportFormat", swagger);
        Assert.Contains("ManagementDashboardResponse", swagger);
        Assert.Contains("FrontDeskDashboardResponse", swagger);
        Assert.Contains("RevenueDashboardResponse", swagger);
        Assert.Contains("HousekeepingDashboardSummaryResponse", swagger);
        Assert.Contains("MaintenanceDashboardSummaryResponse", swagger);
        Assert.Contains("ReportDefinitionDto", swagger);
        Assert.Contains("ReportResultDto", swagger);
        Assert.Contains("ReportExportResponse", swagger);
    }
}
