using Xunit;

namespace AtithiSuite.API.Tests.IdentityAccess;

public sealed class PermissionAuthorizationTests
{
    [Fact]
    public void PermissionAuthorization_ProvidesDynamicPermissionAndHotelAccessPolicies()
    {
        var source = File.ReadAllText(IdentityAccessTestPaths.Source("src", "AtithiSuite.API", "Auth", "PermissionAuthorization.cs"));

        Assert.Contains("RequirePermissionAttribute", source);
        Assert.Contains("PermissionPolicyProvider", source);
        Assert.Contains("PermissionAuthorizationHandler", source);
        Assert.Contains("RequireHotelAccessAttribute", source);
        Assert.Contains("HotelAccessAuthorizationHandler", source);
        Assert.Contains("PolicyPrefix = \"Permission:\"", source);
        Assert.Contains("hotel.access", source);
        Assert.Contains("HasClaim(\"permission\"", source);
        Assert.Contains("HasHotelAccessAsync", source);
    }
}
