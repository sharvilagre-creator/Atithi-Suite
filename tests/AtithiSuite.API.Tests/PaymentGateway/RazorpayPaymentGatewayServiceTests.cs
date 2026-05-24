using System.Security.Cryptography;
using System.Text;
using AtithiSuite.Application.Services;
using AtithiSuite.Infrastructure.Payments;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AtithiSuite.API.Tests.PaymentGateway;

public sealed class RazorpayPaymentGatewayServiceTests
{
    [Fact]
    public async Task VerifyPaymentAsync_ValidatesOrderPaymentSignature()
    {
        const string secret = "test-secret";
        const string orderId = "order_123";
        const string paymentId = "pay_123";
        var service = CreateService(secret: secret);

        var result = await service.VerifyPaymentAsync(new VerifyPaymentRequest
        {
            SecretReference = "Payments:Razorpay:KeySecret",
            GatewayOrderId = orderId,
            GatewayPaymentId = paymentId,
            GatewaySignature = HmacHex(secret, $"{orderId}|{paymentId}")
        });

        Assert.True(result.IsVerified);
        Assert.Null(result.ErrorMessage);
    }

    [Fact]
    public async Task VerifyWebhookAsync_RequiresRawPayloadSignature()
    {
        const string secret = "webhook-secret";
        const string payload = """{"event":"payment.captured","payload":{"payment":{"entity":{"id":"pay_123"}}}}""";
        var service = CreateService(webhookSecret: secret);

        var result = await service.VerifyWebhookAsync(new VerifyWebhookRequest
        {
            ProviderCode = "RAZORPAY",
            RawPayload = payload,
            WebhookSecretReference = "Payments:Razorpay:WebhookSecret",
            SignatureHeader = HmacHex(secret, payload)
        });

        Assert.True(result.IsVerified);
    }

    [Fact]
    public async Task VerifyWebhookAsync_RejectsTamperedPayload()
    {
        const string secret = "webhook-secret";
        var service = CreateService(webhookSecret: secret);

        var result = await service.VerifyWebhookAsync(new VerifyWebhookRequest
        {
            ProviderCode = "RAZORPAY",
            RawPayload = """{"event":"payment.failed"}""",
            WebhookSecretReference = "Payments:Razorpay:WebhookSecret",
            SignatureHeader = HmacHex(secret, """{"event":"payment.captured"}""")
        });

        Assert.False(result.IsVerified);
        Assert.Equal("Webhook signature verification failed.", result.ErrorMessage);
    }

    [Fact]
    public async Task CreateRefundAsync_ReturnsGatewayRefundReference()
    {
        var service = CreateService();

        var result = await service.CreateRefundAsync(new CreateRefundRequest
        {
            GatewayPaymentId = "pay_123",
            Amount = 500m,
            AmountInSubUnits = 50000,
            CurrencyCode = "INR",
            Reason = "Cancellation refund"
        });

        Assert.StartsWith("rfnd_atithi_", result.GatewayRefundId);
        Assert.Equal("Processing", result.Status);
        Assert.Contains("pay_123", result.RawResponseJson);
    }

    private static RazorpayPaymentGatewayService CreateService(string secret = "secret", string webhookSecret = "webhook-secret")
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Payments:Razorpay:KeySecret"] = secret,
                ["Payments:Razorpay:WebhookSecret"] = webhookSecret
            })
            .Build();

        return new RazorpayPaymentGatewayService(configuration, NullLogger<RazorpayPaymentGatewayService>.Instance);
    }

    private static string HmacHex(string secret, string value)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        return Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();
    }
}
