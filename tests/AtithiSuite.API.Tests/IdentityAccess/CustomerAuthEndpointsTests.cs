using Xunit;

namespace AtithiSuite.API.Tests.IdentityAccess;

public sealed class CustomerAuthEndpointsTests
{
    [Fact]
    public void CustomerAuthController_ExposesOtpRefreshLogoutAndMeRoutes()
    {
        var source = File.ReadAllText(IdentityAccessTestPaths.Source("src", "AtithiSuite.API", "Controllers", "CustomerAuthController.cs"));

        string[] routes =
        [
            "request-otp",
            "verify-otp",
            "refresh",
            "refresh-token",
            "logout",
            "/api/v1/customer/me"
        ];

        foreach (var route in routes)
        {
            Assert.Contains($"\"{route}\"", source);
        }

        Assert.Contains("customer.self-service", source);
        Assert.Contains("customerRefreshToken", source);
        Assert.Contains("HttpOnly = true", source);
    }
}
