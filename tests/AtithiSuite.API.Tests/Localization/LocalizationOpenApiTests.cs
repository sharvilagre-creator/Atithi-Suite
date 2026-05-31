using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.Localization;

public sealed class LocalizationOpenApiTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public LocalizationOpenApiTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Swagger_documents_accept_language_header()
    {
        using var client = _factory.CreateClient();

        var swagger = await client.GetStringAsync("/swagger/v1/swagger.json");

        Assert.Contains("\"Accept-Language\"", swagger, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("en-IN", swagger, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("mr-IN", swagger, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Swagger_documents_master_translation_endpoints()
    {
        using var client = _factory.CreateClient();

        var swagger = await client.GetStringAsync("/swagger/v1/swagger.json");

        Assert.Contains("/api/v1/localization/entity-translations", swagger, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("/api/v1/room-types/{roomTypeId}/translations", swagger, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("/api/v1/amenities/{id}/translations", swagger, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("/api/v1/rate-plans/{id}/translations", swagger, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("/api/v1/hotels/{hotelId}/content-translations", swagger, StringComparison.OrdinalIgnoreCase);
    }
}
