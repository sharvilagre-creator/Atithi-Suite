using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Core.Interfaces;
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
    public async Task RefreshAsync_UsesFixedClockForExpiryAndSkewRefresh()
    {
        var now = new DateTimeOffset(2026, 6, 7, 10, 0, 0, TimeSpan.Zero);
        var repository = AgodaRepository();
        var options = Options.Create(new AgodaOptions { TokenLifetimeMinutes = 60, TokenRefreshSkewMinutes = 5, TokenEncryptionKey = "test-key", AllowMockProviderResponses = true });
        var service = new AgodaAuthService(new AgodaTokenCacheService(repository, options), options, new FixedTimeProvider(now));
        var settings = await repository.GetAgodaSettingsAsync(repository.Connection.OtaConnectionId);

        var first = await service.RefreshAsync(settings!, forceRefresh: false);
        repository.ProviderTokenCache!.ExpiresOnUtc = now.UtcDateTime.AddMinutes(4);
        var second = await service.RefreshAsync(settings!, forceRefresh: false);

        Assert.Equal(now.UtcDateTime.AddMinutes(60), first.ExpiresOnUtc);
        Assert.False(first.ReusedExistingToken);
        Assert.Equal(now.UtcDateTime.AddMinutes(60), second.ExpiresOnUtc);
        Assert.False(second.ReusedExistingToken);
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

    [Fact]
    public async Task TokenRefreshJob_PagesThroughEligibleAgodaConnectionsAndSkipsNoProviderTraffic()
    {
        var repository = new FakeOtaRepository();
        repository.Connections.Clear();
        for (var index = 0; index < 201; index++)
        {
            repository.Connections.Add(AgodaConnection(index, providerTraffic: true));
        }

        repository.Connections.Add(AgodaConnection(201, providerTraffic: false));
        var backgroundJobs = new RecordingBackgroundJobRepository();
        var auth = new RecordingAgodaAuthService();
        var job = new AgodaTokenRefreshJob(backgroundJobs, repository, auth, NullLogger<AgodaTokenRefreshJob>.Instance);

        await job.ExecuteAsync();

        Assert.Equal(201, auth.ConnectionIds.Count);
        Assert.Equal(repository.Connections[200].OtaConnectionId, auth.ConnectionIds[^1]);
        Assert.DoesNotContain(repository.Connections[^1].OtaConnectionId, auth.ConnectionIds);
        Assert.Equal("Healthy", backgroundJobs.LastStatus);
        Assert.Contains("Checked 201/201 eligible", backgroundJobs.LastMessage, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("skipped 1", backgroundJobs.LastMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task TokenRefreshJob_RecordsUnhealthyHeartbeatAndRethrowsWhenConnectionLoadFails()
    {
        var repository = new FakeOtaRepository
        {
            ListChannelsException = new InvalidOperationException("channel load failed")
        };
        var backgroundJobs = new RecordingBackgroundJobRepository();
        var job = new AgodaTokenRefreshJob(backgroundJobs, repository, new RecordingAgodaAuthService(), NullLogger<AgodaTokenRefreshJob>.Instance);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => job.ExecuteAsync());

        Assert.Equal("channel load failed", ex.Message);
        Assert.Equal(nameof(AgodaTokenRefreshJob), backgroundJobs.LastJobName);
        Assert.Equal("Unhealthy", backgroundJobs.LastStatus);
        Assert.Equal("channel load failed", backgroundJobs.LastMessage);
    }

    [Fact]
    public async Task TokenRefreshJob_ContinuesWhenRefreshAndErrorRecordingFail()
    {
        var repository = new FakeOtaRepository
        {
            RecordErrorException = new InvalidOperationException("error center offline")
        };
        repository.Connections.Clear();
        var failed = AgodaConnection(0, providerTraffic: true);
        var successful = AgodaConnection(1, providerTraffic: true);
        repository.Connections.Add(failed);
        repository.Connections.Add(successful);
        var backgroundJobs = new RecordingBackgroundJobRepository();
        var auth = new RecordingAgodaAuthService();
        auth.ThrowOnConnectionIds.Add(failed.OtaConnectionId);
        var job = new AgodaTokenRefreshJob(backgroundJobs, repository, auth, NullLogger<AgodaTokenRefreshJob>.Instance);

        await job.ExecuteAsync();

        Assert.Equal([failed.OtaConnectionId, successful.OtaConnectionId], auth.ConnectionIds);
        Assert.Equal("Degraded", backgroundJobs.LastStatus);
        Assert.Contains("failures 1", backgroundJobs.LastMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task TokenRefreshJob_DoesNotRecordDuplicateOpenTokenErrors()
    {
        var repository = AgodaRepository();
        var backgroundJobs = new RecordingBackgroundJobRepository();
        var auth = new RecordingAgodaAuthService();
        auth.Responses[repository.Connection.OtaConnectionId] = new AgodaTokenStatusResponse
        {
            Status = "ProviderClientNotConfigured",
            LastError = "Provider client unavailable."
        };
        var job = new AgodaTokenRefreshJob(backgroundJobs, repository, auth, NullLogger<AgodaTokenRefreshJob>.Instance);

        await job.ExecuteAsync();
        await job.ExecuteAsync();

        Assert.Single(repository.Errors);
        Assert.Equal("AGODA_PROVIDER_CLIENT_NOT_CONFIGURED", repository.Errors[0].ErrorCode);
        Assert.Equal("Degraded", backgroundJobs.LastStatus);
    }

    [Fact]
    public async Task TokenRefreshJob_RecordsConfigurationFailureCodes()
    {
        var repository = new FakeOtaRepository();
        repository.Connections.Clear();
        var missingCredentials = AgodaConnection(0, providerTraffic: true);
        var whitelistRequired = AgodaConnection(1, providerTraffic: true);
        var providerNotConfigured = AgodaConnection(2, providerTraffic: true);
        repository.Connections.Add(missingCredentials);
        repository.Connections.Add(whitelistRequired);
        repository.Connections.Add(providerNotConfigured);
        var auth = new RecordingAgodaAuthService();
        auth.Responses[missingCredentials.OtaConnectionId] = new AgodaTokenStatusResponse { Status = "MissingCredentials", LastError = "Missing credentials." };
        auth.Responses[whitelistRequired.OtaConnectionId] = new AgodaTokenStatusResponse { Status = "IpWhitelistRequired", LastError = "Whitelist required." };
        auth.Responses[providerNotConfigured.OtaConnectionId] = new AgodaTokenStatusResponse { Status = "ProviderClientNotConfigured", LastError = "Provider not configured." };
        var backgroundJobs = new RecordingBackgroundJobRepository();
        var job = new AgodaTokenRefreshJob(backgroundJobs, repository, auth, NullLogger<AgodaTokenRefreshJob>.Instance);

        await job.ExecuteAsync();

        Assert.Equal(3, repository.Errors.Count);
        Assert.Contains(repository.Errors, error => error.ErrorCode == "AGODA_TOKEN_REFRESH_FAILED" && error.Severity == "Error");
        Assert.Contains(repository.Errors, error => error.ErrorCode == "AGODA_IP_WHITELIST_REQUIRED" && error.Severity == "Warning");
        Assert.Contains(repository.Errors, error => error.ErrorCode == "AGODA_PROVIDER_CLIENT_NOT_CONFIGURED" && error.Severity == "Error");
        Assert.Equal("Degraded", backgroundJobs.LastStatus);
    }

    private static FakeOtaRepository AgodaRepository() => new()
    {
        Connection =
        {
            OtaChannelId = 2,
            ChannelCode = "AGODA",
            ChannelName = "Agoda",
            IsAriSyncEnabled = true,
            IsReservationImportEnabled = true,
            AutoSyncAvailability = true,
            AutoSyncRates = true,
            AutoSyncRestrictions = true,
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

    private static OtaHotelConnectionRecord AgodaConnection(int index, bool providerTraffic) => new()
    {
        OtaConnectionId = Guid.Parse($"11111111-1111-1111-1111-{index + 1:000000000000}"),
        HotelId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
        OtaChannelId = 2,
        ChannelCode = "AGODA",
        ChannelName = "Agoda",
        ExternalHotelCode = $"AGH{index + 1:000}",
        ConnectionName = $"Agoda {index + 1}",
        Environment = "Sandbox",
        ProviderMode = "YCS",
        AgodaApiVersion = "YCS5",
        OAuthClientIdReference = "vault://agoda/client-id",
        OAuthClientSecretReference = "vault://agoda/client-secret",
        AccessTokenCacheKey = $"agoda-token-{index + 1}",
        WhitelistedIpNotes = "Sandbox",
        IsAriSyncEnabled = providerTraffic,
        IsReservationImportEnabled = providerTraffic,
        AutoSyncAvailability = providerTraffic,
        AutoSyncRates = providerTraffic,
        AutoSyncRestrictions = providerTraffic,
        BookingPollingIntervalMinutes = 5,
        AriBatchSizeLimitBytes = 1_000_000,
        Status = "Active",
        CreatedOnUtc = new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc)
    };

    private sealed class FixedTimeProvider : TimeProvider
    {
        private readonly DateTimeOffset _utcNow;

        public FixedTimeProvider(DateTimeOffset utcNow) => _utcNow = utcNow;

        public override DateTimeOffset GetUtcNow() => _utcNow;
    }

    private sealed class RecordingAgodaAuthService : IAgodaAuthService
    {
        public List<Guid> ConnectionIds { get; } = [];
        public Dictionary<Guid, AgodaTokenStatusResponse> Responses { get; } = [];
        public HashSet<Guid> ThrowOnConnectionIds { get; } = [];

        public Task<AgodaTokenStatusResponse> GetStatusAsync(Guid connectionId, CancellationToken cancellationToken = default) =>
            throw new NotImplementedException();

        public Task<AgodaTokenStatusResponse> RefreshAsync(AgodaConnectionSettingsRecord settings, bool forceRefresh, CancellationToken cancellationToken = default)
        {
            ConnectionIds.Add(settings.OtaConnectionId);
            if (ThrowOnConnectionIds.Contains(settings.OtaConnectionId))
            {
                throw new InvalidOperationException("Agoda auth failed");
            }

            return Task.FromResult(Responses.TryGetValue(settings.OtaConnectionId, out var response)
                ? response
                : new AgodaTokenStatusResponse { Status = "Active", ReusedExistingToken = false });
        }
    }
}
