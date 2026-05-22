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

    [Fact]
    public void Customer_account_list_procedure_matches_repository_parameters()
    {
        var sql = File.ReadAllText(IdentityAccessSqlPath());

        var start = sql.IndexOf("CREATE OR ALTER PROCEDURE dbo.sp_IdentityAccess_CustomerAccounts_List", StringComparison.OrdinalIgnoreCase);
        Assert.True(start >= 0, "Customer account list procedure is missing.");
        var end = sql.IndexOf("CREATE OR ALTER PROCEDURE dbo.sp_IdentityAccess_LoginActivity_List", start, StringComparison.OrdinalIgnoreCase);
        Assert.True(end > start, "Could not isolate customer account list procedure.");
        var procedure = sql[start..end];

        Assert.Contains("@Search NVARCHAR(100) = NULL", procedure, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("@Status NVARCHAR(20) = NULL", procedure, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("@PageNumber INT = 1", procedure, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("@PageSize INT = 25", procedure, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Identity_audit_procedures_use_normalized_production_audit_columns()
    {
        var sql = File.ReadAllText(IdentityAccessSqlPath());

        Assert.Contains("INSERT INTO dbo.AuditLogs (UserId, ActionType, EntityName, EntityId, HotelId, TraceId, IpAddress, UserAgent, OldValueJson, NewValueJson)", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("a.Id AS AuditLogId", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("a.UserId AS ActorUserId", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("a.ActionType AS Action", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("a.TraceId AS CorrelationId", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("a.OldValueJson AS BeforeValue", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("a.NewValueJson AS AfterValue", sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Migration_seeds_full_database_driven_navigation_catalog()
    {
        var sql = File.ReadAllText(IdentityAccessSqlPath());

        string[] expectedMenuCodes =
        [
            "ADMIN_MASTERS_SETUP",
            "ADMIN_SYSTEM_ADMINISTRATION",
            "ADMIN_FRONT_OFFICE",
            "ADMIN_BILLING_PAYMENTS",
            "ADMIN_HOUSEKEEPING_MAINTENANCE",
            "ADMIN_REPORTS",
            "ADMIN_COMMUNICATION",
            "ADMIN_SETTINGS",
            "OWNER_MASTERS_SETUP",
            "OWNER_COMMUNICATION",
            "OWNER_SETTINGS"
        ];

        foreach (var menuCode in expectedMenuCodes)
        {
            Assert.Contains(menuCode, sql, StringComparison.OrdinalIgnoreCase);
        }

        Assert.Contains("AdminNavigation", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("OwnerNavigation", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("@MenuPermissionSeed", sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Migration_does_not_assign_staff_navigation_to_customer_role()
    {
        var sql = File.ReadAllText(IdentityAccessSqlPath());

        Assert.Contains("AND r.RoleCode <> 'CUSTOMER'", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("WHERE r.RoleCode = 'CUSTOMER'", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("m.ModuleName IN ('AdminNavigation','OwnerNavigation')", sql, StringComparison.OrdinalIgnoreCase);
    }

    private static string IdentityAccessSqlPath() =>
        IdentityAccessTestPaths.Source("src", "AtithiSuite.Infrastructure", "Persistence", "Sql", "IdentityAccess", "identity-access-module.sql");
}
