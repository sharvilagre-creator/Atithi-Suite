using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Infrastructure.Distribution;
using Microsoft.Extensions.Options;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class GoMmtBrandMapperTests
{
    [Theory]
    [InlineData("MakeMyTrip", "MAKEMYTRIP")]
    [InlineData("MMT voucher", "MAKEMYTRIP")]
    [InlineData("goibibo", "GOIBIBO")]
    [InlineData("", "UNKNOWN")]
    [InlineData("Unknown OTA", "UNKNOWN")]
    public void ResolveBrand_MapsPayloadOrVoucherText(string input, string expected)
    {
        var mapper = new GoMmtReservationMapper();

        var result = mapper.ResolveBrand(input);

        Assert.Equal(expected, result);
    }

    [Fact]
    public void ResolveBrand_UsesVoucherBrandWhenModeRequestsVoucher()
    {
        var mapper = new GoMmtReservationMapper();

        var result = mapper.ResolveBrand("MakeMyTrip", "https://voucher.goibibo.com/GI-1", "VoucherBrand");

        Assert.Equal("GOIBIBO", result.BrandCode);
        Assert.False(result.RequiresReview);
    }

    [Fact]
    public void ResolveBrand_UsesDefaultEnabledBrandWhenBrandIsUnknown()
    {
        var mapper = new GoMmtReservationMapper();

        var result = mapper.ResolveBrand(null, null, "DefaultBrand", makeMyTripEnabled: false, goibiboEnabled: true);

        Assert.Equal("GOIBIBO", result.BrandCode);
        Assert.False(result.RequiresReview);
    }

    [Fact]
    public void ResolveBrand_RoutesDisabledBrandToNeedsReview()
    {
        var mapper = new GoMmtReservationMapper();

        var result = mapper.ResolveBrand("MakeMyTrip", null, makeMyTripEnabled: false, goibiboEnabled: true);

        Assert.Equal("MAKEMYTRIP", result.BrandCode);
        Assert.True(result.RequiresReview);
        Assert.Equal("GO_MMT_BRAND_DISABLED", result.ErrorCode);
    }

    [Fact]
    public void ResolveBrand_RoutesUnknownBrandToNeedsReview()
    {
        var mapper = new GoMmtReservationMapper();

        var result = mapper.ResolveBrand("unknown ota", null, "PayloadBrand");

        Assert.Equal("UNKNOWN", result.BrandCode);
        Assert.True(result.RequiresReview);
        Assert.Equal("GO_MMT_BRAND_UNKNOWN", result.ErrorCode);
    }

    [Fact]
    public async Task SaveSettings_AllowsDisabledBrandWithoutThatBrandSeed()
    {
        var repository = Repository();
        repository.BookingBrands.RemoveAll(item => item.BrandCode == "GOIBIBO");
        var service = new GoMmtIntegrationService(repository, Options.Create(new GoMmtOptions()));

        var result = await service.SaveSettingsAsync(repository.Connection.OtaConnectionId, new GoMmtConnectionSettingsRequest
        {
            ProviderMode = "Manual",
            BrandMappingMode = "PayloadBrand",
            ExternalHotelCode = "GOMMT100",
            AccessTokenReference = "vault://go-mmt/token",
            EnableMakeMyTrip = true,
            EnableGoibibo = false,
            BookingPollingIntervalMinutes = 5,
            AriBatchSizeLimitBytes = 1_000_000
        }, Guid.NewGuid());

        Assert.True(result.Success);
        Assert.True(result.Data!.EnableMakeMyTrip);
        Assert.False(result.Data.EnableGoibibo);
    }

    private static FakeOtaRepository Repository()
    {
        var repository = new FakeOtaRepository();
        repository.Connection.OtaChannelId = 4;
        repository.Connection.ChannelCode = "GO_MMT";
        repository.Connection.ChannelName = "MakeMyTrip / Goibibo";
        repository.Connection.ExternalHotelCode = "GOMMT100";
        repository.Connection.CredentialReference = "vault://go-mmt/token";
        repository.Connection.ProviderMode = "Manual";
        return repository;
    }
}
