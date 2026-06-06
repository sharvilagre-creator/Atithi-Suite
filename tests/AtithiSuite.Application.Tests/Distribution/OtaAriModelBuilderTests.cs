using AtithiSuite.Application.Services;
using AtithiSuite.Application.Tests.TestSupport;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class OtaAriModelBuilderTests
{
    private static readonly Guid RoomTypeId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly Guid RatePlanId = Guid.Parse("44444444-4444-4444-4444-444444444444");

    [Fact]
    public async Task BuildAsync_UsesPmsRoomsRatesAndRestrictions()
    {
        var repository = new FakeOtaRepository();
        var inventoryRepository = CreateRateInventoryRepository(repository.Connection.HotelId);
        var builder = new OtaAriModelBuilder(repository, inventoryRepository);

        var update = await builder.BuildAsync(repository.Connection, QueueItem("Restriction"));

        var room = Assert.Single(update.Rooms);
        var date = Assert.Single(room.Dates);
        var rate = Assert.Single(date.Rates);
        Assert.Equal(7, date.RoomsToSell);
        Assert.True(date.RoomClosed);
        Assert.Equal(1234.56m, rate.Price);
        Assert.True(rate.StopSell);
        Assert.Equal(2, rate.MinimumStay);
        Assert.Equal(5, rate.MaximumStay);
    }

    [Fact]
    public async Task BuildAsync_TreatsQueueEndDateAsInclusiveSnapshotRange()
    {
        var repository = new FakeOtaRepository();
        var inventoryRepository = CreateRateInventoryRepository(repository.Connection.HotelId);
        var builder = new OtaAriModelBuilder(repository, inventoryRepository);

        var update = await builder.BuildAsync(repository.Connection, QueueItem("Availability", new DateOnly(2026, 6, 1), new DateOnly(2026, 6, 2)));

        Assert.Equal(2, update.Rooms.Single().Dates.Count);
        Assert.Equal(new DateOnly(2026, 6, 1), update.FromDate);
        Assert.Equal(new DateOnly(2026, 6, 2), update.ToDate);
    }

    private static OtaSyncQueueRecord QueueItem(string syncType, DateOnly? fromDate = null, DateOnly? toDate = null) => new()
    {
        OtaConnectionId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
        HotelId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
        OtaChannelId = 1,
        SyncType = syncType,
        RoomTypeId = RoomTypeId,
        RatePlanId = RatePlanId,
        FromDate = fromDate ?? new DateOnly(2026, 6, 1),
        ToDate = toDate ?? new DateOnly(2026, 6, 1)
    };

    private static InMemoryRateInventoryRepository CreateRateInventoryRepository(Guid hotelId) =>
        new(
            new List<RoomInventoryRepositoryRow>
            {
                new()
                {
                    Id = Guid.NewGuid(),
                    HotelId = hotelId,
                    RoomTypeId = RoomTypeId,
                    InventoryDate = new DateOnly(2026, 6, 1),
                    TotalRooms = 10,
                    BookedRooms = 2,
                    BlockedRooms = 1,
                    StopSell = true,
                    Status = "Active"
                },
                new()
                {
                    Id = Guid.NewGuid(),
                    HotelId = hotelId,
                    RoomTypeId = RoomTypeId,
                    InventoryDate = new DateOnly(2026, 6, 2),
                    TotalRooms = 8,
                    BookedRooms = 1,
                    BlockedRooms = 0,
                    Status = "Active"
                }
            },
            new List<RoomRateCalendarRepositoryRow>
            {
                new()
                {
                    Id = Guid.NewGuid(),
                    HotelId = hotelId,
                    RoomTypeId = RoomTypeId,
                    RatePlanId = RatePlanId,
                    RateDate = new DateOnly(2026, 6, 1),
                    BaseRate = 1234.56m,
                    StopSell = true,
                    MinimumStayNights = 2,
                    MaximumStayNights = 5,
                    Status = "Active"
                }
            });
}
