using Xunit;

namespace AtithiSuite.API.Tests.IdentityAccess;

public sealed class StaffAuthEndpointsTests
{
    [Fact]
    public void AuthV1Controller_ExposesRequiredStaffAuthenticationRoutes()
    {
        var source = File.ReadAllText(IdentityAccessTestPaths.Source("src", "AtithiSuite.API", "Controllers", "AuthV1Controller.cs"));

        string[] routes =
        [
            "staff/login",
            "staff/refresh",
            "staff/logout",
            "staff/forgot-password",
            "staff/reset-password",
            "staff/change-password",
            "me",
            "staff/mfa/verify"
        ];

        foreach (var route in routes)
        {
            Assert.Contains($"\"{route}\"", source);
        }

        Assert.Contains("SetRefreshCookie", source);
        Assert.Contains("VerifyMfaAsync", source);
        Assert.DoesNotContain("MfaPreparedForLater", source);
        Assert.Contains("HttpOnly = true", source);
        Assert.Contains("SameSite = SameSiteMode.Strict", source);
    }
}
