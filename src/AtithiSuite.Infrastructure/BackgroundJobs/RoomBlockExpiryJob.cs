using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AtithiSuite.Infrastructure.BackgroundJobs;

public sealed class RoomBlockExpiryJobOptions
{
    public bool Enabled { get; set; } = true;
    public int PollIntervalMinutes { get; set; } = 60;
    public string TimeZoneId { get; set; } = "India Standard Time";
}

public sealed class RoomBlockExpiryJob : IProductionReadinessBackgroundJob
{
    public const string Name = "RoomBlockExpiryJob";

    private readonly IBackgroundJobRepository _backgroundJobs;
    private readonly IRoomBlockRepository _roomBlocks;
    private readonly IOptions<RoomBlockExpiryJobOptions> _options;
    private readonly ILogger<RoomBlockExpiryJob> _logger;

    public RoomBlockExpiryJob(
        IBackgroundJobRepository backgroundJobs,
        IRoomBlockRepository roomBlocks,
        IOptions<RoomBlockExpiryJobOptions> options,
        ILogger<RoomBlockExpiryJob> logger)
    {
        _backgroundJobs = backgroundJobs;
        _roomBlocks = roomBlocks;
        _options = options;
        _logger = logger;
    }

    public string JobName => Name;

    public async Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        var businessDate = GetBusinessDate(_options.Value.TimeZoneId, DateTime.UtcNow);
        var expired = await _roomBlocks.ExpireDueBlocksAsync(businessDate, Guid.Empty, cancellationToken);
        await _backgroundJobs.UpdateHeartbeatAsync(JobName, "Healthy", $"Expired {expired} due room blocks for business date {businessDate:yyyy-MM-dd}.", cancellationToken);
        _logger.LogInformation("Room block expiry job expired {ExpiredCount} room blocks for business date {BusinessDate}", expired, businessDate);
    }

    public static DateOnly GetBusinessDate(string? timeZoneId, DateTime utcNow)
    {
        var timeZone = ResolveTimeZone(timeZoneId);
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utcNow, DateTimeKind.Utc), timeZone));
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
}

public sealed class RoomBlockExpiryWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IOptionsMonitor<RoomBlockExpiryJobOptions> _options;
    private readonly ILogger<RoomBlockExpiryWorker> _logger;

    public RoomBlockExpiryWorker(
        IServiceScopeFactory scopeFactory,
        IOptionsMonitor<RoomBlockExpiryJobOptions> options,
        ILogger<RoomBlockExpiryWorker> logger)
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
                await RunOnceAsync(stoppingToken);
            }

            await Task.Delay(GetPollInterval(options), stoppingToken);
        }
    }

    internal async Task RunOnceAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var job = scope.ServiceProvider.GetRequiredService<RoomBlockExpiryJob>();
        var backgroundJobs = scope.ServiceProvider.GetService<IBackgroundJobRepository>();
        BackgroundJobRunRecord? run = null;

        try
        {
            if (backgroundJobs is not null)
            {
                run = await backgroundJobs.CreateRunAsync(new BackgroundJobRunRecord
                {
                    JobName = RoomBlockExpiryJob.Name,
                    TriggerType = "Scheduled",
                    Status = "Running"
                }, cancellationToken);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Room block expiry run could not be recorded before execution");
        }

        try
        {
            await job.ExecuteAsync(cancellationToken);

            await CompleteRunQuietlyAsync(backgroundJobs, run, "Succeeded", null, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Room block expiry job failed");
            await CompleteRunQuietlyAsync(backgroundJobs, run, "Failed", ex.Message, cancellationToken);
        }
    }

    private static TimeSpan GetPollInterval(RoomBlockExpiryJobOptions options) =>
        TimeSpan.FromMinutes(Math.Clamp(options.PollIntervalMinutes, 5, 1440));

    private async Task CompleteRunQuietlyAsync(
        IBackgroundJobRepository? backgroundJobs,
        BackgroundJobRunRecord? run,
        string status,
        string? errorMessage,
        CancellationToken cancellationToken)
    {
        if (run is null || backgroundJobs is null)
        {
            return;
        }

        try
        {
            await backgroundJobs.CompleteRunAsync(run.Id, status, errorMessage, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Room block expiry run could not be marked {Status}", status);
        }
    }
}
