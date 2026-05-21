using System.Net;
using System.Net.Http.Json;
using AtithiSuite.API.Tests.TestSupport;
using AtithiSuite.Application.DTOs.Localization;
using Xunit;

namespace AtithiSuite.API.Tests.Localization;

public sealed class LocalizationEndpointTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public LocalizationEndpointTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Languages_endpoint_defaults_content_language_to_english()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/v1/localization/languages");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("en-IN", response.Content.Headers.ContentLanguage.Single());
        var languages = await response.Content.ReadFromJsonAsync<List<SupportedLanguageDto>>();
        Assert.Contains(languages!, language => language.LanguageCode == "mr-IN");
    }

    [Fact]
    public async Task Languages_endpoint_uses_accept_language_for_content_language()
    {
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("mr-IN");

        var response = await client.GetAsync("/api/v1/localization/languages");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("mr-IN", response.Content.Headers.ContentLanguage.Single());
    }

}
