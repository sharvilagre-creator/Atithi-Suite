using System.Reflection;
using AtithiSuite.API.Auth;
using AtithiSuite.API.Controllers;
using AtithiSuite.Application.DTOs.Payments;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AtithiSuite.API.Tests.PaymentGateway;

public sealed class PaymentGatewayAdminSessionTests
{
    [Fact]
    public void PaymentSessionsEndpoint_UsesAdminRouteAndViewPermission()
    {
        var method = typeof(PaymentGatewayAdminController).GetMethod(nameof(PaymentGatewayAdminController.PaymentSessions))
            ?? throw new MissingMethodException(nameof(PaymentGatewayAdminController), nameof(PaymentGatewayAdminController.PaymentSessions));

        Assert.Equal("payment-sessions", method.GetCustomAttribute<HttpGetAttribute>()?.Template);
        Assert.Equal(
            $"Permission:{ProductionPermissions.PaymentGatewaySessionView}",
            method.GetCustomAttribute<RequirePermissionAttribute>()?.Policy);
    }

    [Fact]
    public async Task ListSessionsAsync_NormalizesAdminFiltersAndClampsPaging()
    {
        var repo = new RecordingPaymentGatewayRepository();
        var service = new PaymentGatewayApplicationService(
            repo,
            new RecordingPaymentGatewayFactory(new RecordingPaymentGatewayService()),
            new RecordingNotifications(),
            NullLogger<PaymentGatewayApplicationService>.Instance);

        var result = await service.ListSessionsAsync(new PaymentSessionListQueryDto
        {
            ProviderCode = " RAZORPAY ",
            PaymentSessionStatus = " Paid ",
            BookingNumber = " BK-1001 ",
            GatewayOrderId = " order_test_1 ",
            CustomerMobile = " +919876543210 ",
            Page = 0,
            PageSize = 500
        });

        Assert.Single(result.Items);
        Assert.Equal(1, repo.LastSessionQuery?.PageNumber);
        Assert.Equal(25, repo.LastSessionQuery?.PageSize);
        Assert.Equal("RAZORPAY", repo.LastSessionQuery?.ProviderCode);
        Assert.Equal("Paid", repo.LastSessionQuery?.PaymentSessionStatus);
        Assert.Equal("BK-1001", repo.LastSessionQuery?.BookingNumber);
    }
}
