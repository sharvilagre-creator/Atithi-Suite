using AtithiSuite.Application.DTOs.Distribution;

namespace AtithiSuite.Application.Services;

public interface IAgodaIntegrationService
{
    Task<AgodaConnectionSettingsResponse?> GetSettingsAsync(Guid connectionId, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<AgodaConnectionSettingsResponse>> SaveSettingsAsync(Guid connectionId, AgodaConnectionSettingsRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<AgodaTokenStatusResponse>> RefreshTokenAsync(Guid connectionId, AgodaTokenRefreshRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<AgodaProductFetchResponse>> FetchProductsAsync(Guid connectionId, AgodaProductFetchRequest request, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<AgodaBookingPullResponse>> PullBookingsAsync(Guid connectionId, AgodaBookingPullRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<AgodaHealthPage> ListHealthAsync(OtaListQueryDto query, CancellationToken cancellationToken = default);
}
