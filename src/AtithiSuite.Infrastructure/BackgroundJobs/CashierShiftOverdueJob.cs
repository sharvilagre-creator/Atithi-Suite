using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AtithiSuite.Infrastructure.BackgroundJobs;

public sealed class CashierShiftOverdueJob : IProductionReadinessBackgroundJob
{
    private readonly IBackgroundJobRepository _backgroundJobs;
    private readonly IFinanceRepository _financeRepository;
    private readonly IOptions<CashierShiftOverdueJobOptions> _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<CashierShiftOverdueJob> _logger;

    public CashierShiftOverdueJob(
        IBackgroundJobRepository backgroundJobs,
        IFinanceRepository financeRepository,
        IOptions<CashierShiftOverdueJobOptions> options,
        TimeProvider timeProvider,
        ILogger<CashierShiftOverdueJob> logger)
    {
        _backgroundJobs = backgroundJobs;
        _financeRepository = financeRepository;
        _options = options;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public string JobName => nameof(CashierShiftOverdueJob);

    public async Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var batchSize = Math.Clamp(_options.Value.BatchSize, 1, 500);
            var reason = string.IsNullOrWhiteSpace(_options.Value.Reason)
                ? "Shift was not closed after planned end time."
                : _options.Value.Reason.Trim();
            var flagged = await _financeRepository.FlagOverdueCashierShiftsAsync(batchSize, _timeProvider.GetUtcNow().UtcDateTime, reason, cancellationToken);

            await _backgroundJobs.UpdateHeartbeatAsync(
                JobName,
                "Healthy",
                $"Flagged {flagged} overdue cashier shift(s).",
                cancellationToken);

            _logger.LogInformation("Cashier shift overdue job flagged {FlaggedCount} shift(s)", flagged);
        }
        catch (Exception ex)
        {
            await _backgroundJobs.UpdateHeartbeatAsync(JobName, "Unhealthy", ex.Message, cancellationToken);
            _logger.LogError(ex, "Cashier shift overdue job failed");
            throw;
        }
    }
}

public sealed class CashierShiftOverdueJobOptions
{
    public int BatchSize { get; set; } = 100;
    public string Reason { get; set; } = "Shift was not closed after planned end time.";
}
