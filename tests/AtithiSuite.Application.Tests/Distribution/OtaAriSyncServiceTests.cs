using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class OtaAriSyncServiceTests
{
    [Fact]
    public async Task QueueManualAriSync_RequiresCompleteMappings()
    {
        var repository = new FakeOtaRepository { MappingComplete = false };
        var service = new OtaAriSyncService(repository);

        var result = await service.QueueManualAriSyncAsync(repository.Connection.OtaConnectionId, Request(), Guid.NewGuid());

        Assert.False(result.Success);
        Assert.Empty(repository.Queue);
    }

    [Fact]
    public async Task QueueManualAriSync_CreatesStableDeduplicatedQueueItems()
    {
        var repository = new FakeOtaRepository();
        var service = new OtaAriSyncService(repository);

        var first = await service.QueueManualAriSyncAsync(repository.Connection.OtaConnectionId, Request(), Guid.NewGuid());
        var second = await service.QueueManualAriSyncAsync(repository.Connection.OtaConnectionId, Request(), Guid.NewGuid());

        Assert.True(first.Success);
        Assert.True(second.Success);
        Assert.Single(repository.Queue);
        Assert.Equal(repository.Queue[0].OtaSyncQueueId, second.Data!.Items[0].OtaSyncQueueId);
    }

    private static OtaAriSyncRequest Request() => new()
    {
        SyncTypes = ["Availability"],
        FromDate = new DateOnly(2026, 6, 1),
        ToDate = new DateOnly(2026, 6, 7),
        Reason = "Test"
    };
}
