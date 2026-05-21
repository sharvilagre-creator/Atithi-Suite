using Xunit;

namespace AtithiSuite.API.Tests.IdentityAccess;

public sealed class SecurityAuditSessionTests
{
    [Fact]
    public void SecurityController_ExposesAuditSessionAndPermissionChangeOperations()
    {
        var controller = File.ReadAllText(IdentityAccessTestPaths.Source("src", "AtithiSuite.API", "Controllers", "SecurityController.cs"));
        var service = File.ReadAllText(IdentityAccessTestPaths.Source("src", "AtithiSuite.Application", "Services", "IdentityAccessService.cs"));
        var repository = File.ReadAllText(IdentityAccessTestPaths.Source("src", "AtithiSuite.Infrastructure", "Repositories", "IdentityAccessRepository.cs"));

        Assert.Contains("\"login-activity\"", controller);
        Assert.Contains("\"active-sessions\"", controller);
        Assert.Contains("\"sessions/{sessionId:guid}/revoke\"", controller);
        Assert.Contains("\"audit-logs\"", controller);
        Assert.Contains("\"permission-change-log\"", controller);

        Assert.Contains("ListLoginActivityAsync", service);
        Assert.Contains("ListSessionsAsync", service);
        Assert.Contains("RevokeSessionAsync", service);
        Assert.Contains("ListAuditLogsAsync", service);

        Assert.Contains("dbo.sp_IdentityAccess_LoginActivity_List", repository);
        Assert.Contains("dbo.sp_IdentityAccess_UserSessions_List", repository);
        Assert.Contains("dbo.sp_IdentityAccess_UserSession_Revoke", repository);
        Assert.Contains("dbo.sp_IdentityAccess_Audit_List", repository);
    }
}
