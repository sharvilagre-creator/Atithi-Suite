using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class OtaSettlementDashboardReportServiceTests
{
    [Fact]
    public async Task Dashboard_AggregatesKpisAndOtaWiseSummaries()
    {
        var repository = new InMemoryOtaSettlementRepository();
        var ota = new FakeOtaRepository();
        var service = OtaSettlementServiceFactory.Create(repository, ota);
        repository.Batches.Add(Batch(ota, "BOOKING_COM", 900m, 900m, "Posted", "Posted", unmatched: 0));
        repository.Batches.Add(Batch(ota, "BOOKING_COM", 500m, 0m, "Imported", "NotReady", unmatched: 2));
        repository.Batches.Add(Batch(ota, "EXPEDIA", 300m, 0m, "Disputed", "NotReady", unmatched: 1, channelId: 3, difference: 25m));

        var dashboard = await service.GetDashboardAsync(new OtaSettlementDashboardQueryDto { HotelId = ota.Connection.HotelId });

        Assert.Equal(1_700m, dashboard.ExpectedAmount);
        Assert.Equal(900m, dashboard.SettledAmount);
        Assert.Equal(800m, dashboard.OpenAmount);
        Assert.Equal(25m, dashboard.DisputedAmount);
        Assert.Equal(3, dashboard.UnmatchedLineCount);
        Assert.Equal(2, dashboard.ChannelSummaries.Count);
        Assert.Contains(dashboard.ChannelSummaries, row => row.ChannelCode == "BOOKING_COM" && row.BatchCount == 2 && row.ExpectedAmount == 1_400m);
        Assert.Contains(dashboard.ChannelSummaries, row => row.ChannelCode == "EXPEDIA" && row.BatchCount == 1 && row.DisputedAmount == 25m);
    }

    [Fact]
    public async Task Reports_ReturnSummaryBatchesAndUnmatchedRows()
    {
        var repository = new InMemoryOtaSettlementRepository();
        var ota = new FakeOtaRepository();
        var service = OtaSettlementServiceFactory.Create(repository, ota);
        var batch = Batch(ota, "BOOKING_COM", 900m, 0m, "Imported", "NotReady", unmatched: 1);
        repository.Batches.Add(batch);
        repository.Lines.Add(Line(batch, 1, "EXT-IMPORTED", "Imported"));
        repository.Lines.Add(Line(batch, 2, "EXT-UNMATCHED", "Unmatched"));
        repository.Lines.Add(Line(batch, 3, "EXT-MISMATCHED", "Mismatched"));
        repository.Lines.Add(Line(batch, 4, "EXT-DUPLICATE", "Duplicate"));
        repository.Lines.Add(Line(batch, 5, "EXT-MATCHED", "Matched"));

        var summary = await service.GetSummaryReportAsync(new OtaSettlementReportQueryDto { HotelId = ota.Connection.HotelId });
        var unmatched = await service.GetUnmatchedReportAsync(new OtaSettlementReportQueryDto { HotelId = ota.Connection.HotelId });
        var mismatched = await service.GetUnmatchedReportAsync(new OtaSettlementReportQueryDto { HotelId = ota.Connection.HotelId, MatchStatus = "Mismatched" });

        Assert.Single(summary.Batches);
        Assert.Equal(900m, summary.Totals.ExpectedAmount);
        Assert.Equal(4, unmatched.Items.Count);
        Assert.DoesNotContain(unmatched.Items, line => line.MatchStatus == "Matched");
        Assert.Single(mismatched.Items);
        Assert.Equal("EXT-MISMATCHED", mismatched.Items.Single().ExternalReservationId);
    }

    private static OtaSettlementBatchRecord Batch(FakeOtaRepository ota, string channelCode, decimal net, decimal bank, string status, string postingStatus, int unmatched, int channelId = 1, decimal difference = 0m) => new()
    {
        BatchId = Guid.NewGuid(),
        HotelId = ota.Connection.HotelId,
        OtaConnectionId = ota.Connection.OtaConnectionId,
        OtaChannelId = channelId,
        ChannelCode = channelCode,
        ChannelName = channelCode,
        BatchNumber = $"BATCH-{Guid.NewGuid():N}"[..14],
        SettlementPeriodFrom = new DateOnly(2026, 6, 1),
        SettlementPeriodTo = new DateOnly(2026, 6, 7),
        CurrencyCode = "INR",
        NetAmount = net,
        BankMatchedAmount = bank,
        DifferenceAmount = difference,
        UnmatchedLineCount = unmatched,
        BatchStatus = status,
        PostingStatus = postingStatus
    };

    private static OtaSettlementLineRecord Line(OtaSettlementBatchRecord batch, int lineNumber, string externalReservationId, string status) => new()
    {
        LineId = Guid.NewGuid(),
        BatchId = batch.BatchId,
        HotelId = batch.HotelId,
        OtaConnectionId = batch.OtaConnectionId,
        LineNumber = lineNumber,
        ExternalReservationId = externalReservationId,
        NetAmount = 900m,
        MatchStatus = status
    };
}
