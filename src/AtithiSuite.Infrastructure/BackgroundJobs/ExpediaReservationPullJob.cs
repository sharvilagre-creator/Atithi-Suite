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
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<ExpediaReservationPullJob> _logger;

    public ExpediaReservationPullJob(
        IBackgroundJobRepository backgroundJobs,
        IOtaRepository otaRepository,
        IExpediaIntegrationService expediaIntegration,
        ILogger<ExpediaReservationPullJob> logger,
        TimeProvider? timeProvider = null)
    {
        _backgroundJobs = backgroundJobs;
        _otaRepository = otaRepository;
        _expediaIntegration = expediaIntegration;
        _timeProvider = timeProvider ?? TimeProvider.System;
        _logger = logger;
    }

    public string JobName => nameof(ExpediaReservationPullJob);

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
            _logger.LogError(ex, "Expedia reservation pull job failed");
            throw;
        }
    }

    private async Task ExecuteCoreAsync(CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        var toUtc = _timeProvider.GetUtcNow().UtcDateTime;
        var connections = await LoadExpediaConnectionsAsync(cancellationToken);
        var eligibleConnections = connections.Where(item => item.IsReservationImportEnabled).ToList();
        var polled = 0;
        var fetched = 0;
        var duplicates = 0;
        var needsReview = 0;
        var confirmations = 0;
        var errors = 0;
        var failedConnections = 0;

        foreach (var connection in eligibleConnections)
        {
            var fromUtc = PollWindowStart(connection, toUtc);

            try
            {
                polled++;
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

                var data = response.Data;
                if (!response.Success || data is null)
                {
                    failedConnections++;
                    errors++;
                    await TryRecordPollErrorAsync(connection, response.Message, cancellationToken);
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
                await TryRecordPollErrorAsync(connection, ex.Message, cancellationToken);
                _logger.LogError(ex, "Expedia reservation pull failed for connection {ConnectionId}", connection.OtaConnectionId);
            }
        }

        stopwatch.Stop();
        var status = failedConnections == 0 && errors == 0 ? "Healthy" : "Degraded";
        var skippedDisabled = connections.Count - eligibleConnections.Count;
        var message = $"Polled {polled}/{eligibleConnections.Count} eligible Expedia connection(s) in {stopwatch.ElapsedMilliseconds} ms; skipped {skippedDisabled} disabled, fetched {fetched}, duplicates {duplicates}, NeedsReview {needsReview}, confirmations {confirmations}, errors {errors}.";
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

        var rows = new List<OtaHotelConnectionRecord>();
        var pageNumber = 1;

        while (true)
        {
            var result = await _otaRepository.ListConnectionsAsync(new OtaConnectionQuery
            {
                OtaChannelId = expedia.OtaChannelId,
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

    private async Task TryRecordPollErrorAsync(OtaHotelConnectionRecord connection, string? message, CancellationToken cancellationToken)
    {
        try
        {
            await RecordPollErrorAsync(connection, message, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Expedia reservation pull error recording failed for connection {ConnectionId}", connection.OtaConnectionId);
        }
    }
}
