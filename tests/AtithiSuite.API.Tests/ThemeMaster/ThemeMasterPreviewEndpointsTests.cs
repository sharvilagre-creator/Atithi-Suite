using System.Net.Http.Json;
using System.Text.Json;
using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.ThemeMaster;

public class ThemeMasterPreviewEndpointsTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public ThemeMasterPreviewEndpointsTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task GetThemePreview_ReturnsThemeLookAndFeelWithoutChangingCurrentSelection()
    {
        await _factory.ResetDatabaseAsync(ThemeMasterTestData.SeedThemeMaster);
        var client = _factory.CreateAuthorizedClient();

        var preview = await client.GetAsync($"/api/v1/themes/{ThemeMasterTestData.AlternateThemeId}/preview");
        var previewPayload = await preview.Content.ReadFromJsonAsync<JsonElement>();
        var current = await client.GetAsync("/api/v1/themes/current");
        var currentPayload = await current.Content.ReadFromJsonAsync<JsonElement>();

        preview.EnsureSuccessStatusCode();
        current.EnsureSuccessStatusCode();
        Assert.Equal(ThemeMasterTestData.AlternateThemeId, previewPayload.GetProperty("id").GetGuid());
        Assert.Equal("Amber Desk", previewPayload.GetProperty("themeName").GetString());
        Assert.Equal(ThemeMasterTestData.ActiveThemeId, currentPayload.GetProperty("id").GetGuid());
    }
}
