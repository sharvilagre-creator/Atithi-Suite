using AtithiSuite.Application.DTOs.Distribution;

namespace AtithiSuite.Application.Services;

public interface IExpediaIntegrationService
{
    Task<ExpediaConnectionSettingsResponse?> GetSettingsAsync(Guid connectionId, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<ExpediaConnectionSettingsResponse>> SaveSettingsAsync(Guid connectionId, ExpediaConnectionSettingsRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<ExpediaProductFetchResponse>> FetchProductsAsync(Guid connectionId, ExpediaProductFetchRequest request, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<ExpediaReservationPullResponse>> PullReservationsAsync(Guid connectionId, ExpediaReservationPullRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<ExpediaReservationConfirmationResponse>> ConfirmReservationAsync(Guid importId, ExpediaReservationConfirmationRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<ExpediaHealthPage> ListHealthAsync(OtaListQueryDto query, CancellationToken cancellationToken = default);
}
