using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Distribution;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class BookingComAriPayloadBuilderTests
{
    [Fact]
    public void Build_AvailabilityPayload_IncludesHotelRoomAndDate()
    {
        var builder = new BookingComAriPayloadBuilder();

        var payload = builder.Build(new OtaAriUpdateRequest
        {
            HotelId = Guid.NewGuid(),
            OtaConnectionId = Guid.NewGuid(),
            OtaChannelId = 1,
            ExternalHotelCode = "H100",
            SyncType = "Availability",
            FromDate = new DateOnly(2026, 6, 1),
            ToDate = new DateOnly(2026, 6, 1),
            Rooms =
            [
                new()
                {
                    RoomTypeId = Guid.NewGuid(),
                    ExternalRoomTypeCode = "DLX",
                    Dates = [new() { Date = new DateOnly(2026, 6, 1), RoomsToSell = 4 }]
                }
            ]
        });

        Assert.Contains("OTA_HotelAvailNotifRQ", payload.RequestPayload);
        Assert.Contains("HotelCode=\"H100\"", payload.RequestPayload);
        Assert.Contains("InvTypeCode=\"DLX\"", payload.RequestPayload);
        Assert.Contains("BookingLimit=\"4\"", payload.RequestPayload);
        Assert.False(string.IsNullOrWhiteSpace(payload.PayloadHash));
    }

    [Fact]
    public void ParseResponse_DetectsXmlError()
    {
        var builder = new BookingComAriPayloadBuilder();

        var result = builder.ParseResponse("<Errors><Error Code=\"400\">Invalid room</Error></Errors>", 200);

        Assert.False(result.Success);
        Assert.Equal("400", result.ErrorCode);
        Assert.Contains("Invalid room", result.ErrorMessage);
    }

    [Fact]
    public void Build_RatePayload_UsesRateAmountDocumentAndSingleHotelCode()
    {
        var builder = new BookingComAriPayloadBuilder();

        var payload = builder.Build(Request("Rate", ratePrice: 2500m, roomsToSell: null));

        Assert.Contains("OTA_HotelRateAmountNotifRQ", payload.RequestPayload);
        Assert.Equal(1, Count(payload.RequestPayload, "HotelCode=\"H100\""));
        Assert.Contains("RatePlanCode=\"BAR\"", payload.RequestPayload);
        Assert.Contains("AmountAfterTax=\"2500.00\"", payload.RequestPayload);
        Assert.DoesNotContain("BookingLimit=", payload.RequestPayload);
    }

    [Fact]
    public void Build_RestrictionPayload_IncludesStopSellAndStayControls()
    {
        var builder = new BookingComAriPayloadBuilder();

        var payload = builder.Build(Request("Restriction", stopSell: true, minStay: 2, maxStay: 5));

        Assert.Contains("OTA_HotelAvailNotifRQ", payload.RequestPayload);
        Assert.Contains("Status=\"Close\"", payload.RequestPayload);
        Assert.Contains("MinLOS=\"2\"", payload.RequestPayload);
        Assert.Contains("MaxLOS=\"5\"", payload.RequestPayload);
    }

    [Fact]
    public void WorkerSource_ContainsMonthlySplitSupportForBookingComBatches()
    {
        var source = File.ReadAllText(Path.Combine(RepoRoot(), "src", "AtithiSuite.Infrastructure", "BackgroundJobs", "OtaAriSyncWorker.cs"));

        Assert.Contains("SplitByMonth", source);
        Assert.Contains("PartialSuccess", source);
    }

    private static OtaAriUpdateRequest Request(string syncType, decimal? ratePrice = null, bool? stopSell = null, int? minStay = null, int? maxStay = null, int? roomsToSell = 3) => new()
    {
        HotelId = Guid.NewGuid(),
        OtaConnectionId = Guid.NewGuid(),
        OtaChannelId = 1,
        ExternalHotelCode = "H100",
        SyncType = syncType,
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
                        RoomsToSell = roomsToSell,
                        Rates =
                        [
                            new()
                            {
                                RatePlanId = Guid.NewGuid(),
                                ExternalRatePlanCode = "BAR",
                                Price = ratePrice,
                                StopSell = stopSell,
                                MinimumStay = minStay,
                                MaximumStay = maxStay
                            }
                        ]
                    }
                ]
            }
        ]
    };

    private static int Count(string text, string value) =>
        text.Split(value, StringSplitOptions.None).Length - 1;

    private static string RepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "atithi-suite.slnx"))) directory = directory.Parent;
        return directory?.FullName ?? throw new InvalidOperationException("Repository root could not be resolved.");
    }
}
