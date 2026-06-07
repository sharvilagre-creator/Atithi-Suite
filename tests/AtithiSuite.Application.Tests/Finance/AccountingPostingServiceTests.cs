using System.Text.Json;
using AtithiSuite.Application.DTOs.Finance;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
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

    [Fact]
    public async Task ProcessPendingAsync_ClaimsQueueAndLogsWithFixedClock()
    {
        var now = new DateTimeOffset(2026, 6, 7, 8, 30, 0, TimeSpan.Zero);
        var finance = new FinanceRepositoryStub();
        var posting = new AccountingPostingRepositoryStub();
        var hotelId = Guid.NewGuid();
        SeedPostingSetup(finance, hotelId);
        var request = new SourcePostingRequest
        {
            HotelId = hotelId,
            SourceId = Guid.NewGuid(),
            SourceType = "Invoice",
            EventCode = "INVOICE_POSTED",
            SourceDocumentNumber = "INV-2",
            PostingDate = new DateOnly(2026, 6, 3),
            Amount = 1000,
            TaxableAmount = 900,
            TaxAmount = 100,
            CashBankAmount = 1000
        };
        posting.QueueItems.Add(new AccountingPostingQueueRecord
        {
            AccountingPostingQueueId = Guid.NewGuid(),
            HotelId = hotelId,
            EventCode = request.EventCode,
            SourceType = request.SourceType,
            SourceId = request.SourceId,
            SourceDocumentNumber = request.SourceDocumentNumber,
            PostingDate = request.PostingDate,
            PayloadJson = JsonSerializer.Serialize(request),
            QueueStatus = "Pending",
            CreatedOnUtc = now.UtcDateTime.AddMinutes(-5)
        });
        var service = new AccountingPostingService(posting, finance, timeProvider: new FixedTimeProvider(now));

        var processed = await service.ProcessPendingAsync(10, "worker-1");

        Assert.Equal(1, processed);
        Assert.Equal(10, posting.LastClaimBatchSize);
        Assert.Equal("worker-1", posting.LastClaimWorkerId);
        Assert.Equal(now.UtcDateTime, posting.LastClaimUtcNow);
        Assert.Contains(posting.Logs, log =>
            log.LogStatus == "Succeeded" &&
            log.StartedOnUtc == now.UtcDateTime &&
            log.FinishedOnUtc == now.UtcDateTime);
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

    private sealed class FixedTimeProvider : TimeProvider
    {
        private readonly DateTimeOffset _utcNow;

        public FixedTimeProvider(DateTimeOffset utcNow) => _utcNow = utcNow;

        public override DateTimeOffset GetUtcNow() => _utcNow;
    }
}
