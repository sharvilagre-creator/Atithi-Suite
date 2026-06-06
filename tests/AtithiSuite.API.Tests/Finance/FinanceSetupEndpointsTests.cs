using AtithiSuite.API.Auth;
using AtithiSuite.API.Controllers;
using Xunit;

namespace AtithiSuite.API.Tests.Finance;

public sealed class FinanceSetupEndpointsTests
{
    [Theory]
    [InlineData("account-groups")]
    [InlineData("chart-of-accounts")]
    [InlineData("ledger-mappings")]
    [InlineData("fiscal-years")]
    [InlineData("accounting-periods")]
    [InlineData("bank-accounts")]
    [InlineData("posting-rules")]
    public void SetupController_ExposesExpectedRoutes(string template)
    {
        Assert.Contains(template, FinanceApiTestHelpers.Templates(typeof(FinanceSetupController)));
    }

    [Theory]
    [InlineData(ProductionPermissions.FinanceChartOfAccountsManage)]
    [InlineData(ProductionPermissions.FinanceLedgerMappingManage)]
    [InlineData(ProductionPermissions.FinancePeriodLock)]
    [InlineData(ProductionPermissions.FinancePeriodReopen)]
    [InlineData(ProductionPermissions.FinanceBankReconciliationManage)]
    public void SetupController_ProtectsMutatingRoutes(string permission)
    {
        Assert.Contains(permission, FinanceApiTestHelpers.Permissions(typeof(FinanceSetupController)));
    }
}
