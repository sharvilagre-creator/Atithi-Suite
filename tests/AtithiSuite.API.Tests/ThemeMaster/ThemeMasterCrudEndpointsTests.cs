using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.ThemeMaster;

public class ThemeMasterCrudEndpointsTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public ThemeMasterCrudEndpointsTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task GetThemes_ReturnsFilteredThemesAndCurrentFlag()
    {
        await _factory.ResetDatabaseAsync(ThemeMasterTestData.SeedThemeMaster);
        var client = _factory.CreateAuthorizedClient();

        var response = await client.GetAsync("/api/v1/themes?search=ocean&status=Active&page=1&size=10");

        response.EnsureSuccessStatusCode();
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        var theme = payload.GetProperty("items").EnumerateArray().Single();
        Assert.Equal("Ocean Blue", theme.GetProperty("themeName").GetString());
        Assert.True(theme.GetProperty("isCurrent").GetBoolean());
    }

    [Fact]
    public async Task CreateTheme_WithDuplicateName_ReturnsConflict()
    {
        await _factory.ResetDatabaseAsync(ThemeMasterTestData.SeedThemeMaster);
        var client = _factory.CreateAuthorizedClient();

        var response = await client.PostAsJsonAsync("/api/v1/themes", new
        {
            themeName = " ocean blue ",
            status = "Active"
        });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task CreateUpdateDeleteTheme_CompletesMasterFlow()
    {
        await _factory.ResetDatabaseAsync(ThemeMasterTestData.SeedThemeMaster);
        var client = _factory.CreateAuthorizedClient();

        var create = await client.PostAsJsonAsync("/api/v1/themes", new
        {
            themeName = "Forest Light",
            status = "Active",
            settings = new[]
            {
                new { key = "site.background.color", value = "#f1f8f4" },
                new { key = "header.background.color", value = "#0f5132" },
                new { key = "branding.titleText", value = "Forest Console" }
            }
        });
        var created = await create.Content.ReadFromJsonAsync<JsonElement>();
        var id = created.GetProperty("id").GetGuid();
        var settings = created.GetProperty("settings").EnumerateArray().ToList();
        Assert.Equal(195, settings.Count);
        Assert.Contains(settings, x => x.GetProperty("key").GetString() == "branding.titleText" && x.GetProperty("value").GetString() == "Forest Console");
        Assert.Contains(settings, x => x.GetProperty("key").GetString() == "status.active.background.color" && x.GetProperty("value").GetString() == "#e8f7ee");

        var update = await client.PutAsJsonAsync($"/api/v1/themes/{id}", new
        {
            themeName = "Forest Night",
            status = "Inactive",
            settings = new[]
            {
                new { key = "site.background.color", value = "#102a1d" },
                new { key = "header.background.color", value = "#07170f" },
                new { key = "branding.titleText", value = "Forest Night Console" }
            }
        });
        var getUpdated = await client.GetAsync($"/api/v1/themes/{id}");
        var updated = await getUpdated.Content.ReadFromJsonAsync<JsonElement>();
        var delete = await client.DeleteAsync($"/api/v1/themes/{id}");

        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        Assert.True(update.StatusCode == HttpStatusCode.NoContent, await update.Content.ReadAsStringAsync());
        Assert.Equal("Forest Night", updated.GetProperty("themeName").GetString());
        Assert.Equal("Inactive", updated.GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
    }
}
