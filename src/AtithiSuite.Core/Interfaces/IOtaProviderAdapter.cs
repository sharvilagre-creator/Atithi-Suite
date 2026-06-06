namespace AtithiSuite.Core.Interfaces;

public interface IOtaProviderAdapter
{
    string OtaCode { get; }

    Task<OtaTestConnectionResult> TestConnectionAsync(OtaConnectionContext context, CancellationToken cancellationToken = default);
    Task<OtaSyncResult> PushAvailabilityAsync(OtaAvailabilitySyncRequest request, CancellationToken cancellationToken = default);
    Task<OtaSyncResult> PushRatesAsync(OtaRateSyncRequest request, CancellationToken cancellationToken = default);
    Task<OtaSyncResult> PushRestrictionsAsync(OtaRestrictionSyncRequest request, CancellationToken cancellationToken = default);
    Task<OtaReservationPullResult> PullReservationsAsync(OtaReservationPullRequest request, CancellationToken cancellationToken = default);
    Task<OtaWebhookParseResult> ParseWebhookAsync(OtaWebhookRequest request, CancellationToken cancellationToken = default);
    Task<OtaWebhookParseResult> ParseReservationModificationAsync(OtaWebhookRequest request, CancellationToken cancellationToken = default);
    Task<OtaAcknowledgementResult> AcknowledgeModificationAsync(OtaModificationAcknowledgementRequest request, CancellationToken cancellationToken = default);
}

public sealed class OtaConnectionContext
{
    public Guid OtaConnectionId { get; set; }
    public Guid HotelId { get; set; }
    public int OtaChannelId { get; set; }
    public string OtaCode { get; set; } = string.Empty;
    public string ExternalHotelCode { get; set; } = string.Empty;
    public string Environment { get; set; } = "Sandbox";
    public string? CredentialReference { get; set; }
    public string? WebhookSecretReference { get; set; }
    public string? CertificateReference { get; set; }
    public string? ProviderMode { get; set; }
    public string? ApiBaseUrl { get; set; }
    public string? OAuthClientIdReference { get; set; }
    public string? OAuthClientSecretReference { get; set; }
    public string? AccessTokenCacheKey { get; set; }
    public DateTime? AccessTokenExpiresOnUtc { get; set; }
    public string? AgodaApiVersion { get; set; }
    public string? WhitelistedIpNotes { get; set; }
}

public sealed class OtaTestConnectionResult
{
    public bool Success { get; set; }
    public string Status { get; set; } = "Failed";
    public string Message { get; set; } = string.Empty;
    public string? ProviderCorrelationId { get; set; }
    public string? ErrorCode { get; set; }
}

public abstract class OtaProviderRequest
{
    public OtaConnectionContext Context { get; set; } = new();
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public Guid? RoomTypeId { get; set; }
    public Guid? RatePlanId { get; set; }
    public string? PayloadJson { get; set; }
}

public sealed class OtaAvailabilitySyncRequest : OtaProviderRequest
{
}

public sealed class OtaRateSyncRequest : OtaProviderRequest
{
}

public sealed class OtaRestrictionSyncRequest : OtaProviderRequest
{
}

public sealed class OtaSyncResult
{
    public bool Success { get; set; }
    public string SyncStatus { get; set; } = "Failed";
    public string? ProviderCorrelationId { get; set; }
    public string? ProviderErrorCode { get; set; }
    public string? ProviderErrorMessage { get; set; }
    public string? RequestPayload { get; set; }
    public string? ResponsePayload { get; set; }
}

public sealed class OtaReservationPullRequest
{
    public OtaConnectionContext Context { get; set; } = new();
    public DateTime? ModifiedSinceUtc { get; set; }
}

public sealed class OtaReservationPullResult
{
    public bool Success { get; set; }
    public string? ProviderCorrelationId { get; set; }
    public string? ErrorMessage { get; set; }
    public IReadOnlyList<string> RawPayloads { get; set; } = Array.Empty<string>();
    public IReadOnlyList<OtaWebhookParseResult> Reservations { get; set; } = Array.Empty<OtaWebhookParseResult>();
}

public sealed class OtaWebhookRequest
{
    public OtaConnectionContext Context { get; set; } = new();
    public string RawPayload { get; set; } = string.Empty;
    public IReadOnlyDictionary<string, string> Headers { get; set; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    public string? SignatureHeader { get; set; }
}

public sealed class OtaWebhookParseResult
{
    public bool Success { get; set; }
    public string? EventId { get; set; }
    public string EventType { get; set; } = "Unknown";
    public string? ExternalReservationId { get; set; }
    public string? ErrorMessage { get; set; }
    public string? NormalizedPayloadJson { get; set; }
}

public sealed class OtaModificationAcknowledgementRequest
{
    public OtaConnectionContext Context { get; set; } = new();
    public string ExternalReservationId { get; set; } = string.Empty;
    public string? ExternalMessageId { get; set; }
    public string? RawPayload { get; set; }
}

public sealed class OtaAcknowledgementResult
{
    public bool Success { get; set; } = true;
    public string Status { get; set; } = "Acknowledged";
    public string? ProviderCorrelationId { get; set; }
    public string? ErrorCode { get; set; }
    public string? ErrorMessage { get; set; }
}
