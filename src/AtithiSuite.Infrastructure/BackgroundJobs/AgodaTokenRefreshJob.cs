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
        var connections = await LoadAgodaConnectionsAsync(cancellationToken);
        var checkedCount = 0;
        var refreshed = 0;
        var reused = 0;
        var failures = 0;

        foreach (var connection in connections)
        {
            var settings = await _otaRepository.GetAgodaSettingsAsync(connection.OtaConnectionId, cancellationToken);
            if (settings is null)
            {
                continue;
            }

            try
            {
                var status = await _authService.RefreshAsync(settings, forceRefresh: false, cancellationToken);
                checkedCount++;

                if (status.Status is "Failed" or "MissingCredentials" or "IpWhitelistRequired" or "ProviderClientNotConfigured")
                {
                    failures++;
                    await RecordTokenErrorAsync(connection, status.Status, status.LastError, cancellationToken);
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
                await RecordTokenErrorAsync(connection, "Failed", ex.Message, cancellationToken);
                _logger.LogError(ex, "Agoda token refresh failed for connection {ConnectionId}", connection.OtaConnectionId);
            }
        }

        var statusText = failures == 0 ? "Healthy" : "Degraded";
        var message = $"Checked {checkedCount}/{connections.Count} Agoda token(s); refreshed {refreshed}, reused {reused}, failures {failures}.";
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

        var result = await _otaRepository.ListConnectionsAsync(new OtaConnectionQuery
        {
            OtaChannelId = agoda.OtaChannelId,
            Status = "Active",
            PageNumber = 1,
            PageSize = PageSize
        }, cancellationToken);

        return result.Items;
    }

    private async Task RecordTokenErrorAsync(OtaHotelConnectionRecord connection, string status, string? message, CancellationToken cancellationToken)
    {
        await _otaRepository.RecordErrorAsync(new RecordOtaErrorCommand
        {
            HotelId = connection.HotelId,
            OtaConnectionId = connection.OtaConnectionId,
            OtaChannelId = connection.OtaChannelId,
            ErrorSource = "AgodaTokenRefresh",
            Severity = status.Equals("IpWhitelistRequired", StringComparison.OrdinalIgnoreCase) ? "Warning" : "Error",
            ErrorCode = status.Equals("IpWhitelistRequired", StringComparison.OrdinalIgnoreCase)
                ? "AGODA_IP_WHITELIST_REQUIRED"
                : status.Equals("ProviderClientNotConfigured", StringComparison.OrdinalIgnoreCase)
                    ? "AGODA_PROVIDER_CLIENT_NOT_CONFIGURED"
                : "AGODA_TOKEN_REFRESH_FAILED",
            ErrorMessage = string.IsNullOrWhiteSpace(message) ? "Agoda token refresh failed." : message
        }, cancellationToken);
    }
}
