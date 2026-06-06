using AtithiSuite.API.Auth;
using AtithiSuite.API.Controllers;
using Xunit;

namespace AtithiSuite.API.Tests.Finance;

public sealed class FinanceReconciliationEndpointsTests
{
    [Theory]
    [InlineData("bank-reconciliation-lines")]
    [InlineData("bank-reconciliation-lines/{lineId:guid}/match")]
    [InlineData("bank-reconciliation-lines/{lineId:guid}/ignore")]
    [InlineData("bank-reconciliation-lines/candidates")]
    public void ReconciliationController_ExposesStatementLineRoutes(string template)
    {
        Assert.Contains(template, FinanceApiTestHelpers.Templates(typeof(FinanceReconciliationController)));
    }

    [Fact]
    public void ReconciliationController_RequiresViewAndManagePermissions()
    {
        var permissions = FinanceApiTestHelpers.Permissions(typeof(FinanceReconciliationController));
        Assert.Contains(ProductionPermissions.FinanceBankReconciliationView, permissions);
        Assert.Contains(ProductionPermissions.FinanceBankReconciliationManage, permissions);
    }
}
