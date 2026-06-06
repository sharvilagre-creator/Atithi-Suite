using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Distribution;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class GoMmtAriPayloadBuilderTests
{
    [Fact]
    public void Build_IncludesAvailabilityRateRestrictionAndPackageValues()
    {
        var builder = new GoMmtPayloadBuilder();

        var payload = builder.Build(Request());

        Assert.Contains("\"Provider\":\"GO_MMT\"", payload.RequestPayload);
        Assert.Contains("\"ExternalHotelCode\":\"GOMMT100\"", payload.RequestPayload);
        Assert.Contains("\"ExternalRoomTypeCode\":\"DLX\"", payload.RequestPayload);
        Assert.Contains("\"RoomsToSell\":3", payload.RequestPayload);
        Assert.Contains("\"ExternalRatePlanCode\":\"BAR\"", payload.RequestPayload);
        Assert.Contains("\"ExternalProductCode\":\"DLX-BAR-BF\"", payload.RequestPayload);
        Assert.Contains("\"ExternalPackageCode\":\"PKG-BF\"", payload.RequestPayload);
        Assert.Contains("\"ExternalMealPlanCode\":\"BF\"", payload.RequestPayload);
        Assert.Contains("\"ExternalInclusionCode\":\"BREAKFAST\"", payload.RequestPayload);
        Assert.Contains("\"IsLinkedRate\":true", payload.RequestPayload);
        Assert.Contains("\"Price\":4800", payload.RequestPayload);
        Assert.Contains("\"StopSell\":false", payload.RequestPayload);
        Assert.Contains("\"MinimumStay\":1", payload.RequestPayload);
        Assert.Contains("\"MaximumStay\":5", payload.RequestPayload);
        Assert.False(string.IsNullOrWhiteSpace(payload.PayloadHash));
    }

    [Fact]
    public void Build_IncludesMultiDayDateRange()
    {
        var builder = new GoMmtPayloadBuilder();
        var request = Request();
        request.ToDate = new DateOnly(2026, 6, 2);
        request.Rooms[0].Dates.Add(new OtaAriDateUpdate
        {
            Date = new DateOnly(2026, 6, 2),
            RoomsToSell = 2,
            RoomClosed = true,
            Rates = [Rate()]
        });

        var payload = builder.Build(request);

        Assert.Contains("\"Date\":\"2026-06-01\"", payload.RequestPayload);
        Assert.Contains("\"Date\":\"2026-06-02\"", payload.RequestPayload);
        Assert.Contains("\"RoomClosed\":true", payload.RequestPayload);
    }

    [Fact]
    public void BuildBatches_SplitsPayloadWhenBatchLimitWouldBeExceeded()
    {
        var builder = new GoMmtPayloadBuilder();
        var request = Request();
        request.AriBatchSizeLimitBytes = 10_000;
        request.Rooms[0].Dates.Clear();
        for (var day = 1; day <= 80; day++)
        {
            request.Rooms[0].Dates.Add(new OtaAriDateUpdate
            {
                Date = new DateOnly(2026, 6, 1).AddDays(day - 1),
                RoomsToSell = 2,
                Rates = [Rate()]
            });
        }
        request.ToDate = new DateOnly(2026, 8, 19);

        var batches = builder.BuildBatches(request);

        Assert.True(batches.Count > 1);
        Assert.All(batches, batch => Assert.False(string.IsNullOrWhiteSpace(batch.PayloadHash)));
        Assert.All(batches, batch => Assert.True(System.Text.Encoding.UTF8.GetByteCount(batch.RequestPayload) <= 10_000));
    }

    [Fact]
    public void ParseResponse_ReturnsNotApprovedFallbackForEmptyPayload()
    {
        var builder = new GoMmtPayloadBuilder();

        var result = builder.ParseResponse(null);

        Assert.False(result.Success);
        Assert.Equal("Skipped", result.SyncStatus);
        Assert.Equal("GO_MMT_API_NOT_APPROVED", result.ErrorCode);
    }

    [Fact]
    public void ParseResponse_MapsHttpFailureAsRejection()
    {
        var builder = new GoMmtPayloadBuilder();

        var result = builder.ParseResponse("""{"status":"Rejected"}""", 422);

        Assert.False(result.Success);
        Assert.Equal("Failed", result.SyncStatus);
        Assert.Equal("GO_MMT_ARI_REJECTED", result.ErrorCode);
    }

    private static OtaAriUpdateRequest Request() => new()
    {
        HotelId = Guid.NewGuid(),
        OtaConnectionId = Guid.NewGuid(),
        OtaChannelId = 4,
        ExternalHotelCode = "GOMMT100",
        CurrencyCode = "INR",
        SyncType = "Restriction",
        ProviderMode = "Hybrid",
        FromDate = new DateOnly(2026, 6, 1),
        ToDate = new DateOnly(2026, 6, 1),
        Rooms =
        [
            new()
            {
                RoomTypeId = Guid.NewGuid(),
                ExternalRoomTypeCode = "DLX",
                ExternalProductCode = "DLX",
                Dates =
                [
                    new()
                    {
                        Date = new DateOnly(2026, 6, 1),
                        RoomsToSell = 3,
                        RoomClosed = false,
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
        ExternalProductCode = "DLX-BAR-BF",
        ExternalPackageCode = "PKG-BF",
        ExternalPackageName = "Breakfast package",
        ExternalMealPlanCode = "BF",
        ExternalInclusionCode = "BREAKFAST",
        IsLinkedRate = true,
        LinkedRateRuleJson = """{"baseRate":"BAR"}""",
        RateTransmissionType = "SellRate",
        Price = 4800,
        StopSell = false,
        MinimumStay = 1,
        MaximumStay = 5
    };
}
