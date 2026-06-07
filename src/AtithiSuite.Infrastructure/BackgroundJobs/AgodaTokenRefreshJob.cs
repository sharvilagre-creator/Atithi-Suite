using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Distribution;
using Microsoft.Extensions.Logging;

namespace AtithiSuite.Infrastructure.BackgroundJobs;

public sealed class AgodaTokenRefreshJob : IProductionReadinessBackgroundJob
{
    private const int PageSize = 200;

    private readonly IBackgroundJobRepository _backgroundJobs;
    private readonly IOtaRepository _otaRepository;
    private readonly IAgodaAuthService _authService;
    private readonly ILogger<AgodaTokenRefreshJob> _logger;

    public AgodaTokenRefreshJob(
        IBackgroundJobRepository backgroundJobs,
        IOtaRepository otaRepository,
        IAgodaAuthService authService,
        ILogger<AgodaTokenRefreshJob> logger)
    {
        _backgroundJobs = backgroundJobs;
        _otaRepository = otaRepository;
        _authService = authService;
        _logger = logger;
    }

    public string JobName => nameof(AgodaTokenRefreshJob);

    public async Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await ExecuteCoreAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            await _backgroundJobs.UpdateHeartbeatAsync(JobName, "Unhealthy", ex.Message, cancellationToken);
            _logger.LogError(ex, "Agoda token refresh job failed");
            throw;
        }
    }

    private async Task ExecuteCoreAsync(CancellationToken cancellationToken)
    {
        var connections = await LoadAgodaConnectionsAsync(cancellationToken);
        var eligibleConnections = connections.Where(HasProviderTrafficEnabled).ToList();
        var skipped = connections.Count - eligibleConnections.Count;
        var checkedCount = 0;
        var refreshed = 0;
        var reused = 0;
        var failures = 0;

        foreach (var connection in eligibleConnections)
        {
            var settings = await _otaRepository.GetAgodaSettingsAsync(connection.OtaConnectionId, cancellationToken);
            if (settings is null)
            {
                skipped++;
                continue;
            }

            try
            {
                checkedCount++;
                var status = await _authService.RefreshAsync(settings, forceRefresh: false, cancellationToken);

                if (status.Status is "Failed" or "MissingCredentials" or "IpWhitelistRequired" or "ProviderClientNotConfigured")
                {
                    failures++;
                    await TryRecordTokenErrorAsync(connection, status.Status, status.LastError, cancellationToken);
                    continue;
                }

                if (status.ReusedExistingToken)
                {
                    reused++;
                }
                else
                {
                    refreshed++;
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                failures++;
                await TryRecordTokenErrorAsync(connection, "Failed", ex.Message, cancellationToken);
                _logger.LogError(ex, "Agoda token refresh failed for connection {ConnectionId}", connection.OtaConnectionId);
            }
        }

        var statusText = failures == 0 ? "Healthy" : "Degraded";
        var message = $"Checked {checkedCount}/{eligibleConnections.Count} eligible Agoda token(s); skipped {skipped} no-provider-traffic/missing-settings, refreshed {refreshed}, reused {reused}, failures {failures}.";
        await _backgroundJobs.UpdateHeartbeatAsync(JobName, statusText, message, cancellationToken);
        _logger.LogInformation("{JobName}: {Message}", JobName, message);
    }

    private async Task<IReadOnlyList<OtaHotelConnectionRecord>> LoadAgodaConnectionsAsync(CancellationToken cancellationToken)
    {
        var channels = await _otaRepository.ListChannelsAsync(cancellationToken);
        var agoda = channels.FirstOrDefault(item => item.ChannelCode.Equals("AGODA", StringComparison.OrdinalIgnoreCase));
        if (agoda is null)
        {
            return Array.Empty<OtaHotelConnectionRecord>();
        }

        var rows = new List<OtaHotelConnectionRecord>();
        var pageNumber = 1;

        while (true)
        {
            var result = await _otaRepository.ListConnectionsAsync(new OtaConnectionQuery
            {
                OtaChannelId = agoda.OtaChannelId,
                Status = "Active",
                PageNumber = pageNumber,
                PageSize = PageSize
            }, cancellationToken);

            rows.AddRange(result.Items);
            if (result.Items.Count == 0 || pageNumber * PageSize >= result.TotalCount)
            {
                break;
            }

            pageNumber++;
        }

        return rows;
    }

    private async Task RecordTokenErrorAsync(OtaHotelConnectionRecord connection, string status, string? message, CancellationToken cancellationToken)
    {
        var errorCode = TokenErrorCode(status);
        var existing = await _otaRepository.ListErrorsAsync(new OtaErrorQuery
        {
            OtaConnectionId = connection.OtaConnectionId,
            ErrorSource = "AgodaTokenRefresh",
            ErrorCode = errorCode,
            IsResolved = false,
            PageNumber = 1,
            PageSize = 1
        }, cancellationToken);
        if (existing.TotalCount > 0)
        {
            return;
        }

        await _otaRepository.RecordErrorAsync(new RecordOtaErrorCommand
        {
            HotelId = connection.HotelId,
            OtaConnectionId = connection.OtaConnectionId,
            OtaChannelId = connection.OtaChannelId,
            ErrorSource = "AgodaTokenRefresh",
            Severity = status.Equals("IpWhitelistRequired", StringComparison.OrdinalIgnoreCase) ? "Warning" : "Error",
            ErrorCode = errorCode,
            ErrorMessage = string.IsNullOrWhiteSpace(message) ? "Agoda token refresh failed." : message
        }, cancellationToken);
    }

    private async Task TryRecordTokenErrorAsync(OtaHotelConnectionRecord connection, string status, string? message, CancellationToken cancellationToken)
    {
        try
        {
            await RecordTokenErrorAsync(connection, status, message, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Agoda token refresh error recording failed for connection {ConnectionId}", connection.OtaConnectionId);
        }
    }

    private static bool HasProviderTrafficEnabled(OtaHotelConnectionRecord connection) =>
        connection.IsAriSyncEnabled ||
        connection.IsReservationImportEnabled ||
        connection.AutoSyncAvailability ||
        connection.AutoSyncRates ||
        connection.AutoSyncRestrictions;

    private static string TokenErrorCode(string status) =>
        status.Equals("IpWhitelistRequired", StringComparison.OrdinalIgnoreCase)
            ? "AGODA_IP_WHITELIST_REQUIRED"
            : status.Equals("ProviderClientNotConfigured", StringComparison.OrdinalIgnoreCase)
                ? "AGODA_PROVIDER_CLIENT_NOT_CONFIGURED"
                : "AGODA_TOKEN_REFRESH_FAILED";
}
