using System.Net;
using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.Amenities;

public class AmenityOpenApiTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public AmenityOpenApiTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task SwaggerJson_ExposesAmenityEndpointPaths()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/swagger/v1/swagger.json");
        var swagger = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("/api/v1/amenity-categories", swagger);
        Assert.Contains("/api/v1/amenities", swagger);
        Assert.Contains("/api/v1/hotels/{hotelId}/amenities", swagger);
        Assert.Contains("/api/v1/room-types/{roomTypeId}/amenities", swagger);
        Assert.Contains("/api/v1/rooms/{roomId}/amenities", swagger);
        Assert.Contains("/api/v1/amenity-targets/hotels", swagger);
        Assert.Contains("/api/v1/amenity-targets/room-types", swagger);
        Assert.Contains("/api/v1/amenity-targets/rooms", swagger);
    }
}
