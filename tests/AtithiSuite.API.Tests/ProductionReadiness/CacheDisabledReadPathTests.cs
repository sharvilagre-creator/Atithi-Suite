using System.Net.Http.Json;
using System.Text.Json;
using AtithiSuite.API.Auth;
using AtithiSuite.API.Tests.Availability;
using AtithiSuite.API.Tests.Hotels;
using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.ProductionReadiness;

public sealed class CacheDisabledReadPathTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public CacheDisabledReadPathTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Cache_disabled_mode_still_serves_supported_read_paths()
    {
        await _factory.ResetDatabaseAsync(context =>
        {
            AvailabilitySearchTestData.SeedAvailableStay(context);
            HotelOperationalSettingsTestData.SeedSetting(context);
        });
        var anonymous = _factory.CreateClient();
        var staff = _factory.CreateAuthorizedClient("Staff")
            .WithPermissions(ProductionPermissions.BookingView)
            .WithHotelAccess(AvailabilitySearchTestData.HotelId);
        var admin = _factory.CreateAuthorizedClient("Admin");

        var languages = await anonymous.GetAsync("/api/v1/localization/languages");
        var settings = await admin.GetAsync("/api/v1/property/hotel-operational-settings?search=Test&page=1&size=8");
        var availability = await staff.PostAsJsonAsync("/api/v1/availability/search", new
        {
            hotelId = AvailabilitySearchTestData.HotelId,
            checkInDate = "2026-06-01",
            checkoutDate = "2026-06-04",
            adults = 2,
            children = 1,
            rooms = 1
        });

        languages.EnsureSuccessStatusCode();
        settings.EnsureSuccessStatusCode();
        availability.EnsureSuccessStatusCode();
        var availabilityPayload = await availability.Content.ReadFromJsonAsync<JsonElement>();
        Assert.NotEmpty(availabilityPayload.GetProperty("items").EnumerateArray());
    }
}

