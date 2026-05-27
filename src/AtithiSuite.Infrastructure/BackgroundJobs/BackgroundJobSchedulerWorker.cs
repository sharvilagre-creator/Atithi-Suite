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
    public int MaxRunsPerPoll { get; set; } = 5;
    public int LeaseSeconds { get; set; } = 180;
    public int HeartbeatIntervalSeconds { get; set; } = 30;
    public int StaleRunTimeoutSeconds { get; set; } = 900;
    public Dictionary<string, BackgroundJobScheduleOptions> Jobs { get; } = new(StringComparer.OrdinalIgnoreCase);
}

public sealed class BackgroundJobScheduleOptions
{
    public bool Enabled { get; set; }
    public int? IntervalSeconds { get; set; }
    public int? IntervalMinutes { get; set; }
    public string? Cron { get; set; }
    public string? TimeZoneId { get; set; }
}

public sealed class BackgroundJobSchedulerWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IOptionsMonitor<BackgroundJobSchedulerOptions> _options;
    private readonly ILogger<BackgroundJobSchedulerWorker> _logger;
    private readonly Dictionary<string, DateTime> _lastCronWarningHeartbeatUtc = new(StringComparer.OrdinalIgnoreCase);
    private readonly string _workerId = $"{Environment.MachineName}:{Guid.NewGuid():N}";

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
                try
                {
                    await RunDueJobsAsync(options, DateTime.UtcNow, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Background job scheduler poll failed");
                }
            }

            await Task.Delay(TimeSpan.FromSeconds(Math.Clamp(options.PollIntervalSeconds, 5, 3600)), stoppingToken);
        }
    }

    public async Task<IReadOnlyList<BackgroundJobRunRecord>> RunDueJobsAsync(
        BackgroundJobSchedulerOptions options,
        DateTime utcNow,
        CancellationToken cancellationToken = default)
    {
        using var scope = _scopeFactory.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IBackgroundJobRepository>();
        var dispatcher = scope.ServiceProvider.GetRequiredService<IBackgroundJobExecutionDispatcher>();
        var runs = new List<BackgroundJobRunRecord>();

        await MarkStaleRunsAsync(repository, options, utcNow, cancellationToken);
        runs.AddRange(await EnqueueDueScheduledRunsAsync(repository, options, utcNow, cancellationToken));

        var maxRuns = Math.Clamp(options.MaxRunsPerPoll, 1, 50);
        for (var index = 0; index < maxRuns; index++)
        {
            BackgroundJobRunRecord? run;
            try
            {
                run = await repository.ClaimNextQueuedRunAsync(new BackgroundJobClaimCommand
                {
                    WorkerId = _workerId,
                    UtcNow = utcNow,
                    LeaseSeconds = Math.Clamp(options.LeaseSeconds, 30, 3600)
                }, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Could not claim queued background job run");
                break;
            }

            if (run is null)
            {
                break;
            }

            if (run.Status.Equals("Running", StringComparison.OrdinalIgnoreCase))
            {
                run = await dispatcher.ExecuteAsync(run, cancellationToken);
            }

            runs.Add(run);
        }

        return runs;
    }

    private async Task MarkStaleRunsAsync(
        IBackgroundJobRepository repository,
        BackgroundJobSchedulerOptions options,
        DateTime utcNow,
        CancellationToken cancellationToken)
    {
        try
        {
            var staleCount = await repository.MarkStaleRunningAsync(new BackgroundJobStaleRunCommand
            {
                UtcNow = utcNow,
                StaleAfterSeconds = Math.Clamp(options.StaleRunTimeoutSeconds, 60, 86400)
            }, cancellationToken);

            if (staleCount > 0)
            {
                _logger.LogWarning("Marked {StaleCount} stale background job run(s) as timed out", staleCount);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not mark stale background job runs");
        }
    }

    private async Task<IReadOnlyList<BackgroundJobRunRecord>> EnqueueDueScheduledRunsAsync(
        IBackgroundJobRepository repository,
        BackgroundJobSchedulerOptions options,
        DateTime utcNow,
        CancellationToken cancellationToken)
    {
        var runs = new List<BackgroundJobRunRecord>();
        foreach (var (jobName, schedule) in options.Jobs.OrderBy(item => item.Key, StringComparer.OrdinalIgnoreCase))
        {
            if (!schedule.Enabled)
            {
                continue;
            }

            try
            {
                var command = CreateScheduleCommand(jobName, schedule, utcNow);
                if (command is null)
                {
                    await RecordInvalidCronHeartbeatAsync(repository, jobName, schedule, utcNow, cancellationToken);
                    continue;
                }

                var run = await repository.EnqueueScheduledRunAsync(command, cancellationToken);
                if (run is not null && !run.Status.Equals("Queued", StringComparison.OrdinalIgnoreCase))
                {
                    runs.Add(run);
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Could not enqueue scheduled background job {JobName}", jobName);
                try
                {
                    await repository.UpdateHeartbeatAsync(jobName, "Unhealthy", ex.Message, cancellationToken);
                }
                catch (Exception heartbeatEx)
                {
                    _logger.LogWarning(heartbeatEx, "Could not record failed scheduler heartbeat for {JobName}", jobName);
                }
            }
        }

        return runs;
    }

    private static BackgroundJobScheduleRunCommand? CreateScheduleCommand(
        string jobName,
        BackgroundJobScheduleOptions schedule,
        DateTime utcNow)
    {
        if (!string.IsNullOrWhiteSpace(schedule.Cron))
        {
            if (!CronSchedule.TryParse(schedule.Cron, out var cron))
            {
                return null;
            }

            var timeZone = ResolveTimeZone(schedule.TimeZoneId);
            var scheduledForUtc = cron.GetOccurrenceUtc(utcNow, timeZone, searchForward: false);
            var nextRunOnUtc = cron.GetOccurrenceUtc(utcNow.AddMinutes(1), timeZone, searchForward: true);
            if (scheduledForUtc is null)
            {
                return null;
            }

            return new BackgroundJobScheduleRunCommand
            {
                JobName = jobName,
                UtcNow = utcNow,
                ScheduledForUtc = scheduledForUtc,
                NextRunOnUtc = nextRunOnUtc
            };
        }

        var interval = GetInterval(schedule);
        if (interval is null)
        {
            return null;
        }

        return new BackgroundJobScheduleRunCommand
        {
            JobName = jobName,
            UtcNow = utcNow,
            MinimumIntervalSeconds = (int)interval.Value.TotalSeconds,
            NextRunOnUtc = utcNow.Add(interval.Value)
        };
    }

    private async Task RecordInvalidCronHeartbeatAsync(
        IBackgroundJobRepository repository,
        string jobName,
        BackgroundJobScheduleOptions schedule,
        DateTime utcNow,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(schedule.Cron))
        {
            return;
        }

        if (_lastCronWarningHeartbeatUtc.TryGetValue(jobName, out var lastHeartbeatUtc) &&
            utcNow - lastHeartbeatUtc < TimeSpan.FromHours(1))
        {
            return;
        }

        await repository.UpdateHeartbeatAsync(jobName, "Degraded", $"Cron schedule '{schedule.Cron}' is invalid or could not be evaluated.", cancellationToken);
        _lastCronWarningHeartbeatUtc[jobName] = utcNow;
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

    private static TimeZoneInfo ResolveTimeZone(string? timeZoneId)
    {
        foreach (var candidate in CandidateTimeZoneIds(timeZoneId))
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(candidate);
            }
            catch (TimeZoneNotFoundException)
            {
            }
            catch (InvalidTimeZoneException)
            {
            }
        }

        return TimeZoneInfo.Utc;
    }

    private static IEnumerable<string> CandidateTimeZoneIds(string? timeZoneId)
    {
        if (!string.IsNullOrWhiteSpace(timeZoneId))
        {
            yield return timeZoneId.Trim();
        }

        yield return "India Standard Time";
        yield return "Asia/Kolkata";
        yield return "UTC";
    }

    private sealed class CronSchedule
    {
        private const int SearchWindowMinutes = 366 * 24 * 60;

        private readonly CronField _minutes;
        private readonly CronField _hours;
        private readonly CronField _daysOfMonth;
        private readonly CronField _months;
        private readonly CronField _daysOfWeek;

        private CronSchedule(CronField minutes, CronField hours, CronField daysOfMonth, CronField months, CronField daysOfWeek)
        {
            _minutes = minutes;
            _hours = hours;
            _daysOfMonth = daysOfMonth;
            _months = months;
            _daysOfWeek = daysOfWeek;
        }

        public static bool TryParse(string value, out CronSchedule schedule)
        {
            schedule = null!;
            var parts = value.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (parts.Length != 5)
            {
                return false;
            }

            if (!CronField.TryParse(parts[0], 0, 59, out var minutes) ||
                !CronField.TryParse(parts[1], 0, 23, out var hours) ||
                !CronField.TryParse(parts[2], 1, 31, out var daysOfMonth) ||
                !CronField.TryParse(parts[3], 1, 12, out var months) ||
                !CronField.TryParse(parts[4], 0, 7, out var daysOfWeek))
            {
                return false;
            }

            schedule = new CronSchedule(minutes, hours, daysOfMonth, months, daysOfWeek);
            return true;
        }

        public DateTime? GetOccurrenceUtc(DateTime utcNow, TimeZoneInfo timeZone, bool searchForward)
        {
            var local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utcNow, DateTimeKind.Utc), timeZone);
            local = new DateTime(local.Year, local.Month, local.Day, local.Hour, local.Minute, 0, DateTimeKind.Unspecified);

            for (var index = 0; index < SearchWindowMinutes; index++)
            {
                var candidate = searchForward ? local.AddMinutes(index) : local.AddMinutes(-index);
                if (Matches(candidate))
                {
                    return TimeZoneInfo.ConvertTimeToUtc(candidate, timeZone);
                }
            }

            return null;
        }

        private bool Matches(DateTime local)
        {
            var dayOfWeek = (int)local.DayOfWeek;
            return _minutes.Contains(local.Minute) &&
                _hours.Contains(local.Hour) &&
                _daysOfMonth.Contains(local.Day) &&
                _months.Contains(local.Month) &&
                (_daysOfWeek.Contains(dayOfWeek) || (dayOfWeek == 0 && _daysOfWeek.Contains(7)));
        }
    }

    private sealed class CronField
    {
        private readonly HashSet<int> _values;

        private CronField(HashSet<int> values) => _values = values;

        public bool Contains(int value) => _values.Contains(value);

        public static bool TryParse(string value, int min, int max, out CronField field)
        {
            field = null!;
            var values = new HashSet<int>();
            foreach (var part in value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (!AddPart(part, min, max, values))
                {
                    return false;
                }
            }

            if (values.Count == 0)
            {
                return false;
            }

            field = new CronField(values);
            return true;
        }

        private static bool AddPart(string part, int min, int max, HashSet<int> values)
        {
            var step = 1;
            var rangePart = part;
            var stepIndex = part.IndexOf('/', StringComparison.Ordinal);
            if (stepIndex >= 0)
            {
                rangePart = part[..stepIndex];
                if (!int.TryParse(part[(stepIndex + 1)..], out step) || step <= 0)
                {
                    return false;
                }
            }

            var start = min;
            var end = max;
            if (rangePart != "*")
            {
                var range = rangePart.Split('-', StringSplitOptions.TrimEntries);
                if (range.Length == 1)
                {
                    if (!int.TryParse(range[0], out start))
                    {
                        return false;
                    }

                    end = start;
                }
                else if (range.Length == 2)
                {
                    if (!int.TryParse(range[0], out start) || !int.TryParse(range[1], out end))
                    {
                        return false;
                    }
                }
                else
                {
                    return false;
                }
            }

            if (start < min || start > max || end < min || end > max || start > end)
            {
                return false;
            }

            for (var value = start; value <= end; value += step)
            {
                values.Add(value);
            }

            return true;
        }
    }
}
