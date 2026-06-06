using AtithiSuite.API.Auth;
using AtithiSuite.API.Controllers;
using Xunit;

namespace AtithiSuite.API.Tests.Finance;

public sealed class FinanceSubLedgerEndpointsTests
{
    [Fact]
    public void ReceivableCashBankAndCashierControllers_ExposeSubledgerRoutes()
    {
        Assert.Contains("receivables", FinanceApiTestHelpers.Templates(typeof(FinanceReceivablesController)));
        Assert.Contains("cash-bank-ledger", FinanceApiTestHelpers.Templates(typeof(FinanceCashBankController)));
        Assert.Contains("cashier-shifts", FinanceApiTestHelpers.Templates(typeof(FinanceCashierController)));
    }

    [Fact]
    public void SubledgerControllers_ProtectFinancePermissions()
    {
        Assert.Contains(ProductionPermissions.FinanceReceivableView, FinanceApiTestHelpers.Permissions(typeof(FinanceReceivablesController)));
        Assert.Contains(ProductionPermissions.FinanceBankReconciliationView, FinanceApiTestHelpers.Permissions(typeof(FinanceCashBankController)));
        Assert.Contains(ProductionPermissions.FinanceCashierApprove, FinanceApiTestHelpers.Permissions(typeof(FinanceCashierController)));
    }
}
