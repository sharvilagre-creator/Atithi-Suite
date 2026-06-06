using Xunit;

namespace AtithiSuite.API.Tests.Finance;

public sealed class FinancePostingSqlTests
{
    private static readonly string Script = FinanceApiTestHelpers.Source("src", "AtithiSuite.Infrastructure", "Persistence", "Sql", "Finance", "accounting-finance-ledger-module.sql");

    [Theory]
    [InlineData("UX_AccountingPostingQueue_SourceEvent")]
    [InlineData("CK_JournalEntries_Balanced")]
    [InlineData("CK_JournalEntryLines_DebitCredit")]
    [InlineData("IX_GeneralLedgerEntries_Report")]
    public void Script_EnforcesQueueJournalAndGlSafety(string expected)
    {
        Assert.Contains(expected, Script, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("Invoices")]
    [InlineData("BookingPayments")]
    [InlineData("PaymentGatewayRefunds")]
    [InlineData("OutletBills")]
    [InlineData("BookingCancellations")]
    [InlineData("BookingNoShows")]
    public void Script_AddsAccountingPostingStatusToSourceTables(string sourceTable)
    {
        Assert.Contains(sourceTable, Script, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("AccountingPostingQueueId", Script, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("AccountingJournalEntryId", Script, StringComparison.OrdinalIgnoreCase);
    }
}
