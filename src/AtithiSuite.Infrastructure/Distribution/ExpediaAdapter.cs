using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Infrastructure.Distribution;

public sealed class ExpediaAdapter : IOtaProviderAdapter
{
    private readonly ExpediaAuthHandler _authHandler;
    private readonly ExpediaAvailabilityRateClient _ariClient;
    private readonly ExpediaReservationClient _reservationClient;
    private readonly ExpediaReservationParser _reservationParser;

    public ExpediaAdapter(
        ExpediaAuthHandler authHandler,
        ExpediaAvailabilityRateClient ariClient,
        ExpediaReservationClient reservationClient,
        ExpediaReservationParser reservationParser)
    {
        _authHandler = authHandler;
        _ariClient = ariClient;
        _reservationClient = reservationClient;
        _reservationParser = reservationParser;
    }

    public string OtaCode => "EXPEDIA";

    public Task<OtaTestConnectionResult> TestConnectionAsync(OtaConnectionContext context, CancellationToken cancellationToken = default)
    {
        var check = _authHandler.Check(context);
        return Task.FromResult(check.Success
            ? new OtaTestConnectionResult
            {
                Success = true,
                Status = "Ready",
                Message = "Expedia connection metadata and credential references are configured.",
                ProviderCorrelationId = $"expedia-test-{Guid.NewGuid():N}"
            }
            : new OtaTestConnectionResult
            {
                Success = false,
                Status = check.Status,
                Message = check.ErrorMessage ?? "Expedia connection is not ready.",
                ErrorCode = check.ErrorCode
            });
    }

    public Task<OtaSyncResult> PushAvailabilityAsync(OtaAvailabilitySyncRequest request, CancellationToken cancellationToken = default) =>
        ValidateSync(request.Context) ?? _ariClient.PushAvailabilityAsync(request, cancellationToken);

    public Task<OtaSyncResult> PushRatesAsync(OtaRateSyncRequest request, CancellationToken cancellationToken = default) =>
        ValidateSync(request.Context) ?? _ariClient.PushRatesAsync(request, cancellationToken);

    public Task<OtaSyncResult> PushRestrictionsAsync(OtaRestrictionSyncRequest request, CancellationToken cancellationToken = default) =>
        ValidateSync(request.Context) ?? _ariClient.PushRestrictionsAsync(request, cancellationToken);

    public async Task<OtaReservationPullResult> PullReservationsAsync(OtaReservationPullRequest request, CancellationToken cancellationToken = default)
    {
        var check = _authHandler.Check(request.Context);
        if (!check.Success)
        {
            return new OtaReservationPullResult { Success = false, ErrorMessage = check.ErrorMessage };
        }

        var payloads = await _reservationClient.PullReservationPayloadsAsync(request.Context, request.ModifiedSinceUtc, cancellationToken);
        var parsed = payloads
            .Select(payload => _reservationParser.Parse(new OtaWebhookRequest
            {
                Context = request.Context,
                RawPayload = payload,
                Headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    ["X-Expedia-Event-Type"] = "Create"
                }
            }))
            .ToList();

        return new OtaReservationPullResult
        {
            Success = parsed.All(item => item.Success),
            ProviderCorrelationId = $"expedia-pull-{Guid.NewGuid():N}",
            RawPayloads = payloads,
            Reservations = parsed,
            ErrorMessage = parsed.Any(item => !item.Success) ? "One or more Expedia reservations could not be parsed." : null
        };
    }

    public Task<OtaWebhookParseResult> ParseWebhookAsync(OtaWebhookRequest request, CancellationToken cancellationToken = default) =>
        Task.FromResult(_reservationParser.Parse(request));

    public Task<OtaWebhookParseResult> ParseReservationModificationAsync(OtaWebhookRequest request, CancellationToken cancellationToken = default) =>
        ParseWebhookAsync(request, cancellationToken);

    public Task<OtaAcknowledgementResult> AcknowledgeModificationAsync(OtaModificationAcknowledgementRequest request, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaAcknowledgementResult
        {
            Success = true,
            Status = "Acknowledged",
            ProviderCorrelationId = $"expedia-ack-{Guid.NewGuid():N}"
        });

    private Task<OtaSyncResult>? ValidateSync(OtaConnectionContext context)
    {
        var check = _authHandler.Check(context);
        return check.Success
            ? null
            : Task.FromResult(new OtaSyncResult
            {
                Success = false,
                SyncStatus = "Failed",
                ProviderErrorCode = check.ErrorCode,
                ProviderErrorMessage = check.ErrorMessage
            });
    }
}
