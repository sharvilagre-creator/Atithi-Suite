using System.Security.Claims;
using AtithiSuite.API.Auth;
using Microsoft.AspNetCore.Authorization;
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
        Assert.Contains("permission", source);
        Assert.Contains("HasPermissionAsync", source);
        Assert.Contains("HasHotelAccessAsync", source);
    }

    [Fact]
    public async Task PermissionAuthorization_RequiresExplicitPermissionClaim()
    {
        var requirement = new PermissionRequirement(ProductionPermissions.PlannerOverlayView);
        var handler = new PermissionAuthorizationHandler();

        var adminWithoutPermission = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.Role, "Admin")],
            "Test"));
        var deniedContext = new AuthorizationHandlerContext([requirement], adminWithoutPermission, resource: null);

        await handler.HandleAsync(deniedContext);

        Assert.False(deniedContext.HasSucceeded);

        var userWithPermission = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim("permission", "PLANNER.OVERLAY.VIEW")],
            "Test"));
        var allowedContext = new AuthorizationHandlerContext([requirement], userWithPermission, resource: null);

        await handler.HandleAsync(allowedContext);

        Assert.True(allowedContext.HasSucceeded);
    }
}
