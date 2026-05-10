using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.ThemeMaster;

public class ThemeMasterOpenApiTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public ThemeMasterOpenApiTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task SwaggerJson_ExposesThemeMasterEndpointPaths()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/swagger/v1/swagger.json");
        var swagger = await response.Content.ReadAsStringAsync();

        response.EnsureSuccessStatusCode();
        Assert.Contains("/api/v1/themes/lookups", swagger);
        Assert.Contains("/api/v1/themes", swagger);
        Assert.Contains("/api/v1/themes/{id}", swagger);
        Assert.Contains("/api/v1/themes/{id}/status", swagger);
        Assert.Contains("/api/v1/themes/{id}/select-current", swagger);
        Assert.Contains("/api/v1/themes/current", swagger);
        Assert.Contains("/api/v1/themes/{id}/preview", swagger);
        Assert.Contains("/api/v1/themes/{id}/assets/{assetKey}", swagger);
    }
}
