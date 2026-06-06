using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Services;

public interface IOtaAriSyncService
{
    Task<OtaApiResponse<OtaAriSyncQueuedDto>> QueueManualAriSyncAsync(Guid connectionId, OtaAriSyncRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<OtaAriSyncQueuedDto>> QueueFullRefreshAsync(Guid connectionId, OtaAriFullRefreshRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaPagedResult<OtaSyncQueueItemDto>> ListQueueAsync(OtaListQueryDto query, CancellationToken cancellationToken = default);
    Task<OtaSyncQueueItemDto?> GetQueueItemAsync(Guid queueId, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<OtaSyncQueueItemDto>> RetryQueueItemAsync(Guid queueId, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<OtaSyncQueueItemDto>> CancelQueueItemAsync(Guid queueId, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaPagedResult<OtaSyncLogDto>> ListSyncLogsAsync(OtaListQueryDto query, CancellationToken cancellationToken = default);
    Task<int> QueuePostCommitAriSyncAsync(Guid hotelId, string relatedEntityType, Guid relatedEntityId, Guid actorId, CancellationToken cancellationToken = default);
}

public sealed class OtaAriSyncService : IOtaAriSyncService
{
    private static readonly string[] DefaultSyncTypes = ["Availability", "Rate", "Restriction"];

    private readonly IOtaRepository _repository;
    private readonly IOtaAriQueueService _queueService;
    private readonly IAuditLogService? _auditLogService;

    public OtaAriSyncService(IOtaRepository repository, IAuditLogService? auditLogService = null, IOtaAriQueueService? queueService = null)
    {
        _repository = repository;
        _queueService = queueService ?? new OtaAriQueueService(repository);
        _auditLogService = auditLogService;
    }

    public async Task<OtaApiResponse<OtaAriSyncQueuedDto>> QueueManualAriSyncAsync(Guid connectionId, OtaAriSyncRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var connection = await _repository.GetConnectionAsync(connectionId, cancellationToken);
        if (connection is null)
        {
            return Failure<OtaAriSyncQueuedDto>("OTA connection was not found.", "OTA_CONNECTION_NOT_FOUND");
        }

        if (!connection.IsAriSyncEnabled || !connection.Status.Equals("Active", StringComparison.OrdinalIgnoreCase))
        {
            return Failure<OtaAriSyncQueuedDto>("ARI sync is only available for active connections with ARI enabled.", "OTA_ARI_NOT_ENABLED");
        }

        var completeness = await _repository.GetMappingCompletenessAsync(connectionId, cancellationToken);
        if (!completeness.IsComplete)
        {
            return Failure<OtaAriSyncQueuedDto>("Room and rate mappings are required before ARI sync can be queued.", "OTA_MAPPING_INCOMPLETE");
        }

        var syncTypes = NormalizeSyncTypes(request.SyncTypes);
        var items = new List<OtaSyncQueueItemDto>();
        foreach (var syncType in syncTypes)
        {
            var queued = await _queueService.QueueAsync(
                connection,
                syncType,
                request.RoomTypeId,
                request.RatePlanId,
                request.FromDate,
                request.ToDate,
                "ManualAriSync",
                null,
                actorId,
                syncType.Equals("Availability", StringComparison.OrdinalIgnoreCase) ? 10 : 20,
                cancellationToken);

            items.Add(Map(queued));
        }

        await AuditLogWriter.WriteAsync(_auditLogService, "OtaSyncQueue", AuditLogWriter.Create, actorId, connection.HotelId, connectionId, newValue: new
        {
            SyncTypes = syncTypes,
            request.FromDate,
            request.ToDate,
            request.RoomTypeId,
            request.RatePlanId
        }, cancellationToken: cancellationToken);

        return new OtaApiResponse<OtaAriSyncQueuedDto>
        {
            Success = true,
            Message = "OTA ARI sync queued.",
            Data = new OtaAriSyncQueuedDto { Items = items }
        };
    }

    public Task<OtaApiResponse<OtaAriSyncQueuedDto>> QueueFullRefreshAsync(Guid connectionId, OtaAriFullRefreshRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        _queueService.QueueFullRefreshAsync(connectionId, request, actorId, cancellationToken);

    public async Task<OtaPagedResult<OtaSyncQueueItemDto>> ListQueueAsync(OtaListQueryDto query, CancellationToken cancellationToken = default)
    {
        var result = await _repository.ListSyncQueueAsync(new OtaSyncQueueQuery
        {
            HotelId = query.HotelId,
            OtaConnectionId = query.ConnectionId,
            QueueStatus = Normalize(query.Status),
            SyncType = Normalize(query.Search),
            DateFrom = query.DateFrom,
            DateTo = query.DateTo,
            PageNumber = NormalizePage(query.Page),
            PageSize = NormalizePageSize(query.PageSize)
        }, cancellationToken);

        return new OtaPagedResult<OtaSyncQueueItemDto>
        {
            Items = result.Items.Select(Map).ToList(),
            TotalCount = result.TotalCount,
            Page = result.PageNumber,
            PageSize = result.PageSize
        };
    }

    public async Task<OtaSyncQueueItemDto?> GetQueueItemAsync(Guid queueId, CancellationToken cancellationToken = default)
    {
        var item = await _repository.GetSyncQueueItemAsync(queueId, cancellationToken);
        return item is null ? null : Map(item);
    }

    public async Task<OtaApiResponse<OtaSyncQueueItemDto>> RetryQueueItemAsync(Guid queueId, Guid actorId, CancellationToken cancellationToken = default)
    {
        var item = await _repository.RetrySyncQueueItemAsync(queueId, actorId, cancellationToken);
        if (item is null)
        {
            return Failure<OtaSyncQueueItemDto>("OTA sync queue item was not found.", "OTA_SYNC_QUEUE_NOT_FOUND");
        }

        await AuditLogWriter.WriteAsync(_auditLogService, "OtaSyncQueue", "Retry", actorId, item.HotelId, queueId, newValue: new { item.QueueStatus }, cancellationToken: cancellationToken);

        return new OtaApiResponse<OtaSyncQueueItemDto>
        {
            Success = true,
            Message = "OTA sync retry queued.",
            Data = Map(item)
        };
    }

    public async Task<OtaApiResponse<OtaSyncQueueItemDto>> CancelQueueItemAsync(Guid queueId, Guid actorId, CancellationToken cancellationToken = default)
    {
        var item = await _repository.CancelSyncQueueItemAsync(queueId, actorId, cancellationToken);
        if (item is null)
        {
            return Failure<OtaSyncQueueItemDto>("OTA sync queue item was not found.", "OTA_SYNC_QUEUE_NOT_FOUND");
        }

        if (!item.QueueStatus.Equals("Cancelled", StringComparison.OrdinalIgnoreCase))
        {
            return Failure<OtaSyncQueueItemDto>("Only pending ARI sync queue items can be cancelled.", "OTA_SYNC_QUEUE_NOT_CANCELLABLE");
        }

        await AuditLogWriter.WriteAsync(_auditLogService, "OtaSyncQueue", "Cancel", actorId, item.HotelId, queueId, newValue: new { item.QueueStatus }, cancellationToken: cancellationToken);

        return new OtaApiResponse<OtaSyncQueueItemDto>
        {
            Success = true,
            Message = "OTA sync queue item cancelled.",
            Data = Map(item)
        };
    }

    public async Task<OtaPagedResult<OtaSyncLogDto>> ListSyncLogsAsync(OtaListQueryDto query, CancellationToken cancellationToken = default)
    {
        var result = await _repository.ListSyncLogsAsync(new OtaSyncLogQuery
        {
            HotelId = query.HotelId,
            OtaConnectionId = query.ConnectionId,
            SyncStatus = Normalize(query.Status),
            DateFrom = query.DateFrom,
            DateTo = query.DateTo,
            PageNumber = NormalizePage(query.Page),
            PageSize = NormalizePageSize(query.PageSize)
        }, cancellationToken);

        return new OtaPagedResult<OtaSyncLogDto>
        {
            Items = result.Items.Select(Map).ToList(),
            TotalCount = result.TotalCount,
            Page = result.PageNumber,
            PageSize = result.PageSize
        };
    }

    public async Task<int> QueuePostCommitAriSyncAsync(Guid hotelId, string relatedEntityType, Guid relatedEntityId, Guid actorId, CancellationToken cancellationToken = default)
    {
        var connections = await _repository.ListConnectionsAsync(new OtaConnectionQuery
        {
            HotelId = hotelId,
            Status = "Active",
            PageNumber = 1,
            PageSize = 50
        }, cancellationToken);

        var queued = 0;
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var syncTypes = SyncTypesForEntity(relatedEntityType);
        foreach (var connection in connections.Items.Where(item => item.IsAriSyncEnabled))
        {
            var completeness = await _repository.GetMappingCompletenessAsync(connection.OtaConnectionId, cancellationToken);
            if (!completeness.IsComplete)
            {
                continue;
            }

            foreach (var syncType in syncTypes.Where(syncType => IsEnabledForSyncType(connection, syncType)))
            {
                await _queueService.QueueAsync(
                    connection,
                    syncType,
                    null,
                    null,
                    today,
                    today.AddDays(30),
                    relatedEntityType,
                    relatedEntityId,
                    actorId,
                    priority: Priority(syncType),
                    cancellationToken);
                queued++;
            }
        }

        return queued;
    }

    private static IReadOnlyList<string> SyncTypesForEntity(string relatedEntityType)
    {
        if (relatedEntityType.Contains("Rate", StringComparison.OrdinalIgnoreCase) ||
            relatedEntityType.Contains("Season", StringComparison.OrdinalIgnoreCase) ||
            relatedEntityType.Contains("Demand", StringComparison.OrdinalIgnoreCase))
        {
            return ["Rate", "Restriction"];
        }

        if (relatedEntityType.Contains("Restriction", StringComparison.OrdinalIgnoreCase))
        {
            return ["Restriction"];
        }

        return ["Availability"];
    }

    private static bool IsEnabledForSyncType(OtaHotelConnectionRecord connection, string syncType) =>
        syncType switch
        {
            "Availability" => connection.AutoSyncAvailability,
            "Rate" => connection.AutoSyncRates,
            "Restriction" => connection.AutoSyncRestrictions,
            _ => true
        };

    private static int Priority(string syncType) =>
        syncType.Equals("Availability", StringComparison.OrdinalIgnoreCase) ? 10 : 20;

    private static IReadOnlyList<string> NormalizeSyncTypes(IReadOnlyList<string>? requested)
    {
        var source = requested is { Count: > 0 } ? requested : DefaultSyncTypes;
        return source
            .Select(item => Normalize(item) ?? string.Empty)
            .Where(item => item.Length > 0)
            .Select(item => item.Equals("FullAri", StringComparison.OrdinalIgnoreCase) ? "FullAri" : item)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static OtaSyncQueueItemDto Map(OtaSyncQueueRecord record) => new()
    {
        OtaSyncQueueId = record.OtaSyncQueueId,
        OtaConnectionId = record.OtaConnectionId,
        HotelId = record.HotelId,
        OtaChannelId = record.OtaChannelId,
        ChannelCode = record.ChannelCode,
        SyncType = record.SyncType,
        RoomTypeId = record.RoomTypeId,
        RatePlanId = record.RatePlanId,
        FromDate = record.FromDate,
        ToDate = record.ToDate,
        QueueStatus = record.QueueStatus,
        AttemptCount = record.AttemptCount,
        MaxAttempts = record.MaxAttempts,
        ScheduledOnUtc = record.ScheduledOnUtc,
        CompletedOnUtc = record.CompletedOnUtc,
        LastErrorCode = record.LastErrorCode,
        LastErrorMessage = record.LastErrorMessage,
        RelatedEntityType = record.RelatedEntityType,
        RelatedEntityId = record.RelatedEntityId,
        EntityType = record.EntityType,
        EntityId = record.EntityId,
        IdempotencyKey = record.IdempotencyKey,
        PayloadScope = record.PayloadScope,
        LastProviderCorrelationId = record.LastProviderCorrelationId
    };

    private static OtaSyncLogDto Map(OtaSyncLogRecord record) => new()
    {
        OtaSyncLogId = record.OtaSyncLogId,
        OtaSyncQueueId = record.OtaSyncQueueId,
        OtaConnectionId = record.OtaConnectionId,
        HotelId = record.HotelId,
        OtaChannelId = record.OtaChannelId,
        ChannelCode = record.ChannelCode,
        AttemptNumber = record.AttemptNumber,
        RequestPayload = record.RequestPayload,
        ResponsePayload = record.ResponsePayload,
        HttpStatusCode = record.HttpStatusCode,
        ProviderErrorCode = record.ProviderErrorCode,
        ProviderErrorMessage = record.ProviderErrorMessage,
        SyncStatus = record.SyncStatus,
        StartedOnUtc = record.StartedOnUtc,
        CompletedOnUtc = record.CompletedOnUtc,
        DurationMs = record.DurationMs,
        CorrelationId = record.CorrelationId
    };

    private static OtaApiResponse<T> Failure<T>(string message, string code) => new()
    {
        Success = false,
        Message = $"{message} ({code})"
    };

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static int NormalizePage(int page) => page < 1 ? 1 : page;
    private static int NormalizePageSize(int pageSize) => pageSize is < 1 or > 200 ? 25 : pageSize;
}
