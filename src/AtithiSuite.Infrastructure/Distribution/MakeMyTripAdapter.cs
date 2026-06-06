using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Infrastructure.Distribution;

public sealed class MakeMyTripAdapter : IOtaProviderAdapter
{
    public string OtaCode => "MAKEMYTRIP";

    public Task<OtaTestConnectionResult> TestConnectionAsync(OtaConnectionContext context, CancellationToken cancellationToken = default) =>
        NotConfiguredTestAsync();

    public Task<OtaSyncResult> PushAvailabilityAsync(OtaAvailabilitySyncRequest request, CancellationToken cancellationToken = default) =>
        NotConfiguredSyncAsync("availability");

    public Task<OtaSyncResult> PushRatesAsync(OtaRateSyncRequest request, CancellationToken cancellationToken = default) =>
        NotConfiguredSyncAsync("rate");

    public Task<OtaSyncResult> PushRestrictionsAsync(OtaRestrictionSyncRequest request, CancellationToken cancellationToken = default) =>
        NotConfiguredSyncAsync("restriction");

    public Task<OtaReservationPullResult> PullReservationsAsync(OtaReservationPullRequest request, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaReservationPullResult { Success = false, ErrorMessage = "MakeMyTrip adapter is not configured for this pilot." });

    public Task<OtaWebhookParseResult> ParseWebhookAsync(OtaWebhookRequest request, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaWebhookParseResult { Success = false, EventType = "Unknown", ErrorMessage = "MakeMyTrip adapter is not configured for this pilot." });

    public Task<OtaWebhookParseResult> ParseReservationModificationAsync(OtaWebhookRequest request, CancellationToken cancellationToken = default) =>
        ParseWebhookAsync(request, cancellationToken);

    public Task<OtaAcknowledgementResult> AcknowledgeModificationAsync(OtaModificationAcknowledgementRequest request, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaAcknowledgementResult
        {
            Success = false,
            Status = "NotConfigured",
            ErrorCode = "OTA_PROVIDER_NOT_CONFIGURED",
            ErrorMessage = "MakeMyTrip modification acknowledgement is not configured for this pilot."
        });

    private static Task<OtaTestConnectionResult> NotConfiguredTestAsync() =>
        Task.FromResult(new OtaTestConnectionResult
        {
            Success = false,
            Status = "NotConfigured",
            Message = "MakeMyTrip adapter is present as a certification placeholder and is not configured for this pilot.",
            ErrorCode = "OTA_PROVIDER_NOT_CONFIGURED"
        });

    private static Task<OtaSyncResult> NotConfiguredSyncAsync(string operation) =>
        Task.FromResult(new OtaSyncResult
        {
            Success = false,
            SyncStatus = "Skipped",
            ProviderErrorCode = "OTA_PROVIDER_NOT_CONFIGURED",
            ProviderErrorMessage = $"MakeMyTrip {operation} sync is not configured for this pilot."
        });
}
