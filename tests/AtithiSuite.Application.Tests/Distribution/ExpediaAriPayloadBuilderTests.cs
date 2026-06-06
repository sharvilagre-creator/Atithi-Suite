using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Distribution;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class ExpediaAriPayloadBuilderTests
{
    [Fact]
    public void Build_IncludesHotelRoomRateAndRestrictionValues()
    {
        var builder = new ExpediaPayloadBuilder(new ExpediaErrorMapper());

        var payload = builder.Build(Request("Restriction"));

        Assert.Contains("ExpediaAvailabilityRateRQ", payload.RequestPayload);
        Assert.Contains("HotelId=\"EXP100\"", payload.RequestPayload);
        Assert.Contains("RoomTypeId=\"DLX\"", payload.RequestPayload);
        Assert.Contains("RatePlanId=\"BAR\"", payload.RequestPayload);
        Assert.Contains("RateTransmissionType=\"SellRate\"", payload.RequestPayload);
        Assert.Contains("MinLOS=\"1\"", payload.RequestPayload);
        Assert.False(string.IsNullOrWhiteSpace(payload.PayloadHash));
    }

    [Fact]
    public void Build_IncludesMultiDayDateRangeAndProductIds()
    {
        var builder = new ExpediaPayloadBuilder(new ExpediaErrorMapper());
        var request = Request("Rate");
        request.ToDate = new DateOnly(2026, 6, 2);
        request.Rooms[0].Dates.Add(new OtaAriDateUpdate
        {
            Date = new DateOnly(2026, 6, 2),
            RoomsToSell = null,
            Rates = [Rate("NetRate")]
        });

        var payload = builder.Build(request);

        Assert.Contains("Value=\"2026-06-01\"", payload.RequestPayload);
        Assert.Contains("Value=\"2026-06-02\"", payload.RequestPayload);
        Assert.Contains("ProductId=\"EXP100-DLX-BAR\"", payload.RequestPayload);
        Assert.Contains("RateTransmissionType=\"NetRate\"", payload.RequestPayload);
    }

    [Fact]
    public void ParseResponse_MapsPartialSuccess()
    {
        var builder = new ExpediaPayloadBuilder(new ExpediaErrorMapper());

        var result = builder.ParseResponse("""{"status":"PartialSuccess","warnings":["rate"]}""");

        Assert.True(result.Success);
        Assert.Equal("PartialSuccess", result.SyncStatus);
        Assert.Equal("EXPEDIA_PARTIAL_SUCCESS", result.ErrorCode);
    }

    private static OtaAriUpdateRequest Request(string syncType) => new()
    {
        HotelId = Guid.NewGuid(),
        OtaConnectionId = Guid.NewGuid(),
        OtaChannelId = 3,
        ExternalHotelCode = "EXP100",
        SyncType = syncType,
        ProviderMode = "EXPEDIA_CONNECT",
        FromDate = new DateOnly(2026, 6, 1),
        ToDate = new DateOnly(2026, 6, 1),
        Rooms =
        [
            new()
            {
                RoomTypeId = Guid.NewGuid(),
                ExternalRoomTypeCode = "DLX",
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

    private static OtaAriRateUpdate Rate(string rateTransmissionType = "SellRate") => new()
    {
        RatePlanId = Guid.NewGuid(),
        ExternalRatePlanCode = "BAR",
        ExternalProductCode = "EXP100-DLX-BAR",
        RateTransmissionType = rateTransmissionType,
        Price = 4800m,
        StopSell = false
    };
}
