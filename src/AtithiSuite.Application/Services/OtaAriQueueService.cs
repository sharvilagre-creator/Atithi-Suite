using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Services;

public interface IOtaAriQueueService
{
    Task<OtaSyncQueueRecord> QueueAsync(
        OtaHotelConnectionRecord connection,
        string syncType,
        Guid? roomTypeId,
        Guid? ratePlanId,
        DateOnly fromDate,
        DateOnly toDate,
        string entityType,
        Guid? entityId,
        Guid actorId,
        int? priority = null,
        CancellationToken cancellationToken = default);

    Task<OtaApiResponse<OtaAriSyncQueuedDto>> QueueFullRefreshAsync(
        Guid connectionId,
        OtaAriFullRefreshRequest request,
        Guid actorId,
        CancellationToken cancellationToken = default);
}

public sealed class OtaAriQueueService : IOtaAriQueueService
{
    private static readonly string[] DefaultSyncTypes = ["Availability", "Rate", "Restriction"];
    private readonly IOtaRepository _repository;

    public OtaAriQueueService(IOtaRepository repository) => _repository = repository;

    public async Task<OtaSyncQueueRecord> QueueAsync(
        OtaHotelConnectionRecord connection,
        string syncType,
        Guid? roomTypeId,
        Guid? ratePlanId,
        DateOnly fromDate,
        DateOnly toDate,
        string entityType,
        Guid? entityId,
        Guid actorId,
        int? priority = null,
        CancellationToken cancellationToken = default)
    {
        var normalizedSyncType = NormalizeSyncType(syncType);
        var payloadScope = $"{normalizedSyncType}:{roomTypeId?.ToString("N") ?? "all"}:{ratePlanId?.ToString("N") ?? "all"}:{fromDate:yyyyMMdd}:{toDate:yyyyMMdd}";
        var idempotencyKey = $"{connection.OtaConnectionId:N}:{payloadScope}:{entityType}:{entityId?.ToString("N") ?? "none"}";
        var payload = JsonSerializer.Serialize(new
        {
            connection.OtaConnectionId,
            connection.HotelId,
            connection.ChannelCode,
            syncType = normalizedSyncType,
            roomTypeId,
            ratePlanId,
            fromDate,
            toDate,
            entityType,
            entityId
        });

        var debounceUntil = DateTime.UtcNow.AddSeconds(Math.Clamp(connection.AriSyncDelaySeconds, 0, 300));
        return await _repository.QueueAriSyncAsync(new QueueOtaAriSyncCommand
        {
            OtaConnectionId = connection.OtaConnectionId,
            SyncType = normalizedSyncType,
            RoomTypeId = roomTypeId,
            RatePlanId = ratePlanId,
            FromDate = fromDate,
            ToDate = toDate,
            PayloadHash = Hash(payload),
            Priority = priority ?? Priority(normalizedSyncType),
            RelatedEntityType = entityType,
            RelatedEntityId = entityId,
            EntityType = entityType,
            EntityId = entityId,
            IdempotencyKey = Hash(idempotencyKey),
            PayloadScope = payloadScope,
            DebounceUntilUtc = debounceUntil,
            ActorId = actorId
        }, cancellationToken);
    }

    public async Task<OtaApiResponse<OtaAriSyncQueuedDto>> QueueFullRefreshAsync(
        Guid connectionId,
        OtaAriFullRefreshRequest request,
        Guid actorId,
        CancellationToken cancellationToken = default)
    {
        var connection = await _repository.GetConnectionAsync(connectionId, cancellationToken);
        if (connection is null || connection.HotelId != request.HotelId)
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

        if (request.FromDate > request.ToDate || request.ToDate.DayNumber - request.FromDate.DayNumber > 365)
        {
            return Failure<OtaAriSyncQueuedDto>("Full refresh date range is invalid.", "OTA_ARI_RANGE_INVALID");
        }

        var items = new List<OtaSyncQueueItemDto>();
        foreach (var syncType in NormalizeSyncTypes(request.SyncTypes))
        {
            foreach (var (fromDate, toDate) in MonthSlices(request.FromDate, request.ToDate))
            {
                var item = await QueueAsync(
                    connection,
                    syncType,
                    request.RoomTypeId,
                    request.RatePlanId,
                    fromDate,
                    toDate,
                    "ManualFullRefresh",
                    null,
                    actorId,
                    priority: 40,
                    cancellationToken);

                items.Add(Map(item));
            }
        }

        return new OtaApiResponse<OtaAriSyncQueuedDto>
        {
            Success = true,
            Message = "OTA ARI full refresh queued.",
            Data = new OtaAriSyncQueuedDto { Items = items }
        };
    }

    private static IEnumerable<(DateOnly FromDate, DateOnly ToDate)> MonthSlices(DateOnly fromDate, DateOnly toDate)
    {
        var cursor = fromDate;
        while (cursor <= toDate)
        {
            var endOfMonth = new DateOnly(cursor.Year, cursor.Month, DateTime.DaysInMonth(cursor.Year, cursor.Month));
            var sliceEnd = endOfMonth < toDate ? endOfMonth : toDate;
            yield return (cursor, sliceEnd);
            cursor = sliceEnd.AddDays(1);
        }
    }

    private static IReadOnlyList<string> NormalizeSyncTypes(IReadOnlyList<string>? syncTypes)
    {
        var source = syncTypes is { Count: > 0 } ? syncTypes : DefaultSyncTypes;
        return source.Select(NormalizeSyncType).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    private static string NormalizeSyncType(string? syncType)
    {
        var value = string.IsNullOrWhiteSpace(syncType) ? "Availability" : syncType.Trim();
        return value.Equals("ARI", StringComparison.OrdinalIgnoreCase) || value.Equals("FullAri", StringComparison.OrdinalIgnoreCase)
            ? "FullAri"
            : value;
    }

    private static int Priority(string syncType) =>
        syncType.Equals("Availability", StringComparison.OrdinalIgnoreCase) ? 10 : 20;

    private static string Hash(string value) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();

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

    private static OtaApiResponse<T> Failure<T>(string message, string code) => new()
    {
        Success = false,
        Message = $"{message} ({code})"
    };
}
