using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class ExpediaAriQueueTests
{
    [Fact]
    public async Task QueueAsync_DeduplicatesExpediaPayloadScopeAndKeepsHighestPriority()
    {
        var repository = new FakeOtaRepository();
        repository.Connection.OtaChannelId = 3;
        repository.Connection.ChannelCode = "EXPEDIA";
        repository.Connection.ChannelName = "Expedia";
        repository.Connection.ProviderMode = "EXPEDIA_CONNECT";
        repository.Connection.ReservationManagementMode = "BookingNotification";
        var service = new OtaAriQueueService(repository);
        var fromDate = new DateOnly(2026, 6, 1);
        var toDate = new DateOnly(2026, 6, 7);

        var first = await service.QueueAsync(repository.Connection, "Rate", null, null, fromDate, toDate, "ManualAriSync", null, Guid.NewGuid(), 20);
        var second = await service.QueueAsync(repository.Connection, "Rate", null, null, fromDate, toDate, "ManualAriSync", null, Guid.NewGuid(), 5);

        Assert.Same(first, second);
        Assert.Single(repository.Queue);
        Assert.Equal(5, repository.Queue[0].Priority);
        Assert.False(string.IsNullOrWhiteSpace(repository.Queue[0].PayloadHash));
        Assert.False(string.IsNullOrWhiteSpace(repository.Queue[0].IdempotencyKey));
        Assert.Contains("Rate:all:all:20260601:20260607", repository.Queue[0].PayloadScope);
    }

    [Fact]
    public async Task QueueManualAriSync_RejectsExpediaWhenMappingsAreIncomplete()
    {
        var repository = new FakeOtaRepository { MappingComplete = false };
        repository.Connection.OtaChannelId = 3;
        repository.Connection.ChannelCode = "EXPEDIA";
        repository.Connection.ChannelName = "Expedia";
        repository.Connection.ProviderMode = "EXPEDIA_CONNECT";
        repository.Connection.ReservationManagementMode = "BookingNotification";
        var service = new OtaAriSyncService(repository);

        var result = await service.QueueManualAriSyncAsync(repository.Connection.OtaConnectionId, Request(), Guid.NewGuid());

        Assert.False(result.Success);
        Assert.Empty(repository.Queue);
        Assert.Contains("OTA_MAPPING_INCOMPLETE", result.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task RetryQueueItemAsync_RequeuesFailedExpediaAriItem()
    {
        var repository = new FakeOtaRepository();
        repository.Connection.OtaChannelId = 3;
        repository.Connection.ChannelCode = "EXPEDIA";
        var service = new OtaAriSyncService(repository);
        var queued = await new OtaAriQueueService(repository).QueueAsync(
            repository.Connection,
            "Availability",
            null,
            null,
            new DateOnly(2026, 6, 1),
            new DateOnly(2026, 6, 1),
            "ManualAriSync",
            null,
            Guid.NewGuid());
        queued.QueueStatus = "Failed";

        var result = await service.RetryQueueItemAsync(queued.OtaSyncQueueId, Guid.NewGuid());

        Assert.True(result.Success);
        Assert.Equal("Pending", result.Data!.QueueStatus);
    }

    private static OtaAriSyncRequest Request() => new()
    {
        SyncTypes = ["Availability", "Rate"],
        FromDate = new DateOnly(2026, 6, 1),
        ToDate = new DateOnly(2026, 6, 7),
        Reason = "Expedia certification"
    };
}
