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
    public void Migration_seeds_ota_settlement_navigation_under_distribution_with_permissions()
    {
        var sql = File.ReadAllText(IdentityAccessSqlPath());

        string[] menuCodes =
        [
            "ADMIN_DISTRIBUTION",
            "ADMIN_OTA_SETTLEMENT",
            "ADMIN_OTA_SETTLEMENT_DASHBOARD",
            "ADMIN_OTA_SETTLEMENT_IMPORT",
            "ADMIN_OTA_SETTLEMENT_WORKBENCH",
            "ADMIN_OTA_SETTLEMENT_BANK_MATCHING",
            "ADMIN_OTA_SETTLEMENT_EXCEPTIONS",
            "ADMIN_OTA_SETTLEMENT_REPORTS"
        ];

        foreach (var menuCode in menuCodes)
        {
            Assert.Contains(menuCode, sql, StringComparison.OrdinalIgnoreCase);
        }

        Assert.Contains("Settlement Dashboard", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Settlement Import", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Settlement Workbench", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Bank Matching", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Settlement Exceptions", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Settlement Reports", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("('ADMIN_OTA_SETTLEMENT_DASHBOARD','ota-settlement.dashboard.view')", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("('ADMIN_OTA_SETTLEMENT_IMPORT','ota-settlement.import')", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("('ADMIN_OTA_SETTLEMENT_WORKBENCH','ota-settlement.batch.view')", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("('ADMIN_OTA_SETTLEMENT_BANK_MATCHING','ota-settlement.bank-match')", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("('ADMIN_OTA_SETTLEMENT_EXCEPTIONS','ota-settlement.batch.view')", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("('ADMIN_OTA_SETTLEMENT_REPORTS','ota-settlement.report.view')", sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Migration_seeds_finance_permission_catalog_roles_and_navigation()
    {
        var sql = File.ReadAllText(IdentityAccessSqlPath());

        string[] financePermissions =
        [
            "finance.coa.view",
            "finance.coa.manage",
            "finance.ledger-mapping.view",
            "finance.ledger-mapping.manage",
            "finance.period.view",
            "finance.period.manage",
            "finance.period.lock",
            "finance.period.reopen",
            "finance.posting.view",
            "finance.posting.retry",
            "finance.posting.manual",
            "finance.journal.view",
            "finance.journal.create",
            "finance.journal.post",
            "finance.journal.reverse",
            "finance.receivable.view",
            "finance.receivable.adjust",
            "finance.cashier.open",
            "finance.cashier.close",
            "finance.cashier.approve",
            "finance.bank-recon.view",
            "finance.bank-recon.manage",
            "finance.tax.view",
            "finance.tax.export",
            "finance.report.trial-balance",
            "finance.report.general-ledger",
            "finance.report.profit-loss",
            "finance.report.balance-sheet",
            "finance.report.receivables",
            "finance.report.tax",
            "finance.export"
        ];

        foreach (var permission in financePermissions)
        {
            Assert.Contains($"('{permission}'", sql, StringComparison.OrdinalIgnoreCase);
        }

        Assert.Contains("('ACCOUNTANT','finance.ledger-mapping.manage')", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("('GENERAL_MANAGER','finance.bank-recon.manage')", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("('FRONT_DESK','finance.cashier.open')", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ADMIN_FINANCE_LEDGER_MAPPINGS", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("OWNER_FINANCE_GST_OUTPUT_REGISTER", sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Migration_seeds_linen_laundry_permission_catalog_and_role_grants()
    {
        var sql = File.ReadAllText(IdentityAccessSqlPath());

        string[] linenPermissions =
        [
            "linen.dashboard.view",
            "linen.item.view",
            "linen.item.manage",
            "linen.location.view",
            "linen.location.manage",
            "linen.stock.view",
            "linen.stock.adjust",
            "linen.dirty-collection.view",
            "linen.dirty-collection.create",
            "linen.dirty-collection.post",
            "linen.laundry-outward.view",
            "linen.laundry-outward.create",
            "linen.laundry-outward.post",
            "linen.laundry-inward.view",
            "linen.laundry-inward.create",
            "linen.laundry-inward.post",
            "linen.issue.view",
            "linen.issue.create",
            "linen.issue.post",
            "linen.damage-loss.view",
            "linen.damage-loss.create",
            "linen.damage-loss.approve",
            "linen.damage-loss.post",
            "linen.damage-loss.create-guest-charge",
            "linen.report.view"
        ];

        foreach (var permission in linenPermissions)
        {
            Assert.Contains($"'{permission}'", sql, StringComparison.OrdinalIgnoreCase);
        }

        Assert.Contains("('HOUSEKEEPING_STAFF','linen.dirty-collection.create')", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("('HOUSEKEEPING_STAFF','linen.dashboard.view')", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("('HOUSEKEEPING_SUPERVISOR','linen.stock.adjust')", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("('HOUSEKEEPING_SUPERVISOR','linen.laundry-inward.post')", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("('ACCOUNTANT','linen.laundry-inward.view')", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("('ACCOUNTANT','linen.report.view')", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("('GENERAL_MANAGER','linen.damage-loss.approve')", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("('GENERAL_MANAGER','linen.stock.adjust')", sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Migration_seeds_linen_laundry_navigation_under_housekeeping_menu()
    {
        var sql = File.ReadAllText(IdentityAccessSqlPath());

        string[] linenMenuCodes =
        [
            "ADMIN_LINEN_MANAGEMENT",
            "ADMIN_LINEN_DASHBOARD",
            "ADMIN_LINEN_ITEMS",
            "ADMIN_LINEN_LOCATIONS",
            "ADMIN_LINEN_STOCK_BALANCES",
            "ADMIN_DIRTY_LINEN_COLLECTIONS",
            "ADMIN_LAUNDRY_OUTWARDS",
            "ADMIN_LAUNDRY_INWARDS",
            "ADMIN_LINEN_ISSUES",
            "ADMIN_LINEN_DAMAGE_LOSS",
            "ADMIN_LINEN_REPORTS"
        ];

        foreach (var menuCode in linenMenuCodes)
        {
            Assert.Contains(menuCode, sql, StringComparison.OrdinalIgnoreCase);
        }

        Assert.Contains("('ADMIN_LINEN_MANAGEMENT', 'ADMIN_HOUSEKEEPING_MAINTENANCE', 'Linen Management'", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("/admin/housekeeping-maintenance/linen-dashboard", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("/admin/housekeeping-maintenance/dirty-linen-collections", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("('ADMIN_LINEN_DASHBOARD','linen.dashboard.view')", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("('ADMIN_LINEN_ITEMS','linen.item.view')", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("('ADMIN_LINEN_STOCK_BALANCES','linen.stock.adjust')", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("('ADMIN_LINEN_DAMAGE_LOSS','linen.damage-loss.approve')", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("('ADMIN_LINEN_REPORTS','linen.report.view')", sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Migration_does_not_assign_staff_navigation_to_customer_role()
    {
        var sql = File.ReadAllText(IdentityAccessSqlPath());

        Assert.Contains("AND r.RoleCode <> 'CUSTOMER'", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("WHERE r.RoleCode = 'CUSTOMER'", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("m.ModuleName IN ('AdminNavigation','OwnerNavigation')", sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Migration_seeds_role_security_rank_for_hierarchy_enforcement()
    {
        var sql = File.ReadAllText(IdentityAccessSqlPath());

        Assert.Contains("ALTER TABLE dbo.Roles ADD SecurityRank INT", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("CK_Roles_SecurityRank", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("('SUPER_ADMIN', 'Admin', 'Platform-wide administrator with all permissions.', 1, 1000)", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("('OWNER', 'Owner', 'Tenant or hotel-group owner.', 1, 900)", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("('HOTEL_ADMIN', 'Hotel Admin', 'Property administrator for hotel setup and operations.', 1, 800)", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("('GENERAL_MANAGER', 'General Manager', 'General manager with operational and reporting access.', 1, 700)", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("('CUSTOMER', 'Customer', 'Customer self-service account.', 1, 0)", sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void User_and_role_lists_filter_by_actor_security_rank()
    {
        var sql = File.ReadAllText(IdentityAccessSqlPath());

        Assert.Contains("@ActorUserId UNIQUEIDENTIFIER = NULL", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("@ActorMaxRoleRank", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("@ActorIsSuperAdmin", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("actorType.UserTypeSecurityRank > COALESCE(actorRoles.RoleSecurityRank, 0)", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("actorType.UserTypeSecurityRank >= 1000", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("COALESCE(r.SecurityRank, 0) < @ActorMaxRoleRank", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("COALESCE(targetRole.SecurityRank, 0)", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("UserTypeSecurityRank", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("WHEN 'HotelAdmin' THEN 800", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("sp_IdentityAccess_UserSessions_List", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("sp_IdentityAccess_UserSession_Revoke", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Cannot revoke sessions for users at this role level.", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("RoleCode = 'SUPER_ADMIN'", sql, StringComparison.OrdinalIgnoreCase);
    }

    private static string IdentityAccessSqlPath() =>
        IdentityAccessTestPaths.Source("src", "AtithiSuite.Infrastructure", "Persistence", "Sql", "IdentityAccess", "identity-access-module.sql");
}
