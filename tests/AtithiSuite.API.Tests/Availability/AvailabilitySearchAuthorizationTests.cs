using System.Net;
using System.Net.Http.Json;
using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.Availability;

public class AvailabilitySearchAuthorizationTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public AvailabilitySearchAuthorizationTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Search_ForCustomerRole_ReturnsForbidden()
    {
        await _factory.ResetDatabaseAsync(AvailabilitySearchTestData.SeedAvailableStay);
        var client = _factory.CreateAuthorizedClient("Customer")
            .WithHotelAccess(AvailabilitySearchTestData.HotelId);

        var response = await client.PostAsJsonAsync("/api/v1/availability/search", new
        {
            hotelId = AvailabilitySearchTestData.HotelId,
            checkInDate = "2026-06-01",
            checkoutDate = "2026-06-04",
            adults = 1,
            rooms = 1
        });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
