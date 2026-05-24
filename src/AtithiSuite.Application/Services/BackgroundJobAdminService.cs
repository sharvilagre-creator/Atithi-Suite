using AtithiSuite.Application.DTOs.SystemAdministration;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Services;

public interface IBackgroundJobAdminService
{
    Task<IReadOnlyList<BackgroundJobDto>> ListJobsAsync(CancellationToken cancellationToken = default);
    Task<PagedResponse<BackgroundJobRunDto>> ListRunsAsync(string jobName, BackgroundJobRunQueryDto query, CancellationToken cancellationToken = default);
    Task<BackgroundJobRunDto> RunNowAsync(string jobName, Guid actorId, BackgroundJobActionRequest request, CancellationToken cancellationToken = default);
    Task<BackgroundJobRunDto> RetryAsync(string jobName, Guid actorId, BackgroundJobActionRequest request, CancellationToken cancellationToken = default);
    Task<BackgroundJobDto> SetEnabledAsync(string jobName, Guid actorId, BackgroundJobEnabledRequest request, CancellationToken cancellationToken = default);
}

public interface IBackgroundJobExecutionDispatcher
{
    Task<BackgroundJobRunRecord> ExecuteAsync(BackgroundJobRunRecord run, CancellationToken cancellationToken = default);
}

public sealed class BackgroundJobAdminService : IBackgroundJobAdminService
{
    private readonly IBackgroundJobRepository _repository;
    private readonly IBackgroundJobExecutionDispatcher? _executionDispatcher;

    public BackgroundJobAdminService(IBackgroundJobRepository repository)
        : this(repository, null)
    {
    }

    public BackgroundJobAdminService(
        IBackgroundJobRepository repository,
        IBackgroundJobExecutionDispatcher? executionDispatcher = null)
    {
        _repository = repository;
        _executionDispatcher = executionDispatcher;
    }

    public async Task<IReadOnlyList<BackgroundJobDto>> ListJobsAsync(CancellationToken cancellationToken = default)
    {
        var records = await _repository.ListDefinitionsAsync(cancellationToken);
        return records.Select(Map).ToList();
    }

    public async Task<PagedResponse<BackgroundJobRunDto>> ListRunsAsync(string jobName, BackgroundJobRunQueryDto query, CancellationToken cancellationToken = default)
    {
        jobName = NormalizeJobName(jobName);
        var result = await _repository.ListRunsAsync(new BackgroundJobRunQuery
        {
            JobName = jobName,
            Status = Normalize(query.Status),
            FromUtc = query.FromUtc,
            ToUtc = query.ToUtc,
            PageNumber = NormalizePage(query.Page),
            PageSize = NormalizePageSize(query.PageSize)
        }, cancellationToken);

        return new PagedResponse<BackgroundJobRunDto>
        {
            Items = result.Items.Select(Map).ToList(),
            TotalCount = result.TotalCount,
            PageNumber = result.PageNumber,
            PageSize = result.PageSize
        };
    }

    public Task<BackgroundJobRunDto> RunNowAsync(string jobName, Guid actorId, BackgroundJobActionRequest request, CancellationToken cancellationToken = default) =>
        CreateRunAsync(jobName, "Manual", actorId, request.FailedRunId, cancellationToken);

    public Task<BackgroundJobRunDto> RetryAsync(string jobName, Guid actorId, BackgroundJobActionRequest request, CancellationToken cancellationToken = default) =>
        CreateRunAsync(jobName, "Retry", actorId, request.FailedRunId, cancellationToken);

    public async Task<BackgroundJobDto> SetEnabledAsync(string jobName, Guid actorId, BackgroundJobEnabledRequest request, CancellationToken cancellationToken = default)
    {
        jobName = NormalizeJobName(jobName);
        if (actorId == Guid.Empty)
        {
            throw new ProductionReadinessValidationException("Actor is required.", Error("actorId", "Actor is required."));
        }

        var record = await _repository.SetEnabledAsync(jobName, request.IsEnabled, actorId, request.Reason, cancellationToken)
            ?? throw new ProductionReadinessNotFoundException("Background job was not found.");

        return Map(record);
    }

    private async Task<BackgroundJobRunDto> CreateRunAsync(string jobName, string triggerType, Guid actorId, Guid? parentRunId, CancellationToken cancellationToken)
    {
        jobName = NormalizeJobName(jobName);
        if (actorId == Guid.Empty)
        {
            throw new ProductionReadinessValidationException("Actor is required.", Error("actorId", "Actor is required."));
        }

        var definitions = await _repository.ListDefinitionsAsync(cancellationToken);
        var definition = definitions.FirstOrDefault(job => job.JobName.Equals(jobName, StringComparison.OrdinalIgnoreCase))
            ?? throw new ProductionReadinessNotFoundException("Background job was not found.");

        if (!definition.IsEnabled)
        {
            throw new ProductionReadinessConflictException("Background job is disabled.");
        }

        if (triggerType.Equals("Manual", StringComparison.OrdinalIgnoreCase) && !definition.AllowManualRun)
        {
            throw new ProductionReadinessConflictException("Background job does not allow manual runs.");
        }

        if (triggerType.Equals("Retry", StringComparison.OrdinalIgnoreCase) && !definition.AllowRetry)
        {
            throw new ProductionReadinessConflictException("Background job does not allow retries.");
        }

        var runningRuns = await _repository.ListRunsAsync(new BackgroundJobRunQuery
        {
            JobName = jobName,
            Status = "Running",
            PageNumber = 1,
            PageSize = 1
        }, cancellationToken);

        if (runningRuns.TotalCount > 0 && definition.ConcurrencyPolicy.Equals("Forbid", StringComparison.OrdinalIgnoreCase))
        {
            throw new ProductionReadinessConflictException("Background job is already running.");
        }

        var status = runningRuns.TotalCount > 0 && definition.ConcurrencyPolicy.Equals("SkipIfRunning", StringComparison.OrdinalIgnoreCase)
            ? "Skipped"
            : "Queued";
        var shouldExecute = _executionDispatcher is not null && !status.Equals("Skipped", StringComparison.OrdinalIgnoreCase);

        var run = await _repository.CreateRunAsync(new BackgroundJobRunRecord
        {
            JobName = jobName,
            TriggerType = triggerType,
            TriggeredByUserId = actorId,
            ParentRunId = parentRunId,
            Status = shouldExecute ? "Running" : status,
            ErrorMessage = status == "Skipped" ? "Skipped because another run is already active." : null
        }, cancellationToken) ?? throw new ProductionReadinessNotFoundException("Background job was not found.");

        if (shouldExecute)
        {
            run = await _executionDispatcher!.ExecuteAsync(run, cancellationToken);
        }

        return Map(run);
    }

    private static BackgroundJobDto Map(BackgroundJobDefinitionRecord record) => new()
    {
        JobName = record.JobName,
        DisplayName = record.DisplayName,
        Description = record.Description,
        ScheduleExpression = record.ScheduleExpression,
        LastRunOnUtc = record.LastRunOnUtc,
        NextRunOnUtc = record.NextRunOnUtc,
        Status = record.Status,
        LastRunStatus = record.LastRunStatus,
        LastHeartbeatOnUtc = record.LastHeartbeatOnUtc,
        HeartbeatStatus = record.HeartbeatStatus,
        HeartbeatMessage = record.HeartbeatMessage,
        DurationMs = record.DurationMs,
        ErrorMessage = record.ErrorMessage,
        IsEnabled = record.IsEnabled,
        CanRunNow = record.AllowManualRun && record.IsEnabled,
        CanRetry = record.AllowRetry && record.IsEnabled,
        ConcurrencyPolicy = record.ConcurrencyPolicy,
        MaxRetryCount = record.MaxRetryCount
    };

    private static BackgroundJobRunDto Map(BackgroundJobRunRecord record) => new()
    {
        Id = record.Id,
        JobName = record.JobName,
        TriggerType = record.TriggerType,
        TriggeredByUserId = record.TriggeredByUserId,
        StartedOnUtc = record.StartedOnUtc,
        CompletedOnUtc = record.CompletedOnUtc,
        DurationMs = record.DurationMs,
        Status = record.Status,
        ErrorMessage = record.ErrorMessage,
        TraceId = record.TraceId,
        ParentRunId = record.ParentRunId
    };

    private static string NormalizeJobName(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ProductionReadinessValidationException("Background job name is required.", Error("jobName", "Background job name is required."));
        }

        return value.Trim();
    }

    private static Dictionary<string, string[]> Error(string field, string message) => new() { [field] = [message] };
    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static int NormalizePage(int page) => page < 1 ? 1 : page;
    private static int NormalizePageSize(int pageSize) => pageSize is < 1 or > 200 ? 25 : pageSize;
}

public sealed class ProductionReadinessNotFoundException : Exception
{
    public ProductionReadinessNotFoundException(string message) : base(message)
    {
    }
}

public sealed class ProductionReadinessConflictException : Exception
{
    public ProductionReadinessConflictException(string message) : base(message)
    {
    }
}
