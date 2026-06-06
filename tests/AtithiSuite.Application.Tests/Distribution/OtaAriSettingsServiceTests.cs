using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class OtaAriSettingsServiceTests
{
    [Fact]
    public async Task GetAriSettingsAsync_ReturnsConnectionDefaults()
    {
        var repository = new FakeOtaRepository();
        var service = new OtaConnectionService(repository, new FakeOtaProviderFactory());

        var settings = await service.GetAriSettingsAsync(repository.Connection.OtaConnectionId);

        Assert.NotNull(settings);
        Assert.True(settings!.AutoSyncAvailability);
        Assert.Equal(365, settings.SyncHorizonDays);
        Assert.Equal(3, settings.RetryMaxAttempts);
    }

    [Theory]
    [InlineData(0, 30, 3)]
    [InlineData(366, 30, 3)]
    [InlineData(30, 301, 3)]
    [InlineData(30, 30, 0)]
    [InlineData(30, 30, 11)]
    public async Task SaveAriSettingsAsync_ValidatesHorizonDelayAndRetryRanges(int horizon, int delay, int retries)
    {
        var repository = new FakeOtaRepository();
        var service = new OtaConnectionService(repository, new FakeOtaProviderFactory());

        var result = await service.SaveAriSettingsAsync(repository.Connection.OtaConnectionId, Request(horizon, delay, retries), Guid.Empty);

        Assert.False(result.Success);
        Assert.Contains("OTA_ARI_SETTINGS_INVALID", result.Message);
    }

    [Fact]
    public async Task SaveAriSettingsAsync_RequiresCompleteMappingsForAutomaticSync()
    {
        var repository = new FakeOtaRepository { MappingComplete = false };
        var service = new OtaConnectionService(repository, new FakeOtaProviderFactory());

        var result = await service.SaveAriSettingsAsync(repository.Connection.OtaConnectionId, Request(120, 30, 3), Guid.Empty);

        Assert.False(result.Success);
        Assert.Contains("OTA_MAPPING_INCOMPLETE", result.Message);
    }

    [Fact]
    public async Task SaveAriSettingsAsync_PersistsSourceSkipPolicyAndModes()
    {
        var repository = new FakeOtaRepository();
        var service = new OtaConnectionService(repository, new FakeOtaProviderFactory());
        var request = Request(120, 15, 4);
        request.RateSyncMode = "NetRate";
        request.RestrictionSyncMode = "All";
        request.SkipSourceOtaAfterOtaBookingImport = true;

        var result = await service.SaveAriSettingsAsync(repository.Connection.OtaConnectionId, request, Guid.Empty);

        Assert.True(result.Success);
        Assert.Equal("NetRate", repository.Connection.RateSyncMode);
        Assert.Equal("All", repository.Connection.RestrictionSyncMode);
        Assert.True(repository.Connection.SkipSourceOtaAfterOtaBookingImport);
    }

    private static OtaAriSettingsRequest Request(int horizon, int delay, int retries) => new()
    {
        AutoSyncAvailability = true,
        AutoSyncRates = true,
        AutoSyncRestrictions = true,
        SyncHorizonDays = horizon,
        SyncDelaySeconds = delay,
        RetryMaxAttempts = retries,
        RateSyncMode = "SellRate",
        RestrictionSyncMode = "ProviderSupportedOnly"
    };
}
