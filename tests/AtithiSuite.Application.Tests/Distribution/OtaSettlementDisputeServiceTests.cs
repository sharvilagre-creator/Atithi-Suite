using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class OtaSettlementDisputeServiceTests
{
    private static readonly Guid ActorId = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000003");

    [Fact]
    public async Task LineDetail_ReturnsDeductionsWithConfigurableLabelsAndMappingKeys()
    {
        var setup = CreateSetup();
        setup.Repository.Deductions.Add(new OtaSettlementDeductionRecord
        {
            DeductionId = Guid.NewGuid(),
            LineId = setup.Line.LineId,
            BatchId = setup.Batch.BatchId,
            DeductionType = "Commission",
            DeductionLabel = "OTA commission",
            Amount = 80m,
            TaxTreatment = "Taxable",
            AccountMappingKey = "OTA_COMMISSION"
        });

        var detail = await setup.Service.GetLineAsync(setup.Line.LineId);

        var deduction = Assert.Single(detail!.Deductions);
        Assert.Equal("OTA commission", deduction.DeductionLabel);
        Assert.Equal("OTA_COMMISSION", deduction.AccountMappingKey);
    }

    [Fact]
    public async Task AcceptDifference_CapturesReasonAndMovesLineToAccepted()
    {
        var setup = CreateSetup();

        var result = await setup.Service.AcceptDifferenceAsync(setup.Line.LineId, new OtaSettlementAcceptDifferenceRequest
        {
            AcceptedDifferenceAmount = 25m,
            Reason = "OTA rounded commission"
        }, ActorId);

        Assert.True(result.Success);
        Assert.Equal("DifferenceAccepted", setup.Line.MatchStatus);
        Assert.Contains(setup.Repository.StatusHistory, row => row.Action == "AcceptDifference" && row.Note == "OTA rounded commission");
    }

    [Fact]
    public async Task DisputeWorkflow_CreatesOpenDisputeAndResolvedDisputeUnblocksLine()
    {
        var setup = CreateSetup();

        var created = await setup.Service.CreateDisputeAsync(new OtaSettlementDisputeRequest
        {
            LineId = setup.Line.LineId,
            DisputeType = "CommissionMismatch",
            DisputeAmount = 25m,
            Reason = "OTA commission mismatch",
            OtaTicketReference = "OTA-TICKET-1"
        }, ActorId);
        var resolved = await setup.Service.UpdateDisputeAsync(created.Data!.DisputeId, new OtaSettlementDisputeUpdateRequest
        {
            DisputeStatus = "Resolved",
            ResolutionNote = "OTA accepted the correction",
            OtaTicketReference = "OTA-TICKET-1"
        }, ActorId);

        Assert.True(created.Success);
        Assert.True(resolved.Success);
        Assert.Equal("Open", created.Data!.DisputeStatus);
        Assert.Equal("Resolved", resolved.Data!.DisputeStatus);
        Assert.Equal("DifferenceAccepted", setup.Line.MatchStatus);
        Assert.Contains(setup.Repository.StatusHistory, row => row.Action == "CreateDispute");
        Assert.Contains(setup.Repository.StatusHistory, row => row.Action == "UpdateDispute");
    }

    [Fact]
    public async Task UpdateDispute_RejectsStaleRowVersion()
    {
        var setup = CreateSetup();
        var created = await setup.Service.CreateDisputeAsync(new OtaSettlementDisputeRequest
        {
            LineId = setup.Line.LineId,
            DisputeType = "CommissionMismatch",
            DisputeAmount = 25m,
            Reason = "OTA commission mismatch"
        }, ActorId);

        var result = await setup.Service.UpdateDisputeAsync(created.Data!.DisputeId, new OtaSettlementDisputeUpdateRequest
        {
            DisputeStatus = "Resolved",
            ResolutionNote = "stale resolution",
            RowVersion = "0x0000000000000000"
        }, ActorId);

        Assert.False(result.Success);
        Assert.Contains("OTA_SETTLEMENT_ROW_VERSION_CONFLICT", result.Message);
        Assert.Equal("Open", setup.Repository.Disputes.Single().DisputeStatus);
    }

    private static DisputeSetup CreateSetup()
    {
        var repository = new InMemoryOtaSettlementRepository();
        var ota = new FakeOtaRepository();
        var service = OtaSettlementServiceFactory.Create(repository, ota);
        var batch = new OtaSettlementBatchRecord
        {
            BatchId = Guid.NewGuid(),
            HotelId = ota.Connection.HotelId,
            OtaConnectionId = ota.Connection.OtaConnectionId,
            OtaChannelId = ota.Connection.OtaChannelId,
            BatchNumber = "DISPUTE-1",
            SettlementPeriodFrom = new DateOnly(2026, 6, 1),
            SettlementPeriodTo = new DateOnly(2026, 6, 7),
            CurrencyCode = "INR",
            NetAmount = 900m,
            BatchStatus = "Matched",
            PostingStatus = "NotReady"
        };
        var line = new OtaSettlementLineRecord
        {
            LineId = Guid.NewGuid(),
            BatchId = batch.BatchId,
            HotelId = batch.HotelId,
            OtaConnectionId = batch.OtaConnectionId,
            LineNumber = 1,
            ExternalReservationId = "EXT-DISPUTE",
            BookingId = Guid.NewGuid(),
            BookingNumber = "BKG-DISPUTE",
            GrossAmount = 900m,
            NetAmount = 900m,
            PmsExpectedAmount = 875m,
            DifferenceAmount = 25m,
            MatchStatus = "Mismatched",
            SuggestedAction = "ReviewDifference"
        };
        repository.Batches.Add(batch);
        repository.Lines.Add(line);
        return new DisputeSetup(repository, service, batch, line);
    }

    private sealed record DisputeSetup(InMemoryOtaSettlementRepository Repository, OtaSettlementFinanceService Service, OtaSettlementBatchRecord Batch, OtaSettlementLineRecord Line);
}
