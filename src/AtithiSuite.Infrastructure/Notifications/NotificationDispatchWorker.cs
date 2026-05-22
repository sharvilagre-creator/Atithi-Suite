using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AtithiSuite.Infrastructure.Notifications;

public sealed class NotificationWorkerOptions
{
    public bool DispatchEnabled { get; set; }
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
            if (options.DispatchEnabled)
            {
                await DispatchOnceAsync(options, stoppingToken);
            }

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
            var dueRows = await repository.ClaimDueQueueAsync(new NotificationClaimDueCommand
            {
                BatchSize = Math.Clamp(options.BatchSize, 1, 100),
                ProcessingTimeoutMinutes = Math.Clamp(options.ProcessingTimeoutMinutes, 1, 120),
                NowUtc = DateTime.UtcNow
            }, cancellationToken);

            foreach (var row in dueRows)
            {
                var provider = providers.FirstOrDefault(item => item.Channel.Equals(row.Channel, StringComparison.OrdinalIgnoreCase));
                if (provider is null)
                {
                    await repository.MarkFailedAsync(new NotificationMarkFailedCommand
                    {
                        QueueId = row.Id,
                        ProviderName = "Unsupported",
                        ErrorMessage = $"No provider is registered for channel {row.Channel}.",
                        RetryDelayMinutes = 60
                    }, cancellationToken);
                    continue;
                }

                try
                {
                    var result = await provider.SendAsync(new NotificationProviderMessage
                    {
                        QueueId = row.Id,
                        HotelId = row.HotelId,
                        Channel = row.Channel,
                        RecipientAddress = row.RecipientAddress,
                        RecipientName = row.RecipientName,
                        Subject = row.Subject,
                        Body = row.Body
                    }, cancellationToken);

                    if (result.Success)
                    {
                        await repository.MarkSentAsync(new NotificationMarkSentCommand
                        {
                            QueueId = row.Id,
                            ProviderName = result.ProviderName,
                            ProviderMessageId = result.ProviderMessageId,
                            SentOnUtc = DateTime.UtcNow
                        }, cancellationToken);
                    }
                    else
                    {
                        await repository.MarkFailedAsync(new NotificationMarkFailedCommand
                        {
                            QueueId = row.Id,
                            ProviderName = result.ProviderName,
                            ErrorMessage = result.ErrorMessage ?? "Provider rejected the notification.",
                            RetryDelayMinutes = RetryDelayMinutes(row.AttemptCount)
                        }, cancellationToken);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Notification queue item {QueueId} failed during dispatch", row.Id);
                    await repository.MarkFailedAsync(new NotificationMarkFailedCommand
                    {
                        QueueId = row.Id,
                        ProviderName = provider.ProviderName,
                        ErrorMessage = ex.Message,
                        RetryDelayMinutes = RetryDelayMinutes(row.AttemptCount)
                    }, cancellationToken);
                }
            }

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

    private static int RetryDelayMinutes(int attemptCount) =>
        attemptCount switch
        {
            <= 0 => 5,
            1 => 15,
            _ => 60
        };
}
