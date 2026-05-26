using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AtithiSuite.API.Auth;
using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.Availability;

public class AvailabilitySearchFilterEndpointsTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public AvailabilitySearchFilterEndpointsTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Search_AppliesRoomTypeAndRatePlanFilters()
    {
        await _factory.ResetDatabaseAsync(AvailabilitySearchTestData.SeedAvailableStay);
        var client = OperationalAvailabilityClient();

        var response = await client.PostAsJsonAsync("/api/v1/availability/search", new
        {
            hotelId = AvailabilitySearchTestData.HotelId,
            checkInDate = "2026-06-01",
            checkoutDate = "2026-06-04",
            adults = 1,
            rooms = 1,
            roomTypeId = AvailabilitySearchTestData.RoomTypeId,
            ratePlanId = AvailabilitySearchTestData.RatePlanId
        });
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();

        response.EnsureSuccessStatusCode();
        Assert.Single(payload.GetProperty("items").EnumerateArray());
    }

    [Fact]
    public async Task Search_ReturnsBadRequestForInvalidRoomTypeFilter()
    {
        await _factory.ResetDatabaseAsync(AvailabilitySearchTestData.SeedAvailableStay);
        var client = OperationalAvailabilityClient();

        var response = await client.PostAsJsonAsync("/api/v1/availability/search", new
        {
            hotelId = AvailabilitySearchTestData.HotelId,
            checkInDate = "2026-06-01",
            checkoutDate = "2026-06-04",
            adults = 1,
            rooms = 1,
            roomTypeId = Guid.Parse("99999999-9999-9999-9999-999999999999")
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private HttpClient OperationalAvailabilityClient() =>
        _factory.CreateAuthorizedClient("Staff")
            .WithPermissions(ProductionPermissions.BookingView)
            .WithHotelAccess(AvailabilitySearchTestData.HotelId);
}
