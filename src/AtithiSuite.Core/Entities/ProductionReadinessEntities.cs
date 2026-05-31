namespace AtithiSuite.Core.Entities;

public sealed class PagedResult<T>
{
    public IReadOnlyList<T> Items { get; set; } = Array.Empty<T>();
    public int TotalCount { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 25;
}

public abstract class PagedQuery
{
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 25;
}

public sealed class AuditLogRecord
{
    public Guid Id { get; set; }
    public Guid? HotelId { get; set; }
    public string? HotelName { get; set; }
    public Guid? UserId { get; set; }
    public string? ActorName { get; set; }
    public Guid? CustomerAccountId { get; set; }
    public string EntityName { get; set; } = string.Empty;
    public string? EntityId { get; set; }
    public string ActionType { get; set; } = string.Empty;
    public string? OldValueJson { get; set; }
    public string? NewValueJson { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public string? TraceId { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public int TotalCount { get; set; }
}

public sealed class AuditLogQuery : PagedQuery
{
    public Guid? HotelId { get; set; }
    public Guid? UserId { get; set; }
    public Guid? CustomerAccountId { get; set; }
    public string? EntityName { get; set; }
    public string? EntityId { get; set; }
    public string? ActionType { get; set; }
    public DateTime? FromUtc { get; set; }
    public DateTime? ToUtc { get; set; }
    public string? Search { get; set; }
}

public sealed class ApiErrorLogRecord
{
    public Guid Id { get; set; }
    public string TraceId { get; set; } = string.Empty;
    public Guid? UserId { get; set; }
    public Guid? CustomerAccountId { get; set; }
    public Guid? HotelId { get; set; }
    public string RequestPath { get; set; } = string.Empty;
    public string HttpMethod { get; set; } = string.Empty;
    public int StatusCode { get; set; }
    public int ElapsedMs { get; set; }
    public string? ErrorCode { get; set; }
    public string ErrorMessage { get; set; } = string.Empty;
    public string? ExceptionType { get; set; }
    public string? Exception { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public int TotalCount { get; set; }
}

public sealed class ApiErrorLogQuery : PagedQuery
{
    public Guid? HotelId { get; set; }
    public int? StatusCode { get; set; }
    public string? ErrorCode { get; set; }
    public string? TraceId { get; set; }
    public DateTime? FromUtc { get; set; }
    public DateTime? ToUtc { get; set; }
    public string? Path { get; set; }
}

public sealed class BackgroundJobDefinitionRecord
{
    public string JobName { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? ScheduleExpression { get; set; }
    public DateTime? LastRunOnUtc { get; set; }
    public DateTime? NextRunOnUtc { get; set; }
    public string Status { get; set; } = "Unknown";
    public string? LastRunStatus { get; set; }
    public DateTime? LastHeartbeatOnUtc { get; set; }
    public string? HeartbeatStatus { get; set; }
    public string? HeartbeatMessage { get; set; }
    public int? DurationMs { get; set; }
    public string? ErrorMessage { get; set; }
    public bool IsEnabled { get; set; }
    public bool AllowManualRun { get; set; }
    public bool AllowRetry { get; set; }
    public string ConcurrencyPolicy { get; set; } = "SkipIfRunning";
    public int MaxRetryCount { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }
}

public sealed class BackgroundJobRunRecord
{
    public Guid Id { get; set; }
    public string JobName { get; set; } = string.Empty;
    public string TriggerType { get; set; } = "Scheduled";
    public Guid? TriggeredByUserId { get; set; }
    public DateTime? ScheduledForUtc { get; set; }
    public DateTime StartedOnUtc { get; set; }
    public DateTime? CompletedOnUtc { get; set; }
    public int? DurationMs { get; set; }
    public string Status { get; set; } = "Queued";
    public string? ErrorMessage { get; set; }
    public string? TraceId { get; set; }
    public Guid? ParentRunId { get; set; }
    public DateTime? HeartbeatOnUtc { get; set; }
    public DateTime? LeaseUntilUtc { get; set; }
    public string? WorkerId { get; set; }
    public int TotalCount { get; set; }
}

public sealed class BackgroundJobRunQuery : PagedQuery
{
    public string JobName { get; set; } = string.Empty;
    public string? Status { get; set; }
    public DateTime? FromUtc { get; set; }
    public DateTime? ToUtc { get; set; }
}

public sealed class BackgroundJobScheduleRunCommand
{
    public string JobName { get; set; } = string.Empty;
    public DateTime UtcNow { get; set; }
    public DateTime? ScheduledForUtc { get; set; }
    public DateTime? NextRunOnUtc { get; set; }
    public int? MinimumIntervalSeconds { get; set; }
    public string? TraceId { get; set; }
}

public sealed class BackgroundJobClaimCommand
{
    public string WorkerId { get; set; } = string.Empty;
    public DateTime UtcNow { get; set; }
    public int LeaseSeconds { get; set; } = 180;
}

public sealed class BackgroundJobHeartbeatCommand
{
    public Guid RunId { get; set; }
    public string WorkerId { get; set; } = string.Empty;
    public DateTime UtcNow { get; set; }
    public int LeaseSeconds { get; set; } = 180;
}

public sealed class BackgroundJobStaleRunCommand
{
    public DateTime UtcNow { get; set; }
    public int StaleAfterSeconds { get; set; } = 900;
}

public sealed class HealthCheckSnapshotRecord
{
    public Guid Id { get; set; }
    public string ComponentName { get; set; } = string.Empty;
    public string ComponentType { get; set; } = string.Empty;
    public string Status { get; set; } = "Unknown";
    public DateTime CheckedOnUtc { get; set; }
    public int? ElapsedMs { get; set; }
    public string? Message { get; set; }
    public string? TraceId { get; set; }
}

public sealed class IdempotencyRecord
{
    public Guid Id { get; set; }
    public string Scope { get; set; } = string.Empty;
    public string IdempotencyKey { get; set; } = string.Empty;
    public Guid? HotelId { get; set; }
    public string? RequestHash { get; set; }
    public string? ResponseJson { get; set; }
    public string Status { get; set; } = "Processing";
    public DateTime? LockedUntilUtc { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public DateTime? CompletedOnUtc { get; set; }
    public bool WasCreated { get; set; }
}

public sealed class FileAssetRecord
{
    public Guid Id { get; set; }
    public Guid? HotelId { get; set; }
    public Guid? OwnerUserId { get; set; }
    public Guid? CustomerAccountId { get; set; }
    public string? RelatedEntityName { get; set; }
    public string? RelatedEntityId { get; set; }
    public string FileCategory { get; set; } = string.Empty;
    public string Visibility { get; set; } = "Private";
    public string OriginalFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public string Extension { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public string StorageProvider { get; set; } = "Local";
    public string StoragePath { get; set; } = string.Empty;
    public string? Sha256Hash { get; set; }
    public string ScanStatus { get; set; } = "NotRequired";
    public string Status { get; set; } = "Active";
    public DateTime CreatedOnUtc { get; set; }
    public int TotalCount { get; set; }
}

public sealed class FileAssetQuery : PagedQuery
{
    public Guid? HotelId { get; set; }
    public string? Visibility { get; set; }
    public string? FileCategory { get; set; }
}

public sealed class SupportOperationLogRecord
{
    public Guid Id { get; set; }
    public string OperationType { get; set; } = string.Empty;
    public Guid? HotelId { get; set; }
    public string? EntityName { get; set; }
    public string? EntityId { get; set; }
    public Guid RequestedByUserId { get; set; }
    public string? Reason { get; set; }
    public string Status { get; set; } = "Requested";
    public string? ResultJson { get; set; }
    public string? TraceId { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public int TotalCount { get; set; }
}

public sealed class SupportOperationQuery : PagedQuery
{
}

public sealed class ReadinessChecklistRunRecord
{
    public Guid Id { get; set; }
    public string EnvironmentName { get; set; } = string.Empty;
    public string ChecklistType { get; set; } = string.Empty;
    public string Status { get; set; } = "Draft";
    public Guid StartedByUserId { get; set; }
    public DateTime StartedOnUtc { get; set; }
    public DateTime? CompletedOnUtc { get; set; }
    public Guid? ApprovedByUserId { get; set; }
    public DateTime? ApprovedOnUtc { get; set; }
}

public sealed class ReadinessChecklistRunQuery
{
    public string? EnvironmentName { get; set; }
    public string? ChecklistType { get; set; }
    public string? Status { get; set; }
}

public sealed class ReadinessChecklistCreateCommand
{
    public string EnvironmentName { get; set; } = "UAT";
    public string ChecklistType { get; set; } = "GoLive";
    public Guid StartedByUserId { get; set; }
}

public sealed class ReadinessChecklistItemRecord
{
    public Guid Id { get; set; }
    public Guid RunId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Status { get; set; } = "Pending";
    public string? EvidenceUrl { get; set; }
    public string? Notes { get; set; }
    public Guid? UpdatedByUserId { get; set; }
    public DateTime? UpdatedOnUtc { get; set; }
}

public sealed class ReadinessChecklistItemUpdateCommand
{
    public Guid RunId { get; set; }
    public Guid ItemId { get; set; }
    public string Status { get; set; } = "Pending";
    public string? EvidenceUrl { get; set; }
    public string? Notes { get; set; }
    public Guid UpdatedByUserId { get; set; }
}

public sealed class ReadinessChecklistApprovalCommand
{
    public Guid RunId { get; set; }
    public Guid ApprovedByUserId { get; set; }
    public string? Notes { get; set; }
}
