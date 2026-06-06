using AtithiSuite.API.Auth;
using Xunit;

namespace AtithiSuite.API.Tests.Finance;

public sealed class FinanceOpenApiTests
{
    private static readonly string Contract = File.ReadAllText(Path.Combine(
        RepoRoot(),
        "specs",
        "041-accounting-finance-ledger",
        "contracts",
        "finance-accounting.openapi.yaml"));

    [Theory]
    [InlineData("/finance/account-groups")]
    [InlineData("/finance/chart-of-accounts")]
    [InlineData("/finance/ledger-mappings")]
    [InlineData("/finance/fiscal-years")]
    [InlineData("/finance/posting-rules")]
    [InlineData("/finance/posting-queue")]
    [InlineData("/finance/journals")]
    [InlineData("/finance/receivables")]
    [InlineData("/finance/cash-bank-ledger")]
    [InlineData("/finance/cashier-shifts")]
    [InlineData("/finance/bank-accounts")]
    [InlineData("/finance/bank-reconciliation-lines")]
    [InlineData("/finance/tax/gst-output-register")]
    [InlineData("/finance/reports/trial-balance")]
    [InlineData("/finance/reports/general-ledger")]
    [InlineData("/finance/reports/profit-loss")]
    [InlineData("/finance/reports/balance-sheet")]
    public void Contract_DefinesFinanceRoute(string route)
    {
        Assert.Contains(route, Contract, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(ProductionPermissions.FinanceChartOfAccountsView)]
    [InlineData(ProductionPermissions.FinanceChartOfAccountsManage)]
    [InlineData(ProductionPermissions.FinanceLedgerMappingView)]
    [InlineData(ProductionPermissions.FinanceLedgerMappingManage)]
    [InlineData(ProductionPermissions.FinancePostingView)]
    [InlineData(ProductionPermissions.FinancePostingRetry)]
    [InlineData(ProductionPermissions.FinanceJournalCreate)]
    [InlineData(ProductionPermissions.FinanceJournalReverse)]
    [InlineData(ProductionPermissions.FinanceReceivableView)]
    [InlineData(ProductionPermissions.FinanceCashierApprove)]
    [InlineData(ProductionPermissions.FinanceBankReconciliationManage)]
    [InlineData(ProductionPermissions.FinanceTaxView)]
    [InlineData(ProductionPermissions.FinanceReportTrialBalance)]
    [InlineData(ProductionPermissions.FinanceReportGeneralLedger)]
    [InlineData(ProductionPermissions.FinanceReportProfitLoss)]
    [InlineData(ProductionPermissions.FinanceReportBalanceSheet)]
    public void Contract_DeclaresRequiredFinancePermission(string permission)
    {
        Assert.Contains($"x-required-permission: {permission}", Contract, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Contract_RequiresBearerAuthAndSharedErrorResponses()
    {
        Assert.Contains("bearerAuth", Contract, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("#/components/responses/Unauthorized", Contract, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("#/components/responses/Forbidden", Contract, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("#/components/responses/ValidationError", Contract, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("#/components/responses/Conflict", Contract, StringComparison.OrdinalIgnoreCase);
    }

    private static string RepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "atithi-suite.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("Repository root could not be resolved.");
    }
}
