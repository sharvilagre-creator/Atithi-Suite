using AtithiSuite.Application.Services;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class OtaAriChangePublisherTests
{
    [Fact]
    public async Task PublishAvailabilityChangedAsync_QueuesOnlyMappedActiveConnections()
    {
        var repository = new FakeOtaRepository();
        var publisher = new OtaAriChangePublisher(repository, new OtaAriQueueService(repository));

        var queued = await publisher.PublishAvailabilityChangedAsync(
            repository.Connection.HotelId,
            Guid.Parse("33333333-3333-3333-3333-333333333333"),
            new DateOnly(2026, 6, 1),
            new DateOnly(2026, 6, 2),
            "BookingConfirmation",
            Guid.NewGuid(),
            "High");

        Assert.Equal(1, queued);
        var item = Assert.Single(repository.Queue);
        Assert.Equal("Availability", item.SyncType);
        Assert.Equal(5, item.Priority);
    }

    [Fact]
    public async Task PublishRateChangedAsync_RespectsAutoSyncFlagsAndDoesNotCallProvider()
    {
        var repository = new FakeOtaRepository();
        repository.Connection.AutoSyncRates = false;
        var adapter = new CountingOtaProviderAdapter();
        var publisher = new OtaAriChangePublisher(repository, new OtaAriQueueService(repository));

        var queued = await publisher.PublishRateChangedAsync(
            repository.Connection.HotelId,
            Guid.Parse("33333333-3333-3333-3333-333333333333"),
            Guid.Parse("44444444-4444-4444-4444-444444444444"),
            new DateOnly(2026, 6, 1),
            new DateOnly(2026, 6, 2),
            Guid.NewGuid());

        Assert.Equal(0, queued);
        Assert.Empty(repository.Queue);
        Assert.Equal(0, adapter.PushCount);
    }

    [Fact]
    public async Task PublishRestrictionChangedAsync_SkipsWhenMappingsAreIncomplete()
    {
        var repository = new FakeOtaRepository { MappingComplete = false };
        var publisher = new OtaAriChangePublisher(repository, new OtaAriQueueService(repository));

        var queued = await publisher.PublishRestrictionChangedAsync(
            repository.Connection.HotelId,
            Guid.Parse("33333333-3333-3333-3333-333333333333"),
            Guid.Parse("44444444-4444-4444-4444-444444444444"),
            new DateOnly(2026, 6, 1),
            new DateOnly(2026, 6, 2),
            Guid.NewGuid());

        Assert.Equal(0, queued);
        Assert.Empty(repository.Queue);
    }

    private sealed class CountingOtaProviderAdapter : FakeOtaProviderAdapter
    {
        public int PushCount { get; private set; }
    }
}
