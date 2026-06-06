using System.Net;
using System.Net.Http.Json;
using AtithiSuite.API.Tests.TestSupport;
using AtithiSuite.Application.DTOs.Customer;
using AtithiSuite.Application.DTOs.Localization;
using AtithiSuite.Application.DTOs.SystemAdministration;
using Xunit;

namespace AtithiSuite.API.Tests.Localization;

public sealed class LocalizedMessageTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public LocalizedMessageTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Validation_filter_returns_localized_message_and_stable_error_codes()
    {
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.TryAddWithoutValidation("Accept-Language", "mr-IN");

        var response = await client.PostAsJsonAsync("/api/v1/auth/staff/login", new { email = "", password = "" });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Contains("mr-IN", response.Content.Headers.ContentLanguage);

        var payload = await response.Content.ReadFromJsonAsync<ApiErrorResponse>();
        Assert.NotNull(payload);
        Assert.False(payload!.Success);
        Assert.NotEqual("Validation failed.", payload.Message);
        Assert.Contains(payload.Errors, error =>
            error.Code == "VALIDATION_REQUIRED" &&
            error.Field == "Email" &&
            !string.Equals(error.Message, "Email is required.", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Customer_language_endpoint_localizes_business_error_message()
    {
        using var client = _factory.CreateAuthorizedClient("Customer");
        client.DefaultRequestHeaders.TryAddWithoutValidation("Accept-Language", "mr-IN");

        var response = await client.PutAsJsonAsync(
            "/api/v1/customer/me/language",
            new UpdateLanguagePreferenceRequest { LanguageCode = "mr-IN" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("mr-IN", response.Content.Headers.ContentLanguage);

        var payload = await response.Content.ReadFromJsonAsync<CustomerApiErrorResponse>();
        Assert.NotNull(payload);
        Assert.False(payload!.Success);
        Assert.Equal("CUSTOMER_ACCOUNT_MISSING", payload.MessageCode);
        Assert.NotEqual("Customer account identity is missing.", payload.Message);
    }
}
