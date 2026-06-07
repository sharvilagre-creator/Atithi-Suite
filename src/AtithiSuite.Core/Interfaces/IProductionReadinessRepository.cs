using AtithiSuite.Core.Entities;

namespace AtithiSuite.Core.Interfaces;

public interface IProductionReadinessRepository
{
    Task<Guid> InsertApiErrorLogAsync(ApiErrorLogRecord record, CancellationToken cancellationToken = default);
    Task<PagedResult<ApiErrorLogRecord>> ListApiErrorLogsAsync(ApiErrorLogQuery query, CancellationToken cancellationToken = default);
    Task<ApiErrorLogRecord?> GetApiErrorLogAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Guid> InsertSupportOperationAsync(SupportOperationLogRecord record, CancellationToken cancellationToken = default);
    Task<PagedResult<SupportOperationLogRecord>> ListSupportOperationsAsync(PagedQuery query, CancellationToken cancellationToken = default);
    Task<IdempotencyRecord?> TryCreateIdempotencyRecordAsync(IdempotencyRecord record, CancellationToken cancellationToken = default);
    Task<IdempotencyRecord?> GetIdempotencyRecordAsync(string scope, string idempotencyKey, CancellationToken cancellationToken = default);
    Task<IdempotencyRecord?> CompleteIdempotencyRecordAsync(string scope, string idempotencyKey, string? responseJson, CancellationToken cancellationToken = default);
    Task<IdempotencyRecord?> FailIdempotencyRecordAsync(string scope, string idempotencyKey, string? responseJson, CancellationToken cancellationToken = default);
    Task<DatabaseCleanupResult> RunDatabaseCleanupAsync(DatabaseCleanupCommand command, CancellationToken cancellationToken = default);
    Task<PagedResult<FileAssetRecord>> ListFileAssetsAsync(FileAssetQuery query, CancellationToken cancellationToken = default);
    Task<FileAssetRecord?> GetFileAssetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ReadinessChecklistRunRecord>> ListReadinessChecklistRunsAsync(ReadinessChecklistRunQuery query, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ReadinessChecklistItemRecord>> ListReadinessChecklistItemsAsync(Guid runId, CancellationToken cancellationToken = default);
    Task<ReadinessChecklistRunRecord?> CreateReadinessChecklistRunAsync(ReadinessChecklistCreateCommand command, CancellationToken cancellationToken = default);
    Task<ReadinessChecklistItemRecord?> UpdateReadinessChecklistItemAsync(ReadinessChecklistItemUpdateCommand command, CancellationToken cancellationToken = default);
    Task<ReadinessChecklistRunRecord?> ApproveReadinessChecklistRunAsync(ReadinessChecklistApprovalCommand command, CancellationToken cancellationToken = default);
}

public sealed class DatabaseCleanupCommand
{
    public DateTime NowUtc { get; set; } = DateTime.UtcNow;
    public int ApiErrorRetentionDays { get; set; } = 90;
    public int BackgroundJobRunRetentionDays { get; set; } = 30;
    public int NotificationLogRetentionDays { get; set; } = 180;
    public int NotificationQueueRetentionDays { get; set; } = 30;
    public int IdempotencyRetentionDays { get; set; } = 7;
    public int SupportOperationRetentionDays { get; set; } = 180;
    public int ReportExportRetentionDays { get; set; } = 30;
    public int BatchSize { get; set; } = 1000;
}

public sealed class DatabaseCleanupResult
{
    public int ApiErrorLogsDeleted { get; set; }
    public int BackgroundJobRunsDeleted { get; set; }
    public int NotificationLogsDeleted { get; set; }
    public int NotificationQueueDeleted { get; set; }
    public int IdempotencyRecordsDeleted { get; set; }
    public int SupportOperationLogsDeleted { get; set; }
    public int ReportExportHistoriesDeleted { get; set; }
    public int TotalDeleted { get; set; }
}
