using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using AtithiSuite.Application.Tests.Finance;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class OtaSettlementBankPostingServiceTests
{
    private static readonly Guid ActorId = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000004");

    [Fact]
    public async Task BankMatch_ValidatesSelectedCashBankLedgerEntryAmountReferenceAndDate()
    {
        var setup = CreateReadySetup();
        var ledgerId = setup.AddLedger(amount: 900m, reference: "UTR-1", date: new DateOnly(2026, 6, 8));

        var result = await setup.Service.BankMatchAsync(setup.Batch.BatchId, new OtaSettlementBankMatchRequest
        {
            CashBankLedgerEntryId = ledgerId,
            BankDate = new DateOnly(2026, 6, 8),
            BankAmount = 900m,
            BankReferenceNumber = "UTR-1",
            Reason = "Bank statement match"
        }, ActorId);

        Assert.True(result.Success);
        Assert.Equal("Matched", result.Data!.MatchStatus);
        Assert.Equal(ledgerId, result.Data.CashBankLedgerEntryId);
        Assert.Equal(900m, setup.Batch.BankMatchedAmount);
    }

    [Fact]
    public async Task BankMatch_RejectsLedgerReferenceMismatch()
    {
        var setup = CreateReadySetup();
        var ledgerId = setup.AddLedger(amount: 900m, reference: "UTR-LEDGER", date: new DateOnly(2026, 6, 8));

        var result = await setup.Service.BankMatchAsync(setup.Batch.BatchId, new OtaSettlementBankMatchRequest
        {
            CashBankLedgerEntryId = ledgerId,
            BankDate = new DateOnly(2026, 6, 8),
            BankAmount = 900m,
            BankReferenceNumber = "UTR-REQUEST",
            Reason = "Bank statement match"
        }, ActorId);

        Assert.False(result.Success);
        Assert.Contains("OTA_SETTLEMENT_BANK_LEDGER_REFERENCE_MISMATCH", result.Message);
    }

    [Fact]
    public async Task BankMatch_RejectsStaleBatchRowVersion()
    {
        var setup = CreateReadySetup();
        setup.Batch.RowVersion = "0x0000000000000002";
        var ledgerId = setup.AddLedger(amount: 900m, reference: "UTR-STALE", date: new DateOnly(2026, 6, 8));

        var result = await setup.Service.BankMatchAsync(setup.Batch.BatchId, new OtaSettlementBankMatchRequest
        {
            CashBankLedgerEntryId = ledgerId,
            BankDate = new DateOnly(2026, 6, 8),
            BankAmount = 900m,
            BankReferenceNumber = "UTR-STALE",
            Reason = "Bank statement match",
            RowVersion = "0x0000000000000001"
        }, ActorId);

        Assert.False(result.Success);
        Assert.Contains("OTA_SETTLEMENT_ROW_VERSION_CONFLICT", result.Message);
        Assert.Empty(setup.Repository.BankMatches);
    }

    [Fact]
    public async Task ManualBankMatch_AllowsControlledDifferenceWhenCalculatedDifferenceMatches()
    {
        var setup = CreateReadySetup();
        var ledgerId = setup.AddLedger(amount: 875m, reference: "UTR-MANUAL", date: new DateOnly(2026, 6, 8));

        var result = await setup.Service.ManualBankMatchAsync(setup.Batch.BatchId, new OtaSettlementManualBankMatchRequest
        {
            CashBankLedgerEntryId = ledgerId,
            BankDate = new DateOnly(2026, 6, 8),
            BankAmount = 875m,
            BankReferenceNumber = "UTR-MANUAL",
            DifferenceAmount = 25m,
            Reason = "Bank fee deducted by OTA"
        }, ActorId);

        Assert.True(result.Success);
        Assert.Equal("ManualDifference", result.Data!.MatchStatus);
        Assert.Equal(25m, result.Data.DifferenceAmount);
    }

    [Fact]
    public async Task MarkReady_BlocksUnmatchedLinesAndOpenDisputes()
    {
        var setup = CreateReadySetup(lineStatus: "Unmatched");

        var result = await setup.Service.MarkReadyAsync(setup.Batch.BatchId, new OtaSettlementActionRequest { Reason = "ready" }, ActorId);

        Assert.False(result.Success);
        Assert.Contains("OTA_SETTLEMENT_READY_UNMATCHED_LINES", result.Message);
    }

    [Fact]
    public async Task PostAccounting_HandsOffToPostingServiceAndIsIdempotent()
    {
        var setup = CreateReadySetup();
        setup.Posting.JournalEntryId = Guid.NewGuid();
        setup.Repository.BankMatches.Add(new OtaSettlementBankMatchRecord
        {
            BankMatchId = Guid.NewGuid(),
            BatchId = setup.Batch.BatchId,
            HotelId = setup.Batch.HotelId,
            BankDate = new DateOnly(2026, 6, 8),
            BankAmount = 900m,
            BankReferenceNumber = "UTR-POST",
            MatchStatus = "Matched"
        });
        setup.Batch.BatchStatus = "ReadyForPosting";
        setup.Batch.PostingStatus = "Ready";

        var first = await setup.Service.PostAccountingAsync(setup.Batch.BatchId, new OtaSettlementPostAccountingRequest
        {
            PostingDate = new DateOnly(2026, 6, 9),
            ProcessNow = true,
            Reason = "post"
        }, ActorId);
        var second = await setup.Service.PostAccountingAsync(setup.Batch.BatchId, new OtaSettlementPostAccountingRequest
        {
            PostingDate = new DateOnly(2026, 6, 9),
            ProcessNow = true,
            Reason = "retry"
        }, ActorId);

        Assert.True(first.Success);
        Assert.True(second.Success);
        Assert.Single(setup.Posting.SourceRequests);
        Assert.Equal(new DateOnly(2026, 6, 9), setup.Posting.SourceRequests.Single().PostingDate);
        Assert.Equal("OtaSettlementBatch", setup.Posting.SourceRequests.Single().SourceType);
    }

    private static BankSetup CreateReadySetup(string lineStatus = "Matched")
    {
        var repository = new InMemoryOtaSettlementRepository();
        var ota = new FakeOtaRepository();
        var finance = new FinanceRepositoryStub();
        var posting = new RecordingAccountingPostingService();
        var service = OtaSettlementServiceFactory.Create(repository, ota, posting, finance);
        var batch = new OtaSettlementBatchRecord
        {
            BatchId = Guid.NewGuid(),
            HotelId = ota.Connection.HotelId,
            OtaConnectionId = ota.Connection.OtaConnectionId,
            OtaChannelId = ota.Connection.OtaChannelId,
            BatchNumber = "BANK-1",
            SettlementPeriodFrom = new DateOnly(2026, 6, 1),
            SettlementPeriodTo = new DateOnly(2026, 6, 7),
            SettlementDate = new DateOnly(2026, 6, 8),
            CurrencyCode = "INR",
            NetAmount = 900m,
            BatchStatus = "Matched",
            PostingStatus = "NotReady"
        };
        repository.Batches.Add(batch);
        repository.Lines.Add(new OtaSettlementLineRecord
        {
            LineId = Guid.NewGuid(),
            BatchId = batch.BatchId,
            HotelId = batch.HotelId,
            OtaConnectionId = batch.OtaConnectionId,
            LineNumber = 1,
            ExternalReservationId = "EXT-BANK",
            GrossAmount = 900m,
            NetAmount = 900m,
            PmsExpectedAmount = 900m,
            MatchStatus = lineStatus
        });
        repository.RecalculateBatchTotalsAsync(batch.BatchId).GetAwaiter().GetResult();
        return new BankSetup(repository, finance, posting, service, batch);
    }

    private sealed record BankSetup(InMemoryOtaSettlementRepository Repository, FinanceRepositoryStub Finance, RecordingAccountingPostingService Posting, OtaSettlementFinanceService Service, OtaSettlementBatchRecord Batch)
    {
        public Guid AddLedger(decimal amount, string reference, DateOnly date)
        {
            var ledgerId = Guid.NewGuid();
            Finance.CashBankLedger.Add(new CashBankLedgerEntryRecord
            {
                CashBankLedgerEntryId = ledgerId,
                HotelId = Batch.HotelId,
                AccountId = Guid.NewGuid(),
                BankAccountId = Guid.NewGuid(),
                TransactionDate = date,
                ReferenceNumber = reference,
                DebitAmount = amount,
                ReconciliationStatus = "Unreconciled"
            });
            return ledgerId;
        }
    }
}
