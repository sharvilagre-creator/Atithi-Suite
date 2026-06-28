using Xunit;

namespace AtithiSuite.Application.Tests.Caching;

public sealed class HotelSettingsCachePolicyTests
{
    [Fact]
    public void Hotel_settings_services_use_hotel_settings_domain_and_write_invalidation()
    {
        var operational = ReadSource("src/AtithiSuite.Application/Services/HotelOperationalSettingsService.cs");
        var bookingPolicy = ReadSource("src/AtithiSuite.Application/Services/HotelBookingPolicySettingsService.cs");

        Assert.Contains("CacheDomain.HotelSettings", operational);
        Assert.Contains("InvalidateSettingsAsync(\"hotel-operational-settings-created\"", operational);
        Assert.Contains("InvalidateSettingsAsync(\"hotel-operational-settings-updated\"", operational);
        Assert.Contains("InvalidateSettingsAsync(\"hotel-operational-settings-deleted\"", operational);

        Assert.Contains("CacheDomain.HotelSettings", bookingPolicy);
        Assert.Contains("InvalidateSettingsAsync(\"hotel-booking-policy-settings-created\"", bookingPolicy);
        Assert.Contains("InvalidateSettingsAsync(\"hotel-booking-policy-settings-updated\"", bookingPolicy);
        Assert.Contains("InvalidateSettingsAsync(\"hotel-booking-policy-settings-deleted\"", bookingPolicy);
    }

    private static string ReadSource(string relativePath)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "atithi-suite.slnx")))
        {
            directory = directory.Parent;
        }

        Assert.NotNull(directory);
        return File.ReadAllText(Path.Combine(directory!.FullName, relativePath));
    }
}
