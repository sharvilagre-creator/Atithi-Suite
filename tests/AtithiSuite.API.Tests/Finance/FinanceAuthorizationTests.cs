using System.Security.Claims;
using AtithiSuite.API.Auth;
using Xunit;

namespace AtithiSuite.API.Tests.Finance;

public sealed class FinanceAuthorizationTests
{
    [Theory]
    [InlineData(ProductionPermissions.FinanceChartOfAccountsView)]
    [InlineData(ProductionPermissions.FinanceLedgerMappingView)]
    [InlineData(ProductionPermissions.FinancePostingView)]
    [InlineData(ProductionPermissions.FinanceJournalView)]
    [InlineData(ProductionPermissions.FinanceReceivableView)]
    [InlineData(ProductionPermissions.FinanceBankReconciliationView)]
    [InlineData(ProductionPermissions.FinanceReportTrialBalance)]
    public void FinanceViewRoles_AreAllowedForViewPermissions(string permission)
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Role, "Accountant")], "Test"));

        Assert.True(OtaPermissionRules.RoleAllows(principal, permission));
    }

    [Fact]
    public void CashierOpen_AllowsFrontDeskRole()
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Role, "Front Desk")], "Test"));

        Assert.True(OtaPermissionRules.RoleAllows(principal, ProductionPermissions.FinanceCashierOpen));
    }
}
