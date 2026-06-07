using System.Diagnostics;
using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace AtithiSuite.Infrastructure.BackgroundJobs;

public sealed class AgodaBookingPollJob : IProductionReadinessBackgroundJob
{
    private const int PageSize = 200;

    private readonly IBackgroundJobRepository _backgroundJobs;
    private readonly IOtaRepository _otaRepository;
    private readonly IAgodaIntegrationService _agodaIntegration;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<AgodaBookingPollJob> _logger;

    public AgodaBookingPollJob(
        IBackgroundJobRepository backgroundJobs,
        IOtaRepository otaRepository,
        IAgodaIntegrationService agodaIntegration,
        ILogger<AgodaBookingPollJob> logger,
        TimeProvider? timeProvider = null)
    {
        _backgroundJobs = backgroundJobs;
        _otaRepository = otaRepository;
        _agodaIntegration = agodaIntegration;
        _timeProvider = timeProvider ?? TimeProvider.System;
        _logger = logger;
    }

    public string JobName => nameof(AgodaBookingPollJob);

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
            _logger.LogError(ex, "Agoda booking poll job failed");
            throw;
        }
    }

    private async Task ExecuteCoreAsync(CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        var toUtc = _timeProvider.GetUtcNow().UtcDateTime;
        var connections = await LoadAgodaConnectionsAsync(cancellationToken);
        var eligibleConnections = connections.Where(item => item.IsReservationImportEnabled).ToList();
        var polled = 0;
        var fetched = 0;
        var duplicates = 0;
        var needsReview = 0;
        var errors = 0;
        var failedConnections = 0;

        foreach (var connection in eligibleConnections)
        {
            var fromUtc = PollWindowStart(connection, toUtc);

            try
            {
                polled++;
                var response = await _agodaIntegration.PullBookingsAsync(
                    connection.OtaConnectionId,
                    new AgodaBookingPullRequest
                    {
                        FromUtc = fromUtc,
                        ToUtc = toUtc,
                        IncludeDetails = true,
                        Reason = "Scheduled Agoda booking poll"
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
                _logger.LogError(ex, "Agoda booking poll failed for connection {ConnectionId}", connection.OtaConnectionId);
            }
        }

        stopwatch.Stop();
        var status = failedConnections == 0 && errors == 0 ? "Healthy" : "Degraded";
        var skippedDisabled = connections.Count - eligibleConnections.Count;
        var message = $"Polled {polled}/{eligibleConnections.Count} eligible Agoda connection(s) in {stopwatch.ElapsedMilliseconds} ms; skipped {skippedDisabled} disabled, fetched {fetched}, duplicates {duplicates}, NeedsReview {needsReview}, errors {errors}.";
        await _backgroundJobs.UpdateHeartbeatAsync(JobName, status, message, cancellationToken);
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
            ErrorSource = "AgodaBookingPoll",
            Severity = "Error",
            ErrorCode = "AGODA_BOOKING_POLL_FAILED",
            ErrorMessage = string.IsNullOrWhiteSpace(message) ? "Agoda booking poll failed." : message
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
            _logger.LogWarning(ex, "Agoda booking poll error recording failed for connection {ConnectionId}", connection.OtaConnectionId);
        }
    }
}
