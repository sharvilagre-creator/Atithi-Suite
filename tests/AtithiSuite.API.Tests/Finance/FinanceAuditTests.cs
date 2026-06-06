using Xunit;

namespace AtithiSuite.API.Tests.Finance;

public sealed class FinanceAuditTests
{
    [Theory]
    [InlineData("finance.account-group.save", "FinanceSetupService.cs")]
    [InlineData("finance.posting.success", "AccountingPostingService.cs")]
    [InlineData("finance.journal.reverse", "FinanceJournalService.cs")]
    [InlineData("finance.bank-recon.match", "BankReconciliationService.cs")]
    [InlineData("finance.cashier.approve", "CashierShiftService.cs")]
    public void FinanceServices_WriteNamedAuditEvents(string eventName, string fileName)
    {
        var source = FinanceApiTestHelpers.Source("src", "AtithiSuite.Application", "Services", fileName);

        Assert.Contains(eventName, source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("AuditLogWriteRequest", source, StringComparison.OrdinalIgnoreCase);
    }
}
