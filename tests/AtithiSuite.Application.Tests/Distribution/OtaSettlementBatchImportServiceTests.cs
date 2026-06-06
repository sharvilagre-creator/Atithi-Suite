using AtithiSuite.Application.DTOs.Distribution;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class OtaSettlementBatchImportServiceTests
{
    private static readonly Guid ActorId = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");

    [Fact]
    public async Task CreateBatch_CreatesManualBatchAndRejectsDuplicateNaturalKey()
    {
        var settlements = new InMemoryOtaSettlementRepository();
        var ota = new FakeOtaRepository();
        var service = OtaSettlementServiceFactory.Create(settlements, ota);
        var request = BatchRequest(ota);

        var created = await service.CreateBatchAsync(request, ActorId);
        var duplicate = await service.CreateBatchAsync(request, ActorId);

        Assert.True(created.Success);
        Assert.Single(settlements.Batches);
        Assert.False(duplicate.Success);
        Assert.Contains("OTA_SETTLEMENT_BATCH_DUPLICATE", duplicate.Message);
    }

    [Fact]
    public async Task CreateBatch_RejectsDuplicateExternalSettlementIdPerConnection()
    {
        var settlements = new InMemoryOtaSettlementRepository();
        var ota = new FakeOtaRepository();
        var service = OtaSettlementServiceFactory.Create(settlements, ota);
        var first = await service.CreateBatchAsync(BatchRequest(ota, batchNumber: "SETTLE-EXT-1", externalSettlementId: "OTA-PAYOUT-1"), ActorId);
        var duplicate = await service.CreateBatchAsync(BatchRequest(ota, batchNumber: "SETTLE-EXT-2", externalSettlementId: "OTA-PAYOUT-1"), ActorId);

        Assert.True(first.Success);
        Assert.False(duplicate.Success);
        Assert.Contains("OTA_SETTLEMENT_EXTERNAL_SETTLEMENT_DUPLICATE", duplicate.Message);
        Assert.Single(settlements.Batches);
    }

    [Fact]
    public async Task ImportFile_PersistsImportAndValidatesHeaderAgainstLineTotals()
    {
        var settlements = new InMemoryOtaSettlementRepository();
        var ota = new FakeOtaRepository();
        var service = OtaSettlementServiceFactory.Create(settlements, ota);
        var request = ImportRequest(ota, netAmount: 1_000m, fileHash: "hash-total-mismatch");

        var result = await service.ImportFileAsync(request, ActorId);

        Assert.True(result.Success);
        Assert.Single(settlements.ImportFiles);
        Assert.Single(settlements.Lines);
        Assert.False(result.Data!.Validation.IsValid);
        Assert.Equal(1_000m, result.Data.Validation.HeaderNetAmount);
        Assert.Equal(900m, result.Data.Validation.CalculatedNetAmount);
        Assert.Contains(result.Data.Validation.Issues, issue => issue.Code == "NET_TOTAL_MISMATCH");
    }

    [Fact]
    public async Task ImportFile_DetectsDuplicateReservationLines()
    {
        var settlements = new InMemoryOtaSettlementRepository();
        var ota = new FakeOtaRepository();
        var service = OtaSettlementServiceFactory.Create(settlements, ota);
        var request = ImportRequest(ota, netAmount: 1_800m, fileHash: "hash-duplicate-lines");
        request.FileContent = CsvHeader() +
            "EXT-1,OTA-1,,Priya Shah,2026-06-01,2026-06-03,HotelCollect,1000,80,20,0,900\n" +
            "EXT-1,OTA-1,,Priya Shah,2026-06-01,2026-06-03,HotelCollect,1000,80,20,0,900\n";

        var result = await service.ImportFileAsync(request, ActorId);

        Assert.True(result.Success);
        Assert.False(result.Data!.Validation.IsValid);
        Assert.Contains(result.Data.Validation.Issues, issue => issue.Code == "DUPLICATE_SETTLEMENT_LINE");
        Assert.All(settlements.Lines, line => Assert.Equal("Duplicate", line.MatchStatus));
    }

    [Fact]
    public async Task ImportFile_RejectsDuplicateFileHashBeforeCreatingBatch()
    {
        var settlements = new InMemoryOtaSettlementRepository();
        var ota = new FakeOtaRepository();
        var service = OtaSettlementServiceFactory.Create(settlements, ota);
        var first = await service.ImportFileAsync(ImportRequest(ota, fileHash: "hash-reused"), ActorId);
        var second = await service.ImportFileAsync(ImportRequest(ota, batchNumber: "SETTLE-2", fileHash: "hash-reused"), ActorId);

        Assert.True(first.Success);
        Assert.False(second.Success);
        Assert.Contains("OTA_SETTLEMENT_IMPORT_DUPLICATE_FILE", second.Message);
        Assert.Single(settlements.Batches);
    }

    internal static OtaSettlementBatchRequest BatchRequest(FakeOtaRepository ota, string batchNumber = "SETTLE-1", decimal netAmount = 900m, string? externalSettlementId = null) => new()
    {
        HotelId = ota.Connection.HotelId,
        OtaConnectionId = ota.Connection.OtaConnectionId,
        OtaChannelId = ota.Connection.OtaChannelId,
        BatchNumber = batchNumber,
        ExternalSettlementId = externalSettlementId,
        SettlementPeriodFrom = new DateOnly(2026, 6, 1),
        SettlementPeriodTo = new DateOnly(2026, 6, 7),
        SettlementDate = new DateOnly(2026, 6, 8),
        CurrencyCode = "INR",
        GrossAmount = 1_000m,
        CommissionAmount = 80m,
        TaxAmount = 20m,
        TdsAmount = 0m,
        NetAmount = netAmount
    };

    internal static OtaSettlementImportRequest ImportRequest(FakeOtaRepository ota, string batchNumber = "SETTLE-1", decimal netAmount = 900m, string fileHash = "hash-1") => new()
    {
        HotelId = ota.Connection.HotelId,
        OtaConnectionId = ota.Connection.OtaConnectionId,
        OtaChannelId = ota.Connection.OtaChannelId,
        BatchNumber = batchNumber,
        SettlementPeriodFrom = new DateOnly(2026, 6, 1),
        SettlementPeriodTo = new DateOnly(2026, 6, 7),
        SettlementDate = new DateOnly(2026, 6, 8),
        CurrencyCode = "INR",
        GrossAmount = 1_000m,
        CommissionAmount = 80m,
        TaxAmount = 20m,
        TdsAmount = 0m,
        NetAmount = netAmount,
        FileName = "settlement.csv",
        ContentType = "text/csv",
        FileSizeBytes = 256,
        FileHash = fileHash,
        HasHeaderRow = true,
        FileContent = CsvHeader() + "EXT-1,OTA-1,,Priya Shah,2026-06-01,2026-06-03,HotelCollect,1000,80,20,0,900\n"
    };

    private static string CsvHeader() =>
        "externalReservationId,externalBookingNumber,bookingNumber,guestName,checkIn,checkOut,collectType,gross,commission,tax,tds,net\n";
}
