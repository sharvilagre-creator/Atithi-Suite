using System.Net;
using System.Net.Http.Json;
using AtithiSuite.API.Tests.TestSupport;
using AtithiSuite.Application.DTOs.Customer;
using AtithiSuite.Application.DTOs.Localization;
using Xunit;

namespace AtithiSuite.API.Tests.Localization;

public sealed class LanguagePreferenceEndpointsTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public LanguagePreferenceEndpointsTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task User_language_endpoint_persists_preference()
    {
        using var client = _factory.CreateAuthorizedClient("Admin");

        var saveResponse = await client.PutAsJsonAsync("/api/v1/users/me/language", new UpdateLanguagePreferenceRequest { LanguageCode = "mr" });
        var getResponse = await client.GetAsync("/api/v1/users/me/language");

        Assert.Equal(HttpStatusCode.OK, saveResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        var saved = await saveResponse.Content.ReadFromJsonAsync<LanguagePreferenceResponse>();
        var fetched = await getResponse.Content.ReadFromJsonAsync<LanguagePreferenceResponse>();
        Assert.Equal("mr-IN", saved!.LanguageCode);
        Assert.Equal("mr-IN", fetched!.LanguageCode);
    }

    [Fact]
    public async Task Customer_language_endpoint_persists_preference()
    {
        using var client = _factory.CreateCustomerClient();

        var saveResponse = await client.PutAsJsonAsync("/api/v1/customer/me/language", new UpdateLanguagePreferenceRequest { LanguageCode = "mr-IN" });
        var getResponse = await client.GetAsync("/api/v1/customer/me/language");

        Assert.Equal(HttpStatusCode.OK, saveResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        var saved = await saveResponse.Content.ReadFromJsonAsync<CustomerApiResponse<LanguagePreferenceResponse>>();
        var fetched = await getResponse.Content.ReadFromJsonAsync<CustomerApiResponse<LanguagePreferenceResponse>>();
        Assert.Equal("mr-IN", saved!.Data!.LanguageCode);
        Assert.Equal("mr-IN", fetched!.Data!.LanguageCode);
    }
}
