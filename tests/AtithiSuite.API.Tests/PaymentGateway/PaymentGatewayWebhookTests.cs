using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AtithiSuite.API.Tests.PaymentGateway;

public sealed class PaymentGatewayWebhookTests
{
    [Fact]
    public async Task ProcessWebhookAsync_VerifiedCapturedPayment_InsertsPaymentAndConfirmsBooking()
    {
        var repo = new RecordingPaymentGatewayRepository();
        var gateway = new RecordingPaymentGatewayService();
        var notifications = new RecordingNotifications();
        var service = CreateService(repo, gateway, notifications);

        var result = await service.ProcessWebhookAsync("RAZORPAY", CapturedPayload("evt_paid_1"), Headers());

        Assert.True(result.Accepted);
        Assert.Equal("Payment processed successfully.", result.Message);
        var success = Assert.Single(repo.SuccessCommands);
        Assert.Equal(RecordingPaymentGatewayRepository.SessionId, success.PaymentSessionId);
        Assert.Equal("pay_test_1", success.GatewayPaymentId);
        Assert.Equal(200000, success.AmountInSubUnits);
        Assert.Equal("sig_test", Assert.Single(gateway.WebhookRequests).SignatureHeader);
        Assert.Contains(notifications.Published, item => item.EventCode == "BOOKING_CONFIRMED");
        Assert.Contains(notifications.Published, item => item.EventCode == "PAYMENT_RECEIVED");
    }

    [Fact]
    public async Task ProcessWebhookAsync_DuplicateWebhook_IsAcknowledgedWithoutDuplicatePayment()
    {
        var repo = new RecordingPaymentGatewayRepository();
        var service = CreateService(repo, new RecordingPaymentGatewayService(), new RecordingNotifications());
        var payload = CapturedPayload("evt_duplicate_1");

        var first = await service.ProcessWebhookAsync("RAZORPAY", payload, Headers());
        var duplicate = await service.ProcessWebhookAsync("RAZORPAY", payload, Headers());

        Assert.True(first.Accepted);
        Assert.True(duplicate.Accepted);
        Assert.True(duplicate.Duplicate);
        Assert.Equal("Duplicate webhook acknowledged.", duplicate.Message);
        Assert.Single(repo.SuccessCommands);
        Assert.Equal(2, repo.InsertedEvents.Count);
        Assert.Equal("Duplicate", repo.GatewayEvent?.ProcessingStatus);
    }

    [Fact]
    public async Task ProcessWebhookAsync_CapturedPaymentAfterHoldExpired_IsStoredAsFailedWithoutConfirmingBooking()
    {
        var repo = new RecordingPaymentGatewayRepository();
        repo.Session!.PaymentSessionStatus = "Expired";
        var notifications = new RecordingNotifications();
        var service = CreateService(repo, new RecordingPaymentGatewayService(), notifications);

        var result = await service.ProcessWebhookAsync("RAZORPAY", CapturedPayload("evt_late_paid_1"), Headers());

        Assert.True(result.Accepted);
        Assert.Equal("Webhook stored as failed because payment arrived after the booking hold expired.", result.Message);
        Assert.Empty(repo.SuccessCommands);
        Assert.Equal("Failed", repo.GatewayEvent?.ProcessingStatus);
        Assert.Equal("Payment arrived after the booking hold expired.", repo.GatewayEvent?.ErrorMessage);
        Assert.DoesNotContain(notifications.Published, item => item.EventCode == "BOOKING_CONFIRMED");
        Assert.DoesNotContain(notifications.Published, item => item.EventCode == "PAYMENT_RECEIVED");
    }

    [Fact]
    public async Task ProcessWebhookAsync_RefundProcessed_CompletesRefundAndQueuesNotification()
    {
        var repo = new RecordingPaymentGatewayRepository
        {
            GatewayRefund = new PaymentGatewayRefundRecord
            {
                PaymentGatewayRefundId = Guid.Parse("55555555-5555-5555-5555-555555555555"),
                HotelId = RecordingPaymentGatewayRepository.HotelId,
                BookingId = RecordingPaymentGatewayRepository.BookingId,
                BookingNumber = "BK-1001",
                PaymentSessionId = RecordingPaymentGatewayRepository.SessionId,
                ProviderId = 1,
                ProviderCode = "RAZORPAY",
                ProviderName = "Razorpay",
                GatewayPaymentId = "pay_test_1",
                GatewayRefundId = "rfnd_test_1",
                RefundAmount = 500m,
                RefundAmountInSubUnits = 50000,
                CurrencyCode = "INR",
                RefundStatus = "Processing",
                RequestedOnUtc = DateTime.UtcNow,
                RefundDueAmount = 500m,
                PaymentStatus = "RefundDue"
            }
        };
        repo.Session!.GatewayPaymentId = "pay_test_1";
        var notifications = new RecordingNotifications();
        var service = CreateService(repo, new RecordingPaymentGatewayService(), notifications);

        var result = await service.ProcessWebhookAsync("RAZORPAY", RefundProcessedPayload("evt_refund_1"), Headers());

        Assert.True(result.Accepted);
        Assert.Equal("Refund webhook processed.", result.Message);
        var refund = Assert.Single(repo.CompletedRefunds);
        Assert.Equal("Processed", refund.RefundStatus);
        Assert.Equal("rfnd_test_1", refund.GatewayRefundId);
        Assert.NotNull(refund.PaymentGatewayEventId);
        Assert.Equal("Processed", repo.GatewayEvent?.ProcessingStatus);
        Assert.Equal("REFUND_PROCESSED", Assert.Single(notifications.Published).EventCode);
    }

    internal static string CapturedPayload(string eventId, long amount = 200000) => $$"""
        {
          "id": "{{eventId}}",
          "event": "payment.captured",
          "payload": {
            "payment": {
              "entity": {
                "id": "pay_test_1",
                "order_id": "order_test_1",
                "amount": {{amount}},
                "currency": "INR",
                "status": "captured",
                "method": "upi"
              }
            }
          }
        }
        """;

    private static string RefundProcessedPayload(string eventId, long amount = 50000) => $$"""
        {
          "id": "{{eventId}}",
          "event": "refund.processed",
          "payload": {
            "refund": {
              "entity": {
                "id": "rfnd_test_1",
                "amount": {{amount}},
                "currency": "INR",
                "payment_id": "pay_test_1",
                "status": "processed"
              }
            },
            "payment": {
              "entity": {
                "id": "pay_test_1",
                "order_id": "order_test_1"
              }
            }
          }
        }
        """;

    internal static IReadOnlyDictionary<string, string> Headers() => new Dictionary<string, string>
    {
        ["X-Razorpay-Signature"] = "sig_test"
    };

    private static PaymentGatewayApplicationService CreateService(
        RecordingPaymentGatewayRepository repo,
        RecordingPaymentGatewayService gateway,
        RecordingNotifications notifications) =>
        new(repo, new RecordingPaymentGatewayFactory(gateway), notifications, NullLogger<PaymentGatewayApplicationService>.Instance);
}
