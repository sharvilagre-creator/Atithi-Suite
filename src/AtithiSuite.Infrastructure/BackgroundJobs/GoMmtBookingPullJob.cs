using AtithiSuite.Core.Interfaces;
using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using Microsoft.Extensions.Logging;

namespace AtithiSuite.Infrastructure.BackgroundJobs;

public sealed class GoMmtBookingPullJob : IProductionReadinessBackgroundJob
{
    private const int ConnectionPageSize = 100;

    private readonly IBackgroundJobRepository _backgroundJobs;
    private readonly IOtaRepository _otaRepository;
    private readonly IGoMmtIntegrationService _goMmtService;
    private readonly ILogger<GoMmtBookingPullJob> _logger;

    public GoMmtBookingPullJob(
        IBackgroundJobRepository backgroundJobs,
        IOtaRepository otaRepository,
        IGoMmtIntegrationService goMmtService,
        ILogger<GoMmtBookingPullJob> logger)
    {
        _backgroundJobs = backgroundJobs;
        _otaRepository = otaRepository;
        _goMmtService = goMmtService;
        _logger = logger;
    }

    public string JobName => nameof(GoMmtBookingPullJob);

    public async Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var connections = await ListActiveGoMmtConnectionsAsync(_otaRepository, cancellationToken);

        var scanned = 0;
        var pulled = 0;
        var skipped = 0;
        foreach (var connection in connections)
        {
            scanned++;
            var settings = await _otaRepository.GetGoMmtSettingsAsync(connection.OtaConnectionId, cancellationToken);
            if (settings is null || !settings.BookingImportEnabled)
            {
                skipped++;
                continue;
            }

            var interval = Math.Clamp(settings.BookingPollingIntervalMinutes, 5, 60);
            var fromUtc = settings.LastSuccessfulImportOnUtc ?? now.AddMinutes(-interval);
            var result = await _goMmtService.PullBookingsAsync(
                connection.OtaConnectionId,
                new GoMmtBookingPullRequest
                {
                    FromUtc = fromUtc,
                    ToUtc = now,
                    IncludeCancellations = settings.CancellationImportEnabled,
                    IncludeModifications = settings.ModificationImportEnabled,
                    Reason = "Scheduled Go-MMT booking pull"
                },
                Guid.Empty,
                cancellationToken);

            if (result.Success)
            {
                pulled++;
            }
            else
            {
                skipped++;
                _logger.LogWarning("Go-MMT booking pull skipped for connection {ConnectionId}: {Message}", connection.OtaConnectionId, result.Message);
            }
        }

        var status = skipped == 0 ? "Healthy" : pulled > 0 ? "Degraded" : "WaitingForProvider";
        await HeartbeatAsync(_backgroundJobs, _logger, JobName, $"Go-MMT booking pull scanned {scanned} connection(s), pulled {pulled}, skipped {skipped}.", cancellationToken, status);
    }

    internal static async Task<IReadOnlyList<OtaHotelConnectionRecord>> ListActiveGoMmtConnectionsAsync(IOtaRepository otaRepository, CancellationToken cancellationToken)
    {
        var pageNumber = 1;
        var rows = new List<OtaHotelConnectionRecord>();

        while (true)
        {
            var page = await otaRepository.ListConnectionsAsync(new OtaConnectionQuery
            {
                Status = "Active",
                PageNumber = pageNumber,
                PageSize = ConnectionPageSize
            }, cancellationToken);

            rows.AddRange(page.Items.Where(item => item.ChannelCode.Equals("GO_MMT", StringComparison.OrdinalIgnoreCase)));

            if (page.Items.Count == 0 || pageNumber * ConnectionPageSize >= page.TotalCount)
            {
                break;
            }

            pageNumber++;
        }

        return rows;
    }

    internal static async Task HeartbeatAsync(
        IBackgroundJobRepository backgroundJobs,
        ILogger logger,
        string jobName,
        string message,
        CancellationToken cancellationToken,
        string status = "WaitingForProvider")
    {
        await backgroundJobs.UpdateHeartbeatAsync(jobName, status, message, cancellationToken);
        logger.LogInformation("{JobName}: {Message}", jobName, message);
    }
}

public sealed class GoMmtPaymentStatusSyncJob : IProductionReadinessBackgroundJob
{
    private readonly IBackgroundJobRepository _backgroundJobs;
    private readonly IOtaRepository _otaRepository;
    private readonly IGoMmtIntegrationService _goMmtService;
    private readonly ILogger<GoMmtPaymentStatusSyncJob> _logger;

    public GoMmtPaymentStatusSyncJob(
        IBackgroundJobRepository backgroundJobs,
        IOtaRepository otaRepository,
        IGoMmtIntegrationService goMmtService,
        ILogger<GoMmtPaymentStatusSyncJob> logger)
    {
        _backgroundJobs = backgroundJobs;
        _otaRepository = otaRepository;
        _goMmtService = goMmtService;
        _logger = logger;
    }

    public string JobName => nameof(GoMmtPaymentStatusSyncJob);

    public async Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        var (scanned, updated, skipped) = await PullPaymentsForConnectionsAsync(
            settings => settings.PaymentStatusImportEnabled,
            "Scheduled Go-MMT payment status sync",
            cancellationToken);

        var status = skipped == 0 ? "Healthy" : updated > 0 ? "Degraded" : "WaitingForProvider";
        await GoMmtBookingPullJob.HeartbeatAsync(_backgroundJobs, _logger, JobName, $"Go-MMT payment status sync scanned {scanned} connection(s), updated {updated}, skipped {skipped}.", cancellationToken, status);
    }

    internal async Task<(int Scanned, int Updated, int Skipped)> PullPaymentsForConnectionsAsync(
        Func<GoMmtConnectionSettingsRecord, bool> isEnabled,
        string reason,
        CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var connections = await GoMmtBookingPullJob.ListActiveGoMmtConnectionsAsync(_otaRepository, cancellationToken);

        var scanned = 0;
        var updated = 0;
        var skipped = 0;
        foreach (var connection in connections)
        {
            scanned++;
            var settings = await _otaRepository.GetGoMmtSettingsAsync(connection.OtaConnectionId, cancellationToken);
            if (settings is null || !isEnabled(settings))
            {
                skipped++;
                continue;
            }

            var fromDate = DateOnly.FromDateTime((settings.LastPaymentStatusPullOnUtc ?? now.AddDays(-1)).Date);
            var toDate = DateOnly.FromDateTime(now.Date);
            var result = await _goMmtService.PullPaymentsAsync(
                connection.OtaConnectionId,
                new GoMmtPaymentPullRequest { FromDate = fromDate, ToDate = toDate },
                Guid.Empty,
                cancellationToken);

            if (result.Success)
            {
                updated += Math.Max(1, (result.Data?.PaymentRecordsUpdated ?? 0) + (result.Data?.SettlementRecordsUpdated ?? 0));
            }
            else
            {
                skipped++;
                _logger.LogWarning("Go-MMT payment sync skipped for connection {ConnectionId}: {Message}. Reason: {Reason}", connection.OtaConnectionId, result.Message, reason);
            }
        }

        return (scanned, updated, skipped);
    }
}

public sealed class GoMmtSettlementSyncJob : IProductionReadinessBackgroundJob
{
    private readonly IBackgroundJobRepository _backgroundJobs;
    private readonly GoMmtPaymentStatusSyncJob _paymentSyncJob;
    private readonly ILogger<GoMmtSettlementSyncJob> _logger;

    public GoMmtSettlementSyncJob(
        IBackgroundJobRepository backgroundJobs,
        GoMmtPaymentStatusSyncJob paymentSyncJob,
        ILogger<GoMmtSettlementSyncJob> logger)
    {
        _backgroundJobs = backgroundJobs;
        _paymentSyncJob = paymentSyncJob;
        _logger = logger;
    }

    public string JobName => nameof(GoMmtSettlementSyncJob);

    public async Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        var (scanned, updated, skipped) = await _paymentSyncJob.PullPaymentsForConnectionsAsync(
            settings => settings.SettlementImportEnabled,
            "Scheduled Go-MMT settlement sync",
            cancellationToken);

        var status = skipped == 0 ? "Healthy" : updated > 0 ? "Degraded" : "WaitingForProvider";
        await GoMmtBookingPullJob.HeartbeatAsync(_backgroundJobs, _logger, JobName, $"Go-MMT settlement sync scanned {scanned} connection(s), updated {updated}, skipped {skipped}.", cancellationToken, status);
    }
}

public sealed class GoMmtInvoiceUploadRetryJob : IProductionReadinessBackgroundJob
{
    private readonly IBackgroundJobRepository _backgroundJobs;
    private readonly IOtaRepository _otaRepository;
    private readonly IGoMmtIntegrationService _goMmtService;
    private readonly ILogger<GoMmtInvoiceUploadRetryJob> _logger;

    public GoMmtInvoiceUploadRetryJob(
        IBackgroundJobRepository backgroundJobs,
        IOtaRepository otaRepository,
        IGoMmtIntegrationService goMmtService,
        ILogger<GoMmtInvoiceUploadRetryJob> logger)
    {
        _backgroundJobs = backgroundJobs;
        _otaRepository = otaRepository;
        _goMmtService = goMmtService;
        _logger = logger;
    }

    public string JobName => nameof(GoMmtInvoiceUploadRetryJob);

    public async Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        var connections = await GoMmtBookingPullJob.ListActiveGoMmtConnectionsAsync(_otaRepository, cancellationToken);

        var scanned = 0;
        var retried = 0;
        var skipped = 0;
        foreach (var connection in connections)
        {
            scanned++;
            var settings = await _otaRepository.GetGoMmtSettingsAsync(connection.OtaConnectionId, cancellationToken);
            if (settings is null || !settings.GstInvoiceUploadEnabled)
            {
                skipped++;
                continue;
            }

            foreach (var status in new[] { "Pending", "Failed" })
            {
                var page = await _goMmtService.ListInvoiceUploadsAsync(new OtaListQueryDto
                {
                    ConnectionId = connection.OtaConnectionId,
                    Status = status,
                    Page = 1,
                    PageSize = 50
                }, cancellationToken);

                foreach (var item in page.Items)
                {
                    var result = await _goMmtService.UploadInvoiceAsync(
                        item.InvoiceUploadRecordId,
                        new GoMmtInvoiceUploadRequest { Action = "Retry", Note = "Scheduled Go-MMT invoice retry." },
                        Guid.Empty,
                        cancellationToken);

                    if (result.Success)
                    {
                        retried++;
                    }
                    else
                    {
                        skipped++;
                        _logger.LogWarning("Go-MMT invoice retry failed for record {InvoiceUploadRecordId}: {Message}", item.InvoiceUploadRecordId, result.Message);
                    }
                }
            }
        }

        var jobStatus = skipped == 0 ? "Healthy" : retried > 0 ? "Degraded" : "WaitingForProvider";
        await GoMmtBookingPullJob.HeartbeatAsync(_backgroundJobs, _logger, JobName, $"Go-MMT invoice upload retry scanned {scanned} connection(s), retried {retried}, skipped {skipped}.", cancellationToken, jobStatus);
    }
}

public sealed class GoMmtReconciliationJob : IProductionReadinessBackgroundJob
{
    private readonly IBackgroundJobRepository _backgroundJobs;
    private readonly IOtaRepository _otaRepository;
    private readonly IOtaReconciliationService _reconciliationService;
    private readonly ILogger<GoMmtReconciliationJob> _logger;

    public GoMmtReconciliationJob(
        IBackgroundJobRepository backgroundJobs,
        IOtaRepository otaRepository,
        IOtaReconciliationService reconciliationService,
        ILogger<GoMmtReconciliationJob> logger)
    {
        _backgroundJobs = backgroundJobs;
        _otaRepository = otaRepository;
        _reconciliationService = reconciliationService;
        _logger = logger;
    }

    public string JobName => nameof(GoMmtReconciliationJob);

    public async Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        var connections = await GoMmtBookingPullJob.ListActiveGoMmtConnectionsAsync(_otaRepository, cancellationToken);

        var queued = 0;
        var skipped = 0;
        foreach (var connection in connections)
        {
            var settings = await _otaRepository.GetGoMmtSettingsAsync(connection.OtaConnectionId, cancellationToken);
            if (settings is null)
            {
                skipped++;
                continue;
            }

            var result = await _reconciliationService.CreateRunAsync(new OtaReconciliationRunRequest
            {
                HotelId = connection.HotelId,
                OtaConnectionId = connection.OtaConnectionId,
                RunType = "GoMmtOperational",
                FromDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1)),
                ToDate = DateOnly.FromDateTime(DateTime.UtcNow)
            }, Guid.Empty, cancellationToken);

            if (result.Success)
            {
                queued++;
            }
            else
            {
                skipped++;
                _logger.LogWarning("Go-MMT reconciliation run could not be created for connection {ConnectionId}: {Message}", connection.OtaConnectionId, result.Message);
            }
        }

        var status = skipped == 0 ? "Healthy" : queued > 0 ? "Degraded" : "WaitingForProvider";
        await GoMmtBookingPullJob.HeartbeatAsync(_backgroundJobs, _logger, JobName, $"Go-MMT reconciliation queued {queued} run(s), skipped {skipped}.", cancellationToken, status);
    }
}
