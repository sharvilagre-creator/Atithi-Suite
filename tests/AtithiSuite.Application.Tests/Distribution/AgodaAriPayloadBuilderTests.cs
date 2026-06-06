using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Distribution;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class AgodaAriPayloadBuilderTests
{
    [Fact]
    public void Build_IncludesProductCodesAndRestrictionDefaults()
    {
        var builder = new AgodaAriPayloadBuilder(new AgodaErrorMapper());

        var payload = builder.Build(Request("Restriction"));

        Assert.Contains("AgodaYcsAriRQ", payload.RequestPayload);
        Assert.Contains("HotelCode=\"AGH100\"", payload.RequestPayload);
        Assert.Contains("ProductCode=\"AGH100-DLX-BAR\"", payload.RequestPayload);
        Assert.Contains("MinLOS=\"1\"", payload.RequestPayload);
        Assert.Contains("MaxLOS=\"30\"", payload.RequestPayload);
        Assert.False(string.IsNullOrWhiteSpace(payload.PayloadHash));
    }

    [Fact]
    public void BuildBatches_RespectsSmallBatchLimit()
    {
        var builder = new AgodaAriPayloadBuilder(new AgodaErrorMapper());
        var request = Request("Rate");
        request.AriBatchSizeLimitBytes = 500;
        request.Rooms[0].Dates.Add(new OtaAriDateUpdate
        {
            Date = new DateOnly(2026, 6, 2),
            Rates = [Rate()]
        });

        var batches = builder.BuildBatches(request);

        Assert.True(batches.Count >= 1);
        Assert.All(batches, batch => Assert.Contains("AGH100-DLX-BAR", batch.RequestPayload));
    }

    [Fact]
    public void ParseResponse_MapsRequestTooLarge()
    {
        var builder = new AgodaAriPayloadBuilder(new AgodaErrorMapper());

        var result = builder.ParseResponse("""{"status":"Error","code":"RequestTooLarge"}""");

        Assert.False(result.Success);
        Assert.Equal("AGODA_REQUEST_TOO_LARGE", result.ErrorCode);
    }

    private static OtaAriUpdateRequest Request(string syncType) => new()
    {
        HotelId = Guid.NewGuid(),
        OtaConnectionId = Guid.NewGuid(),
        OtaChannelId = 2,
        ExternalHotelCode = "AGH100",
        SyncType = syncType,
        ProviderMode = "YCS",
        FromDate = new DateOnly(2026, 6, 1),
        ToDate = new DateOnly(2026, 6, 1),
        Rooms =
        [
            new()
            {
                RoomTypeId = Guid.NewGuid(),
                ExternalRoomTypeCode = "DLX",
                ExternalProductCode = "AGH100-DLX",
                Dates =
                [
                    new()
                    {
                        Date = new DateOnly(2026, 6, 1),
                        RoomsToSell = 3,
                        Rates = [Rate()]
                    }
                ]
            }
        ]
    };

    private static OtaAriRateUpdate Rate() => new()
    {
        RatePlanId = Guid.NewGuid(),
        ExternalRatePlanCode = "BAR",
        ExternalProductCode = "AGH100-DLX-BAR",
        Price = 4200m,
        StopSell = false
    };
}
