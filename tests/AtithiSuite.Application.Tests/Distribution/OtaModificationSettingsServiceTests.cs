using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class OtaModificationSettingsServiceTests
{
    [Fact]
    public async Task GetModificationSettingsAsync_ReturnsDefaultsAndRowVersion()
    {
        var repository = new FakeOtaRepository();
        var service = new OtaConnectionService(repository, new FakeOtaProviderFactory());

        var settings = await service.GetModificationSettingsAsync(repository.Connection.OtaConnectionId);

        Assert.NotNull(settings);
        Assert.True(settings!.AutoApplyLowRiskModifications);
        Assert.False(settings.AutoApplyMediumRiskModifications);
        Assert.True(settings.RequireApprovalForDateChange);
        Assert.False(string.IsNullOrWhiteSpace(settings.RowVersion));
    }

    [Theory]
    [InlineData(-1d, null)]
    [InlineData(null, -1d)]
    [InlineData(null, 101d)]
    public async Task SaveModificationSettingsAsync_ValidatesPriceTolerance(double? amount, double? percentage)
    {
        var repository = new FakeOtaRepository();
        var service = new OtaConnectionService(repository, new FakeOtaProviderFactory());

        var result = await service.SaveModificationSettingsAsync(
            repository.Connection.OtaConnectionId,
            Request(amount.HasValue ? (decimal)amount.Value : null, percentage.HasValue ? (decimal)percentage.Value : null),
            Guid.NewGuid());

        Assert.False(result.Success);
        Assert.Contains("OTA_MODIFICATION_SETTINGS_INVALID", result.Message);
    }

    [Fact]
    public async Task SaveModificationSettingsAsync_BlocksAutoApplyWhenMappingsAreIncomplete()
    {
        var repository = new FakeOtaRepository { MappingComplete = false };
        var service = new OtaConnectionService(repository, new FakeOtaProviderFactory());

        var result = await service.SaveModificationSettingsAsync(repository.Connection.OtaConnectionId, Request(), Guid.NewGuid());

        Assert.False(result.Success);
        Assert.Contains("OTA_MAPPING_INCOMPLETE", result.Message);
    }

    [Fact]
    public async Task SaveModificationSettingsAsync_DetectsRowVersionConflict()
    {
        var repository = new FakeOtaRepository();
        repository.Connection.RowVersion = Convert.FromBase64String("AQIDBA==");
        var service = new OtaConnectionService(repository, new FakeOtaProviderFactory());

        var result = await service.SaveModificationSettingsAsync(repository.Connection.OtaConnectionId, Request(rowVersion: "BQYHCA=="), Guid.NewGuid());

        Assert.False(result.Success);
        Assert.Contains("OTA_MODIFICATION_SETTINGS_CONFLICT", result.Message);
    }

    [Fact]
    public async Task SaveModificationSettingsAsync_AuditsAndPersistsValidSettings()
    {
        var repository = new FakeOtaRepository();
        var service = new OtaConnectionService(repository, new FakeOtaProviderFactory());

        var result = await service.SaveModificationSettingsAsync(repository.Connection.OtaConnectionId, Request(amount: 500, percentage: 5), Guid.NewGuid());

        Assert.True(result.Success);
        Assert.Equal(500, result.Data!.ModificationPriceToleranceAmount);
        Assert.Equal(5, result.Data.ModificationPriceTolerancePercentage);
        Assert.False(result.Data.AutoApplyHighRiskModifications);
    }

    private static OtaModificationSettingsRequest Request(decimal? amount = null, decimal? percentage = null, string? rowVersion = null) => new()
    {
        AutoApplyLowRiskModifications = true,
        AutoApplyMediumRiskModifications = false,
        AutoApplyHighRiskModifications = false,
        ModificationPriceToleranceAmount = amount,
        ModificationPriceTolerancePercentage = percentage,
        RequireApprovalForDateChange = true,
        RequireApprovalForRoomTypeChange = true,
        RequireApprovalForPriceChange = true,
        RequireApprovalForCheckedInBooking = true,
        RowVersion = rowVersion
    };
}
