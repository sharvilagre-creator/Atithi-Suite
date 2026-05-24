using AtithiSuite.Application.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AtithiSuite.API.Tests.PaymentGateway;

public sealed class PaymentGatewaySecurityTests
{
    [Fact]
    public async Task ProcessWebhookAsync_AmountMismatch_RecordsSuspiciousFailureAndDoesNotConfirmBooking()
    {
        var repo = new RecordingPaymentGatewayRepository();
        var service = CreateService(repo, new RecordingPaymentGatewayService());

        var result = await service.ProcessWebhookAsync(
            "RAZORPAY",
            PaymentGatewayWebhookTests.CapturedPayload("evt_amount_mismatch", amount: 199900),
            PaymentGatewayWebhookTests.Headers());

        Assert.True(result.Accepted);
        Assert.Contains("amount mismatch", result.Message, StringComparison.OrdinalIgnoreCase);
        var failed = Assert.Single(repo.FailedCommands);
        Assert.Equal("AMOUNT_MISMATCH", failed.FailureCode);
        Assert.Empty(repo.SuccessCommands);
    }

    [Fact]
    public async Task ProcessWebhookAsync_InvalidSignature_StoresRawEventAndSkipsPaymentProcessing()
    {
        var repo = new RecordingPaymentGatewayRepository();
        var gateway = new RecordingPaymentGatewayService
        {
            WebhookResult = new VerifyWebhookResult { IsVerified = false, ErrorMessage = "signature mismatch" }
        };
        var service = CreateService(repo, gateway);

        var result = await service.ProcessWebhookAsync(
            "RAZORPAY",
            PaymentGatewayWebhookTests.CapturedPayload("evt_bad_signature"),
            PaymentGatewayWebhookTests.Headers());

        Assert.False(result.Accepted);
        Assert.Equal("signature mismatch", result.Message);
        Assert.Equal("Failed", repo.GatewayEvent?.ProcessingStatus);
        Assert.Equal("signature mismatch", repo.GatewayEvent?.ErrorMessage);
        Assert.Empty(repo.SuccessCommands);
        Assert.Empty(repo.FailedCommands);
    }

    private static PaymentGatewayApplicationService CreateService(
        RecordingPaymentGatewayRepository repo,
        RecordingPaymentGatewayService gateway) =>
        new(repo, new RecordingPaymentGatewayFactory(gateway), new RecordingNotifications(), NullLogger<PaymentGatewayApplicationService>.Instance);
}
