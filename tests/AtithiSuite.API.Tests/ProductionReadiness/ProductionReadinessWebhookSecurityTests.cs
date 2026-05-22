using System.Security.Cryptography;
using System.Text;
using AtithiSuite.Application.Services;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace AtithiSuite.API.Tests.ProductionReadiness;

public sealed class ProductionReadinessWebhookSecurityTests
{
    [Fact]
    public void Payment_webhook_signature_validator_accepts_current_valid_signature()
    {
        const string secret = "test-webhook-secret";
        var payload = "{\"event\":\"payment.success\",\"paymentId\":\"pay_123\"}";
        var timestamp = DateTimeOffset.UtcNow.ToString("O");
        var signature = Signature(secret, timestamp, payload);
        var validator = Validator(secret);

        var valid = validator.IsValid(new PaymentWebhookSignatureValidationRequest
        {
            Provider = "TestGateway",
            Timestamp = timestamp,
            Payload = payload,
            Signature = $"sha256={signature}"
        });

        Assert.True(valid);
    }

    [Fact]
    public void Payment_webhook_signature_validator_rejects_invalid_or_stale_signatures()
    {
        var validator = Validator("test-webhook-secret");

        Assert.False(validator.IsValid(new PaymentWebhookSignatureValidationRequest
        {
            Provider = "TestGateway",
            Timestamp = DateTimeOffset.UtcNow.ToString("O"),
            Payload = "{}",
            Signature = "sha256=bad"
        }));

        Assert.False(validator.IsValid(new PaymentWebhookSignatureValidationRequest
        {
            Provider = "TestGateway",
            Timestamp = DateTimeOffset.UtcNow.AddMinutes(-20).ToString("O"),
            Payload = "{}",
            Signature = Signature("test-webhook-secret", DateTimeOffset.UtcNow.AddMinutes(-20).ToString("O"), "{}")
        }));
    }

    private static PaymentWebhookSignatureValidator Validator(string secret) =>
        new(new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Payments:TestGateway:WebhookSecret"] = secret,
                ["Payments:TestGateway:WebhookToleranceSeconds"] = "300"
            })
            .Build());

    private static string Signature(string secret, string timestamp, string payload)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        return Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes($"{timestamp}.{payload}"))).ToLowerInvariant();
    }
}

