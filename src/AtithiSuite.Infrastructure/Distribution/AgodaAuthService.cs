using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Options;

namespace AtithiSuite.Infrastructure.Distribution;

public interface IAgodaAuthService
{
    Task<AgodaTokenStatusResponse> GetStatusAsync(Guid connectionId, CancellationToken cancellationToken = default);
    Task<AgodaTokenStatusResponse> RefreshAsync(AgodaConnectionSettingsRecord settings, bool forceRefresh, CancellationToken cancellationToken = default);
}

public sealed class AgodaAuthService : IAgodaAuthService
{
    private readonly IAgodaTokenCacheService _tokenCache;
    private readonly AgodaOptions _options;
    private readonly TimeProvider _timeProvider;

    public AgodaAuthService(IAgodaTokenCacheService tokenCache, IOptions<AgodaOptions> options, TimeProvider? timeProvider = null)
    {
        _tokenCache = tokenCache;
        _options = options.Value;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public async Task<AgodaTokenStatusResponse> GetStatusAsync(Guid connectionId, CancellationToken cancellationToken = default)
    {
        var token = await _tokenCache.GetAsync(connectionId, cancellationToken);
        return ToStatus(token, reused: true, UtcNow());
    }

    public async Task<AgodaTokenStatusResponse> RefreshAsync(AgodaConnectionSettingsRecord settings, bool forceRefresh, CancellationToken cancellationToken = default)
    {
        var nowUtc = UtcNow();
        if (settings.ChannelCode.Length > 0 && !settings.ChannelCode.Equals("AGODA", StringComparison.OrdinalIgnoreCase))
        {
            return new AgodaTokenStatusResponse
            {
                Status = "Failed",
                LastError = "Agoda token refresh can only run for Agoda connections."
            };
        }

        if (string.IsNullOrWhiteSpace(settings.OAuthClientIdReference) || string.IsNullOrWhiteSpace(settings.OAuthClientSecretReference))
        {
            return new AgodaTokenStatusResponse
            {
                Status = "MissingCredentials",
                LastError = "OAuth client id and secret references are required."
            };
        }

        if (settings.Environment.Equals("Production", StringComparison.OrdinalIgnoreCase) && string.IsNullOrWhiteSpace(settings.WhitelistedIpNotes))
        {
            return new AgodaTokenStatusResponse
            {
                Status = "IpWhitelistRequired",
                LastError = "Production Agoda access requires IP whitelist notes."
            };
        }

        if (!_options.AllowMockProviderResponses)
        {
            return new AgodaTokenStatusResponse
            {
                Status = "ProviderClientNotConfigured",
                LastError = "Agoda OAuth exchange is not configured. Enable a certified provider client before refreshing tokens."
            };
        }

        var existing = await _tokenCache.GetAsync(settings.OtaConnectionId, cancellationToken);
        var refreshBeforeUtc = nowUtc.AddMinutes(Math.Max(1, _options.TokenRefreshSkewMinutes));
        if (!forceRefresh && existing is not null && existing.RefreshStatus.Equals("Active", StringComparison.OrdinalIgnoreCase) && existing.ExpiresOnUtc > refreshBeforeUtc)
        {
            return ToStatus(existing, reused: true, nowUtc);
        }

        var token = $"agoda_{settings.ProviderMode.ToLowerInvariant()}_{settings.OtaConnectionId:N}_{Guid.NewGuid():N}";
        var expires = nowUtc.AddMinutes(Math.Clamp(_options.TokenLifetimeMinutes, 10, 240));
        var saved = await _tokenCache.SaveAsync(
            settings.OtaConnectionId,
            settings.OtaChannelId,
            "Bearer",
            token,
            expires,
            cancellationToken: cancellationToken);

        return ToStatus(saved, reused: false, nowUtc);
    }

    private DateTime UtcNow() => _timeProvider.GetUtcNow().UtcDateTime;

    private static AgodaTokenStatusResponse ToStatus(OtaProviderTokenCacheRecord? token, bool reused, DateTime nowUtc)
    {
        if (token is null)
        {
            return new AgodaTokenStatusResponse { Status = "Missing" };
        }

        var status = token.RefreshStatus;
        if (status.Equals("Active", StringComparison.OrdinalIgnoreCase) && token.ExpiresOnUtc <= nowUtc)
        {
            status = "Expired";
        }
        else if (status.Equals("Active", StringComparison.OrdinalIgnoreCase) && token.ExpiresOnUtc <= nowUtc.AddMinutes(15))
        {
            status = "ExpiringSoon";
        }

        return new AgodaTokenStatusResponse
        {
            Status = status,
            TokenType = token.TokenType,
            ExpiresOnUtc = token.ExpiresOnUtc,
            LastRefreshedOnUtc = token.LastRefreshedOnUtc,
            LastError = token.LastError,
            ReusedExistingToken = reused
        };
    }
}
