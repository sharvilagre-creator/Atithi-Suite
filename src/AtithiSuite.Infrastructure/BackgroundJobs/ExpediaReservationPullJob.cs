using System.Diagnostics;
using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace AtithiSuite.Infrastructure.BackgroundJobs;

public sealed class ExpediaReservationPullJob : IProductionReadinessBackgroundJob
{
    private const int PageSize = 200;
    // Operations rollback: disable Expedia reservation imports on the connection
    // before stopping this job so queued audit history remains readable.

    private readonly IBackgroundJobRepository _backgroundJobs;
    private readonly IOtaRepository _otaRepository;
    private readonly IExpediaIntegrationService _expediaIntegration;
    private readonly ILogger<ExpediaReservationPullJob> _logger;

    public ExpediaReservationPullJob(
        IBackgroundJobRepository backgroundJobs,
        IOtaRepository otaRepository,
        IExpediaIntegrationService expediaIntegration,
        ILogger<ExpediaReservationPullJob> logger)
    {
        _backgroundJobs = backgroundJobs;
        _otaRepository = otaRepository;
        _expediaIntegration = expediaIntegration;
        _logger = logger;
    }

    public string JobName => nameof(ExpediaReservationPullJob);

    public async Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        var connections = await LoadExpediaConnectionsAsync(cancellationToken);
        var polled = 0;
        var fetched = 0;
        var duplicates = 0;
        var needsReview = 0;
        var confirmations = 0;
        var errors = 0;
        var failedConnections = 0;

        foreach (var connection in connections.Where(item => item.IsReservationImportEnabled))
        {
            var toUtc = DateTime.UtcNow;
            var fromUtc = PollWindowStart(connection, toUtc);

            try
            {
                var response = await _expediaIntegration.PullReservationsAsync(
                    connection.OtaConnectionId,
                    new ExpediaReservationPullRequest
                    {
                        FromUtc = fromUtc,
                        ToUtc = toUtc,
                        IncludeDetails = true,
                        Reason = "Scheduled Expedia reservation pull"
                    },
                    Guid.Empty,
                    cancellationToken);

                polled++;
                var data = response.Data;
                if (!response.Success || data is null)
                {
                    failedConnections++;
                    errors++;
                    await RecordPollErrorAsync(connection, response.Message, cancellationToken);
                    continue;
                }

                fetched += data.FetchedCount;
                duplicates += data.DuplicateCount;
                needsReview += data.NeedsReviewCount;
                confirmations += data.ConfirmationRequiredCount;
                errors += data.ErrorCount;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                failedConnections++;
                errors++;
                await RecordPollErrorAsync(connection, ex.Message, cancellationToken);
                _logger.LogError(ex, "Expedia reservation pull failed for connection {ConnectionId}", connection.OtaConnectionId);
            }
        }

        stopwatch.Stop();
        var status = failedConnections == 0 && errors == 0 ? "Healthy" : "Degraded";
        var message = $"Polled {polled}/{connections.Count} Expedia connection(s) in {stopwatch.ElapsedMilliseconds} ms; fetched {fetched}, duplicates {duplicates}, NeedsReview {needsReview}, confirmations {confirmations}, errors {errors}.";
        await _backgroundJobs.UpdateHeartbeatAsync(JobName, status, message, cancellationToken);
        _logger.LogInformation("{JobName}: {Message}", JobName, message);
    }

    private async Task<IReadOnlyList<OtaHotelConnectionRecord>> LoadExpediaConnectionsAsync(CancellationToken cancellationToken)
    {
        var channels = await _otaRepository.ListChannelsAsync(cancellationToken);
        var expedia = channels.FirstOrDefault(item => item.ChannelCode.Equals("EXPEDIA", StringComparison.OrdinalIgnoreCase));
        if (expedia is null)
        {
            return Array.Empty<OtaHotelConnectionRecord>();
        }

        var result = await _otaRepository.ListConnectionsAsync(new OtaConnectionQuery
        {
            OtaChannelId = expedia.OtaChannelId,
            Status = "Active",
            PageNumber = 1,
            PageSize = PageSize
        }, cancellationToken);

        return result.Items;
    }

    private static DateTime PollWindowStart(OtaHotelConnectionRecord connection, DateTime toUtc)
    {
        var interval = TimeSpan.FromMinutes(Math.Clamp(connection.BookingPollingIntervalMinutes, 5, 60));
        var fromUtc = connection.LastSuccessfulImportOnUtc ?? toUtc.Subtract(interval);
        if (toUtc - fromUtc > TimeSpan.FromHours(24))
        {
            return toUtc.AddHours(-24);
        }

        return fromUtc >= toUtc ? toUtc.Subtract(interval) : fromUtc;
    }

    private async Task RecordPollErrorAsync(OtaHotelConnectionRecord connection, string? message, CancellationToken cancellationToken)
    {
        await _otaRepository.RecordErrorAsync(new RecordOtaErrorCommand
        {
            HotelId = connection.HotelId,
            OtaConnectionId = connection.OtaConnectionId,
            OtaChannelId = connection.OtaChannelId,
            ErrorSource = "ExpediaReservationPull",
            Severity = "Error",
            ErrorCode = "EXPEDIA_RESERVATION_PULL_FAILED",
            ErrorMessage = string.IsNullOrWhiteSpace(message) ? "Expedia reservation pull failed." : message
        }, cancellationToken);
    }
}
