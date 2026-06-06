using AtithiSuite.Application.DTOs.Finance;
using AtithiSuite.Application.Services;
using Xunit;

namespace AtithiSuite.Application.Tests.Finance;

public sealed class AccountingPostingServiceTests
{
    [Fact]
    public async Task QueueSource_PostsBalancedInvoiceToJournalAndLogsSuccess()
    {
        var finance = new FinanceRepositoryStub();
        var posting = new AccountingPostingRepositoryStub();
        var hotelId = Guid.NewGuid();
        SeedPostingSetup(finance, hotelId);
        var service = new AccountingPostingService(posting, finance);

        var result = await service.QueueSourceAsync(new SourcePostingRequest
        {
            HotelId = hotelId,
            SourceId = Guid.NewGuid(),
            SourceType = "Invoice",
            EventCode = "INVOICE_POSTED",
            SourceDocumentNumber = "INV-1",
            PostingDate = new DateOnly(2026, 6, 3),
            Amount = 1000,
            TaxableAmount = 900,
            TaxAmount = 100,
            CashBankAmount = 1000
        }, Guid.NewGuid());

        Assert.Equal("Posted", result.QueueStatus);
        Assert.Single(posting.Journals);
        Assert.Contains(posting.Logs, log => log.LogStatus == "Succeeded");
    }

    internal static void SeedPostingSetup(FinanceRepositoryStub finance, Guid hotelId)
    {
        var debit = Guid.NewGuid();
        var credit = Guid.NewGuid();
        finance.ChartOfAccounts.Add(new() { AccountId = debit, HotelId = hotelId, AccountCode = "1100", AccountName = "Receivable", AccountType = "Asset", AllowManualPosting = true, Status = "Active" });
        finance.ChartOfAccounts.Add(new() { AccountId = credit, HotelId = hotelId, AccountCode = "4000", AccountName = "Revenue", AccountType = "Income", NormalBalance = "Credit", AllowManualPosting = true, Status = "Active" });
        finance.AccountingPeriods.Add(new() { AccountingPeriodId = Guid.NewGuid(), HotelId = hotelId, FiscalYearId = Guid.NewGuid(), PeriodCode = "JUN", PeriodName = "June", StartDate = new DateOnly(2026, 6, 1), EndDate = new DateOnly(2026, 6, 30), PeriodStatus = "Open" });
        var ruleId = Guid.NewGuid();
        finance.PostingRules.Add(new() { PostingRuleId = ruleId, HotelId = hotelId, EventCode = "INVOICE_POSTED", RuleName = "Invoice", SourceType = "Invoice", PostingTiming = "OnEvent", Status = "Active" });
        finance.PostingRuleLines.Add(new() { PostingRuleLineId = Guid.NewGuid(), PostingRuleId = ruleId, LineNumber = 1, DebitCredit = "Debit", AccountId = debit, AmountSource = "Amount", Status = "Active", IsReceivableLine = true });
        finance.PostingRuleLines.Add(new() { PostingRuleLineId = Guid.NewGuid(), PostingRuleId = ruleId, LineNumber = 2, DebitCredit = "Credit", AccountId = credit, AmountSource = "Amount", Status = "Active" });
    }
}
