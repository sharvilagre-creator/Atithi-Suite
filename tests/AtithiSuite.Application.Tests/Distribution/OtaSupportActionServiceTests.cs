using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class OtaSupportActionServiceTests
{
    [Fact]
    public async Task RetryFailedSyncs_requeues_failed_items_and_masks_audit_request()
    {
        var repository = new FakeOtaRepository();
        repository.Queue.Add(new OtaSyncQueueRecord
        {
            OtaSyncQueueId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
            OtaConnectionId = repository.Connection.OtaConnectionId,
            HotelId = repository.Connection.HotelId,
            OtaChannelId = repository.Connection.OtaChannelId,
            QueueStatus = "Failed",
            SyncType = "Rate",
            ScheduledOnUtc = DateTime.UtcNow,
            CreatedOnUtc = DateTime.UtcNow
        });
        var service = CreateService(repository);

        var result = await service.RetryFailedSyncsAsync(repository.Connection.OtaConnectionId, new OtaSupportActionRequest
        {
            Reason = "retry",
            CredentialReference = "vault://plain-secret"
        }, Guid.NewGuid());

        Assert.True(result.Success);
        Assert.Equal("Pending", repository.Queue.Single().QueueStatus);
        Assert.Contains("***MASKED***", repository.SupportActions.Single().RequestJson, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("Completed", repository.SupportActions.Single().ActionStatus);
    }

    [Fact]
    public async Task LinkBooking_and_ignore_issue_record_audited_issue_actions()
    {
        var repository = new FakeOtaRepository();
        var importId = Guid.NewGuid();
        var needsReviewId = Guid.NewGuid();
        repository.Imports.Add(new OtaReservationImportRecord
        {
            OtaReservationImportId = importId,
            OtaConnectionId = repository.Connection.OtaConnectionId,
            HotelId = repository.Connection.HotelId,
            OtaChannelId = repository.Connection.OtaChannelId,
            ExternalReservationId = "OTA-1",
            ReservationAction = "Create",
            ImportStatus = "NeedsReview",
            CurrencyCode = "INR",
            CreatedOnUtc = DateTime.UtcNow
        });
        repository.NeedsReview.Add(new OtaNeedsReviewRecord
        {
            NeedsReviewItemId = needsReviewId,
            HotelId = repository.Connection.HotelId,
            OtaConnectionId = repository.Connection.OtaConnectionId,
            OtaReservationImportId = importId,
            ReviewReason = "Missing booking link",
            ReviewStatus = "Open",
            CreatedOnUtc = DateTime.UtcNow
        });
        var service = CreateService(repository);
        var bookingId = Guid.NewGuid();

        var linked = await service.LinkBookingAsync(repository.Connection.OtaConnectionId, new OtaSupportActionRequest { ReservationImportId = importId, BookingId = bookingId }, Guid.NewGuid());
        var ignored = await service.IgnoreIssueAsync(repository.Connection.OtaConnectionId, new OtaSupportActionRequest { RelatedEntityId = needsReviewId, Reason = "duplicate" }, Guid.NewGuid());

        Assert.True(linked.Success);
        Assert.True(ignored.Success);
        Assert.Equal(bookingId, repository.Imports.Single().LinkedBookingId);
        Assert.Equal("Ignored", repository.NeedsReview.Single().ReviewStatus);
        Assert.Contains(repository.SupportActions, item => item.ActionType == "LinkBooking" && item.ActionStatus == "Completed");
        Assert.Contains(repository.SupportActions, item => item.ActionType == "IgnoreIssue" && item.ActionStatus == "Completed");
    }

    [Fact]
    public async Task Issue_action_records_failure_when_required_ids_are_missing()
    {
        var repository = new FakeOtaRepository();
        var service = CreateService(repository);

        var result = await service.LinkBookingAsync(repository.Connection.OtaConnectionId, new OtaSupportActionRequest(), Guid.NewGuid());

        Assert.False(result.Success);
        Assert.Equal("Failed", repository.SupportActions.Single().ActionStatus);
        Assert.Contains("required", repository.SupportActions.Single().ErrorMessage, StringComparison.OrdinalIgnoreCase);
    }

    private static OtaSupportActionService CreateService(FakeOtaRepository repository) =>
        new(repository, new SupportConnectionService(), new SupportAriSyncService(repository), new SupportReconciliationService());

    private sealed class SupportConnectionService : IOtaConnectionService
    {
        public Task<IReadOnlyList<OtaChannelDto>> ListChannelsAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<OtaPagedResult<OtaConnectionDto>> ListConnectionsAsync(OtaListQueryDto query, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<OtaConnectionDto?> GetConnectionAsync(Guid connectionId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<OtaApiResponse<OtaConnectionDto>> SaveConnectionAsync(Guid? connectionId, OtaConnectionSaveRequest request, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<OtaProviderTestConnectionResultDto> TestConnectionAsync(Guid connectionId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new OtaProviderTestConnectionResultDto { Success = true, Status = "Ready", Message = "Ready" });
        public Task<OtaAriSettingsResponse?> GetAriSettingsAsync(Guid connectionId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<OtaApiResponse<OtaAriSettingsResponse>> SaveAriSettingsAsync(Guid connectionId, OtaAriSettingsRequest request, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<OtaModificationSettingsResponse?> GetModificationSettingsAsync(Guid connectionId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<OtaApiResponse<OtaModificationSettingsResponse>> SaveModificationSettingsAsync(Guid connectionId, OtaModificationSettingsRequest request, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<OtaRoomTypeMappingDto>> ListRoomTypeMappingsAsync(Guid connectionId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<OtaRatePlanMappingDto>> ListRatePlanMappingsAsync(Guid connectionId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<OtaApiResponse<IReadOnlyList<OtaRoomTypeMappingDto>>> UpsertRoomTypeMappingsAsync(Guid connectionId, OtaRoomMappingBatchRequest request, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<OtaApiResponse<IReadOnlyList<OtaRatePlanMappingDto>>> UpsertRatePlanMappingsAsync(Guid connectionId, OtaRateMappingBatchRequest request, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<OtaMappingCompletenessRecord> GetMappingCompletenessAsync(Guid connectionId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    }

    private sealed class SupportAriSyncService : IOtaAriSyncService
    {
        private readonly FakeOtaRepository _repository;

        public SupportAriSyncService(FakeOtaRepository repository) => _repository = repository;

        public Task<OtaApiResponse<OtaAriSyncQueuedDto>> QueueManualAriSyncAsync(Guid connectionId, OtaAriSyncRequest request, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<OtaApiResponse<OtaAriSyncQueuedDto>> QueueFullRefreshAsync(Guid connectionId, OtaAriFullRefreshRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new OtaApiResponse<OtaAriSyncQueuedDto> { Success = true, Message = "Queued", Data = new OtaAriSyncQueuedDto() });
        public Task<OtaPagedResult<OtaSyncQueueItemDto>> ListQueueAsync(OtaListQueryDto query, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<OtaSyncQueueItemDto?> GetQueueItemAsync(Guid queueId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<OtaApiResponse<OtaSyncQueueItemDto>> RetryQueueItemAsync(Guid queueId, Guid actorId, CancellationToken cancellationToken = default)
        {
            var item = _repository.Queue.First(row => row.OtaSyncQueueId == queueId);
            item.QueueStatus = "Pending";
            return Task.FromResult(new OtaApiResponse<OtaSyncQueueItemDto> { Success = true, Message = "Retried", Data = new OtaSyncQueueItemDto { OtaSyncQueueId = queueId, QueueStatus = "Pending" } });
        }
        public Task<OtaApiResponse<OtaSyncQueueItemDto>> CancelQueueItemAsync(Guid queueId, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<OtaPagedResult<OtaSyncLogDto>> ListSyncLogsAsync(OtaListQueryDto query, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<int> QueuePostCommitAriSyncAsync(Guid hotelId, string relatedEntityType, Guid relatedEntityId, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    }

    private sealed class SupportReconciliationService : IOtaReconciliationService
    {
        public Task<OtaApiResponse<OtaReconciliationRunDto>> CreateRunAsync(OtaReconciliationRunRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new OtaApiResponse<OtaReconciliationRunDto> { Success = true, Message = "Queued", Data = new OtaReconciliationRunDto { OtaReconciliationRunId = Guid.NewGuid(), RunStatus = "Queued" } });
        public Task<OtaPagedResult<OtaReconciliationRunDto>> ListRunsAsync(OtaListQueryDto query, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<OtaAriMatrixRowDto>> ListAriMatrixRowsAsync(OtaAriMatrixQueryDto query, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<OtaApiResponse<OtaReconciliationRunDto>> CreateAriRunAsync(OtaAriReconciliationRequest request, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    }
}
