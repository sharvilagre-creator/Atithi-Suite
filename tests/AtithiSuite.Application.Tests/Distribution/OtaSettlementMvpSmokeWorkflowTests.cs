using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using AtithiSuite.Application.Tests.Finance;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class OtaSettlementMvpSmokeWorkflowTests
{
    private static readonly Guid ActorId = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000008");

    [Fact]
    public async Task MvpWorkflow_ImportMatchResolveBankPostRetryAndClose()
    {
        var repository = new InMemoryOtaSettlementRepository();
        var ota = new FakeOtaRepository();
        var finance = new FinanceRepositoryStub();
        var posting = new RecordingAccountingPostingService { JournalEntryId = Guid.NewGuid() };
        var service = OtaSettlementServiceFactory.Create(repository, ota, posting, finance);

        repository.BookingMatches.Add(Match(ota.Connection.HotelId, ota.Connection.OtaConnectionId, "EXT-EXACT", 900m));
        repository.BookingMatches.Add(Match(ota.Connection.HotelId, ota.Connection.OtaConnectionId, "EXT-MISMATCH", 475m));

        var import = await service.ImportFileAsync(ImportRequest(ota), ActorId);
        var batchId = import.Data!.Batch!.BatchId;

        var autoMatch = await service.AutoMatchBatchAsync(batchId, new OtaSettlementActionRequest { Reason = "smoke auto-match" }, ActorId);
        var mismatch = repository.Lines.Single(line => line.ExternalReservationId == "EXT-MISMATCH");
        var unmatched = repository.Lines.Single(line => line.ExternalReservationId == "EXT-UNMATCHED");
        repository.Deductions.Add(new OtaSettlementDeductionRecord
        {
            DeductionId = Guid.NewGuid(),
            LineId = mismatch.LineId,
            BatchId = batchId,
            DeductionType = "Commission",
            DeductionLabel = "OTA commission",
            Amount = 25m,
            AccountMappingKey = "OTA_COMMISSION"
        });

        var dispute = await service.CreateDisputeAsync(new OtaSettlementDisputeRequest
        {
            LineId = mismatch.LineId,
            DisputeType = "CommissionMismatch",
            DisputeAmount = 25m,
            Reason = "OTA commission mismatch"
        }, ActorId);
        var resolved = await service.UpdateDisputeAsync(dispute.Data!.DisputeId, new OtaSettlementDisputeUpdateRequest
        {
            DisputeStatus = "Resolved",
            ResolutionNote = "Accepted by OTA"
        }, ActorId);
        var manualBookingId = Guid.NewGuid();
        repository.BookingMatches.Add(Match(ota.Connection.HotelId, ota.Connection.OtaConnectionId, "EXT-MANUAL", 300m, manualBookingId));
        var manualMatch = await service.MatchLineAsync(unmatched.LineId, new OtaSettlementManualMatchRequest
        {
            BookingId = manualBookingId,
            PmsExpectedAmount = 300m,
            Reason = "Manual smoke match"
        }, ActorId);

        var ledgerId = AddCashBankLedger(finance, repository.Batches.Single(), amount: 1_700m);
        var bankMatch = await service.BankMatchAsync(batchId, new OtaSettlementBankMatchRequest
        {
            CashBankLedgerEntryId = ledgerId,
            BankDate = new DateOnly(2026, 6, 8),
            BankAmount = 1_700m,
            BankReferenceNumber = "UTR-SMOKE-1",
            Reason = "Bank statement smoke match"
        }, ActorId);
        var ready = await service.MarkReadyAsync(batchId, new OtaSettlementActionRequest { Reason = "Ready after cleanup" }, ActorId);
        var posted = await service.PostAccountingAsync(batchId, new OtaSettlementPostAccountingRequest
        {
            PostingDate = new DateOnly(2026, 6, 9),
            ProcessNow = true,
            Reason = "Smoke post"
        }, ActorId);
        var retried = await service.PostAccountingAsync(batchId, new OtaSettlementPostAccountingRequest
        {
            PostingDate = new DateOnly(2026, 6, 9),
            ProcessNow = true,
            Reason = "Smoke retry"
        }, ActorId);
        var closed = await service.CloseBatchAsync(batchId, new OtaSettlementActionRequest { Reason = "Smoke close" }, ActorId);

        Assert.True(import.Success);
        Assert.True(autoMatch.Success);
        Assert.Equal(1, autoMatch.Data!.MatchedCount);
        Assert.Equal(1, autoMatch.Data.MismatchedCount);
        Assert.Equal(1, autoMatch.Data.UnmatchedCount);
        Assert.True(dispute.Success);
        Assert.True(resolved.Success);
        Assert.True(manualMatch.Success);
        Assert.True(bankMatch.Success);
        Assert.True(ready.Success);
        Assert.True(posted.Success);
        Assert.True(retried.Success);
        Assert.True(closed.Success);
        Assert.Equal("Closed", repository.Batches.Single().BatchStatus);
        Assert.Equal("Posted", repository.Batches.Single().PostingStatus);
        Assert.Single(posting.SourceRequests);
    }

    private static OtaSettlementBookingMatchCandidate Match(Guid hotelId, Guid connectionId, string externalReservationId, decimal expectedAmount, Guid? bookingId = null) => new()
    {
        HotelId = hotelId,
        OtaConnectionId = connectionId,
        ExternalReservationId = externalReservationId,
        Match = new OtaSettlementBookingMatchRecord
        {
            BookingId = bookingId ?? Guid.NewGuid(),
            BookingNumber = $"BKG-{externalReservationId}",
            ExpectedAmount = expectedAmount,
            MatchMethod = "OtaReference"
        }
    };

    private static OtaSettlementImportRequest ImportRequest(FakeOtaRepository ota) => new()
    {
        HotelId = ota.Connection.HotelId,
        OtaConnectionId = ota.Connection.OtaConnectionId,
        OtaChannelId = ota.Connection.OtaChannelId,
        BatchNumber = "SMOKE-SETTLE-1",
        SettlementPeriodFrom = new DateOnly(2026, 6, 1),
        SettlementPeriodTo = new DateOnly(2026, 6, 7),
        SettlementDate = new DateOnly(2026, 6, 8),
        CurrencyCode = "INR",
        GrossAmount = 1_900m,
        CommissionAmount = 160m,
        TaxAmount = 40m,
        TdsAmount = 0m,
        NetAmount = 1_700m,
        FileName = "settlement-smoke.csv",
        ContentType = "text/csv",
        FileSizeBytes = 512,
        FileHash = "hash-smoke-workflow",
        HasHeaderRow = true,
        FileContent =
            "externalReservationId,externalBookingNumber,bookingNumber,guestName,checkIn,checkOut,collectType,gross,commission,tax,tds,net\n" +
            "EXT-EXACT,OTA-EXACT,,Priya Shah,2026-06-01,2026-06-03,HotelCollect,1000,80,20,0,900\n" +
            "EXT-MISMATCH,OTA-MISMATCH,,Arjun Mehta,2026-06-02,2026-06-04,HotelCollect,550,40,10,0,500\n" +
            "EXT-UNMATCHED,OTA-UNMATCHED,,Nisha Rao,2026-06-05,2026-06-06,HotelCollect,350,40,10,0,300\n"
    };

    private static Guid AddCashBankLedger(FinanceRepositoryStub finance, OtaSettlementBatchRecord batch, decimal amount)
    {
        var ledgerId = Guid.NewGuid();
        finance.CashBankLedger.Add(new CashBankLedgerEntryRecord
        {
            CashBankLedgerEntryId = ledgerId,
            HotelId = batch.HotelId,
            AccountId = Guid.NewGuid(),
            BankAccountId = Guid.NewGuid(),
            TransactionDate = new DateOnly(2026, 6, 8),
            ReferenceNumber = "UTR-SMOKE-1",
            DebitAmount = amount,
            ReconciliationStatus = "Unreconciled"
        });
        return ledgerId;
    }
}
