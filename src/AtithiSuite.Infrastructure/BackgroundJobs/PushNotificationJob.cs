using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Notifications;
using Microsoft.Extensions.Logging;

namespace AtithiSuite.Infrastructure.BackgroundJobs;

public sealed class PushNotificationJob : IProductionReadinessBackgroundJob
{
    private readonly IBackgroundJobRepository _backgroundJobs;
    private readonly PushNotificationProcessor _processor;
    private readonly ILogger<PushNotificationJob> _logger;

    public PushNotificationJob(
        IBackgroundJobRepository backgroundJobs,
        PushNotificationProcessor processor,
        ILogger<PushNotificationJob> logger)
    {
        _backgroundJobs = backgroundJobs;
        _processor = processor;
        _logger = logger;
    }

    public string JobName => nameof(PushNotificationJob);

    public async Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var processed = await _processor.ProcessPendingAsync(cancellationToken);
            await _backgroundJobs.UpdateHeartbeatAsync(JobName, "Healthy", $"Processed {processed} push notification queue item(s).", cancellationToken);
            _logger.LogInformation("Push notification job processed {ProcessedCount} queue item(s)", processed);
        }
        catch (Exception ex)
        {
            await _backgroundJobs.UpdateHeartbeatAsync(JobName, "Unhealthy", ex.Message, cancellationToken);
            _logger.LogError(ex, "Push notification job failed");
            throw;
        }
    }
}
