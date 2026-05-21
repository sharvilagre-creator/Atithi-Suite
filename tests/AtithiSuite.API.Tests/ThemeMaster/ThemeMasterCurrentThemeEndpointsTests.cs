using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.ThemeMaster;

public class ThemeMasterCurrentThemeEndpointsTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public ThemeMasterCurrentThemeEndpointsTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task GetCurrentTheme_WithoutSelection_ReturnsDefaultThemeForAnonymousUsers()
    {
        await _factory.ResetDatabaseAsync();
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/v1/themes/current");

        response.EnsureSuccessStatusCode();
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Default", payload.GetProperty("themeName").GetString());
        Assert.Equal("Atithi Suite", payload.GetProperty("titleText").GetString());
        Assert.True(payload.GetProperty("cssVariables").TryGetProperty("--atithi-header-background-color", out _));
        Assert.True(payload.GetProperty("cssVariables").TryGetProperty("--atithi-button-primary-background-color", out _));
        Assert.True(payload.GetProperty("cssVariables").TryGetProperty("--atithi-planner-booking-confirmed-color", out _));
    }

    [Fact]
    public async Task GetCurrentTheme_WithSelection_ReturnsSelectedThemeLookAndFeel()
    {
        await _factory.ResetDatabaseAsync(ThemeMasterTestData.SeedThemeMaster);
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/v1/themes/current");

        response.EnsureSuccessStatusCode();
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(ThemeMasterTestData.ActiveThemeId, payload.GetProperty("id").GetGuid());
        Assert.Equal("Ocean Console", payload.GetProperty("titleText").GetString());
        Assert.Equal("#004477", payload.GetProperty("cssVariables").GetProperty("--atithi-header-background-color").GetString());
        Assert.Equal("#0b5e92", payload.GetProperty("cssVariables").GetProperty("--atithi-button-primary-background-color").GetString());
        Assert.Equal("/theme-assets/ocean-logo.png", payload.GetProperty("assets").GetProperty("siteLogoUrl").GetString());
        Assert.Equal("#abcdef", payload.GetProperty("tileBackgrounds").GetProperty("clients").GetProperty("color").GetString());
    }

    [Fact]
    public async Task SelectCurrentTheme_RejectsInactiveThemes()
    {
        await _factory.ResetDatabaseAsync(ThemeMasterTestData.SeedThemeMaster);
        var client = _factory.CreateAuthorizedClient();

        var response = await client.PostAsync($"/api/v1/themes/{ThemeMasterTestData.InactiveThemeId}/select-current", null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task SelectCurrentTheme_ChangesCurrentTheme()
    {
        await _factory.ResetDatabaseAsync(ThemeMasterTestData.SeedThemeMaster);
        var client = _factory.CreateAuthorizedClient();

        var select = await client.PostAsync($"/api/v1/themes/{ThemeMasterTestData.AlternateThemeId}/select-current", null);
        var current = await client.GetAsync("/api/v1/themes/current");
        var payload = await current.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.NoContent, select.StatusCode);
        Assert.Equal(ThemeMasterTestData.AlternateThemeId, payload.GetProperty("id").GetGuid());
        Assert.Equal("Amber Desk", payload.GetProperty("themeName").GetString());
    }
}
