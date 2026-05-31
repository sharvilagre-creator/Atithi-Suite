using System.Net;
using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.IdentityAccess;

public sealed class IdentityAccessOpenApiTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public IdentityAccessOpenApiTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task SwaggerJson_ExposesIdentityAccessEndpoints()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/swagger/v1/swagger.json");
        var swagger = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        string[] paths =
        [
            "/api/v1/auth/staff/login",
            "/api/v1/auth/staff/refresh",
            "/api/v1/auth/staff/logout",
            "/api/v1/auth/staff/forgot-password",
            "/api/v1/auth/staff/reset-password",
            "/api/v1/auth/staff/change-password",
            "/api/v1/auth/me",
            "/api/v1/customer/auth/request-otp",
            "/api/v1/customer/auth/verify-otp",
            "/api/v1/customer/auth/refresh-token",
            "/api/v1/customer/me",
            "/api/v1/security/users",
            "/api/v1/security/roles",
            "/api/v1/security/permissions",
            "/api/v1/security/customer-accounts",
            "/api/v1/security/login-activity",
            "/api/v1/security/active-sessions",
            "/api/v1/security/audit-logs"
        ];

        foreach (var path in paths)
        {
            Assert.Contains(path, swagger);
        }
    }
}
