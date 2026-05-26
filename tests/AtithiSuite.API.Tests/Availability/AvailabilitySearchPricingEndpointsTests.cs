using System.Net.Http.Json;
using System.Text.Json;
using AtithiSuite.API.Auth;
using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.Availability;

public class AvailabilitySearchPricingEndpointsTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public AvailabilitySearchPricingEndpointsTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Search_CalculatesBaseTaxDiscountAndTotal()
    {
        await _factory.ResetDatabaseAsync(AvailabilitySearchTestData.SeedWithPromo);
        var client = OperationalAvailabilityClient();

        var response = await client.PostAsJsonAsync("/api/v1/availability/search", new
        {
            hotelId = AvailabilitySearchTestData.HotelId,
            checkInDate = "2026-06-01",
            checkoutDate = "2026-06-04",
            adults = 2,
            children = 0,
            rooms = 1,
            promoCode = "SUMMER10"
        });
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        var item = payload.GetProperty("items").EnumerateArray().Single();

        response.EnsureSuccessStatusCode();
        Assert.Equal(9000m, item.GetProperty("baseRate").GetDecimal());
        Assert.Equal(1080m, item.GetProperty("tax").GetDecimal());
        Assert.Equal(900m, item.GetProperty("discount").GetDecimal());
        Assert.Equal(9180m, item.GetProperty("totalAmount").GetDecimal());
    }

    private HttpClient OperationalAvailabilityClient() =>
        _factory.CreateAuthorizedClient("Staff")
            .WithPermissions(ProductionPermissions.BookingView)
            .WithHotelAccess(AvailabilitySearchTestData.HotelId);
}
