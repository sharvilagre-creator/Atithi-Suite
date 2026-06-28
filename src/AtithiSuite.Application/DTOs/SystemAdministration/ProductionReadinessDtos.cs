namespace AtithiSuite.Application.DTOs.SystemAdministration;

public static class ProductionErrorCodes
{
    public const string ValidationError = "VALIDATION_ERROR";
    public const string Unauthorized = "UNAUTHORIZED";
    public const string Forbidden = "FORBIDDEN";
    public const string NotFound = "NOT_FOUND";
    public const string ConcurrencyConflict = "CONCURRENCY_CONFLICT";
    public const string RoomNotAvailable = "ROOM_NOT_AVAILABLE";
    public const string PaymentFailed = "PAYMENT_FAILED";
    public const string BookingNotCancellable = "BOOKING_NOT_CANCELLABLE";
    public const string InvalidStatusTransition = "INVALID_STATUS_TRANSITION";
    public const string DuplicateRecord = "DUPLICATE_RECORD";
    public const string RateNotConfigured = "RATE_NOT_CONFIGURED";
    public const string InventoryNotConfigured = "INVENTORY_NOT_CONFIGURED";
    public const string RateLimited = "RATE_LIMITED";
    public const string UnexpectedError = "UNEXPECTED_ERROR";
}

public sealed class ApiErrorResponse
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public IReadOnlyList<ApiErrorDetail> Errors { get; set; } = Array.Empty<ApiErrorDetail>();
    public string TraceId { get; set; } = string.Empty;
}

public sealed class ApiErrorDetail
{
    public string Code { get; set; } = string.Empty;
    public string? Field { get; set; }
    public string? Message { get; set; }
}

public sealed class PagedResponse<T>
{
    public IReadOnlyList<T> Items { get; set; } = Array.Empty<T>();
    public int TotalCount { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 25;
}

public abstract class PagedQueryDto
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 25;
}

public sealed class AuditLogListQuery : PagedQueryDto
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

public sealed class AuditLogDto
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
}

public sealed class ApiErrorLogListQuery : PagedQueryDto
{
    public Guid? HotelId { get; set; }
    public int? StatusCode { get; set; }
    public string? ErrorCode { get; set; }
    public string? TraceId { get; set; }
    public DateTime? FromUtc { get; set; }
    public DateTime? ToUtc { get; set; }
    public string? Path { get; set; }
}

public sealed class ApiErrorLogDto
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
    public DateTime CreatedOnUtc { get; set; }
}

public sealed class BackgroundJobDto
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
    public bool CanRunNow { get; set; }
    public bool CanRetry { get; set; }
    public string ConcurrencyPolicy { get; set; } = "SkipIfRunning";
    public int MaxRetryCount { get; set; }
}

public sealed class BackgroundJobRunDto
{
    public Guid Id { get; set; }
    public string JobName { get; set; } = string.Empty;
    public string TriggerType { get; set; } = string.Empty;
    public Guid? TriggeredByUserId { get; set; }
    public DateTime? ScheduledForUtc { get; set; }
    public DateTime StartedOnUtc { get; set; }
    public DateTime? CompletedOnUtc { get; set; }
    public int? DurationMs { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? ErrorMessage { get; set; }
    public string? TraceId { get; set; }
    public Guid? ParentRunId { get; set; }
    public DateTime? HeartbeatOnUtc { get; set; }
    public DateTime? LeaseUntilUtc { get; set; }
    public string? WorkerId { get; set; }
}

public sealed class BackgroundJobRunQueryDto : PagedQueryDto
{
    public string? Status { get; set; }
    public DateTime? FromUtc { get; set; }
    public DateTime? ToUtc { get; set; }
}

public sealed class BackgroundJobActionRequest
{
    public string? Reason { get; set; }
    public Guid? FailedRunId { get; set; }
}

public sealed class BackgroundJobEnabledRequest
{
    public bool IsEnabled { get; set; }
    public string? Reason { get; set; }
}

public sealed class HealthCheckComponentDto
{
    public string Name { get; set; } = string.Empty;
    public string Status { get; set; } = "Unknown";
    public int? ElapsedMs { get; set; }
    public string? Message { get; set; }
    public IReadOnlyDictionary<string, string?>? Metadata { get; set; }
}

public sealed class HealthCheckResponse
{
    public string Status { get; set; } = "Unknown";
    public IReadOnlyList<HealthCheckComponentDto> Components { get; set; } = Array.Empty<HealthCheckComponentDto>();
    public DateTime CheckedOnUtc { get; set; } = DateTime.UtcNow;
    public string? TraceId { get; set; }
}

public sealed class FailedNotificationQuery : PagedQueryDto
{
    public Guid? HotelId { get; set; }
    public string? Channel { get; set; }
    public string? Recipient { get; set; }
}

public sealed class FailedNotificationDto
{
    public Guid Id { get; set; }
    public Guid? HotelId { get; set; }
    public string EventCode { get; set; } = string.Empty;
    public string Channel { get; set; } = string.Empty;
    public string RecipientAddress { get; set; } = string.Empty;
    public string QueueStatus { get; set; } = "Failed";
    public int AttemptCount { get; set; }
    public int MaxAttempts { get; set; }
    public string? LastError { get; set; }
    public DateTime ScheduledOnUtc { get; set; }
    public DateTime? LastAttemptOnUtc { get; set; }
}

public sealed class FailedPaymentQuery : PagedQueryDto
{
    public Guid? HotelId { get; set; }
    public DateOnly? DateFrom { get; set; }
    public DateOnly? DateTo { get; set; }
}

public sealed class FailedPaymentDto
{
    public Guid PaymentId { get; set; }
    public string? ReceiptNumber { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public string GuestName { get; set; } = string.Empty;
    public string PaymentType { get; set; } = string.Empty;
    public string PaymentDirection { get; set; } = string.Empty;
    public decimal PaymentAmount { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public string PaymentStatus { get; set; } = "Failed";
    public DateTime? PaidOnUtc { get; set; }
    public string? TransactionReference { get; set; }
}

public sealed class SupportOperationRequest
{
    public Guid? HotelId { get; set; }
    public string? EntityName { get; set; }
    public string? EntityId { get; set; }
    public string? Reason { get; set; }
    public string? IdempotencyKey { get; set; }
}

public sealed class SupportOperationResponse
{
    public Guid OperationLogId { get; set; }
    public string OperationType { get; set; } = string.Empty;
    public string Status { get; set; } = "Requested";
    public string? Message { get; set; }
}

public sealed class SupportOperationLogDto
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
}

public sealed class SupportOperationListQueryDto : PagedQueryDto
{
}

public sealed class ReadinessChecklistRunQueryDto
{
    public string? EnvironmentName { get; set; }
    public string? ChecklistType { get; set; }
    public string? Status { get; set; }
}

public sealed class ReadinessChecklistCreateRequest
{
    public string EnvironmentName { get; set; } = "UAT";
    public string ChecklistType { get; set; } = "GoLive";
}

public sealed class ReadinessChecklistItemUpdateRequest
{
    public string Status { get; set; } = "Pending";
    public string? EvidenceUrl { get; set; }
    public string? Notes { get; set; }
}

public sealed class ReadinessChecklistApprovalRequest
{
    public string? Notes { get; set; }
}

public sealed class FileAssetDto
{
    public Guid Id { get; set; }
    public Guid? HotelId { get; set; }
    public string? RelatedEntityName { get; set; }
    public string? RelatedEntityId { get; set; }
    public string FileCategory { get; set; } = string.Empty;
    public string Visibility { get; set; } = "Private";
    public string OriginalFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public string Extension { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public string? DownloadUrl { get; set; }
    public string ScanStatus { get; set; } = "NotRequired";
    public string Status { get; set; } = "Active";
    public DateTime CreatedOnUtc { get; set; }
}

public sealed class FileAssetListQueryDto : PagedQueryDto
{
    public Guid? HotelId { get; set; }
    public string? Visibility { get; set; }
    public string? FileCategory { get; set; }
}

public sealed class FileAssetDownloadDto
{
    public Guid Id { get; set; }
    public string OriginalFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public string Visibility { get; set; } = "Private";
    public string DownloadUrl { get; set; } = string.Empty;
    public DateTime ExpiresOnUtc { get; set; }
}

public sealed class FileAssetUploadPolicyResult
{
    public string FileCategory { get; set; } = string.Empty;
    public string Visibility { get; set; } = "Private";
    public bool IsAllowed { get; set; }
    public string? Message { get; set; }
}

public sealed class ReadinessChecklistRunDto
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

public sealed class ReadinessChecklistItemDto
{
    public Guid Id { get; set; }
    public Guid RunId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Status { get; set; } = "Pending";
    public string? EvidenceUrl { get; set; }
    public string? Notes { get; set; }
    public DateTime? UpdatedOnUtc { get; set; }
}
