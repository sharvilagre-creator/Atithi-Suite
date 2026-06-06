using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class OtaAriValidationServiceTests
{
    [Fact]
    public async Task ValidateAsync_RecordsMissingRoomAndRateMappings()
    {
        var repository = new FakeOtaRepository();
        var service = new OtaAriValidationService(repository);

        var noRooms = await service.ValidateAsync(repository.Connection, Request("Availability", rooms: []));
        var noRates = await service.ValidateAsync(repository.Connection, Request("Rate", rates: []));

        Assert.Contains(noRooms, error => error.ErrorCode == "OTA_ARI_ROOM_MAPPING_MISSING");
        Assert.Contains(noRates, error => error.ErrorCode == "OTA_ARI_RATE_MAPPING_MISSING");
    }

    [Fact]
    public async Task ValidateAsync_RecordsNegativeAvailabilityMissingRatesCurrencyAndRestrictionConflicts()
    {
        var repository = new FakeOtaRepository();
        var service = new OtaAriValidationService(repository);

        var result = await service.ValidateAsync(repository.Connection, Request("Restriction", currency: "USD", roomsToSell: -1, price: 0, minStay: 4, maxStay: 2));

        Assert.Contains(result, error => error.ErrorCode == "OTA_ARI_NEGATIVE_AVAILABILITY");
        Assert.Contains(result, error => error.ErrorCode == "OTA_ARI_RATE_MISSING");
        Assert.Contains(result, error => error.ErrorCode == "OTA_ARI_CURRENCY_MISMATCH");
        Assert.Contains(result, error => error.ErrorCode == "OTA_ARI_RESTRICTION_CONFLICT");
    }

    [Theory]
    [InlineData("Resolved")]
    [InlineData("Ignored")]
    [InlineData("Open")]
    public async Task ResolveAsync_UpdatesResolutionStatus(string status)
    {
        var repository = new FakeOtaRepository();
        var service = new OtaAriValidationService(repository);
        var errors = await service.ValidateAsync(repository.Connection, Request("Availability", rooms: []));

        var resolved = await service.ResolveAsync(errors[0].OtaAriValidationErrorId, new OtaAriValidationResolutionRequest { ResolutionStatus = status }, Guid.Empty);

        Assert.NotNull(resolved);
        Assert.Equal(status, resolved!.ResolutionStatus);
    }

    private static OtaAriUpdateRequest Request(
        string syncType,
        string currency = "INR",
        int roomsToSell = 2,
        decimal? price = 1000m,
        int? minStay = null,
        int? maxStay = null,
        IReadOnlyList<OtaAriRoomUpdate>? rooms = null,
        IReadOnlyList<OtaAriRateUpdate>? rates = null)
    {
        var roomTypeId = Guid.Parse("33333333-3333-3333-3333-333333333333");
        var ratePlanId = Guid.Parse("44444444-4444-4444-4444-444444444444");
        return new OtaAriUpdateRequest
        {
            HotelId = Guid.NewGuid(),
            OtaConnectionId = Guid.NewGuid(),
            OtaChannelId = 1,
            ExternalHotelCode = "H100",
            CurrencyCode = currency,
            SyncType = syncType,
            FromDate = new DateOnly(2026, 6, 1),
            ToDate = new DateOnly(2026, 6, 1),
            Rooms = rooms?.ToList() ??
            [
                new()
                {
                    RoomTypeId = roomTypeId,
                    ExternalRoomTypeCode = "DLX",
                    Dates =
                    [
                        new()
                        {
                            Date = new DateOnly(2026, 6, 1),
                            RoomsToSell = roomsToSell,
                            Rates = rates?.ToList() ??
                            [
                                new()
                                {
                                    RatePlanId = ratePlanId,
                                    ExternalRatePlanCode = "BAR",
                                    Price = price,
                                    MinimumStay = minStay,
                                    MaximumStay = maxStay
                                }
                            ]
                        }
                    ]
                }
            ]
        };
    }
}
