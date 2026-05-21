using Xunit;

namespace AtithiSuite.API.Tests.IdentityAccess;

public sealed class IdentityAccessSqlScriptTests
{
    [Fact]
    public void Migration_creates_required_identity_access_tables()
    {
        var sql = File.ReadAllText(IdentityAccessSqlPath());

        string[] requiredTables =
        [
            "dbo.Permissions",
            "dbo.RolePermissions",
            "dbo.Menus",
            "dbo.RoleMenuPermissions",
            "dbo.CustomerAccounts",
            "dbo.CustomerOtpRequests",
            "dbo.LoginActivityLogs",
            "dbo.UserSessions",
            "dbo.RefreshTokens",
            "dbo.UserMfaMethods",
            "dbo.PasswordResetTokens",
            "dbo.AuditLogs"
        ];

        foreach (var table in requiredTables)
        {
            Assert.Contains(table, sql, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void Migration_exposes_core_identity_access_stored_procedures()
    {
        var sql = File.ReadAllText(IdentityAccessSqlPath());

        string[] requiredProcedures =
        [
            "sp_IdentityAccess_User_Save",
            "sp_IdentityAccess_Role_Save",
            "sp_IdentityAccess_RolePermissions_Set",
            "sp_IdentityAccess_RoleMenuPermissions_Set",
            "sp_IdentityAccess_User_SetHotelAccess",
            "sp_IdentityAccess_User_GetByIdentifier",
            "sp_IdentityAccess_CustomerOtp_Create",
            "sp_IdentityAccess_CustomerOtp_MarkAttempt",
            "sp_IdentityAccess_CustomerAccount_GetOrCreate",
            "sp_IdentityAccess_RefreshToken_Create",
            "sp_IdentityAccess_RefreshToken_Revoke",
            "sp_IdentityAccess_LoginActivity_Insert",
            "sp_IdentityAccess_Audit_Insert"
        ];

        foreach (var procedure in requiredProcedures)
        {
            Assert.Contains($"PROCEDURE dbo.{procedure}", sql, StringComparison.OrdinalIgnoreCase);
        }
    }

    private static string IdentityAccessSqlPath() =>
        IdentityAccessTestPaths.Source("src", "AtithiSuite.Infrastructure", "Persistence", "Sql", "IdentityAccess", "identity-access-module.sql");
}
