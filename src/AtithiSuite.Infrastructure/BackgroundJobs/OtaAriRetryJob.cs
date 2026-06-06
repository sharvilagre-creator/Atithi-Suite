using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace AtithiSuite.Infrastructure.BackgroundJobs;

public sealed class OtaAriRetryJob : IProductionReadinessBackgroundJob
{
    private readonly IBackgroundJobRepository _backgroundJobs;
    private readonly IOtaRepository _otaRepository;
    private readonly ILogger<OtaAriRetryJob> _logger;

    public OtaAriRetryJob(IBackgroundJobRepository backgroundJobs, IOtaRepository otaRepository, ILogger<OtaAriRetryJob> logger)
    {
        _backgroundJobs = backgroundJobs;
        _otaRepository = otaRepository;
        _logger = logger;
    }

    public string JobName => nameof(OtaAriRetryJob);

    public async Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        var failed = await _otaRepository.ListSyncQueueAsync(new OtaSyncQueueQuery
        {
            QueueStatus = "Failed",
            PageNumber = 1,
            PageSize = 100
        }, cancellationToken);

        var requeued = 0;
        foreach (var item in failed.Items.Where(item => item.AttemptCount < item.MaxAttempts))
        {
            var retried = await _otaRepository.RetrySyncQueueItemAsync(item.OtaSyncQueueId, Guid.Empty, cancellationToken);
            if (retried?.QueueStatus == "Pending")
            {
                requeued++;
            }
        }

        var message = $"OTA ARI retry job requeued {requeued} failed item(s).";
        await _backgroundJobs.UpdateHeartbeatAsync(JobName, "Healthy", message, cancellationToken);
        _logger.LogInformation("{JobName}: {Message}", JobName, message);
    }
}
