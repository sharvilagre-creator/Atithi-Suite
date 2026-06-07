using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AtithiSuite.Infrastructure.Notifications;

public sealed class NotificationWorkerOptions
{
    public int BatchSize { get; set; } = 25;
    public int PollIntervalSeconds { get; set; } = 60;
    public int ProcessingTimeoutMinutes { get; set; } = 10;
}

public sealed class NotificationDispatchWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IOptionsMonitor<NotificationWorkerOptions> _options;
    private readonly ILogger<NotificationDispatchWorker> _logger;

    public NotificationDispatchWorker(
        IServiceScopeFactory scopeFactory,
        IOptionsMonitor<NotificationWorkerOptions> options,
        ILogger<NotificationDispatchWorker> logger)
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
            await DispatchOnceAsync(options, stoppingToken);

            var delaySeconds = Math.Clamp(options.PollIntervalSeconds, 10, 3600);
            await Task.Delay(TimeSpan.FromSeconds(delaySeconds), stoppingToken);
        }
    }

    internal async Task DispatchOnceAsync(NotificationWorkerOptions options, CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<INotificationRepository>();
        var backgroundJobs = scope.ServiceProvider.GetService<IBackgroundJobRepository>();
        var providers = scope.ServiceProvider.GetServices<INotificationProvider>().ToList();
        var timeProvider = scope.ServiceProvider.GetService<TimeProvider>() ?? TimeProvider.System;
        if (backgroundJobs is not null)
        {
            await backgroundJobs.UpdateHeartbeatAsync("NotificationDispatchJob", "Healthy", "Notification dispatch worker started a poll.", cancellationToken);
        }

        var run = await (backgroundJobs?.CreateRunAsync(new BackgroundJobRunRecord
        {
            JobName = "NotificationDispatchJob",
            TriggerType = "Scheduled",
            Status = "Running"
        }, cancellationToken) ?? Task.FromResult<BackgroundJobRunRecord?>(null));

        try
        {
            await NotificationDispatchProcessor.DispatchDueAsync(
                repository,
                providers,
                options,
                timeProvider,
                _logger,
                cancellationToken);

            if (run is not null && backgroundJobs is not null)
            {
                await backgroundJobs.CompleteRunAsync(run.Id, "Succeeded", null, cancellationToken);
                await backgroundJobs.UpdateHeartbeatAsync("NotificationDispatchJob", "Healthy", "Notification dispatch worker completed a poll.", cancellationToken);
            }
        }
        catch (Exception ex)
        {
            if (run is not null && backgroundJobs is not null)
            {
                await backgroundJobs.CompleteRunAsync(run.Id, "Failed", ex.Message, cancellationToken);
                await backgroundJobs.UpdateHeartbeatAsync("NotificationDispatchJob", "Unhealthy", ex.Message, cancellationToken);
            }

            throw;
        }
    }
}
