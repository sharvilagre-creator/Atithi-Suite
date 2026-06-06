using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.Customer;

public class CustomerMobileOpenApiTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public CustomerMobileOpenApiTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task SwaggerJson_ExposesMobileReadinessEndpoints()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/swagger/v1/swagger.json");
        var swagger = await response.Content.ReadAsStringAsync();

        response.EnsureSuccessStatusCode();
        var expectedPaths = new[]
        {
            "/api/v1/mobile/app-config",
            "/api/v1/mobile/devices/register",
            "/api/v1/mobile/devices/unregister",
            "/api/v1/mobile/notifications",
            "/api/v1/mobile/notifications/{notificationId}/read"
        };

        foreach (var path in expectedPaths)
        {
            Assert.Contains(path, swagger);
        }

        Assert.Contains("X-App-Version", swagger);
        Assert.Contains("X-Device-Id", swagger);
        Assert.Contains("X-Platform", swagger);
        Assert.Contains("MobileAppConfigDto", swagger);
        Assert.Contains("MobileDeviceRegistrationRequest", swagger);
        Assert.Contains("MobileNotificationReadResponse", swagger);
    }
}
