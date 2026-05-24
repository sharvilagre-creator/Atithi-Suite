using AtithiSuite.API.Auth;
using Xunit;

namespace AtithiSuite.API.Tests.PaymentGateway;

public sealed class PaymentGatewayPermissionTests
{
    [Fact]
    public void ProductionPermissions_DefinesGatewayPermissionSurface()
    {
        var permissions = new[]
        {
            ProductionPermissions.PaymentGatewaySettingsView,
            ProductionPermissions.PaymentGatewaySettingsManage,
            ProductionPermissions.PaymentGatewaySessionView,
            ProductionPermissions.PaymentGatewaySessionReconcile,
            ProductionPermissions.PaymentGatewayEventView,
            ProductionPermissions.PaymentGatewayEventRetry,
            ProductionPermissions.PaymentGatewayRefundCreate,
            ProductionPermissions.PaymentGatewayRefundView
        };

        Assert.Equal(permissions.Length, permissions.Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.Contains("payment-gateway.settings.view", permissions);
        Assert.Contains("payment-gateway.refund.create", permissions);
    }

    [Fact]
    public void PaymentGatewaySql_SeedsRolePermissionMappings()
    {
        var sql = File.ReadAllText(SqlPath());

        Assert.Contains("payment-gateway.settings.manage", sql);
        Assert.Contains("payment-gateway.session.reconcile", sql);
        Assert.Contains("payment-gateway.refund.create", sql);
        Assert.Contains("ADMIN_ONLINE_PAYMENT_SESSIONS", sql);
        Assert.Contains("/admin/billing/gateway-settings", sql);
        Assert.Contains("RoleMenuPermissions", sql);
        Assert.Contains("ACCOUNTANT", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("HOTEL_ADMIN", sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void IdentityAccessSql_SeedsGatewayPermissionsInCentralCatalog()
    {
        var sql = File.ReadAllText(IdentityAccessSqlPath());
        var permissions = new[]
        {
            ProductionPermissions.PaymentGatewaySettingsView,
            ProductionPermissions.PaymentGatewaySettingsManage,
            ProductionPermissions.PaymentGatewaySessionView,
            ProductionPermissions.PaymentGatewaySessionReconcile,
            ProductionPermissions.PaymentGatewayEventView,
            ProductionPermissions.PaymentGatewayEventRetry,
            ProductionPermissions.PaymentGatewayRefundCreate,
            ProductionPermissions.PaymentGatewayRefundView
        };

        foreach (var permission in permissions)
        {
            Assert.Contains($"('{permission}'", sql);
        }

        Assert.Contains("('ACCOUNTANT','payment-gateway.session.reconcile')", sql);
        Assert.Contains("('ACCOUNTANT','payment-gateway.refund.create')", sql);
        Assert.Contains("('GENERAL_MANAGER','payment-gateway.session.view')", sql);
        Assert.Contains("('GENERAL_MANAGER','payment-gateway.refund.view')", sql);
        Assert.Contains("('ADMIN_ONLINE_PAYMENT_SESSIONS','payment-gateway.session.view')", sql);
    }

    private static string SqlPath()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "src", "AtithiSuite.Infrastructure", "Persistence", "Sql", "Payments", "payment-gateway-module.sql");
            if (File.Exists(candidate)) return candidate;
            directory = directory.Parent;
        }

        throw new FileNotFoundException("payment-gateway-module.sql was not found from the test output directory.");
    }

    private static string IdentityAccessSqlPath()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "src", "AtithiSuite.Infrastructure", "Persistence", "Sql", "IdentityAccess", "identity-access-module.sql");
            if (File.Exists(candidate)) return candidate;
            directory = directory.Parent;
        }

        throw new FileNotFoundException("identity-access-module.sql was not found from the test output directory.");
    }
}
