using AtithiSuite.Application.DTOs.SystemAdministration;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.BackgroundJobs;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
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
    public async Task Run_now_queues_without_executing_inside_http_request()
    {
        var repository = new CapturingBackgroundJobRepository();
        var service = new BackgroundJobAdminService(repository);
        var actorId = Guid.NewGuid();

        var run = await service.RunNowAsync("NotificationDispatchJob", actorId, new BackgroundJobActionRequest(), CancellationToken.None);

        Assert.Equal("Queued", repository.CreatedRuns.Single().Status);
        Assert.Equal("Queued", run.Status);
        Assert.Null(run.CompletedOnUtc);
    }

    [Fact]
    public async Task Run_now_queues_booking_hold_expiry_job_for_worker_execution()
    {
        var repository = new CapturingBackgroundJobRepository();
        repository.Definition.JobName = "BookingHoldExpiryJob";
        repository.Definition.DisplayName = "Booking Hold Expiry";
        var service = new BackgroundJobAdminService(repository);

        var run = await service.RunNowAsync("BookingHoldExpiryJob", Guid.NewGuid(), new BackgroundJobActionRequest(), CancellationToken.None);

        Assert.Equal("BookingHoldExpiryJob", run.JobName);
        Assert.Equal("Manual", run.TriggerType);
        Assert.Equal("Queued", run.Status);
        Assert.Single(repository.CreatedRuns);
    }

    [Fact]
    public async Task Run_now_queues_even_when_another_run_is_active()
    {
        var repository = new CapturingBackgroundJobRepository
        {
            RunningCount = 1
        };
        var service = new BackgroundJobAdminService(repository);

        var run = await service.RunNowAsync("NotificationDispatchJob", Guid.NewGuid(), new BackgroundJobActionRequest(), CancellationToken.None);

        Assert.Equal("Queued", run.Status);
        Assert.Single(repository.CreatedRuns);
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

    [Fact]
    public async Task List_jobs_surfaces_latest_heartbeat_metadata_for_dashboard()
    {
        var repository = new CapturingBackgroundJobRepository();
        repository.Definition.Status = "Degraded";
        repository.Definition.HeartbeatStatus = "Degraded";
        repository.Definition.HeartbeatMessage = "Provider queue is backing up.";
        repository.Definition.LastHeartbeatOnUtc = DateTime.UtcNow.AddMinutes(-2);
        repository.Definition.LastRunStatus = "Succeeded";
        var service = new BackgroundJobAdminService(repository);

        var job = Assert.Single(await service.ListJobsAsync(CancellationToken.None));

        Assert.Equal("Degraded", job.Status);
        Assert.Equal("Degraded", job.HeartbeatStatus);
        Assert.Equal("Provider queue is backing up.", job.HeartbeatMessage);
        Assert.NotNull(job.LastHeartbeatOnUtc);
        Assert.Equal("Succeeded", job.LastRunStatus);
    }

    [Fact]
    public async Task List_jobs_and_runs_mark_unspecified_database_timestamps_as_utc()
    {
        var repository = new CapturingBackgroundJobRepository();
        var lastRunOnUtc = new DateTime(2026, 6, 7, 9, 35, 0, DateTimeKind.Unspecified);
        var nextRunOnUtc = new DateTime(2026, 6, 7, 9, 36, 0, DateTimeKind.Unspecified);
        repository.Definition.LastRunOnUtc = lastRunOnUtc;
        repository.Definition.NextRunOnUtc = nextRunOnUtc;
        repository.Definition.LastHeartbeatOnUtc = lastRunOnUtc;
        repository.Runs.Add(new BackgroundJobRunRecord
        {
            Id = Guid.NewGuid(),
            JobName = "NotificationDispatchJob",
            TriggerType = "Scheduled",
            ScheduledForUtc = nextRunOnUtc,
            StartedOnUtc = lastRunOnUtc,
            CompletedOnUtc = lastRunOnUtc.AddSeconds(1),
            HeartbeatOnUtc = lastRunOnUtc,
            LeaseUntilUtc = lastRunOnUtc.AddMinutes(3),
            Status = "Succeeded"
        });
        var service = new BackgroundJobAdminService(repository);

        var job = Assert.Single(await service.ListJobsAsync(CancellationToken.None));
        var runs = await service.ListRunsAsync("NotificationDispatchJob", new BackgroundJobRunQueryDto(), CancellationToken.None);
        var run = Assert.Single(runs.Items);

        Assert.Equal(DateTimeKind.Utc, job.LastRunOnUtc?.Kind);
        Assert.Equal(DateTimeKind.Utc, job.NextRunOnUtc?.Kind);
        Assert.Equal(DateTimeKind.Utc, job.LastHeartbeatOnUtc?.Kind);
        Assert.Equal(lastRunOnUtc, DateTime.SpecifyKind(job.LastRunOnUtc!.Value, DateTimeKind.Unspecified));
        Assert.Equal(DateTimeKind.Utc, run.ScheduledForUtc?.Kind);
        Assert.Equal(DateTimeKind.Utc, run.StartedOnUtc.Kind);
        Assert.Equal(DateTimeKind.Utc, run.CompletedOnUtc?.Kind);
        Assert.Equal(DateTimeKind.Utc, run.HeartbeatOnUtc?.Kind);
        Assert.Equal(DateTimeKind.Utc, run.LeaseUntilUtc?.Kind);
    }

    [Fact]
    public async Task Execution_dispatcher_runs_matching_job_and_completes_run()
    {
        var repository = new CapturingBackgroundJobRepository();
        var job = new CapturingBackgroundJob("NotificationDispatchJob");
        var services = new ServiceCollection()
            .AddSingleton<IBackgroundJobRepository>(repository)
            .AddSingleton<IProductionReadinessBackgroundJob>(job)
            .AddSingleton<IOptionsMonitor<BackgroundJobSchedulerOptions>>(new FixedOptionsMonitor<BackgroundJobSchedulerOptions>(new BackgroundJobSchedulerOptions()))
            .BuildServiceProvider();
        var dispatcher = new BackgroundJobExecutionDispatcher(
            services.GetRequiredService<IServiceScopeFactory>(),
            services.GetRequiredService<IOptionsMonitor<BackgroundJobSchedulerOptions>>(),
            NullLogger<BackgroundJobExecutionDispatcher>.Instance);
        var run = new BackgroundJobRunRecord
        {
            Id = Guid.NewGuid(),
            JobName = "NotificationDispatchJob",
            Status = "Running",
            StartedOnUtc = DateTime.UtcNow
        };

        var completed = await dispatcher.ExecuteAsync(run, CancellationToken.None);

        Assert.True(job.WasExecuted);
        Assert.Equal("Succeeded", completed.Status);
        Assert.Contains(repository.CompletedRuns, item => item.RunId == run.Id && item.Status == "Succeeded");
    }

    [Fact]
    public async Task Execution_dispatcher_passes_run_context_to_contextual_job()
    {
        var repository = new CapturingBackgroundJobRepository();
        var job = new CapturingContextualBackgroundJob("ReportAggregationJob");
        var services = new ServiceCollection()
            .AddSingleton<IBackgroundJobRepository>(repository)
            .AddSingleton<IProductionReadinessBackgroundJob>(job)
            .AddSingleton<IOptionsMonitor<BackgroundJobSchedulerOptions>>(new FixedOptionsMonitor<BackgroundJobSchedulerOptions>(new BackgroundJobSchedulerOptions()))
            .BuildServiceProvider();
        var dispatcher = new BackgroundJobExecutionDispatcher(
            services.GetRequiredService<IServiceScopeFactory>(),
            services.GetRequiredService<IOptionsMonitor<BackgroundJobSchedulerOptions>>(),
            NullLogger<BackgroundJobExecutionDispatcher>.Instance);
        var scheduledForUtc = new DateTime(2026, 06, 08, 20, 30, 00, DateTimeKind.Utc);
        var run = new BackgroundJobRunRecord
        {
            Id = Guid.NewGuid(),
            JobName = "ReportAggregationJob",
            Status = "Running",
            ScheduledForUtc = scheduledForUtc,
            StartedOnUtc = scheduledForUtc.AddMinutes(1)
        };

        var completed = await dispatcher.ExecuteAsync(run, CancellationToken.None);

        Assert.True(job.WasContextExecuted);
        Assert.Equal(run.Id, job.RunId);
        Assert.Equal(scheduledForUtc, job.ScheduledForUtc);
        Assert.Equal("Succeeded", completed.Status);
    }

    [Fact]
    public async Task Scheduler_executes_due_interval_job_as_scheduled_run()
    {
        var repository = new CapturingBackgroundJobRepository();
        var dispatcher = new CompletingBackgroundJobExecutionDispatcher();
        var worker = CreateScheduler(repository, dispatcher);
        var options = new BackgroundJobSchedulerOptions();
        options.Jobs["NotificationDispatchJob"] = new BackgroundJobScheduleOptions { Enabled = true, IntervalSeconds = 60 };

        var runs = await worker.RunDueJobsAsync(options, DateTime.UtcNow, CancellationToken.None);

        Assert.Single(runs);
        Assert.Single(repository.CreatedRuns);
        Assert.Equal("Scheduled", repository.CreatedRuns[0].TriggerType);
        Assert.Equal("Running", repository.CreatedRuns[0].Status);
        Assert.Equal("Succeeded", runs[0].Status);
        Assert.Equal(repository.CreatedRuns[0].Id, dispatcher.LastRunId);
    }

    [Fact]
    public async Task Scheduler_records_skipped_run_when_skip_if_running_job_is_active()
    {
        var repository = new CapturingBackgroundJobRepository { RunningCount = 1 };
        var dispatcher = new CompletingBackgroundJobExecutionDispatcher();
        var worker = CreateScheduler(repository, dispatcher);
        var options = new BackgroundJobSchedulerOptions();
        options.Jobs["NotificationDispatchJob"] = new BackgroundJobScheduleOptions { Enabled = true, IntervalSeconds = 60 };

        var runs = await worker.RunDueJobsAsync(options, DateTime.UtcNow, CancellationToken.None);

        Assert.Single(runs);
        Assert.Single(repository.CreatedRuns);
        Assert.Equal("Skipped", runs[0].Status);
        Assert.Contains("already active", runs[0].ErrorMessage, StringComparison.OrdinalIgnoreCase);
        Assert.Null(dispatcher.LastRunId);
    }

    [Fact]
    public async Task Scheduler_enqueues_due_cron_job_as_scheduled_run()
    {
        var repository = new CapturingBackgroundJobRepository();
        var worker = CreateScheduler(repository, new CompletingBackgroundJobExecutionDispatcher());
        var options = new BackgroundJobSchedulerOptions();
        options.Jobs["NotificationDispatchJob"] = new BackgroundJobScheduleOptions { Enabled = true, Cron = "0 2 * * *", TimeZoneId = "India Standard Time" };

        var runs = await worker.RunDueJobsAsync(options, new DateTime(2026, 05, 25, 20, 30, 00, DateTimeKind.Utc), CancellationToken.None);

        Assert.Single(runs);
        Assert.Single(repository.CreatedRuns);
        Assert.Equal("Scheduled", repository.CreatedRuns[0].TriggerType);
        Assert.NotNull(repository.CreatedRuns[0].ScheduledForUtc);
        Assert.Equal("Succeeded", runs[0].Status);
    }

    [Fact]
    public async Task ReportAggregationJob_AggregatesDailyHotelStatisticsAndRecordsHeartbeat()
    {
        var backgroundJobs = new CapturingBackgroundJobRepository();
        var reports = new CapturingReportsDashboardRepository
        {
            AggregationResult = new ReportAggregationRunResult
            {
                AggregatedCount = 2,
                ProcessedCount = 2,
                ChangedCount = 1
            }
        };
        var job = CreateReportAggregationJob(backgroundJobs, reports, new DateTimeOffset(2026, 06, 07, 20, 00, 00, TimeSpan.Zero));

        await job.ExecuteAsync();

        Assert.Single(reports.AggregationCommands);
        var heartbeat = Assert.Single(backgroundJobs.Heartbeats);
        Assert.Equal("ReportAggregationJob", heartbeat.JobName);
        Assert.Equal("Healthy", heartbeat.Status);
        Assert.Contains("2 hotel", heartbeat.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("changed 1", heartbeat.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ReportAggregationJob_UsesConfiguredTimeZoneAndUtcBusinessWindow()
    {
        var backgroundJobs = new CapturingBackgroundJobRepository();
        var reports = new CapturingReportsDashboardRepository();
        var job = CreateReportAggregationJob(
            backgroundJobs,
            reports,
            new DateTimeOffset(2026, 06, 07, 20, 00, 00, TimeSpan.Zero),
            new ReportAggregationJobOptions { TimeZoneId = "Asia/Kolkata", BackfillDays = 1 });

        await job.ExecuteAsync();

        var command = Assert.Single(reports.AggregationCommands);
        Assert.Equal(new DateOnly(2026, 06, 07), command.BusinessDate);
        Assert.Equal(new DateTime(2026, 06, 06, 18, 30, 00, DateTimeKind.Utc), command.BusinessStartUtc);
        Assert.Equal(new DateTime(2026, 06, 07, 18, 30, 00, DateTimeKind.Utc), command.BusinessEndUtc);
    }

    [Fact]
    public async Task ReportAggregationJob_UsesScheduledRunDateForAggregationContext()
    {
        var backgroundJobs = new CapturingBackgroundJobRepository();
        var reports = new CapturingReportsDashboardRepository();
        var job = CreateReportAggregationJob(
            backgroundJobs,
            reports,
            new DateTimeOffset(2026, 06, 15, 12, 00, 00, TimeSpan.Zero),
            new ReportAggregationJobOptions { TimeZoneId = "India Standard Time", BackfillDays = 1 });
        var run = new BackgroundJobRunRecord
        {
            JobName = "ReportAggregationJob",
            ScheduledForUtc = new DateTime(2026, 06, 08, 20, 30, 00, DateTimeKind.Utc),
            StartedOnUtc = new DateTime(2026, 06, 15, 12, 00, 00, DateTimeKind.Utc)
        };

        await job.ExecuteAsync(run);

        var command = Assert.Single(reports.AggregationCommands);
        Assert.Equal(new DateOnly(2026, 06, 08), command.BusinessDate);
        Assert.Equal(new DateTime(2026, 06, 07, 18, 30, 00, DateTimeKind.Utc), command.BusinessStartUtc);
        Assert.Equal(new DateTime(2026, 06, 08, 18, 30, 00, DateTimeKind.Utc), command.BusinessEndUtc);
    }

    [Fact]
    public async Task ReportAggregationJob_BackfillsConfiguredBusinessDateRange()
    {
        var backgroundJobs = new CapturingBackgroundJobRepository();
        var reports = new CapturingReportsDashboardRepository();
        var job = CreateReportAggregationJob(
            backgroundJobs,
            reports,
            new DateTimeOffset(2026, 06, 15, 12, 00, 00, TimeSpan.Zero),
            new ReportAggregationJobOptions { TimeZoneId = "India Standard Time", BackfillDays = 3 });
        var run = new BackgroundJobRunRecord
        {
            JobName = "ReportAggregationJob",
            ScheduledForUtc = new DateTime(2026, 06, 08, 20, 30, 00, DateTimeKind.Utc),
            StartedOnUtc = new DateTime(2026, 06, 15, 12, 00, 00, DateTimeKind.Utc)
        };

        await job.ExecuteAsync(run);

        Assert.Equal(
            [new DateOnly(2026, 06, 06), new DateOnly(2026, 06, 07), new DateOnly(2026, 06, 08)],
            reports.AggregationCommands.Select(command => command.BusinessDate).ToArray());
        Assert.Contains("2026-06-06 through 2026-06-08", backgroundJobs.Heartbeats.Single().Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task DatabaseCleanupJob_RunsCleanupAndRecordsDeletedCount()
    {
        var backgroundJobs = new CapturingBackgroundJobRepository();
        var repository = new CapturingProductionReadinessRepository
        {
            CleanupResult = new DatabaseCleanupResult
            {
                ApiErrorLogsDeleted = 2,
                BackgroundJobRunsDeleted = 3,
                TotalDeleted = 5
            }
        };
        var options = Options.Create(new DatabaseCleanupJobOptions
        {
            ApiErrorRetentionDays = 45,
            BackgroundJobRunRetentionDays = 20,
            BatchSize = 250
        });
        var job = new DatabaseCleanupJob(
            backgroundJobs,
            repository,
            options,
            NullLogger<DatabaseCleanupJob>.Instance);

        await job.ExecuteAsync();

        Assert.NotNull(repository.LastCleanupCommand);
        Assert.Equal(45, repository.LastCleanupCommand.ApiErrorRetentionDays);
        Assert.Equal(20, repository.LastCleanupCommand.BackgroundJobRunRetentionDays);
        Assert.Equal(250, repository.LastCleanupCommand.BatchSize);
        var heartbeat = Assert.Single(backgroundJobs.Heartbeats);
        Assert.Equal("DatabaseCleanupJob", heartbeat.JobName);
        Assert.Equal("Healthy", heartbeat.Status);
        Assert.Contains("Deleted 5 expired operational record", heartbeat.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ApiErrors=2", heartbeat.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("JobRuns=3", heartbeat.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Appsettings_schedules_reminder_jobs_for_background_execution()
    {
        var appsettings = File.ReadAllText(ProductionReadinessTestPaths.Source("src", "AtithiSuite.API", "appsettings.json"));

        foreach (var jobName in new[] { "BookingHoldExpiryJob", "RoomBlockExpiryJob", "CheckInReminderJob", "CheckoutReminderJob", "PaymentReminderJob", "DailyManagerSummaryJob", "ReportAggregationJob", "DatabaseCleanupJob", "AgodaBookingPollJob", "AgodaTokenRefreshJob" })
        {
            Assert.Contains($"\"{jobName}\"", appsettings);
        }

        Assert.Contains("\"BookingHoldExpiryJob\": { \"Enabled\": true, \"IntervalMinutes\": 5", appsettings, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\"ReportAggregationJob\": { \"Enabled\": true, \"Cron\"", appsettings, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\"BackfillDays\": 3", appsettings, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\"DatabaseCleanupJob\": { \"Enabled\": true, \"Cron\"", appsettings, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\"DatabaseCleanup\"", appsettings, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\"ApiErrorRetentionDays\": 90", appsettings, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\"BatchSize\": 1000", appsettings, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\"AgodaBookingPollJob\": { \"Enabled\": false, \"IntervalMinutes\": 5", appsettings, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\"AgodaTokenRefreshJob\": { \"Enabled\": false, \"IntervalMinutes\": 15", appsettings, StringComparison.OrdinalIgnoreCase);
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
        public int StaleCount { get; set; }
        public string? LastSetEnabledReason { get; private set; }
        public List<BackgroundJobRunRecord> CreatedRuns { get; } = [];
        public List<(Guid RunId, string Status, string? ErrorMessage)> CompletedRuns { get; } = [];
        public List<BackgroundJobHeartbeatCommand> HeartbeatCommands { get; } = [];
        public BackgroundJobStaleRunCommand? LastStaleRunCommand { get; private set; }
        public List<(string JobName, string Status, string? Message)> Heartbeats { get; } = [];
        public BackgroundJobDefinitionRecord Definition => _definition;
        public List<BackgroundJobRunRecord> Runs { get; } = [];

        public Task<IReadOnlyList<BackgroundJobDefinitionRecord>> ListDefinitionsAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<BackgroundJobDefinitionRecord>>([_definition]);

        public Task<PagedResult<BackgroundJobRunRecord>> ListRunsAsync(BackgroundJobRunQuery query, CancellationToken cancellationToken = default)
        {
            var runs = Runs
                .Where(item => item.JobName.Equals(query.JobName, StringComparison.OrdinalIgnoreCase))
                .Where(item => string.IsNullOrWhiteSpace(query.Status) || item.Status.Equals(query.Status, StringComparison.OrdinalIgnoreCase))
                .ToList();

            return Task.FromResult(new PagedResult<BackgroundJobRunRecord>
            {
                Items = runs,
                TotalCount = runs.Count > 0 ? runs.Count : string.Equals(query.Status, "Running", StringComparison.OrdinalIgnoreCase) ? RunningCount : 0,
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            });
        }

        public Task<BackgroundJobRunRecord?> CreateRunAsync(BackgroundJobRunRecord run, CancellationToken cancellationToken = default)
        {
            run.Id = Guid.NewGuid();
            run.StartedOnUtc = DateTime.UtcNow;
            CreatedRuns.Add(run);
            return Task.FromResult<BackgroundJobRunRecord?>(run);
        }

        public Task<BackgroundJobRunRecord?> EnqueueScheduledRunAsync(BackgroundJobScheduleRunCommand command, CancellationToken cancellationToken = default)
        {
            var run = new BackgroundJobRunRecord
            {
                Id = Guid.NewGuid(),
                JobName = command.JobName,
                TriggerType = "Scheduled",
                ScheduledForUtc = command.ScheduledForUtc,
                StartedOnUtc = command.UtcNow,
                Status = RunningCount > 0 && !_definition.ConcurrencyPolicy.Equals("Queue", StringComparison.OrdinalIgnoreCase) ? "Skipped" : "Queued",
                ErrorMessage = RunningCount > 0 && !_definition.ConcurrencyPolicy.Equals("Queue", StringComparison.OrdinalIgnoreCase)
                    ? "Skipped because another run is already active."
                    : null,
                CompletedOnUtc = RunningCount > 0 && !_definition.ConcurrencyPolicy.Equals("Queue", StringComparison.OrdinalIgnoreCase) ? command.UtcNow : null
            };
            CreatedRuns.Add(run);
            return Task.FromResult<BackgroundJobRunRecord?>(run);
        }

        public Task<BackgroundJobRunRecord?> ClaimNextQueuedRunAsync(BackgroundJobClaimCommand command, CancellationToken cancellationToken = default)
        {
            var run = CreatedRuns.FirstOrDefault(item => item.Status.Equals("Queued", StringComparison.OrdinalIgnoreCase));
            if (run is null)
            {
                return Task.FromResult<BackgroundJobRunRecord?>(null);
            }

            if (RunningCount > 0 && !_definition.ConcurrencyPolicy.Equals("Queue", StringComparison.OrdinalIgnoreCase))
            {
                run.Status = "Skipped";
                run.ErrorMessage = "Skipped because another run is already active.";
                run.CompletedOnUtc = command.UtcNow;
                return Task.FromResult<BackgroundJobRunRecord?>(run);
            }

            run.Status = "Running";
            run.StartedOnUtc = command.UtcNow;
            run.WorkerId = command.WorkerId;
            run.HeartbeatOnUtc = command.UtcNow;
            run.LeaseUntilUtc = command.UtcNow.AddSeconds(command.LeaseSeconds);
            return Task.FromResult<BackgroundJobRunRecord?>(run);
        }

        public Task<BackgroundJobRunRecord?> HeartbeatRunAsync(BackgroundJobHeartbeatCommand command, CancellationToken cancellationToken = default)
        {
            HeartbeatCommands.Add(command);
            var run = CreatedRuns.FirstOrDefault(item => item.Id == command.RunId);
            if (run is not null)
            {
                run.HeartbeatOnUtc = command.UtcNow;
                run.LeaseUntilUtc = command.UtcNow.AddSeconds(command.LeaseSeconds);
            }

            return Task.FromResult<BackgroundJobRunRecord?>(run);
        }

        public Task<int> MarkStaleRunningAsync(BackgroundJobStaleRunCommand command, CancellationToken cancellationToken = default)
        {
            LastStaleRunCommand = command;
            return Task.FromResult(StaleCount);
        }

        public Task<BackgroundJobRunRecord?> CompleteRunAsync(Guid runId, string status, string? errorMessage, CancellationToken cancellationToken = default)
        {
            CompletedRuns.Add((runId, status, errorMessage));
            var run = CreatedRuns.FirstOrDefault(item => item.Id == runId) ?? new BackgroundJobRunRecord { Id = runId };
            run.Status = status;
            run.ErrorMessage = errorMessage;
            run.CompletedOnUtc = DateTime.UtcNow;
            return Task.FromResult<BackgroundJobRunRecord?>(run);
        }

        public Task<BackgroundJobDefinitionRecord?> SetEnabledAsync(string jobName, bool isEnabled, Guid actorId, string? reason, CancellationToken cancellationToken = default)
        {
            _definition.IsEnabled = isEnabled;
            _definition.Status = isEnabled ? "Queued" : "Disabled";
            LastSetEnabledReason = reason;
            return Task.FromResult<BackgroundJobDefinitionRecord?>(_definition);
        }

        public Task UpdateHeartbeatAsync(string jobName, string status, string? message, CancellationToken cancellationToken = default)
        {
            Heartbeats.Add((jobName, status, message));
            return Task.CompletedTask;
        }
    }

    private sealed class CompletingBackgroundJobExecutionDispatcher : IBackgroundJobExecutionDispatcher
    {
        public Guid? LastRunId { get; private set; }

        public Task<BackgroundJobRunRecord> ExecuteAsync(BackgroundJobRunRecord run, CancellationToken cancellationToken = default)
        {
            LastRunId = run.Id;
            return Task.FromResult(new BackgroundJobRunRecord
            {
                Id = run.Id,
                JobName = run.JobName,
                TriggerType = run.TriggerType,
                TriggeredByUserId = run.TriggeredByUserId,
                ParentRunId = run.ParentRunId,
                StartedOnUtc = run.StartedOnUtc,
                Status = "Succeeded",
                CompletedOnUtc = DateTime.UtcNow
            });
        }
    }

    private sealed class CapturingBackgroundJob : IProductionReadinessBackgroundJob
    {
        public CapturingBackgroundJob(string jobName) => JobName = jobName;

        public string JobName { get; }
        public bool WasExecuted { get; private set; }

        public Task ExecuteAsync(CancellationToken cancellationToken = default)
        {
            WasExecuted = true;
            return Task.CompletedTask;
        }
    }

    private sealed class CapturingContextualBackgroundJob : IProductionReadinessBackgroundJobWithRunContext
    {
        public CapturingContextualBackgroundJob(string jobName) => JobName = jobName;

        public string JobName { get; }
        public bool WasContextExecuted { get; private set; }
        public Guid? RunId { get; private set; }
        public DateTime? ScheduledForUtc { get; private set; }

        public Task ExecuteAsync(CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("Contextual execution should receive the background job run.");

        public Task ExecuteAsync(BackgroundJobRunRecord run, CancellationToken cancellationToken = default)
        {
            WasContextExecuted = true;
            RunId = run.Id;
            ScheduledForUtc = run.ScheduledForUtc;
            return Task.CompletedTask;
        }
    }

    private sealed class CapturingReportsDashboardRepository : IReportsDashboardRepository
    {
        public ReportAggregationRunResult AggregationResult { get; init; } = new();
        public Func<ReportAggregationCommand, ReportAggregationRunResult>? AggregateHandler { get; init; }
        public List<ReportAggregationCommand> AggregationCommands { get; } = [];

        public Task<ReportAggregationRunResult> AggregateDailyHotelStatisticsAsync(ReportAggregationCommand command, CancellationToken cancellationToken = default)
        {
            AggregationCommands.Add(command);
            var result = AggregateHandler?.Invoke(command) ?? AggregationResult;
            if (result.BusinessDate != default)
            {
                return Task.FromResult(result);
            }

            return Task.FromResult(new ReportAggregationRunResult
            {
                BusinessDate = command.BusinessDate,
                AggregatedCount = result.AggregatedCount,
                ProcessedCount = result.ProcessedCount,
                ChangedCount = result.ChangedCount,
                InsertedCount = result.InsertedCount,
                UpdatedCount = result.UpdatedCount
            });
        }

        public Task<ManagementDashboardResult> GetManagementDashboardAsync(DashboardDateRangeCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<FrontDeskDashboardResult> GetFrontDeskDashboardAsync(FrontDeskDashboardCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<RevenueDashboardResult> GetRevenueDashboardAsync(DashboardDateRangeCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ReportsHousekeepingDashboardSummaryResult> GetHousekeepingSummaryAsync(FrontDeskDashboardCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<MaintenanceDashboardSummaryResult> GetMaintenanceSummaryAsync(FrontDeskDashboardCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<ReportDefinitionResult>> GetReportDefinitionsAsync(ReportDefinitionsCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ReportResult?> ExecuteReportAsync(ReportCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ReportExportResult?> CreateExportAsync(ReportExportCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    private sealed class CapturingProductionReadinessRepository : IProductionReadinessRepository
    {
        public DatabaseCleanupResult CleanupResult { get; init; } = new();
        public DatabaseCleanupCommand? LastCleanupCommand { get; private set; }

        public Task<DatabaseCleanupResult> RunDatabaseCleanupAsync(DatabaseCleanupCommand command, CancellationToken cancellationToken = default)
        {
            LastCleanupCommand = command;
            return Task.FromResult(CleanupResult);
        }

        public Task<Guid> InsertApiErrorLogAsync(ApiErrorLogRecord record, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<PagedResult<ApiErrorLogRecord>> ListApiErrorLogsAsync(ApiErrorLogQuery query, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ApiErrorLogRecord?> GetApiErrorLogAsync(Guid id, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<Guid> InsertSupportOperationAsync(SupportOperationLogRecord record, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<PagedResult<SupportOperationLogRecord>> ListSupportOperationsAsync(PagedQuery query, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IdempotencyRecord?> TryCreateIdempotencyRecordAsync(IdempotencyRecord record, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IdempotencyRecord?> GetIdempotencyRecordAsync(string scope, string idempotencyKey, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IdempotencyRecord?> CompleteIdempotencyRecordAsync(string scope, string idempotencyKey, string? responseJson, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IdempotencyRecord?> FailIdempotencyRecordAsync(string scope, string idempotencyKey, string? responseJson, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<PagedResult<FileAssetRecord>> ListFileAssetsAsync(FileAssetQuery query, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<FileAssetRecord?> GetFileAssetAsync(Guid id, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<ReadinessChecklistRunRecord>> ListReadinessChecklistRunsAsync(ReadinessChecklistRunQuery query, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<ReadinessChecklistItemRecord>> ListReadinessChecklistItemsAsync(Guid runId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ReadinessChecklistRunRecord?> CreateReadinessChecklistRunAsync(ReadinessChecklistCreateCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ReadinessChecklistItemRecord?> UpdateReadinessChecklistItemAsync(ReadinessChecklistItemUpdateCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ReadinessChecklistRunRecord?> ApproveReadinessChecklistRunAsync(ReadinessChecklistApprovalCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    private static BackgroundJobSchedulerWorker CreateScheduler(
        IBackgroundJobRepository repository,
        IBackgroundJobExecutionDispatcher dispatcher)
    {
        var services = new ServiceCollection()
            .AddSingleton(repository)
            .AddSingleton(dispatcher)
            .BuildServiceProvider();

        return new BackgroundJobSchedulerWorker(
            services.GetRequiredService<IServiceScopeFactory>(),
            new FixedOptionsMonitor<BackgroundJobSchedulerOptions>(new BackgroundJobSchedulerOptions()),
            NullLogger<BackgroundJobSchedulerWorker>.Instance);
    }

    private static ReportAggregationJob CreateReportAggregationJob(
        CapturingBackgroundJobRepository backgroundJobs,
        CapturingReportsDashboardRepository reports,
        DateTimeOffset utcNow,
        ReportAggregationJobOptions? options = null) =>
        new(
            backgroundJobs,
            reports,
            Options.Create(options ?? new ReportAggregationJobOptions { TimeZoneId = "India Standard Time", BackfillDays = 1 }),
            new FixedTimeProvider(utcNow),
            NullLogger<ReportAggregationJob>.Instance);

    private sealed class FixedTimeProvider : TimeProvider
    {
        private readonly DateTimeOffset _utcNow;

        public FixedTimeProvider(DateTimeOffset utcNow) => _utcNow = utcNow;

        public override DateTimeOffset GetUtcNow() => _utcNow;
    }

    private sealed class FixedOptionsMonitor<T> : IOptionsMonitor<T>
    {
        public FixedOptionsMonitor(T value) => CurrentValue = value;
        public T CurrentValue { get; }
        public T Get(string? name) => CurrentValue;
        public IDisposable? OnChange(Action<T, string?> listener) => null;
    }
}
