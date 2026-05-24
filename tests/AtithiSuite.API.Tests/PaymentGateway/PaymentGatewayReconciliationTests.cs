using System.Reflection;
using AtithiSuite.API.Auth;
using AtithiSuite.API.Controllers;
using AtithiSuite.Application.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AtithiSuite.API.Tests.PaymentGateway;

public sealed class PaymentGatewayReconciliationTests
{
    [Fact]
    public void ReconcileEndpoint_RequiresReconcilePermission()
    {
        var method = typeof(PaymentGatewayAdminController).GetMethod(nameof(PaymentGatewayAdminController.Reconcile))
            ?? throw new MissingMethodException(nameof(PaymentGatewayAdminController), nameof(PaymentGatewayAdminController.Reconcile));

        Assert.Equal(
            $"Permission:{ProductionPermissions.PaymentGatewaySessionReconcile}",
            method.GetCustomAttribute<RequirePermissionAttribute>()?.Policy);
    }

    [Fact]
    public async Task ReconcileAsync_PaidGatewayStatus_ProcessesPaymentOnce()
    {
        var session = RecordingPaymentGatewayRepository.DefaultSession();
        session.PaymentSessionStatus = "Created";
        session.GatewayPaymentId = "pay_test_1";
        var repo = new RecordingPaymentGatewayRepository { Session = session };
        var gateway = new RecordingPaymentGatewayService();
        var service = new PaymentGatewayApplicationService(
            repo,
            new RecordingPaymentGatewayFactory(gateway),
            new RecordingNotifications(),
            NullLogger<PaymentGatewayApplicationService>.Instance);

        var result = await service.ReconcileAsync(session.PaymentSessionId, Guid.Parse("66666666-6666-6666-6666-666666666666"));

        Assert.Equal("Paid", result.Status);
        Assert.Equal("Payment session reconciled as paid.", result.Message);
        var success = Assert.Single(repo.SuccessCommands);
        Assert.Equal("pay_test_1", success.GatewayPaymentId);
        Assert.Equal(session.AmountInSubUnits, success.AmountInSubUnits);
    }

    [Fact]
    public async Task ReconcileAsync_MissingGatewayPaymentId_DoesNotProcessPayment()
    {
        var session = RecordingPaymentGatewayRepository.DefaultSession();
        session.GatewayPaymentId = null;
        var repo = new RecordingPaymentGatewayRepository { Session = session };
        var service = new PaymentGatewayApplicationService(
            repo,
            new RecordingPaymentGatewayFactory(new RecordingPaymentGatewayService()),
            new RecordingNotifications(),
            NullLogger<PaymentGatewayApplicationService>.Instance);

        var result = await service.ReconcileAsync(session.PaymentSessionId, Guid.NewGuid());

        Assert.Equal(session.PaymentSessionStatus, result.Status);
        Assert.Equal("No gateway payment id is recorded yet.", result.Message);
        Assert.Empty(repo.SuccessCommands);
    }
}
