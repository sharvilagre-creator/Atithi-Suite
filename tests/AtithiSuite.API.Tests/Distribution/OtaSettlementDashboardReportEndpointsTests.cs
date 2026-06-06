using AtithiSuite.API.Auth;
using AtithiSuite.API.Controllers;
using AtithiSuite.Application.DTOs.Distribution;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace AtithiSuite.API.Tests.Distribution;

public sealed class OtaSettlementDashboardReportEndpointsTests
{
    [Fact]
    public async Task DashboardAndReports_ReturnExpectedResults()
    {
        var controller = new OtaSettlementController(new FakeOtaSettlementFinanceService());

        var dashboard = Assert.IsType<OkObjectResult>(await controller.Dashboard(new OtaSettlementDashboardQueryDto(), CancellationToken.None));
        var summary = Assert.IsType<OkObjectResult>(await controller.SummaryReport(new OtaSettlementReportQueryDto(), CancellationToken.None));
        var unmatched = Assert.IsType<OkObjectResult>(await controller.UnmatchedReport(new OtaSettlementReportQueryDto(), CancellationToken.None));

        Assert.IsType<OtaSettlementDashboardDto>(dashboard.Value);
        Assert.IsType<OtaSettlementSummaryReportDto>(summary.Value);
        Assert.IsType<OtaPagedResult<OtaSettlementLineDto>>(unmatched.Value);
    }

    [Theory]
    [InlineData(nameof(OtaSettlementController.Dashboard), ProductionPermissions.OtaSettlementDashboardView)]
    [InlineData(nameof(OtaSettlementController.SummaryReport), ProductionPermissions.OtaSettlementReportView)]
    [InlineData(nameof(OtaSettlementController.UnmatchedReport), ProductionPermissions.OtaSettlementReportView)]
    public void DashboardReportEndpoints_DeclareExpectedPermissions(string actionName, string permission)
    {
        var method = typeof(OtaSettlementController).GetMethods().Single(method => method.Name == actionName);
        var attribute = method.GetCustomAttributes(typeof(RequirePermissionAttribute), inherit: false)
            .Cast<RequirePermissionAttribute>()
            .Single();

        Assert.Equal(PermissionPolicyProvider.PolicyPrefix + permission, attribute.Policy);
    }
}
