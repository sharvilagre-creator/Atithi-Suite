using Xunit;

namespace AtithiSuite.API.Tests.IdentityAccess;

public sealed class IdentityAccessRepositoryStoredProcedureTests
{
    [Fact]
    public void Repository_calls_identity_access_stored_procedures_for_data_operations()
    {
        var source = File.ReadAllText(RepositoryPath());

        Assert.DoesNotContain("CommandType.Text", source, StringComparison.OrdinalIgnoreCase);

        string[] requiredProcedureNames =
        [
            "dbo.sp_IdentityAccess_Me_Get",
            "dbo.sp_IdentityAccess_User_Save",
            "dbo.sp_IdentityAccess_User_SetRoles",
            "dbo.sp_IdentityAccess_Role_Save",
            "dbo.sp_IdentityAccess_RolePermissions_Set",
            "dbo.sp_IdentityAccess_RoleMenuPermissions_Set",
            "dbo.sp_IdentityAccess_User_SetHotelAccess",
            "dbo.sp_IdentityAccess_CustomerOtp_Create",
            "dbo.sp_IdentityAccess_CustomerAccount_GetOrCreate",
            "dbo.sp_IdentityAccess_RefreshToken_Create",
            "dbo.sp_IdentityAccess_LoginActivity_List",
            "dbo.sp_IdentityAccess_UserSession_Get",
            "dbo.sp_IdentityAccess_UserSessions_List",
            "dbo.sp_IdentityAccess_Audit_List"
        ];

        foreach (var procedureName in requiredProcedureNames)
        {
            Assert.Contains(procedureName, source, StringComparison.OrdinalIgnoreCase);
        }

        Assert.Contains("new { ActorUserId = actorUserId }", source, StringComparison.OrdinalIgnoreCase);
    }

    private static string RepositoryPath() =>
        IdentityAccessTestPaths.Source("src", "AtithiSuite.Infrastructure", "Repositories", "IdentityAccessRepository.cs");
}
