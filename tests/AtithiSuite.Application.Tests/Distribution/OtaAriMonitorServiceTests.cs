using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class OtaAriMonitorServiceTests
{
    [Fact]
    public async Task ListQueueRetryAndCancel_WorkForPendingAriItems()
    {
        var repository = new FakeOtaRepository();
        var service = new OtaAriSyncService(repository);
        var queued = await service.QueueManualAriSyncAsync(repository.Connection.OtaConnectionId, new OtaAriSyncRequest
        {
            FromDate = new DateOnly(2026, 6, 1),
            ToDate = new DateOnly(2026, 6, 1),
            SyncTypes = ["Availability"]
        }, Guid.Empty);

        var queue = await service.ListQueueAsync(new OtaListQueryDto { Status = "Pending" });
        var retry = await service.RetryQueueItemAsync(queued.Data!.Items[0].OtaSyncQueueId, Guid.Empty);
        var cancel = await service.CancelQueueItemAsync(queued.Data.Items[0].OtaSyncQueueId, Guid.Empty);

        Assert.Single(queue.Items);
        Assert.True(retry.Success);
        Assert.True(cancel.Success);
        Assert.Equal("Cancelled", cancel.Data!.QueueStatus);
    }

    [Fact]
    public async Task ListSyncLogs_ReturnsProviderPayloadsBehindApiPermissionGate()
    {
        var repository = new FakeOtaRepository();
        var service = new OtaAriSyncService(repository);
        await repository.RecordSyncLogAsync(new RecordOtaSyncLogCommand
        {
            OtaConnectionId = repository.Connection.OtaConnectionId,
            HotelId = repository.Connection.HotelId,
            OtaChannelId = repository.Connection.OtaChannelId,
            AttemptNumber = 1,
            RequestPayload = "<OTA_HotelAvailNotifRQ/>",
            ResponsePayload = "<Success/>",
            SyncStatus = "Success",
            StartedOnUtc = DateTime.UtcNow
        });

        var logs = await service.ListSyncLogsAsync(new OtaListQueryDto());

        var log = Assert.Single(logs.Items);
        Assert.Contains("OTA_HotelAvailNotifRQ", log.RequestPayload);
    }

    [Fact]
    public async Task ValidationErrors_CanBeListedResolvedAndReopened()
    {
        var repository = new FakeOtaRepository();
        var validation = new OtaAriValidationService(repository);
        var errors = await validation.ValidateAsync(repository.Connection, new OtaAriUpdateRequest
        {
            HotelId = repository.Connection.HotelId,
            OtaConnectionId = repository.Connection.OtaConnectionId,
            OtaChannelId = repository.Connection.OtaChannelId,
            ExternalHotelCode = "H100",
            SyncType = "Rate",
            FromDate = new DateOnly(2026, 6, 1),
            ToDate = new DateOnly(2026, 6, 1)
        });

        var listed = await validation.ListValidationErrorsAsync(new OtaAriValidationErrorQuery());
        var resolved = await validation.ResolveAsync(errors[0].OtaAriValidationErrorId, new OtaAriValidationResolutionRequest { ResolutionStatus = "Resolved" }, Guid.Empty);
        var reopened = await validation.ResolveAsync(errors[0].OtaAriValidationErrorId, new OtaAriValidationResolutionRequest { ResolutionStatus = "Open" }, Guid.Empty);

        Assert.Single(listed.Items);
        Assert.Equal("Resolved", resolved!.ResolutionStatus);
        Assert.Equal("Open", reopened!.ResolutionStatus);
    }
}
