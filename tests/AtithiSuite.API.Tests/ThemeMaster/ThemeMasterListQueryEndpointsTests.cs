using System.Net.Http.Json;
using System.Text.Json;
using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.ThemeMaster;

public class ThemeMasterListQueryEndpointsTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public ThemeMasterListQueryEndpointsTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task GetThemes_AppliesStatusFilterSortAndPagingBounds()
    {
        await _factory.ResetDatabaseAsync(ThemeMasterTestData.SeedThemeMaster);
        var client = _factory.CreateAuthorizedClient();

        var response = await client.GetAsync("/api/v1/themes?status=Active&sort=status&page=1&size=1");

        response.EnsureSuccessStatusCode();
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(2, payload.GetProperty("totalCount").GetInt32());
        Assert.Equal(1, payload.GetProperty("items").GetArrayLength());
        Assert.Equal(1, payload.GetProperty("size").GetInt32());
    }

    [Fact]
    public async Task GetThemes_ReturnsEmptyResultWhenSearchDoesNotMatch()
    {
        await _factory.ResetDatabaseAsync(ThemeMasterTestData.SeedThemeMaster);
        var client = _factory.CreateAuthorizedClient();

        var response = await client.GetAsync("/api/v1/themes?search=no-match");

        response.EnsureSuccessStatusCode();
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(0, payload.GetProperty("totalCount").GetInt32());
        Assert.Empty(payload.GetProperty("items").EnumerateArray());
    }
}
