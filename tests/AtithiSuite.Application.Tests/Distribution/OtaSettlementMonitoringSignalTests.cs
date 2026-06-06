using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using AtithiSuite.Application.Tests.Finance;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class OtaSettlementMonitoringSignalTests
{
    [Fact]
    public async Task Service_EmitsSignalsForDuplicateImportImportFailureAndUnmatchedLines()
    {
        var settlements = new InMemoryOtaSettlementRepository();
        var ota = new FakeOtaRepository();
        var logger = new RecordingLogger<OtaSettlementFinanceService>();
        var service = OtaSettlementServiceFactory.Create(settlements, ota, logger: logger);
        var bad = OtaSettlementBatchImportServiceTests.ImportRequest(ota, fileHash: "hash-monitor-1");
        bad.FileContent =
            "externalReservationId,externalBookingNumber,bookingNumber,guestName,checkIn,checkOut,collectType,gross,commission,tax,tds,net\n" +
            "EXT-1,OTA-1,,Priya Shah,2026-06-01,2026-06-03,HotelCollect,not-a-number,80,20,0,900\n";
        await service.ImportFileAsync(bad, Guid.NewGuid());
        await service.ImportFileAsync(OtaSettlementBatchImportServiceTests.ImportRequest(ota, batchNumber: "MONITOR-2", fileHash: "hash-monitor-1"), Guid.NewGuid());
        var batch = settlements.Batches.Single();
        settlements.Lines.Add(new OtaSettlementLineRecord
        {
            LineId = Guid.NewGuid(),
            BatchId = batch.BatchId,
            HotelId = batch.HotelId,
            OtaConnectionId = batch.OtaConnectionId,
            LineNumber = 2,
            NetAmount = 100m,
            MatchStatus = "Unmatched"
        });
        await settlements.RecalculateBatchTotalsAsync(batch.BatchId);
        await service.MarkReadyAsync(batch.BatchId, new OtaSettlementActionRequest { Reason = "ready" }, Guid.NewGuid());

        Assert.Contains(logger.Messages, message => message.Contains("ota_settlement_import_failure", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(logger.Messages, message => message.Contains("ota_settlement_duplicate_import", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(logger.Messages, message => message.Contains("ota_settlement_unmatched_critical_lines", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Service_EmitsSignalsForOpenDisputesBankMatchFailureAndPostingFailure()
    {
        var settlements = new InMemoryOtaSettlementRepository();
        var ota = new FakeOtaRepository();
        var finance = new FinanceRepositoryStub();
        var posting = new RecordingAccountingPostingService { FailQueueSource = true };
        var logger = new RecordingLogger<OtaSettlementFinanceService>();
        var service = OtaSettlementServiceFactory.Create(settlements, ota, posting, finance, logger);
        var batch = new OtaSettlementBatchRecord
        {
            BatchId = Guid.NewGuid(),
            HotelId = ota.Connection.HotelId,
            OtaConnectionId = ota.Connection.OtaConnectionId,
            OtaChannelId = ota.Connection.OtaChannelId,
            BatchNumber = "MONITOR-BANK",
            SettlementPeriodFrom = new DateOnly(2026, 6, 1),
            SettlementPeriodTo = new DateOnly(2026, 6, 7),
            CurrencyCode = "INR",
            NetAmount = 900m,
            BatchStatus = "ReadyForPosting",
            PostingStatus = "Ready",
            DisputedLineCount = 1
        };
        settlements.Batches.Add(batch);
        await service.MarkReadyAsync(batch.BatchId, new OtaSettlementActionRequest { Reason = "ready" }, Guid.NewGuid());
        await service.BankMatchAsync(batch.BatchId, new OtaSettlementBankMatchRequest
        {
            CashBankLedgerEntryId = Guid.NewGuid(),
            BankDate = new DateOnly(2026, 6, 8),
            BankAmount = 900m,
            BankReferenceNumber = "UTR-MISSING"
        }, Guid.NewGuid());
        batch.DisputedLineCount = 0;
        settlements.BankMatches.Add(new OtaSettlementBankMatchRecord
        {
            BankMatchId = Guid.NewGuid(),
            BatchId = batch.BatchId,
            HotelId = batch.HotelId,
            BankDate = new DateOnly(2026, 6, 8),
            BankAmount = 900m,
            BankReferenceNumber = "UTR-POST",
            MatchStatus = "Matched"
        });
        await service.PostAccountingAsync(batch.BatchId, new OtaSettlementPostAccountingRequest
        {
            PostingDate = new DateOnly(2026, 6, 9),
            ProcessNow = true,
            Reason = "post"
        }, Guid.NewGuid());

        Assert.Contains(logger.Messages, message => message.Contains("ota_settlement_open_disputes", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(logger.Messages, message => message.Contains("ota_settlement_bank_match_failure", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(logger.Messages, message => message.Contains("ota_settlement_posting_failure", StringComparison.OrdinalIgnoreCase));
    }
}
