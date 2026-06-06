using AtithiSuite.API.Auth;
using AtithiSuite.API.Controllers;
using Xunit;

namespace AtithiSuite.API.Tests.Finance;

public sealed class FinanceReportEndpointsTests
{
    [Theory]
    [InlineData("reports/trial-balance")]
    [InlineData("reports/general-ledger")]
    [InlineData("reports/profit-loss")]
    [InlineData("reports/balance-sheet")]
    [InlineData("reports/day-book")]
    [InlineData("reports/cash-book")]
    [InlineData("reports/bank-book")]
    [InlineData("tax/gst-output-register")]
    public void ReportController_ExposesFinanceReportRoutes(string template)
    {
        Assert.Contains(template, FinanceApiTestHelpers.Templates(typeof(FinanceReportsController)));
    }

    [Theory]
    [InlineData(ProductionPermissions.FinanceReportTrialBalance)]
    [InlineData(ProductionPermissions.FinanceReportGeneralLedger)]
    [InlineData(ProductionPermissions.FinanceReportProfitLoss)]
    [InlineData(ProductionPermissions.FinanceReportBalanceSheet)]
    [InlineData(ProductionPermissions.FinanceTaxView)]
    public void ReportController_RequiresReportPermissions(string permission)
    {
        Assert.Contains(permission, FinanceApiTestHelpers.Permissions(typeof(FinanceReportsController)));
    }
}
