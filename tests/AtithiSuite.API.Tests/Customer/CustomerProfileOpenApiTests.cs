using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.Customer;

public class CustomerProfileOpenApiTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public CustomerProfileOpenApiTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task SwaggerJson_ExposesCustomerProfileEndpoints()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/swagger/v1/swagger.json");
        var swagger = await response.Content.ReadAsStringAsync();

        response.EnsureSuccessStatusCode();
        var expectedPaths = new[]
        {
            "/api/v1/customer/auth/request-otp",
            "/api/v1/customer/auth/verify-otp",
            "/api/v1/customer/auth/refresh",
            "/api/v1/customer/auth/refresh-token",
            "/api/v1/customer/auth/logout",
            "/api/v1/customer/me",
            "/api/v1/customer/profile",
            "/api/v1/customer/language",
            "/api/v1/customer/notification-preferences"
        };

        foreach (var path in expectedPaths)
        {
            Assert.Contains(path, swagger);
        }

        Assert.Contains("CustomerOtpRequestDto", swagger);
        Assert.Contains("CustomerOtpVerifyRequest", swagger);
        Assert.Contains("CustomerProfileDto", swagger);
        Assert.Contains("CustomerProfileUpdateRequest", swagger);
        Assert.Contains("CustomerNotificationPreferencesDto", swagger);
    }
}
