using AtithiSuite.Application.DTOs.Finance;
using AtithiSuite.Application.Services;
using Xunit;

namespace AtithiSuite.Application.Tests.Finance;

public sealed class PostingRuleValidationTests
{
    [Fact]
    public async Task TestPostingRule_ReturnsBalancedJournalLinesForSampleAmounts()
    {
        var repository = new FinanceRepositoryStub();
        var hotelId = Guid.NewGuid();
        var debit = SeedAccount(repository, hotelId, "1100", "Receivable", "Asset");
        var credit = SeedAccount(repository, hotelId, "4000", "Room Revenue", "Income");
        repository.AccountingPeriods.Add(new() { AccountingPeriodId = Guid.NewGuid(), HotelId = hotelId, FiscalYearId = Guid.NewGuid(), PeriodCode = "JUN", PeriodName = "June", StartDate = new DateOnly(2026, 6, 1), EndDate = new DateOnly(2026, 6, 30), PeriodStatus = "Open" });
        var service = new FinanceSetupService(repository);

        var rule = await service.SavePostingRuleAsync(new SavePostingRuleRequest
        {
            HotelId = hotelId,
            EventCode = "INVOICE_POSTED",
            RuleName = "Invoice",
            SourceType = "Invoice",
            PostingTiming = "OnEvent",
            Status = "Active",
            Lines =
            [
                new() { LineNumber = 1, DebitCredit = "Debit", AccountId = debit, AmountSource = "Amount", Status = "Active" },
                new() { LineNumber = 2, DebitCredit = "Credit", AccountId = credit, AmountSource = "Amount", Status = "Active" }
            ]
        }, Guid.NewGuid());

        var result = await service.TestPostingRuleAsync(rule.PostingRuleId, new PostingRuleTestRequest
        {
            PostingDate = new DateOnly(2026, 6, 3),
            Amounts = new Dictionary<string, decimal> { ["Amount"] = 1200 }
        });

        Assert.True(result.Balanced);
        Assert.Equal(1200, result.TotalDebit);
        Assert.Equal(1200, result.TotalCredit);
    }

    [Fact]
    public async Task SavePostingRule_RequiresDebitAndCreditLines()
    {
        var repository = new FinanceRepositoryStub();
        var accountId = SeedAccount(repository, null, "1000", "Cash", "Asset");
        var service = new FinanceSetupService(repository);

        await Assert.ThrowsAsync<FinanceValidationException>(() => service.SavePostingRuleAsync(new SavePostingRuleRequest
        {
            EventCode = "PAYMENT_COLLECTED",
            RuleName = "Payment",
            SourceType = "Payment",
            PostingTiming = "OnEvent",
            Status = "Active",
            Lines = [new() { LineNumber = 1, DebitCredit = "Debit", AccountId = accountId, AmountSource = "Amount", Status = "Active" }]
        }, Guid.NewGuid()));
    }

    private static Guid SeedAccount(FinanceRepositoryStub repository, Guid? hotelId, string code, string name, string type)
    {
        var id = Guid.NewGuid();
        repository.ChartOfAccounts.Add(new() { AccountId = id, HotelId = hotelId, AccountCode = code, AccountName = name, AccountType = type, NormalBalance = type == "Income" ? "Credit" : "Debit", AllowManualPosting = true, Status = "Active" });
        return id;
    }
}
