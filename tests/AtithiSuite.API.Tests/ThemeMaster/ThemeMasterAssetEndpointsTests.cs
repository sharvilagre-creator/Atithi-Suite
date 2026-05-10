using System.Net;
using System.Net.Http.Json;
using System.Net.Http.Headers;
using System.Text.Json;
using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.ThemeMaster;

public class ThemeMasterAssetEndpointsTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public ThemeMasterAssetEndpointsTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task UploadThemeAsset_PersistsMetadataAndUsesPublicPath()
    {
        await _factory.ResetDatabaseAsync(ThemeMasterTestData.SeedThemeMaster);
        var client = _factory.CreateAuthorizedClient();

        using var form = new MultipartFormDataContent();
        using var file = new ByteArrayContent([1, 2, 3, 4]);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        form.Add(file, "file", "logo.png");

        var response = await client.PostAsync($"/api/v1/themes/{ThemeMasterTestData.AlternateThemeId}/assets/site.logo", form);
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();

        response.EnsureSuccessStatusCode();
        Assert.Equal("site.logo", payload.GetProperty("key").GetString());
        Assert.Equal("logo.png", payload.GetProperty("originalFileName").GetString());
        Assert.Equal("image/png", payload.GetProperty("contentType").GetString());
        Assert.StartsWith("/theme-assets/", payload.GetProperty("publicUrl").GetString());
    }

    [Fact]
    public async Task UploadThemeAsset_WithUnsupportedType_ReturnsBadRequest()
    {
        await _factory.ResetDatabaseAsync(ThemeMasterTestData.SeedThemeMaster);
        var client = _factory.CreateAuthorizedClient();

        using var form = new MultipartFormDataContent();
        using var file = new ByteArrayContent([1, 2, 3, 4]);
        file.Headers.ContentType = new MediaTypeHeaderValue("text/plain");
        form.Add(file, "file", "logo.txt");

        var response = await client.PostAsync($"/api/v1/themes/{ThemeMasterTestData.AlternateThemeId}/assets/site.logo", form);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UploadThemeAsset_WithUnsupportedAssetKey_ReturnsBadRequest()
    {
        await _factory.ResetDatabaseAsync(ThemeMasterTestData.SeedThemeMaster);
        var client = _factory.CreateAuthorizedClient();

        using var form = new MultipartFormDataContent();
        using var file = new ByteArrayContent([1, 2, 3, 4]);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        form.Add(file, "file", "logo.png");

        var response = await client.PostAsync($"/api/v1/themes/{ThemeMasterTestData.AlternateThemeId}/assets/unknown.asset", form);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
