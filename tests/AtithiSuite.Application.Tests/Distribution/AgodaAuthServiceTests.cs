using AtithiSuite.Infrastructure.Distribution;
using AtithiSuite.Infrastructure.BackgroundJobs;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class AgodaAuthServiceTests
{
    [Fact]
    public async Task RefreshAsync_CreatesEncryptedTokenAndReusesIt()
    {
        var repository = AgodaRepository();
        var tokenCache = new AgodaTokenCacheService(repository, Options.Create(new AgodaOptions { TokenEncryptionKey = "test-key", AllowMockProviderResponses = true }));
        var service = new AgodaAuthService(tokenCache, Options.Create(new AgodaOptions { TokenLifetimeMinutes = 60, AllowMockProviderResponses = true }));
        var settings = await repository.GetAgodaSettingsAsync(repository.Connection.OtaConnectionId);

        var first = await service.RefreshAsync(settings!, forceRefresh: false);
        var second = await service.RefreshAsync(settings!, forceRefresh: false);

        Assert.Equal("Active", first.Status);
        Assert.False(first.ReusedExistingToken);
        Assert.True(second.ReusedExistingToken);
        Assert.DoesNotContain("agoda_", repository.ProviderTokenCache!.AccessTokenEncrypted, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task RefreshAsync_RequiresOAuthReferences()
    {
        var repository = AgodaRepository();
        repository.Connection.OAuthClientSecretReference = "";
        var service = new AgodaAuthService(
            new AgodaTokenCacheService(repository, Options.Create(new AgodaOptions())),
            Options.Create(new AgodaOptions()));
        var settings = await repository.GetAgodaSettingsAsync(repository.Connection.OtaConnectionId);

        var result = await service.RefreshAsync(settings!, forceRefresh: true);

        Assert.Equal("MissingCredentials", result.Status);
    }

    [Fact]
    public async Task RefreshAsync_DefaultsToProviderClientNotConfigured()
    {
        var repository = AgodaRepository();
        var service = new AgodaAuthService(
            new AgodaTokenCacheService(repository, Options.Create(new AgodaOptions())),
            Options.Create(new AgodaOptions()));
        var settings = await repository.GetAgodaSettingsAsync(repository.Connection.OtaConnectionId);

        var result = await service.RefreshAsync(settings!, forceRefresh: true);

        Assert.Equal("ProviderClientNotConfigured", result.Status);
        Assert.Null(repository.ProviderTokenCache);
    }

    [Fact]
    public async Task SaveSettingsAsync_PreservesConfiguredOAuthReferencesWhenRequestOmitsMaskedValues()
    {
        var repository = AgodaRepository();
        var options = Options.Create(new AgodaOptions());
        var service = new AgodaIntegrationService(
            repository,
            new FakeOtaProviderFactory(),
            new AgodaAuthService(new AgodaTokenCacheService(repository, options), options),
            new AgodaYcsClient(options, new AgodaErrorMapper()),
            new AgodaOtaDirectClient(new AgodaErrorMapper(), options),
            new AgodaProductMapper(),
            options);

        var result = await service.SaveSettingsAsync(repository.Connection.OtaConnectionId, new()
        {
            ProviderMode = "YCS",
            AgodaApiVersion = "YCS5",
            ExternalHotelCode = "AGH100",
            OAuthClientIdReference = "",
            OAuthClientSecretReference = "",
            BookingPollingIntervalMinutes = 5
        }, Guid.NewGuid());

        Assert.True(result.Success);
        Assert.Equal("vault://agoda/client-id", repository.Connection.OAuthClientIdReference);
        Assert.Equal("vault://agoda/client-secret", repository.Connection.OAuthClientSecretReference);
    }

    [Fact]
    public async Task TokenRefreshJob_RefreshesAgodaTokensAndRecordsHeartbeat()
    {
        var repository = AgodaRepository();
        var backgroundJobs = new RecordingBackgroundJobRepository();
        var service = new AgodaAuthService(
            new AgodaTokenCacheService(repository, Options.Create(new AgodaOptions { TokenEncryptionKey = "test-key", AllowMockProviderResponses = true })),
            Options.Create(new AgodaOptions { TokenLifetimeMinutes = 60, AllowMockProviderResponses = true }));
        var job = new AgodaTokenRefreshJob(backgroundJobs, repository, service, NullLogger<AgodaTokenRefreshJob>.Instance);

        await job.ExecuteAsync();

        Assert.NotNull(repository.ProviderTokenCache);
        Assert.Equal(nameof(AgodaTokenRefreshJob), backgroundJobs.LastJobName);
        Assert.Equal("Healthy", backgroundJobs.LastStatus);
        Assert.Contains("refreshed 1", backgroundJobs.LastMessage, StringComparison.OrdinalIgnoreCase);
    }

    private static FakeOtaRepository AgodaRepository() => new()
    {
        Connection =
        {
            OtaChannelId = 2,
            ChannelCode = "AGODA",
            ChannelName = "Agoda",
            ProviderMode = "YCS",
            AgodaApiVersion = "YCS5",
            OAuthClientIdReference = "vault://agoda/client-id",
            OAuthClientSecretReference = "vault://agoda/client-secret",
            AccessTokenCacheKey = "agoda-token",
            WhitelistedIpNotes = "Sandbox",
            BookingPollingIntervalMinutes = 5,
            AriBatchSizeLimitBytes = 1_000_000
        }
    };
}
