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
}
