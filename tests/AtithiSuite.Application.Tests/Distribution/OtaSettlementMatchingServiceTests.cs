using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class OtaSettlementMatchingServiceTests
{
    private static readonly Guid ActorId = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000002");

    [Fact]
    public async Task AutoMatch_MatchesExactReservationReference()
    {
        var setup = CreateSetup();
        var line = setup.AddLine("EXT-100", null, 900m);
        setup.Repository.BookingMatches.Add(Match(setup.Ota.Connection.HotelId, setup.Ota.Connection.OtaConnectionId, "EXT-100", null, 900m));

        var result = await setup.Service.AutoMatchBatchAsync(setup.Batch.BatchId, new OtaSettlementActionRequest { Reason = "test" }, ActorId);

        Assert.True(result.Success);
        Assert.Equal(1, result.Data!.MatchedCount);
        Assert.Equal("Matched", line.MatchStatus);
        Assert.Equal(0m, line.DifferenceAmount);
        Assert.Equal("OtaReference", line.MatchMethod);
    }

    [Fact]
    public async Task AutoMatch_FallsBackToBookingNumberWhenExternalReservationIsMissing()
    {
        var setup = CreateSetup();
        var line = setup.AddLine(null, "BKG-100", 900m);
        setup.Repository.BookingMatches.Add(Match(setup.Ota.Connection.HotelId, setup.Ota.Connection.OtaConnectionId, null, "BKG-100", 900m, "BookingNumber"));

        var result = await setup.Service.AutoMatchBatchAsync(setup.Batch.BatchId, new OtaSettlementActionRequest(), ActorId);

        Assert.True(result.Success);
        Assert.Equal("Matched", line.MatchStatus);
        Assert.Equal("BookingNumber", line.MatchMethod);
    }

    [Fact]
    public async Task AutoMatch_FlagsAmountDifferenceBeyondTolerance()
    {
        var setup = CreateSetup();
        var line = setup.AddLine("EXT-101", null, 900m);
        setup.Repository.BookingMatches.Add(Match(setup.Ota.Connection.HotelId, setup.Ota.Connection.OtaConnectionId, "EXT-101", null, 850m));

        var result = await setup.Service.AutoMatchBatchAsync(setup.Batch.BatchId, new OtaSettlementActionRequest(), ActorId);

        Assert.True(result.Success);
        Assert.Equal(1, result.Data!.MismatchedCount);
        Assert.Equal("Mismatched", line.MatchStatus);
        Assert.Equal("ReviewDifference", line.SuggestedAction);
        Assert.Equal(50m, line.DifferenceAmount);
    }

    [Fact]
    public async Task AutoMatch_MarksDuplicateLinesAndDoesNotMatchThem()
    {
        var setup = CreateSetup();
        var first = setup.AddLine("EXT-DUP", null, 900m, lineNumber: 1);
        var second = setup.AddLine("EXT-DUP", null, 900m, lineNumber: 2);
        setup.Repository.BookingMatches.Add(Match(setup.Ota.Connection.HotelId, setup.Ota.Connection.OtaConnectionId, "EXT-DUP", null, 900m));

        var result = await setup.Service.AutoMatchBatchAsync(setup.Batch.BatchId, new OtaSettlementActionRequest(), ActorId);

        Assert.True(result.Success);
        Assert.Equal(2, result.Data!.UnmatchedCount);
        Assert.Equal("Duplicate", first.MatchStatus);
        Assert.Equal("Duplicate", second.MatchStatus);
        Assert.DoesNotContain(result.Data.UpdatedLines, line => line.MatchStatus == "Matched");
    }

    private static MatchingSetup CreateSetup()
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
            BatchNumber = "MATCH-1",
            SettlementPeriodFrom = new DateOnly(2026, 6, 1),
            SettlementPeriodTo = new DateOnly(2026, 6, 7),
            CurrencyCode = "INR",
            NetAmount = 900m,
            BatchStatus = "Imported",
            PostingStatus = "NotReady"
        };
        repository.Batches.Add(batch);
        return new MatchingSetup(repository, ota, service, batch);
    }

    [Fact]
    public async Task ManualMatch_RejectsBookingOutsideSettlementHotelAndConnection()
    {
        var setup = CreateSetup();
        var line = setup.AddLine("EXT-MANUAL", null, 900m);
        var bookingId = Guid.NewGuid();
        setup.Repository.BookingMatches.Add(Match(Guid.NewGuid(), setup.Ota.Connection.OtaConnectionId, null, null, 900m, bookingId: bookingId));

        var result = await setup.Service.MatchLineAsync(line.LineId, new OtaSettlementManualMatchRequest
        {
            BookingId = bookingId,
            Reason = "manual"
        }, ActorId);

        Assert.False(result.Success);
        Assert.Contains("OTA_SETTLEMENT_BOOKING_SCOPE_MISMATCH", result.Message);
        Assert.Null(line.BookingId);
    }

    [Fact]
    public async Task ManualMatch_RejectsStaleLineRowVersion()
    {
        var setup = CreateSetup();
        var line = setup.AddLine("EXT-STALE", null, 900m);
        line.RowVersion = "0x0000000000000002";
        var match = Match(setup.Ota.Connection.HotelId, setup.Ota.Connection.OtaConnectionId, null, null, 900m);
        setup.Repository.BookingMatches.Add(match);

        var result = await setup.Service.MatchLineAsync(line.LineId, new OtaSettlementManualMatchRequest
        {
            BookingId = match.Match.BookingId,
            Reason = "manual",
            RowVersion = "0x0000000000000001"
        }, ActorId);

        Assert.False(result.Success);
        Assert.Contains("OTA_SETTLEMENT_ROW_VERSION_CONFLICT", result.Message);
        Assert.Null(line.BookingId);
    }

    private static OtaSettlementBookingMatchCandidate Match(Guid hotelId, Guid connectionId, string? externalReservationId, string? externalBookingNumber, decimal expectedAmount, string method = "OtaReference", Guid? bookingId = null) => new()
    {
        HotelId = hotelId,
        OtaConnectionId = connectionId,
        ExternalReservationId = externalReservationId,
        ExternalBookingNumber = externalBookingNumber,
        Match = new OtaSettlementBookingMatchRecord
        {
            BookingId = bookingId ?? Guid.NewGuid(),
            BookingNumber = externalBookingNumber ?? "BKG-1",
            ExpectedAmount = expectedAmount,
            MatchMethod = method
        }
    };

    private sealed record MatchingSetup(InMemoryOtaSettlementRepository Repository, FakeOtaRepository Ota, OtaSettlementFinanceService Service, OtaSettlementBatchRecord Batch)
    {
        public OtaSettlementLineRecord AddLine(string? externalReservationId, string? bookingNumber, decimal netAmount, int lineNumber = 1)
        {
            var line = new OtaSettlementLineRecord
            {
                LineId = Guid.NewGuid(),
                BatchId = Batch.BatchId,
                HotelId = Batch.HotelId,
                OtaConnectionId = Batch.OtaConnectionId,
                LineNumber = lineNumber,
                ExternalReservationId = externalReservationId,
                BookingNumber = bookingNumber,
                GrossAmount = netAmount,
                NetAmount = netAmount,
                MatchStatus = "Imported",
                SuggestedAction = "AutoMatch"
            };
            Repository.Lines.Add(line);
            return line;
        }
    }
}
