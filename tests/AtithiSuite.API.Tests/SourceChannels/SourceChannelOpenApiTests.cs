using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.SourceChannels;

public class SourceChannelOpenApiTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public SourceChannelOpenApiTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task SwaggerJson_ExposesSourceChannelEndpointPaths()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/swagger/v1/swagger.json");
        var swagger = await response.Content.ReadAsStringAsync();

        response.EnsureSuccessStatusCode();
        Assert.Contains("/api/v1/source-channels/lookups", swagger);
        Assert.Contains("/api/v1/booking-sources", swagger);
        Assert.Contains("/api/v1/booking-sources/{id}", swagger);
        Assert.Contains("/api/v1/hotels/{hotelId}/travel-agents", swagger);
        Assert.Contains("/api/v1/hotels/{hotelId}/travel-agents/{id}", swagger);
    }
}
