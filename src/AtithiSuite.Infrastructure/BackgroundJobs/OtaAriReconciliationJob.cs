using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace AtithiSuite.Infrastructure.BackgroundJobs;

public sealed class OtaAriReconciliationJob : IProductionReadinessBackgroundJob
{
    private readonly IBackgroundJobRepository _backgroundJobs;
    private readonly IOtaRepository _otaRepository;
    private readonly ILogger<OtaAriReconciliationJob> _logger;

    public OtaAriReconciliationJob(IBackgroundJobRepository backgroundJobs, IOtaRepository otaRepository, ILogger<OtaAriReconciliationJob> logger)
    {
        _backgroundJobs = backgroundJobs;
        _otaRepository = otaRepository;
        _logger = logger;
    }

    public string JobName => nameof(OtaAriReconciliationJob);

    public async Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        var connections = await _otaRepository.ListConnectionsAsync(new OtaConnectionQuery
        {
            Status = "Active",
            PageNumber = 1,
            PageSize = 100
        }, cancellationToken);

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var checkedRows = 0;
        foreach (var connection in connections.Items.Where(item => item.IsAriSyncEnabled))
        {
            var rows = await _otaRepository.ListAriMatrixRowsAsync(new OtaAriMatrixQuery
            {
                HotelId = connection.HotelId,
                OtaConnectionId = connection.OtaConnectionId,
                FromDate = today,
                ToDate = today.AddDays(30),
                MismatchOnly = true
            }, cancellationToken);

            checkedRows += rows.Count;
        }

        var message = $"OTA ARI reconciliation checked {checkedRows} mismatch row(s).";
        await _backgroundJobs.UpdateHeartbeatAsync(JobName, "Healthy", message, cancellationToken);
        _logger.LogInformation("{JobName}: {Message}", JobName, message);
    }
}
