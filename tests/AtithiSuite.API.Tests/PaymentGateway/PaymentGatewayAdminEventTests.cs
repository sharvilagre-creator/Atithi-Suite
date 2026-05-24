using System.Reflection;
using AtithiSuite.API.Auth;
using AtithiSuite.API.Controllers;
using AtithiSuite.Application.DTOs.Payments;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AtithiSuite.API.Tests.PaymentGateway;

public sealed class PaymentGatewayAdminEventTests
{
    [Fact]
    public void EventEndpoints_UseGatewayEventViewPermission()
    {
        var list = typeof(PaymentGatewayAdminController).GetMethod(nameof(PaymentGatewayAdminController.Events))
            ?? throw new MissingMethodException(nameof(PaymentGatewayAdminController), nameof(PaymentGatewayAdminController.Events));
        var detail = typeof(PaymentGatewayAdminController).GetMethod(nameof(PaymentGatewayAdminController.Event))
            ?? throw new MissingMethodException(nameof(PaymentGatewayAdminController), nameof(PaymentGatewayAdminController.Event));

        Assert.Equal("payment-gateway-events", list.GetCustomAttribute<HttpGetAttribute>()?.Template);
        Assert.Equal("payment-gateway-events/{eventId:guid}", detail.GetCustomAttribute<HttpGetAttribute>()?.Template);
        Assert.Equal($"Permission:{ProductionPermissions.PaymentGatewayEventView}", list.GetCustomAttribute<RequirePermissionAttribute>()?.Policy);
        Assert.Equal($"Permission:{ProductionPermissions.PaymentGatewayEventView}", detail.GetCustomAttribute<RequirePermissionAttribute>()?.Policy);
    }

    [Fact]
    public async Task GatewayEventListHidesPayloadButDetailIncludesIt()
    {
        var eventId = Guid.Parse("55555555-5555-5555-5555-555555555555");
        var repo = new RecordingPaymentGatewayRepository
        {
            GatewayEvent = new PaymentGatewayEventRecord
            {
                PaymentGatewayEventId = eventId,
                ProviderId = 1,
                ProviderCode = "RAZORPAY",
                ProviderName = "Razorpay",
                EventId = "evt_1",
                EventType = "payment.captured",
                GatewayOrderId = "order_test_1",
                GatewayPaymentId = "pay_test_1",
                RawPayload = """{"event":"payment.captured"}""",
                HeadersJson = """{"X-Razorpay-Signature":"sig"}""",
                IsSignatureVerified = true,
                ProcessingStatus = "Processed",
                ReceivedOnUtc = DateTime.UtcNow
            }
        };
        var service = new PaymentGatewayApplicationService(
            repo,
            new RecordingPaymentGatewayFactory(new RecordingPaymentGatewayService()),
            new RecordingNotifications(),
            NullLogger<PaymentGatewayApplicationService>.Instance);

        var list = await service.ListEventsAsync(new PaymentGatewayEventListQueryDto { EventType = " payment.captured " }, includePayload: false);
        var detail = await service.GetEventAsync(eventId);

        var item = Assert.Single(list.Items);
        Assert.Null(item.RawPayload);
        Assert.Null(item.HeadersJson);
        Assert.Equal("payment.captured", repo.LastEventQuery?.EventType);
        Assert.Equal("""{"event":"payment.captured"}""", detail?.RawPayload);
        Assert.Equal("""{"X-Razorpay-Signature":"sig"}""", detail?.HeadersJson);
    }
}
