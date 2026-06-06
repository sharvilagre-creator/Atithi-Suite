using Xunit;

namespace AtithiSuite.API.Tests.Finance;

public sealed class FinanceReconciliationSqlTests
{
    private static readonly string Script = FinanceApiTestHelpers.Source("src", "AtithiSuite.Infrastructure", "Persistence", "Sql", "Finance", "accounting-finance-ledger-module.sql");

    [Fact]
    public void Script_ProtectsOneActiveMatchAndMatchStatuses()
    {
        Assert.Contains("UX_BankReconciliationLines_ActiveMatch", Script, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("MatchStatus IN ('Unmatched','Matched','ManuallyMatched','Ignored')", Script, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Script_IndexesCashBankLedgerForReconciliation()
    {
        Assert.Contains("IX_CashBankLedgerEntries_Reconciliation", Script, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ReconciliationStatus", Script, StringComparison.OrdinalIgnoreCase);
    }
}
