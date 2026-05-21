using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.ThemeMaster;

public class ThemeMasterSettingsEndpointsTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public ThemeMasterSettingsEndpointsTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task CreateTheme_WithPartialSettings_CreatesAllGuidedDefaults()
    {
        await _factory.ResetDatabaseAsync();
        var client = _factory.CreateAuthorizedClient();

        var response = await client.PostAsJsonAsync("/api/v1/themes", new
        {
            themeName = "Partial Settings",
            status = "Active",
            settings = new[]
            {
                new { key = "site.background.color", value = "#123456" },
                new { key = "branding.titleText", value = "Partial Console" }
            }
        });

        response.EnsureSuccessStatusCode();
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        var settings = payload.GetProperty("settings").EnumerateArray().ToList();

        Assert.Equal(195, settings.Count);
        Assert.Contains(settings, x => x.GetProperty("key").GetString() == "site.background.color" && x.GetProperty("value").GetString() == "#123456");
        Assert.Contains(settings, x => x.GetProperty("key").GetString() == "menu.background.color" && x.GetProperty("value").GetString() == "#E0E0E0");
        Assert.Contains(settings, x => x.GetProperty("key").GetString() == "button.primary.background.color" && x.GetProperty("value").GetString() == "#0b5e92");
        Assert.Contains(settings, x => x.GetProperty("key").GetString() == "planner.booking.confirmed.color" && x.GetProperty("value").GetString() == "#17633a");
    }

    [Fact]
    public async Task UpdateTheme_PersistsSettingsForReload()
    {
        await _factory.ResetDatabaseAsync();
        var client = _factory.CreateAuthorizedClient();

        var create = await client.PostAsJsonAsync("/api/v1/themes", new
        {
            themeName = "Amber Desk",
            status = "Active"
        });
        var created = await create.Content.ReadFromJsonAsync<JsonElement>();
        var id = created.GetProperty("id").GetGuid();

        var update = await client.PutAsJsonAsync($"/api/v1/themes/{id}", new
        {
            themeName = "Amber Desk",
            status = "Active",
            settings = new[]
            {
                new { key = "form.control.background.color", value = "#fff7e6" },
                new { key = "form.label.font", value = """{"family":"Arial","size":"14","weight":"600","color":"#221100"}""" }
            }
        });
        var reload = await client.GetAsync($"/api/v1/themes/{id}");
        var payload = await reload.Content.ReadFromJsonAsync<JsonElement>();
        var settings = payload.GetProperty("settings").EnumerateArray().ToList();

        Assert.True(update.StatusCode == HttpStatusCode.NoContent, await update.Content.ReadAsStringAsync());
        Assert.Contains(settings, x => x.GetProperty("key").GetString() == "form.control.background.color" && x.GetProperty("value").GetString() == "#fff7e6");
        Assert.Contains(settings, x => x.GetProperty("key").GetString() == "form.label.font" && x.GetProperty("value").GetString()!.Contains("Arial"));
    }

    [Fact]
    public async Task CreateTheme_WithUnsupportedSetting_ReturnsBadRequest()
    {
        await _factory.ResetDatabaseAsync();
        var client = _factory.CreateAuthorizedClient();

        var response = await client.PostAsJsonAsync("/api/v1/themes", new
        {
            themeName = "Unsupported Setting",
            status = "Active",
            settings = new[] { new { key = "unknown.setting", value = "#ffffff" } }
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
