using AtithiSuite.Application.DTOs.Finance;
using AtithiSuite.Application.Services;
using Xunit;

namespace AtithiSuite.Application.Tests.Finance;

public sealed class AccountingPostingValidationTests
{
    [Fact]
    public async Task QueueSource_FailsWhenPostingDateIsOutsideOpenPeriod()
    {
        var finance = new FinanceRepositoryStub();
        var posting = new AccountingPostingRepositoryStub();
        var hotelId = Guid.NewGuid();
        AccountingPostingServiceTests.SeedPostingSetup(finance, hotelId);
        finance.AccountingPeriods.Clear();
        var service = new AccountingPostingService(posting, finance);

        var result = await service.QueueSourceAsync(new SourcePostingRequest
        {
            HotelId = hotelId,
            SourceId = Guid.NewGuid(),
            SourceType = "Invoice",
            EventCode = "INVOICE_POSTED",
            PostingDate = new DateOnly(2026, 6, 3),
            Amount = 1000
        }, Guid.NewGuid());

        Assert.Equal("Failed", result.QueueStatus);
        Assert.Contains("open accounting period", result.LastErrorMessage);
    }

    [Fact]
    public async Task QueueSource_FailsWhenRuleProducesUnbalancedJournal()
    {
        var finance = new FinanceRepositoryStub();
        var posting = new AccountingPostingRepositoryStub();
        var hotelId = Guid.NewGuid();
        AccountingPostingServiceTests.SeedPostingSetup(finance, hotelId);
        finance.PostingRuleLines[1].AmountSource = "TaxAmount";
        var service = new AccountingPostingService(posting, finance);

        var result = await service.QueueSourceAsync(new SourcePostingRequest
        {
            HotelId = hotelId,
            SourceId = Guid.NewGuid(),
            SourceType = "Invoice",
            EventCode = "INVOICE_POSTED",
            PostingDate = new DateOnly(2026, 6, 3),
            Amount = 1000,
            TaxAmount = 100
        }, Guid.NewGuid());

        Assert.Equal("Failed", result.QueueStatus);
        Assert.Contains("unbalanced", result.LastErrorMessage);
    }
}
