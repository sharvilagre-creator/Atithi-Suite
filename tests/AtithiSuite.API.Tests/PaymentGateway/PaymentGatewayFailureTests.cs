using AtithiSuite.Application.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AtithiSuite.API.Tests.PaymentGateway;

public sealed class PaymentGatewayFailureTests
{
    [Fact]
    public async Task ProcessWebhookAsync_FailedPayment_MarksSessionFailedAndKeepsBookingRetryable()
    {
        var repo = new RecordingPaymentGatewayRepository();
        var notifications = new RecordingNotifications();
        var service = new PaymentGatewayApplicationService(
            repo,
            new RecordingPaymentGatewayFactory(new RecordingPaymentGatewayService()),
            notifications,
            NullLogger<PaymentGatewayApplicationService>.Instance);

        var result = await service.ProcessWebhookAsync("RAZORPAY", FailedPayload(), PaymentGatewayWebhookTests.Headers());

        Assert.True(result.Accepted);
        Assert.Equal("Payment failure recorded.", result.Message);
        var failed = Assert.Single(repo.FailedCommands);
        Assert.Equal(RecordingPaymentGatewayRepository.SessionId, failed.PaymentSessionId);
        Assert.Equal("BAD_REQUEST_ERROR", failed.FailureCode);
        Assert.Equal("payment declined", failed.FailureReason);
        Assert.Empty(repo.SuccessCommands);
        Assert.Equal("Failed", repo.Session?.PaymentSessionStatus);
        Assert.Equal("PAYMENT_FAILED", Assert.Single(notifications.Published).EventCode);
    }

    private static string FailedPayload() => """
        {
          "id": "evt_failed_1",
          "event": "payment.failed",
          "payload": {
            "payment": {
              "entity": {
                "id": "pay_failed_1",
                "order_id": "order_test_1",
                "amount": 200000,
                "currency": "INR",
                "status": "failed",
                "error_code": "BAD_REQUEST_ERROR",
                "error_description": "payment declined"
              }
            }
          }
        }
        """;
}
