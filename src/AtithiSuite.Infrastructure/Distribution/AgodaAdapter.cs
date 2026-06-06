using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Options;

namespace AtithiSuite.Infrastructure.Distribution;

public sealed class AgodaAdapter : IOtaProviderAdapter
{
    private readonly AgodaYcsClient _ycsClient;
    private readonly AgodaOtaDirectClient _otaDirectClient;
    private readonly AgodaBookingParser _bookingParser;
    private readonly AgodaCancellationParser _cancellationParser;
    private readonly AgodaOptions _options;

    public AgodaAdapter(
        AgodaYcsClient ycsClient,
        AgodaOtaDirectClient otaDirectClient,
        AgodaBookingParser bookingParser,
        AgodaCancellationParser cancellationParser,
        IOptions<AgodaOptions>? options = null)
    {
        _ycsClient = ycsClient;
        _otaDirectClient = otaDirectClient;
        _bookingParser = bookingParser;
        _cancellationParser = cancellationParser;
        _options = options?.Value ?? new AgodaOptions();
    }

    public string OtaCode => "AGODA";

    public Task<OtaTestConnectionResult> TestConnectionAsync(OtaConnectionContext context, CancellationToken cancellationToken = default)
    {
        var missing = new List<string>();
        if (string.IsNullOrWhiteSpace(context.ExternalHotelCode)) missing.Add("external hotel code");
        if (string.IsNullOrWhiteSpace(context.ProviderMode)) missing.Add("provider mode");
        if (string.IsNullOrWhiteSpace(context.OAuthClientIdReference)) missing.Add("OAuth client id reference");
        if (string.IsNullOrWhiteSpace(context.OAuthClientSecretReference)) missing.Add("OAuth client secret reference");
        if (context.Environment.Equals("Production", StringComparison.OrdinalIgnoreCase) && string.IsNullOrWhiteSpace(context.WhitelistedIpNotes)) missing.Add("IP whitelist notes");

        var mode = string.IsNullOrWhiteSpace(context.ProviderMode) ? "YCS" : context.ProviderMode;
        if (!mode.Equals("YCS", StringComparison.OrdinalIgnoreCase) && !mode.Equals("OTA_DIRECT", StringComparison.OrdinalIgnoreCase))
        {
            missing.Add("valid provider mode");
        }

        if (missing.Count > 0)
        {
            return Task.FromResult(new OtaTestConnectionResult
            {
                Success = false,
                Status = "NotConfigured",
                ErrorCode = "AGODA_CONNECTION_INCOMPLETE",
                Message = $"Agoda connection is missing {string.Join(", ", missing)}."
            });
        }

        if (!_options.AllowMockProviderResponses)
        {
            return Task.FromResult(new OtaTestConnectionResult
            {
                Success = false,
                Status = "NotConfigured",
                ProviderCorrelationId = $"agoda-test-{context.OtaConnectionId:N}",
                ErrorCode = "AGODA_PROVIDER_CLIENT_NOT_CONFIGURED",
                Message = "Agoda provider client is not configured for live traffic."
            });
        }

        var tokenStatus = context.AccessTokenExpiresOnUtc is null
            ? "TokenMissing"
            : context.AccessTokenExpiresOnUtc <= DateTime.UtcNow ? "TokenExpired" : "Ready";

        return Task.FromResult(new OtaTestConnectionResult
        {
            Success = tokenStatus.Equals("Ready", StringComparison.OrdinalIgnoreCase),
            Status = tokenStatus,
            ProviderCorrelationId = $"agoda-test-{context.OtaConnectionId:N}",
            ErrorCode = tokenStatus.Equals("Ready", StringComparison.OrdinalIgnoreCase) ? null : "AGODA_TOKEN_NOT_READY",
            Message = tokenStatus.Equals("Ready", StringComparison.OrdinalIgnoreCase)
                ? "Agoda connection metadata and token are ready for certification traffic."
                : "Refresh the Agoda OAuth token before enabling provider traffic."
        });
    }

    public Task<OtaSyncResult> PushAvailabilityAsync(OtaAvailabilitySyncRequest request, CancellationToken cancellationToken = default) =>
        IsOtaDirect(request.Context)
            ? _otaDirectClient.PushAvailabilityAsync(request, cancellationToken)
            : _ycsClient.SetAriAsync(request, "Availability", cancellationToken);

    public Task<OtaSyncResult> PushRatesAsync(OtaRateSyncRequest request, CancellationToken cancellationToken = default) =>
        IsOtaDirect(request.Context)
            ? _otaDirectClient.PushRatesAsync(request, cancellationToken)
            : _ycsClient.SetAriAsync(request, "Rate", cancellationToken);

    public Task<OtaSyncResult> PushRestrictionsAsync(OtaRestrictionSyncRequest request, CancellationToken cancellationToken = default) =>
        IsOtaDirect(request.Context)
            ? _otaDirectClient.PushRestrictionsAsync(request, cancellationToken)
            : _ycsClient.SetAriAsync(request, "Restriction", cancellationToken);

    public async Task<OtaReservationPullResult> PullReservationsAsync(OtaReservationPullRequest request, CancellationToken cancellationToken = default)
    {
        if (!_options.AllowMockProviderResponses)
        {
            return new OtaReservationPullResult
            {
                Success = false,
                ProviderCorrelationId = $"agoda-pull-{Guid.NewGuid():N}",
                ErrorMessage = "Agoda provider client is not configured for live booking pull."
            };
        }

        var payloads = IsOtaDirect(request.Context)
            ? await _otaDirectClient.PullReservationPayloadsAsync(request.Context, request.ModifiedSinceUtc, cancellationToken)
            : await _ycsClient.PullBookingPayloadsAsync(request.Context, request.ModifiedSinceUtc, cancellationToken);

        var parsed = payloads.Select(payload => ParseWebhookAsync(new OtaWebhookRequest
        {
            Context = request.Context,
            RawPayload = payload,
            Headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["X-Agoda-Event-Type"] = "Create",
                ["X-Agoda-Hotel-Id"] = request.Context.ExternalHotelCode
            }
        }, cancellationToken).GetAwaiter().GetResult()).ToList();

        return new OtaReservationPullResult
        {
            Success = parsed.All(item => item.Success),
            ProviderCorrelationId = $"agoda-pull-{Guid.NewGuid():N}",
            RawPayloads = payloads,
            Reservations = parsed,
            ErrorMessage = parsed.FirstOrDefault(item => !item.Success)?.ErrorMessage
        };
    }

    public Task<OtaWebhookParseResult> ParseWebhookAsync(OtaWebhookRequest request, CancellationToken cancellationToken = default)
    {
        var eventType = Header(request.Headers, "X-Agoda-Event-Type");
        var parsed = eventType is not null && eventType.Contains("cancel", StringComparison.OrdinalIgnoreCase)
            ? _cancellationParser.Parse(request)
            : _bookingParser.Parse(request);
        return Task.FromResult(parsed);
    }

    public Task<OtaWebhookParseResult> ParseReservationModificationAsync(OtaWebhookRequest request, CancellationToken cancellationToken = default) =>
        ParseWebhookAsync(request, cancellationToken);

    public Task<OtaAcknowledgementResult> AcknowledgeModificationAsync(OtaModificationAcknowledgementRequest request, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaAcknowledgementResult
        {
            Success = true,
            Status = "NeedsReview",
            ProviderCorrelationId = $"agoda-mod-review-{request.ExternalReservationId}",
            ErrorCode = "AGODA_MODIFICATION_MANUAL_REVIEW",
            ErrorMessage = "Agoda modifications are acknowledged but require manual PMS review."
        });

    private static bool IsOtaDirect(OtaConnectionContext context) =>
        context.ProviderMode?.Equals("OTA_DIRECT", StringComparison.OrdinalIgnoreCase) == true;

    private static string? Header(IReadOnlyDictionary<string, string> headers, string name) =>
        headers.TryGetValue(name, out var value)
            ? value
            : headers.FirstOrDefault(item => item.Key.Equals(name, StringComparison.OrdinalIgnoreCase)).Value;
}
