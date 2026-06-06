using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Distribution;
using Microsoft.Extensions.Options;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class GoMmtAriQueueTests
{
    [Fact]
    public async Task QueueAsync_DeduplicatesGoMmtPayloadScopeAndKeepsHighestPriority()
    {
        var repository = GoMmtRepository();
        var service = new OtaAriQueueService(repository);
        var fromDate = new DateOnly(2026, 6, 1);
        var toDate = new DateOnly(2026, 6, 7);

        var first = await service.QueueAsync(repository.Connection, "Rate", null, null, fromDate, toDate, "GoMmtManualAriSync", null, Guid.NewGuid(), 20);
        var second = await service.QueueAsync(repository.Connection, "Rate", null, null, fromDate, toDate, "GoMmtManualAriSync", null, Guid.NewGuid(), 5);

        Assert.Same(first, second);
        Assert.Single(repository.Queue);
        Assert.Equal(5, repository.Queue[0].Priority);
        Assert.False(string.IsNullOrWhiteSpace(repository.Queue[0].PayloadHash));
        Assert.False(string.IsNullOrWhiteSpace(repository.Queue[0].IdempotencyKey));
        Assert.Contains("Rate:all:all:20260601:20260607", repository.Queue[0].PayloadScope);
    }

    [Fact]
    public async Task QueueAriSyncAsync_QueuesGoMmtManualSync()
    {
        var repository = GoMmtRepository();
        repository.GoMmtSettings = GoMmtSettings(repository.Connection);
        var service = new GoMmtIntegrationService(repository, Options.Create(new GoMmtOptions()));

        var result = await service.QueueAriSyncAsync(repository.Connection.OtaConnectionId, Request(), Guid.NewGuid());

        Assert.True(result.Success);
        Assert.Equal(2, result.Data!.QueuedCount);
        Assert.Equal(2, repository.Queue.Count);
        Assert.All(repository.Queue, item => Assert.Equal("GoMmtManualAriSync", item.RelatedEntityType));
    }

    [Fact]
    public async Task QueueAriSyncAsync_RejectsGoMmtWhenMappingsAreIncomplete()
    {
        var repository = GoMmtRepository();
        repository.MappingComplete = false;
        repository.GoMmtSettings = GoMmtSettings(repository.Connection);
        var service = new GoMmtIntegrationService(repository, Options.Create(new GoMmtOptions()));

        var result = await service.QueueAriSyncAsync(repository.Connection.OtaConnectionId, Request(), Guid.NewGuid());

        Assert.False(result.Success);
        Assert.Empty(repository.Queue);
        Assert.Contains("GO_MMT_MAPPING_INCOMPLETE", result.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task RetryQueueItemAsync_RequeuesFailedGoMmtAriItem()
    {
        var repository = GoMmtRepository();
        var service = new OtaAriSyncService(repository);
        var queued = await new OtaAriQueueService(repository).QueueAsync(
            repository.Connection,
            "Availability",
            null,
            null,
            new DateOnly(2026, 6, 1),
            new DateOnly(2026, 6, 1),
            "GoMmtManualAriSync",
            null,
            Guid.NewGuid());
        queued.QueueStatus = "Failed";

        var result = await service.RetryQueueItemAsync(queued.OtaSyncQueueId, Guid.NewGuid());

        Assert.True(result.Success);
        Assert.Equal("Pending", result.Data!.QueueStatus);
    }

    private static GoMmtAriSyncRequest Request() => new()
    {
        SyncTypes = ["Availability", "Rate"],
        FromDate = new DateOnly(2026, 6, 1),
        ToDate = new DateOnly(2026, 6, 7),
        SendImmediately = true
    };

    private static FakeOtaRepository GoMmtRepository()
    {
        var repository = new FakeOtaRepository();
        repository.Connection.OtaChannelId = 4;
        repository.Connection.ChannelCode = "GO_MMT";
        repository.Connection.ChannelName = "MakeMyTrip / Goibibo";
        repository.Connection.ExternalHotelCode = "GOMMT100";
        repository.Connection.ProviderMode = "Hybrid";
        repository.Connection.CredentialReference = "vault://go-mmt/access-token";
        repository.Connection.IsAriSyncEnabled = true;
        repository.Connection.AutoSyncAvailability = true;
        repository.Connection.AutoSyncRates = true;
        repository.Connection.AutoSyncRestrictions = true;
        return repository;
    }

    private static GoMmtConnectionSettingsRecord GoMmtSettings(OtaHotelConnectionRecord connection) => new()
    {
        OtaConnectionId = connection.OtaConnectionId,
        HotelId = connection.HotelId,
        OtaChannelId = connection.OtaChannelId,
        ChannelCode = "GO_MMT",
        ExternalHotelCode = connection.ExternalHotelCode,
        ConnectionStatus = connection.Status,
        ProviderMode = "Hybrid",
        AccessTokenReference = connection.CredentialReference,
        ApprovedApiContractVersion = "pilot-2026-06",
        EnableMakeMyTrip = true,
        EnableGoibibo = true,
        PushAvailabilityEnabled = true,
        PushRatesEnabled = true,
        PushRestrictionsEnabled = true
    };
}
