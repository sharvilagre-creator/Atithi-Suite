using System.Net;
using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.Hotels;

public class HotelOperationalSettingsOpenApiTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public HotelOperationalSettingsOpenApiTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task SwaggerJson_ExposesHotelSettingsEndpointPaths()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/swagger/v1/swagger.json");
        var swagger = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("/api/v1/property/hotel-operational-settings", swagger);
        Assert.Contains("/api/v1/property/hotel-operational-settings/{id}", swagger);
        Assert.Contains("/api/v1/property/hotel-booking-policy-settings", swagger);
        Assert.Contains("/api/v1/property/hotel-booking-policy-settings/{id}", swagger);
    }
}
