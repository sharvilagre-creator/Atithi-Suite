using AtithiSuite.Application.DTOs.Finance;
using AtithiSuite.Application.Services;
using Xunit;

namespace AtithiSuite.Application.Tests.Finance;

public sealed class FinanceJournalServiceTests
{
    [Fact]
    public async Task CreateManualJournalAndReverse_CreatesBalancedPostedJournals()
    {
        var finance = new FinanceRepositoryStub();
        var posting = new AccountingPostingRepositoryStub();
        var hotelId = Guid.NewGuid();
        var debit = SeedManualAccount(finance, hotelId, "1000", "Cash", false);
        var credit = SeedManualAccount(finance, hotelId, "4000", "Revenue", false);
        finance.AccountingPeriods.Add(new() { AccountingPeriodId = Guid.NewGuid(), HotelId = hotelId, FiscalYearId = Guid.NewGuid(), StartDate = new DateOnly(2026, 6, 1), EndDate = new DateOnly(2026, 6, 30), PeriodStatus = "Open" });
        var service = new FinanceJournalService(posting, finance);

        var journal = await service.CreateManualJournalAsync(new ManualJournalRequest
        {
            HotelId = hotelId,
            PostingDate = new DateOnly(2026, 6, 3),
            JournalType = "Manual",
            Description = "Adjustment",
            Lines =
            [
                new() { AccountId = debit, DebitAmount = 500, CreditAmount = 0 },
                new() { AccountId = credit, DebitAmount = 0, CreditAmount = 500 }
            ]
        }, Guid.NewGuid());
        var reversal = await service.ReverseJournalAsync(journal.JournalEntryId, "Reverse adjustment", Guid.NewGuid());

        Assert.Equal("Posted", journal.JournalStatus);
        Assert.Equal(500, reversal.TotalDebit);
        Assert.Equal(2, posting.Journals.Count);
    }

    [Fact]
    public async Task CreateManualJournal_RejectsControlAccount()
    {
        var finance = new FinanceRepositoryStub();
        var posting = new AccountingPostingRepositoryStub();
        var hotelId = Guid.NewGuid();
        var control = SeedManualAccount(finance, hotelId, "1100", "Receivable", true);
        var normal = SeedManualAccount(finance, hotelId, "1000", "Cash", false);
        finance.AccountingPeriods.Add(new() { AccountingPeriodId = Guid.NewGuid(), HotelId = hotelId, FiscalYearId = Guid.NewGuid(), StartDate = new DateOnly(2026, 6, 1), EndDate = new DateOnly(2026, 6, 30), PeriodStatus = "Open" });
        var service = new FinanceJournalService(posting, finance);

        await Assert.ThrowsAsync<FinanceValidationException>(() => service.CreateManualJournalAsync(new ManualJournalRequest
        {
            HotelId = hotelId,
            PostingDate = new DateOnly(2026, 6, 3),
            JournalType = "Manual",
            Description = "Invalid",
            Lines =
            [
                new() { AccountId = control, DebitAmount = 100, CreditAmount = 0 },
                new() { AccountId = normal, DebitAmount = 0, CreditAmount = 100 }
            ]
        }, Guid.NewGuid()));
    }

    private static Guid SeedManualAccount(FinanceRepositoryStub finance, Guid hotelId, string code, string name, bool control)
    {
        var id = Guid.NewGuid();
        finance.ChartOfAccounts.Add(new() { AccountId = id, HotelId = hotelId, AccountCode = code, AccountName = name, AccountType = "Asset", AllowManualPosting = !control, IsControlAccount = control, Status = "Active" });
        return id;
    }
}
