using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AtithiSuite.Infrastructure.BackgroundJobs;

public sealed class AccountingPostingWorker : IProductionReadinessBackgroundJob
{
    private readonly IBackgroundJobRepository _backgroundJobs;
    private readonly IAccountingPostingService _postingService;
    private readonly IOptions<AccountingPostingWorkerOptions> _options;
    private readonly ILogger<AccountingPostingWorker> _logger;

    public AccountingPostingWorker(
        IBackgroundJobRepository backgroundJobs,
        IAccountingPostingService postingService,
        IOptions<AccountingPostingWorkerOptions> options,
        ILogger<AccountingPostingWorker> logger)
    {
        _backgroundJobs = backgroundJobs;
        _postingService = postingService;
        _options = options;
        _logger = logger;
    }

    public string JobName => nameof(AccountingPostingWorker);

    public async Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        if (!_options.Value.Enabled)
        {
            await _backgroundJobs.UpdateHeartbeatAsync(JobName, "Healthy", "Accounting posting worker is disabled by configuration.", cancellationToken);
            _logger.LogInformation("Accounting posting worker skipped because it is disabled");
            return;
        }

        try
        {
            var batchSize = Math.Clamp(_options.Value.BatchSize, 1, 250);
            var processed = await _postingService.ProcessPendingAsync(batchSize, JobName, cancellationToken);

            await _backgroundJobs.UpdateHeartbeatAsync(
                JobName,
                "Healthy",
                $"Processed {processed} accounting posting queue item(s).",
                cancellationToken);

            _logger.LogInformation("Accounting posting worker processed {ProcessedCount} queue item(s)", processed);
        }
        catch (Exception ex)
        {
            await _backgroundJobs.UpdateHeartbeatAsync(JobName, "Unhealthy", ex.Message, cancellationToken);
            _logger.LogError(ex, "Accounting posting worker failed");
            throw;
        }
    }
}

public sealed class AccountingPostingWorkerOptions
{
    public bool Enabled { get; set; } = true;
    public int BatchSize { get; set; } = 50;
}
