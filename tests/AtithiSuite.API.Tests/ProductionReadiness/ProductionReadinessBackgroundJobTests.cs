using AtithiSuite.Application.DTOs.SystemAdministration;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.API.Tests.ProductionReadiness;

public sealed class ProductionReadinessBackgroundJobTests
{
    [Fact]
    public async Task Run_now_and_retry_queue_manual_runs_with_actor_and_parent_run()
    {
        var repository = new CapturingBackgroundJobRepository();
        var service = new BackgroundJobAdminService(repository);
        var actorId = Guid.NewGuid();
        var failedRunId = Guid.NewGuid();

        var runNow = await service.RunNowAsync("NotificationDispatchJob", actorId, new BackgroundJobActionRequest(), CancellationToken.None);
        var retry = await service.RetryAsync("NotificationDispatchJob", actorId, new BackgroundJobActionRequest { FailedRunId = failedRunId }, CancellationToken.None);

        Assert.Equal("Manual", runNow.TriggerType);
        Assert.Equal("Queued", runNow.Status);
        Assert.Equal("Retry", retry.TriggerType);
        Assert.Equal(failedRunId, retry.ParentRunId);
        Assert.All(repository.CreatedRuns, run => Assert.Equal(actorId, run.TriggeredByUserId));
    }

    [Fact]
    public async Task Skip_if_running_records_skipped_run_instead_of_queueing_duplicate_work()
    {
        var repository = new CapturingBackgroundJobRepository
        {
            RunningCount = 1
        };
        var service = new BackgroundJobAdminService(repository);

        var run = await service.RunNowAsync("NotificationDispatchJob", Guid.NewGuid(), new BackgroundJobActionRequest(), CancellationToken.None);

        Assert.Equal("Skipped", run.Status);
        Assert.Contains("already active", run.ErrorMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Disable_updates_job_state_and_blocks_manual_runs()
    {
        var repository = new CapturingBackgroundJobRepository();
        var service = new BackgroundJobAdminService(repository);
        var actorId = Guid.NewGuid();

        var disabled = await service.SetEnabledAsync("NotificationDispatchJob", actorId, new BackgroundJobEnabledRequest { IsEnabled = false, Reason = "Maintenance" }, CancellationToken.None);

        Assert.False(disabled.IsEnabled);
        Assert.Equal("Maintenance", repository.LastSetEnabledReason);
        await Assert.ThrowsAsync<ProductionReadinessConflictException>(() =>
            service.RunNowAsync("NotificationDispatchJob", actorId, new BackgroundJobActionRequest(), CancellationToken.None));
    }

    private sealed class CapturingBackgroundJobRepository : IBackgroundJobRepository
    {
        private readonly BackgroundJobDefinitionRecord _definition = new()
        {
            JobName = "NotificationDispatchJob",
            DisplayName = "Notification Dispatch",
            IsEnabled = true,
            AllowManualRun = true,
            AllowRetry = true,
            ConcurrencyPolicy = "SkipIfRunning",
            MaxRetryCount = 3,
            Status = "Queued"
        };

        public int RunningCount { get; set; }
        public string? LastSetEnabledReason { get; private set; }
        public List<BackgroundJobRunRecord> CreatedRuns { get; } = [];

        public Task<IReadOnlyList<BackgroundJobDefinitionRecord>> ListDefinitionsAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<BackgroundJobDefinitionRecord>>([_definition]);

        public Task<PagedResult<BackgroundJobRunRecord>> ListRunsAsync(BackgroundJobRunQuery query, CancellationToken cancellationToken = default) =>
            Task.FromResult(new PagedResult<BackgroundJobRunRecord>
            {
                Items = [],
                TotalCount = string.Equals(query.Status, "Running", StringComparison.OrdinalIgnoreCase) ? RunningCount : 0,
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            });

        public Task<BackgroundJobRunRecord?> CreateRunAsync(BackgroundJobRunRecord run, CancellationToken cancellationToken = default)
        {
            run.Id = Guid.NewGuid();
            run.StartedOnUtc = DateTime.UtcNow;
            CreatedRuns.Add(run);
            return Task.FromResult<BackgroundJobRunRecord?>(run);
        }

        public Task<BackgroundJobRunRecord?> CompleteRunAsync(Guid runId, string status, string? errorMessage, CancellationToken cancellationToken = default) =>
            Task.FromResult<BackgroundJobRunRecord?>(null);

        public Task<BackgroundJobDefinitionRecord?> SetEnabledAsync(string jobName, bool isEnabled, Guid actorId, string? reason, CancellationToken cancellationToken = default)
        {
            _definition.IsEnabled = isEnabled;
            _definition.Status = isEnabled ? "Queued" : "Disabled";
            LastSetEnabledReason = reason;
            return Task.FromResult<BackgroundJobDefinitionRecord?>(_definition);
        }

        public Task UpdateHeartbeatAsync(string jobName, string status, string? message, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }
}
