using System.Reflection;
using AtithiSuite.API.Auth;
using AtithiSuite.API.Controllers;
using Microsoft.AspNetCore.Authorization;
using Xunit;

namespace AtithiSuite.API.Tests.PaymentGateway;

public sealed class PaymentGatewayRefundPermissionTests
{
    [Fact]
    public void CreateRefund_RequiresGatewayRefundCreatePermission()
    {
        var method = typeof(PaymentGatewayAdminController).GetMethod(nameof(PaymentGatewayAdminController.CreateRefund))
            ?? throw new MissingMethodException(nameof(PaymentGatewayAdminController), nameof(PaymentGatewayAdminController.CreateRefund));

        var permission = method.GetCustomAttribute<RequirePermissionAttribute>();

        Assert.NotNull(permission);
        Assert.Equal($"Permission:{ProductionPermissions.PaymentGatewayRefundCreate}", permission.Policy);
    }

    [Fact]
    public void AdminController_AllowsAccountantRoleForGatewayRefunds()
    {
        var authorize = typeof(PaymentGatewayAdminController).GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(authorize);
        var roles = authorize.Roles ?? string.Empty;
        Assert.Contains("Accountant", roles);
        Assert.Contains("Accounts", roles);
    }
}
