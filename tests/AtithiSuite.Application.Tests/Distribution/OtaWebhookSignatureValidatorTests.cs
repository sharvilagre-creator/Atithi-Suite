using AtithiSuite.Application.Services;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class OtaWebhookSignatureValidatorTests
{
    [Fact]
    public void Validate_AcceptsUppercaseHexSignature()
    {
        var payload = """{"reservationId":"MMT-UPPER"}""";
        var signature = WebhookTestSignatures.Hmac(payload).ToUpperInvariant();
        var validator = new OtaWebhookSignatureValidator();

        var result = validator.Validate(new OtaWebhookSignatureValidationRequest
        {
            RawPayload = payload,
            SignatureHeader = signature,
            SecretReference = WebhookTestSignatures.SecretReference
        });

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_RejectsUnresolvedPlainSecretReference()
    {
        var validator = new OtaWebhookSignatureValidator();

        var result = validator.Validate(new OtaWebhookSignatureValidationRequest
        {
            RawPayload = """{"reservationId":"MMT-PLAIN"}""",
            SignatureHeader = "not-a-signature",
            SecretReference = "test-webhook-secret"
        });

        Assert.False(result.IsValid);
        Assert.Equal("OTA_SIGNATURE_SECRET_UNAVAILABLE", result.ErrorCode);
    }
}
