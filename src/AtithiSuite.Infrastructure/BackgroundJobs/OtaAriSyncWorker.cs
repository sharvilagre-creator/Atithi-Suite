using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace AtithiSuite.Infrastructure.BackgroundJobs;

public sealed class OtaAriSyncWorker : IProductionReadinessBackgroundJob
{
    private readonly IBackgroundJobRepository _backgroundJobs;
    private readonly IOtaRepository _otaRepository;
    private readonly IOtaProviderFactory _providerFactory;
    private readonly IOtaAriModelBuilder _modelBuilder;
    private readonly IOtaAriValidationService _validationService;
    private readonly IOtaAriSyncStateService _syncStateService;
    private readonly IEnumerable<IOtaAriPayloadBuilder> _payloadBuilders;
    private readonly ILogger<OtaAriSyncWorker> _logger;

    public OtaAriSyncWorker(
        IBackgroundJobRepository backgroundJobs,
        IOtaRepository otaRepository,
        IOtaProviderFactory providerFactory,
        IOtaAriModelBuilder modelBuilder,
        IOtaAriValidationService validationService,
        IOtaAriSyncStateService syncStateService,
        IEnumerable<IOtaAriPayloadBuilder> payloadBuilders,
        ILogger<OtaAriSyncWorker> logger)
    {
        _backgroundJobs = backgroundJobs;
        _otaRepository = otaRepository;
        _providerFactory = providerFactory;
        _modelBuilder = modelBuilder;
        _validationService = validationService;
        _syncStateService = syncStateService;
        _payloadBuilders = payloadBuilders;
        _logger = logger;
    }

    public string JobName => nameof(OtaAriSyncWorker);

    public async Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        var claimed = await _otaRepository.ClaimDueSyncQueueAsync(new ClaimOtaSyncQueueCommand
        {
            BatchSize = 10,
            NowUtc = DateTime.UtcNow
        }, cancellationToken);

        var successes = 0;
        var failures = 0;
        foreach (var item in claimed)
        {
            try
            {
                await ProcessAsync(item, cancellationToken);
                successes++;
            }
            catch (Exception ex)
            {
                failures++;
                _logger.LogError(ex, "OTA ARI sync queue item {QueueId} failed.", item.OtaSyncQueueId);
                await _otaRepository.FailSyncQueueItemAsync(new FailOtaSyncQueueCommand
                {
                    OtaSyncQueueId = item.OtaSyncQueueId,
                    ErrorCode = "OTA_WORKER_EXCEPTION",
                    ErrorMessage = ex.Message,
                    Retryable = item.AttemptCount < item.MaxAttempts,
                    NowUtc = DateTime.UtcNow
                }, cancellationToken);

                await _otaRepository.RecordErrorAsync(new RecordOtaErrorCommand
                {
                    HotelId = item.HotelId,
                    OtaConnectionId = item.OtaConnectionId,
                    OtaChannelId = item.OtaChannelId,
                    ErrorSource = "Sync",
                    Severity = item.AttemptCount >= item.MaxAttempts ? "Critical" : "Error",
                    ErrorCode = "OTA_WORKER_EXCEPTION",
                    ErrorMessage = ex.Message,
                    RelatedEntityType = "OtaSyncQueue",
                    RelatedEntityId = item.OtaSyncQueueId
                }, cancellationToken);
            }
        }

        var status = failures == 0 ? "Healthy" : "Degraded";
        var message = $"OTA ARI sync worker processed {claimed.Count} queue item(s): {successes} succeeded, {failures} failed.";
        await _backgroundJobs.UpdateHeartbeatAsync(JobName, status, message, cancellationToken);
        _logger.LogInformation("{JobName}: {Message}", JobName, message);
    }

    private async Task ProcessAsync(OtaSyncQueueRecord item, CancellationToken cancellationToken)
    {
        var connection = await _otaRepository.GetConnectionAsync(item.OtaConnectionId, cancellationToken)
            ?? throw new InvalidOperationException("OTA connection was not found.");

        if (!_providerFactory.TryGetAdapter(connection.ChannelCode, out var adapter))
        {
            throw new InvalidOperationException($"No OTA adapter is registered for {connection.ChannelCode}.");
        }

        var context = new OtaConnectionContext
        {
            OtaConnectionId = connection.OtaConnectionId,
            HotelId = connection.HotelId,
            OtaChannelId = connection.OtaChannelId,
            OtaCode = connection.ChannelCode,
            ExternalHotelCode = connection.ExternalHotelCode,
            Environment = connection.Environment,
            CredentialReference = connection.CredentialReference,
            WebhookSecretReference = connection.WebhookSecretReference,
            CertificateReference = connection.CertificateReference,
            ProviderMode = connection.ProviderMode,
            ApiBaseUrl = connection.ApiBaseUrl,
            OAuthClientIdReference = connection.OAuthClientIdReference,
            OAuthClientSecretReference = connection.OAuthClientSecretReference,
            AccessTokenCacheKey = connection.AccessTokenCacheKey,
            AccessTokenExpiresOnUtc = connection.AccessTokenExpiresOnUtc,
            AgodaApiVersion = connection.AgodaApiVersion,
            WhitelistedIpNotes = connection.WhitelistedIpNotes
        };

        var update = await _modelBuilder.BuildAsync(connection, item, cancellationToken);
        var batches = SplitByMonth(update).ToList();
        var successCount = 0;
        var failureCount = 0;
        string? firstErrorCode = null;
        string? firstErrorMessage = null;
        string? lastCorrelationId = null;
        var isExpedia = IsExpedia(connection);
        var isGoMmt = IsGoMmt(connection);

        foreach (var batch in batches)
        {
            var batchStarted = DateTime.UtcNow;
            var validationErrors = await _validationService.ValidateAsync(connection, batch, cancellationToken);
            if (validationErrors.Count > 0)
            {
                var validationErrorCode = isExpedia
                    ? "EXPEDIA_ARI_VALIDATION_FAILED"
                    : isGoMmt ? "GO_MMT_ARI_VALIDATION_FAILED" : "OTA_ARI_VALIDATION_FAILED";
                var validationErrorMessage = ValidationSummary(validationErrors);
                failureCount++;
                firstErrorCode ??= validationErrorCode;
                firstErrorMessage ??= validationErrorMessage;
                await _syncStateService.RecordFailureAsync(batch, validationErrorMessage, cancellationToken);
                await _otaRepository.RecordSyncLogAsync(new RecordOtaSyncLogCommand
                {
                    OtaSyncQueueId = item.OtaSyncQueueId,
                    OtaConnectionId = item.OtaConnectionId,
                    HotelId = item.HotelId,
                    OtaChannelId = item.OtaChannelId,
                    AttemptNumber = item.AttemptCount,
                    ProviderErrorCode = validationErrorCode,
                    ProviderErrorMessage = validationErrorMessage,
                    SyncStatus = "Failed",
                    StartedOnUtc = batchStarted,
                    CompletedOnUtc = DateTime.UtcNow,
                    DurationMs = 0
                }, cancellationToken);
                if (isExpedia || isGoMmt)
                {
                    _logger.LogWarning(
                        "{ProviderCode} ARI validation failed for queue {QueueId} sync type {SyncType}: {ErrorCodes}.",
                        connection.ChannelCode,
                        item.OtaSyncQueueId,
                        item.SyncType,
                        string.Join(",", validationErrors.Select(error => error.ErrorCode)));

                    await _otaRepository.RecordErrorAsync(new RecordOtaErrorCommand
                    {
                        HotelId = item.HotelId,
                        OtaConnectionId = item.OtaConnectionId,
                        OtaChannelId = item.OtaChannelId,
                        ErrorSource = "Sync",
                        Severity = "Error",
                        ErrorCode = validationErrorCode,
                        ErrorMessage = validationErrorMessage,
                        RelatedEntityType = "OtaSyncQueue",
                        RelatedEntityId = item.OtaSyncQueueId
                    }, cancellationToken);
                }
                continue;
            }

            var payload = BuildPayload(connection, batch, item);
            var result = await DispatchAsync(adapter, item, context, payload.RequestPayload, cancellationToken);
            var completed = DateTime.UtcNow;
            lastCorrelationId = result.ProviderCorrelationId ?? lastCorrelationId;

            await _otaRepository.RecordSyncLogAsync(new RecordOtaSyncLogCommand
            {
                OtaSyncQueueId = item.OtaSyncQueueId,
                SyncStatus = result.SyncStatus,
                OtaConnectionId = item.OtaConnectionId,
                HotelId = item.HotelId,
                OtaChannelId = item.OtaChannelId,
                AttemptNumber = item.AttemptCount,
                RequestPayload = result.RequestPayload,
                ResponsePayload = result.ResponsePayload,
                ProviderErrorCode = result.ProviderErrorCode,
                ProviderErrorMessage = result.ProviderErrorMessage,
                StartedOnUtc = batchStarted,
                CompletedOnUtc = completed,
                DurationMs = (int)Math.Max(0, (completed - batchStarted).TotalMilliseconds),
                CorrelationId = result.ProviderCorrelationId
            }, cancellationToken);

            if (isExpedia || isGoMmt)
            {
                _logger.LogInformation(
                    "{ProviderCode} ARI {SyncType} queue {QueueId} finished provider batch with status {SyncStatus}, correlation {ProviderCorrelationId}, latency {DurationMs}ms.",
                    connection.ChannelCode,
                    item.SyncType,
                    item.OtaSyncQueueId,
                    result.SyncStatus,
                    result.ProviderCorrelationId,
                    (int)Math.Max(0, (completed - batchStarted).TotalMilliseconds));
            }

            if (result.Success)
            {
                successCount++;
                if (IsPartialSuccess(result.SyncStatus))
                {
                    failureCount++;
                    firstErrorCode ??= result.ProviderErrorCode ?? (isExpedia ? "EXPEDIA_PARTIAL_SUCCESS" : isGoMmt ? "GO_MMT_ARI_PARTIAL_SUCCESS" : "OTA_PARTIAL_SUCCESS");
                    firstErrorMessage ??= result.ProviderErrorMessage ?? "OTA ARI sync completed with provider warnings.";
                    if (isGoMmt)
                    {
                        _logger.LogWarning(
                            "GO_MMT ARI queue {QueueId} returned partial success for {SyncType}; correlation {ProviderCorrelationId}; error {ErrorCode}.",
                            item.OtaSyncQueueId,
                            item.SyncType,
                            result.ProviderCorrelationId,
                            firstErrorCode);
                    }

                    await _syncStateService.RecordSuccessAsync(batch, payload.PayloadHash, cancellationToken);
                    continue;
                }

                await _syncStateService.RecordSuccessAsync(batch, payload.PayloadHash, cancellationToken);
                continue;
            }

            failureCount++;
            firstErrorCode ??= result.ProviderErrorCode ?? "OTA_PROVIDER_ERROR";
            firstErrorMessage ??= result.ProviderErrorMessage ?? "OTA provider sync failed.";
            await _syncStateService.RecordFailureAsync(batch, firstErrorMessage, cancellationToken);
        }

        if (failureCount == 0)
        {
            await _otaRepository.CompleteSyncQueueItemAsync(new CompleteOtaSyncQueueCommand
            {
                OtaSyncQueueId = item.OtaSyncQueueId,
                SyncStatus = "Success",
                ProviderCorrelationId = lastCorrelationId
            }, cancellationToken);
            if (isExpedia)
            {
                _logger.LogInformation(
                    "Expedia ARI queue {QueueId} completed successfully with {BatchCount} batch(es), correlation {ProviderCorrelationId}.",
                    item.OtaSyncQueueId,
                    batches.Count,
                    lastCorrelationId);
            }
            else if (isGoMmt)
            {
                _logger.LogInformation(
                    "GO_MMT ARI queue {QueueId} completed successfully with {BatchCount} batch(es), correlation {ProviderCorrelationId}.",
                    item.OtaSyncQueueId,
                    batches.Count,
                    lastCorrelationId);
            }
            return;
        }

        if (successCount > 0)
        {
            await _otaRepository.CompleteSyncQueueItemAsync(new CompleteOtaSyncQueueCommand
            {
                OtaSyncQueueId = item.OtaSyncQueueId,
                SyncStatus = "PartialSuccess",
                ProviderCorrelationId = lastCorrelationId
            }, cancellationToken);

            await _otaRepository.RecordErrorAsync(new RecordOtaErrorCommand
            {
                HotelId = item.HotelId,
                OtaConnectionId = item.OtaConnectionId,
                OtaChannelId = item.OtaChannelId,
                ErrorSource = "Sync",
                Severity = "Warning",
                ErrorCode = firstErrorCode,
                ErrorMessage = firstErrorMessage ?? "OTA ARI sync completed with partial success.",
                RelatedEntityType = "OtaSyncQueue",
                RelatedEntityId = item.OtaSyncQueueId
            }, cancellationToken);
            if (isExpedia)
            {
                _logger.LogWarning(
                    "Expedia ARI queue {QueueId} completed with partial success: {SuccessCount} succeeded, {FailureCount} failed or warned, correlation {ProviderCorrelationId}, error {ErrorCode}.",
                    item.OtaSyncQueueId,
                    successCount,
                    failureCount,
                    lastCorrelationId,
                    firstErrorCode);
            }
            else if (isGoMmt)
            {
                _logger.LogWarning(
                    "GO_MMT ARI queue {QueueId} completed with partial success: {SuccessCount} succeeded, {FailureCount} failed or warned, correlation {ProviderCorrelationId}, error {ErrorCode}.",
                    item.OtaSyncQueueId,
                    successCount,
                    failureCount,
                    lastCorrelationId,
                    firstErrorCode);
            }
            return;
        }

        await _otaRepository.FailSyncQueueItemAsync(new FailOtaSyncQueueCommand
        {
            OtaSyncQueueId = item.OtaSyncQueueId,
            ErrorCode = firstErrorCode ?? "OTA_PROVIDER_ERROR",
            ErrorMessage = firstErrorMessage ?? "OTA provider sync failed.",
            Retryable = item.AttemptCount < item.MaxAttempts && IsRetryableProviderError(connection, firstErrorCode),
            NowUtc = DateTime.UtcNow
        }, cancellationToken);

        if (item.AttemptCount >= item.MaxAttempts)
        {
            await _otaRepository.RecordErrorAsync(new RecordOtaErrorCommand
            {
                HotelId = item.HotelId,
                OtaConnectionId = item.OtaConnectionId,
                OtaChannelId = item.OtaChannelId,
                ErrorSource = "Sync",
                Severity = "Critical",
                ErrorCode = firstErrorCode,
                ErrorMessage = firstErrorMessage ?? "OTA provider retry attempts were exhausted.",
                RelatedEntityType = "OtaSyncQueue",
                RelatedEntityId = item.OtaSyncQueueId
            }, cancellationToken);
            if (isExpedia)
            {
                _logger.LogError(
                    "Expedia ARI queue {QueueId} exhausted retries after {AttemptCount}/{MaxAttempts}; error {ErrorCode}: {ErrorMessage}.",
                    item.OtaSyncQueueId,
                    item.AttemptCount,
                    item.MaxAttempts,
                    firstErrorCode,
                    firstErrorMessage);
            }
            else if (isGoMmt)
            {
                _logger.LogError(
                    "GO_MMT ARI queue {QueueId} exhausted retries after {AttemptCount}/{MaxAttempts}; error {ErrorCode}: {ErrorMessage}.",
                    item.OtaSyncQueueId,
                    item.AttemptCount,
                    item.MaxAttempts,
                    firstErrorCode,
                    firstErrorMessage);
            }
        }
    }

    private OtaProviderPayload BuildPayload(OtaHotelConnectionRecord connection, OtaAriUpdateRequest update, OtaSyncQueueRecord item)
    {
        var builder = _payloadBuilders.FirstOrDefault(candidate => candidate.ProviderCode.Equals(connection.ChannelCode, StringComparison.OrdinalIgnoreCase));
        if (builder is not null)
        {
            return builder.Build(update);
        }

        var payload = $$"""
        {"syncType":"{{item.SyncType}}","queueId":"{{item.OtaSyncQueueId}}","payloadHash":"{{item.PayloadHash}}"}
        """;
        return new OtaProviderPayload { RequestPayload = payload, PayloadHash = item.PayloadHash };
    }

    private static Task<OtaSyncResult> DispatchAsync(IOtaProviderAdapter adapter, OtaSyncQueueRecord item, OtaConnectionContext context, string payloadJson, CancellationToken cancellationToken)
    {
        if (item.SyncType.Equals("Availability", StringComparison.OrdinalIgnoreCase))
        {
            return adapter.PushAvailabilityAsync(BaseRequest<OtaAvailabilitySyncRequest>(item, context, payloadJson), cancellationToken);
        }

        if (item.SyncType.Equals("Rate", StringComparison.OrdinalIgnoreCase))
        {
            return adapter.PushRatesAsync(BaseRequest<OtaRateSyncRequest>(item, context, payloadJson), cancellationToken);
        }

        if (item.SyncType.Equals("Restriction", StringComparison.OrdinalIgnoreCase))
        {
            return adapter.PushRestrictionsAsync(BaseRequest<OtaRestrictionSyncRequest>(item, context, payloadJson), cancellationToken);
        }

        return adapter.PushAvailabilityAsync(BaseRequest<OtaAvailabilitySyncRequest>(item, context, payloadJson), cancellationToken);
    }

    private static T BaseRequest<T>(OtaSyncQueueRecord item, OtaConnectionContext context, string payloadJson)
        where T : OtaProviderRequest, new() =>
        new()
        {
            Context = context,
            FromDate = item.FromDate,
            ToDate = item.ToDate,
            RoomTypeId = item.RoomTypeId,
            RatePlanId = item.RatePlanId,
            PayloadJson = payloadJson
        };

    private static IEnumerable<OtaAriUpdateRequest> SplitByMonth(OtaAriUpdateRequest request)
    {
        var cursor = request.FromDate;
        while (cursor <= request.ToDate)
        {
            var endOfMonth = new DateOnly(cursor.Year, cursor.Month, DateTime.DaysInMonth(cursor.Year, cursor.Month));
            var sliceEnd = endOfMonth < request.ToDate ? endOfMonth : request.ToDate;
            var batch = new OtaAriUpdateRequest
            {
                HotelId = request.HotelId,
                OtaConnectionId = request.OtaConnectionId,
                OtaChannelId = request.OtaChannelId,
                ExternalHotelCode = request.ExternalHotelCode,
                CurrencyCode = request.CurrencyCode,
                SyncType = request.SyncType,
                ProviderMode = request.ProviderMode,
                AriBatchSizeLimitBytes = request.AriBatchSizeLimitBytes,
                FromDate = cursor,
                ToDate = sliceEnd
            };

            foreach (var room in request.Rooms)
            {
                var dates = room.Dates.Where(date => date.Date >= cursor && date.Date <= sliceEnd).ToList();
                if (dates.Count == 0)
                {
                    continue;
                }

                batch.Rooms.Add(new OtaAriRoomUpdate
                {
                    RoomTypeId = room.RoomTypeId,
                    ExternalRoomTypeCode = room.ExternalRoomTypeCode,
                    ExternalProductCode = room.ExternalProductCode,
                    ExternalProductName = room.ExternalProductName,
                    Dates = dates
                });
            }

            yield return batch;
            cursor = sliceEnd.AddDays(1);
        }
    }

    private static bool IsExpedia(OtaHotelConnectionRecord connection) =>
        connection.ChannelCode.Equals("EXPEDIA", StringComparison.OrdinalIgnoreCase);

    private static bool IsGoMmt(OtaHotelConnectionRecord connection) =>
        connection.ChannelCode.Equals("GO_MMT", StringComparison.OrdinalIgnoreCase);

    private static bool IsPartialSuccess(string? status) =>
        status?.Equals("PartialSuccess", StringComparison.OrdinalIgnoreCase) == true;

    private static bool IsRetryableProviderError(OtaHotelConnectionRecord connection, string? errorCode)
    {
        if (!IsGoMmt(connection))
        {
            return true;
        }

        if (string.IsNullOrWhiteSpace(errorCode))
        {
            return true;
        }

        return errorCode.Contains("TIMEOUT", StringComparison.OrdinalIgnoreCase) ||
               errorCode.Contains("HTTP_FAILED", StringComparison.OrdinalIgnoreCase) ||
               errorCode.Contains("PARTIAL", StringComparison.OrdinalIgnoreCase) ||
               errorCode.Contains("PROVIDER_ERROR", StringComparison.OrdinalIgnoreCase);
    }

    private static string ValidationSummary(IReadOnlyList<OtaAriValidationErrorRecord> validationErrors) =>
        string.Join("; ", validationErrors.Select(error => $"{error.ErrorCode}: {error.ErrorMessage}"));
}
