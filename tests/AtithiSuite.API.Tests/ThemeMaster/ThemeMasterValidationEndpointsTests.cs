using System.Net;
using System.Net.Http.Json;
using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.ThemeMaster;

public class ThemeMasterValidationEndpointsTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public ThemeMasterValidationEndpointsTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task CreateTheme_WithInvalidColor_ReturnsBadRequest()
    {
        await _factory.ResetDatabaseAsync();
        var client = _factory.CreateAuthorizedClient();

        var response = await client.PostAsJsonAsync("/api/v1/themes", new
        {
            themeName = "Invalid Color Theme",
            status = "Active",
            settings = new[] { new { key = "site.background.color", value = "blue" } }
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task DeleteCurrentTheme_ReturnsConflict()
    {
        await _factory.ResetDatabaseAsync(ThemeMasterTestData.SeedThemeMaster);
        var client = _factory.CreateAuthorizedClient();

        var response = await client.DeleteAsync($"/api/v1/themes/{ThemeMasterTestData.ActiveThemeId}");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task DeactivateCurrentTheme_ReturnsConflict()
    {
        await _factory.ResetDatabaseAsync(ThemeMasterTestData.SeedThemeMaster);
        var client = _factory.CreateAuthorizedClient();

        var response = await client.PatchAsJsonAsync($"/api/v1/themes/{ThemeMasterTestData.ActiveThemeId}/status", new
        {
            status = "Inactive"
        });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }
}
