using Xunit;

namespace AtithiSuite.API.Tests.IdentityAccess;

public sealed class SecurityControllerTests
{
    [Fact]
    public void SecurityController_ExposesAdministrationRoutesWithPermissionPolicies()
    {
        var source = File.ReadAllText(IdentityAccessTestPaths.Source("src", "AtithiSuite.API", "Controllers", "SecurityController.cs"));

        string[] routes =
        [
            "users",
            "roles",
            "permissions",
            "roles/{roleId:int}/permissions",
            "roles/{roleId:int}/menus",
            "users/{userId:guid}/hotel-access",
            "customer-accounts",
            "login-activity",
            "active-sessions",
            "sessions/{sessionId:guid}/revoke",
            "audit-logs",
            "permission-change-log"
        ];

        foreach (var route in routes)
        {
            Assert.Contains($"\"{route}\"", source);
        }

        string[] permissions =
        [
            "user.view",
            "user.manage",
            "user.lock",
            "role.manage",
            "permission.manage",
            "menu-access.manage",
            "hotel-access.manage",
            "customer.account.view",
            "session.manage",
            "audit.view"
        ];

        foreach (var permission in permissions)
        {
            Assert.Contains($"RequirePermission(\"{permission}\")", source);
        }
    }

    [Fact]
    public void SecurityController_PassesActorIdentityToHierarchyScopedQueries()
    {
        var source = File.ReadAllText(IdentityAccessTestPaths.Source("src", "AtithiSuite.API", "Controllers", "SecurityController.cs"));

        Assert.Contains("ListUsersAsync(query, CurrentUserId()", source);
        Assert.Contains("GetUserAsync(userId, CurrentUserId()", source);
        Assert.Contains("ListRolesAsync(CurrentUserId()", source);
        Assert.Contains("GetRolePermissionsAsync(roleId, CurrentUserId()", source);
        Assert.Contains("GetRoleMenusAsync(roleId, CurrentUserId()", source);
        Assert.Contains("GetHotelAccessAsync(userId, CurrentUserId()", source);
        Assert.Contains("ListSessionsAsync(query, CurrentUserId()", source);
    }
}
