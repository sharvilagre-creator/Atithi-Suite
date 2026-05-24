using AtithiSuite.Application.Services;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AtithiSuite.Infrastructure.BackgroundJobs;

public sealed class BackgroundJobSchedulerOptions
{
    public bool Enabled { get; set; } = true;
    public int PollIntervalSeconds { get; set; } = 30;
    public Dictionary<string, BackgroundJobScheduleOptions> Jobs { get; } = new(StringComparer.OrdinalIgnoreCase);
}

public sealed class BackgroundJobScheduleOptions
{
    public bool Enabled { get; set; }
    public int? IntervalSeconds { get; set; }
    public int? IntervalMinutes { get; set; }
    public string? Cron { get; set; }
}

public sealed class BackgroundJobSchedulerWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IOptionsMonitor<BackgroundJobSchedulerOptions> _options;
    private readonly ILogger<BackgroundJobSchedulerWorker> _logger;
    private readonly Dictionary<string, DateTime> _lastRunUtc = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, DateTime> _lastUnsupportedCronHeartbeatUtc = new(StringComparer.OrdinalIgnoreCase);

    public BackgroundJobSchedulerWorker(
        IServiceScopeFactory scopeFactory,
        IOptionsMonitor<BackgroundJobSchedulerOptions> options,
        ILogger<BackgroundJobSchedulerWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var options = _options.CurrentValue;
            if (options.Enabled)
            {
                await RunDueJobsAsync(options, DateTime.UtcNow, stoppingToken);
            }

            await Task.Delay(TimeSpan.FromSeconds(Math.Clamp(options.PollIntervalSeconds, 5, 3600)), stoppingToken);
        }
    }

    public async Task<IReadOnlyList<BackgroundJobRunRecord>> RunDueJobsAsync(
        BackgroundJobSchedulerOptions options,
        DateTime utcNow,
        CancellationToken cancellationToken = default)
    {
        var runs = new List<BackgroundJobRunRecord>();
        foreach (var (jobName, schedule) in options.Jobs.OrderBy(item => item.Key, StringComparer.OrdinalIgnoreCase))
        {
            if (!schedule.Enabled)
            {
                continue;
            }

            var interval = GetInterval(schedule);
            if (interval is null)
            {
                await RecordUnsupportedCronHeartbeatAsync(jobName, schedule, utcNow, cancellationToken);
                continue;
            }

            if (_lastRunUtc.TryGetValue(jobName, out var lastRunUtc) && utcNow - lastRunUtc < interval.Value)
            {
                continue;
            }

            _lastRunUtc[jobName] = utcNow;
            var run = await TryRunScheduledJobAsync(jobName, cancellationToken);
            if (run is not null)
            {
                runs.Add(run);
            }
        }

        return runs;
    }

    private async Task<BackgroundJobRunRecord?> TryRunScheduledJobAsync(string jobName, CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IBackgroundJobRepository>();
        var dispatcher = scope.ServiceProvider.GetRequiredService<IBackgroundJobExecutionDispatcher>();

        try
        {
            var definitions = await repository.ListDefinitionsAsync(cancellationToken);
            var definition = definitions.FirstOrDefault(item => item.JobName.Equals(jobName, StringComparison.OrdinalIgnoreCase));
            if (definition is null)
            {
                await repository.UpdateHeartbeatAsync(jobName, "Unknown", "Background job is configured but not present in the registry.", cancellationToken);
                return null;
            }

            if (!definition.IsEnabled)
            {
                await repository.UpdateHeartbeatAsync(jobName, "Degraded", "Background job is disabled in the registry.", cancellationToken);
                return null;
            }

            var runningRuns = await repository.ListRunsAsync(new BackgroundJobRunQuery
            {
                JobName = jobName,
                Status = "Running",
                PageNumber = 1,
                PageSize = 1
            }, cancellationToken);

            if (runningRuns.TotalCount > 0 && !definition.ConcurrencyPolicy.Equals("Queue", StringComparison.OrdinalIgnoreCase))
            {
                return await repository.CreateRunAsync(new BackgroundJobRunRecord
                {
                    JobName = jobName,
                    TriggerType = "Scheduled",
                    Status = "Skipped",
                    ErrorMessage = "Skipped because another run is already active."
                }, cancellationToken);
            }

            var run = await repository.CreateRunAsync(new BackgroundJobRunRecord
            {
                JobName = jobName,
                TriggerType = "Scheduled",
                Status = "Running"
            }, cancellationToken);

            return run is null ? null : await dispatcher.ExecuteAsync(run, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Scheduled background job {JobName} failed before execution could complete", jobName);
            try
            {
                await repository.UpdateHeartbeatAsync(jobName, "Unhealthy", ex.Message, cancellationToken);
            }
            catch (Exception heartbeatEx)
            {
                _logger.LogWarning(heartbeatEx, "Could not record failed scheduler heartbeat for {JobName}", jobName);
            }

            return null;
        }
    }

    private async Task RecordUnsupportedCronHeartbeatAsync(
        string jobName,
        BackgroundJobScheduleOptions schedule,
        DateTime utcNow,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(schedule.Cron))
        {
            return;
        }

        if (_lastUnsupportedCronHeartbeatUtc.TryGetValue(jobName, out var lastHeartbeatUtc) &&
            utcNow - lastHeartbeatUtc < TimeSpan.FromHours(1))
        {
            return;
        }

        using var scope = _scopeFactory.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IBackgroundJobRepository>();
        await repository.UpdateHeartbeatAsync(jobName, "Degraded", $"Cron schedule '{schedule.Cron}' is configured; interval scheduler is waiting for cron execution support.", cancellationToken);
        _lastUnsupportedCronHeartbeatUtc[jobName] = utcNow;
    }

    private static TimeSpan? GetInterval(BackgroundJobScheduleOptions schedule)
    {
        if (schedule.IntervalSeconds is > 0)
        {
            return TimeSpan.FromSeconds(Math.Clamp(schedule.IntervalSeconds.Value, 5, 86400));
        }

        if (schedule.IntervalMinutes is > 0)
        {
            return TimeSpan.FromMinutes(Math.Clamp(schedule.IntervalMinutes.Value, 1, 1440));
        }

        return null;
    }
}
