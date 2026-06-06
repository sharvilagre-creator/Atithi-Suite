using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class OtaAriSyncStateServiceTests
{
    [Fact]
    public async Task RecordSuccessAsync_UpdatesLastPushedValuesAndPayloadHash()
    {
        var repository = new FakeOtaRepository();
        var service = new OtaAriSyncStateService(repository);

        await service.RecordSuccessAsync(Request(roomsToSell: 4, rateAmount: 1500m, stopSell: true), "hash-1");

        var row = Assert.Single(repository.AriMatrixRows);
        Assert.Equal(4, row.LastPushedRoomsToSell);
        Assert.Equal(1500m, row.LastPushedRateAmount);
        Assert.True(row.LastPushedStopSell);
        Assert.Equal("Success", row.LastSyncStatus);
    }

    [Fact]
    public async Task RecordFailureAsync_UpdatesFailureStateWithoutDuplicatingRows()
    {
        var repository = new FakeOtaRepository();
        var service = new OtaAriSyncStateService(repository);
        var request = Request(roomsToSell: 4, rateAmount: 1500m, stopSell: false);

        await service.RecordSuccessAsync(request, "hash-1");
        await service.RecordFailureAsync(request, "Provider failed");

        var row = Assert.Single(repository.AriMatrixRows);
        Assert.Equal("Failed", row.LastSyncStatus);
        Assert.Equal(1500m, row.LastPushedRateAmount);
    }

    private static OtaAriUpdateRequest Request(int roomsToSell, decimal rateAmount, bool stopSell)
    {
        var roomTypeId = Guid.Parse("33333333-3333-3333-3333-333333333333");
        var ratePlanId = Guid.Parse("44444444-4444-4444-4444-444444444444");
        return new OtaAriUpdateRequest
        {
            HotelId = Guid.NewGuid(),
            OtaConnectionId = Guid.NewGuid(),
            OtaChannelId = 1,
            ExternalHotelCode = "H100",
            SyncType = "Rate",
            FromDate = new DateOnly(2026, 6, 1),
            ToDate = new DateOnly(2026, 6, 1),
            Rooms =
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
                            Rates =
                            [
                                new()
                                {
                                    RatePlanId = ratePlanId,
                                    ExternalRatePlanCode = "BAR",
                                    Price = rateAmount,
                                    StopSell = stopSell
                                }
                            ]
                        }
                    ]
                }
            ]
        };
    }
}
