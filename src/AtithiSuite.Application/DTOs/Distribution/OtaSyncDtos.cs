namespace AtithiSuite.Application.DTOs.Distribution;

public sealed class OtaAriSyncRequest
{
    public IReadOnlyList<string> SyncTypes { get; set; } = Array.Empty<string>();
    public Guid? RoomTypeId { get; set; }
    public Guid? RatePlanId { get; set; }
    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; }
    public string? Reason { get; set; }
}

public sealed class OtaAriSyncQueuedDto
{
    public IReadOnlyList<OtaSyncQueueItemDto> Items { get; set; } = Array.Empty<OtaSyncQueueItemDto>();
    public int QueuedCount => Items.Count;
    public bool WasDuplicate { get; set; }
}

public sealed class OtaSyncQueueItemDto
{
    public Guid OtaSyncQueueId { get; set; }
    public Guid OtaConnectionId { get; set; }
    public Guid HotelId { get; set; }
    public int OtaChannelId { get; set; }
    public string ChannelCode { get; set; } = string.Empty;
    public string SyncType { get; set; } = string.Empty;
    public Guid? RoomTypeId { get; set; }
    public Guid? RatePlanId { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public string QueueStatus { get; set; } = "Pending";
    public int AttemptCount { get; set; }
    public int MaxAttempts { get; set; } = 3;
    public DateTime ScheduledOnUtc { get; set; }
    public DateTime? CompletedOnUtc { get; set; }
    public string? LastErrorCode { get; set; }
    public string? LastErrorMessage { get; set; }
    public string? RelatedEntityType { get; set; }
    public Guid? RelatedEntityId { get; set; }
    public string? EntityType { get; set; }
    public Guid? EntityId { get; set; }
    public string? IdempotencyKey { get; set; }
    public string? PayloadScope { get; set; }
    public string? LastProviderCorrelationId { get; set; }
}

public sealed class OtaSyncLogDto
{
    public Guid OtaSyncLogId { get; set; }
    public Guid? OtaSyncQueueId { get; set; }
    public Guid OtaConnectionId { get; set; }
    public Guid HotelId { get; set; }
    public int OtaChannelId { get; set; }
    public string ChannelCode { get; set; } = string.Empty;
    public int AttemptNumber { get; set; }
    public string? RequestPayload { get; set; }
    public string? ResponsePayload { get; set; }
    public int? HttpStatusCode { get; set; }
    public string? ProviderErrorCode { get; set; }
    public string? ProviderErrorMessage { get; set; }
    public string SyncStatus { get; set; } = "Skipped";
    public DateTime StartedOnUtc { get; set; }
    public DateTime? CompletedOnUtc { get; set; }
    public int? DurationMs { get; set; }
    public string? CorrelationId { get; set; }
}
