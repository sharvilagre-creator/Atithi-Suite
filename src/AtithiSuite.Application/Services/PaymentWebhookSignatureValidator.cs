using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;

namespace AtithiSuite.Application.Services;

public interface IPaymentWebhookSignatureValidator
{
    bool IsValid(PaymentWebhookSignatureValidationRequest request);
}

public sealed class PaymentWebhookSignatureValidator : IPaymentWebhookSignatureValidator
{
    private readonly IConfiguration _configuration;

    public PaymentWebhookSignatureValidator(IConfiguration configuration) => _configuration = configuration;

    public bool IsValid(PaymentWebhookSignatureValidationRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Provider) ||
            string.IsNullOrWhiteSpace(request.Payload) ||
            string.IsNullOrWhiteSpace(request.Signature) ||
            string.IsNullOrWhiteSpace(request.Timestamp))
        {
            return false;
        }

        if (!DateTimeOffset.TryParse(request.Timestamp, out var timestamp))
        {
            return false;
        }

        var toleranceSeconds = ReadInt($"Payments:{request.Provider}:WebhookToleranceSeconds", 300);
        if (Math.Abs((DateTimeOffset.UtcNow - timestamp.ToUniversalTime()).TotalSeconds) > toleranceSeconds)
        {
            return false;
        }

        var secret = _configuration[$"Payments:{request.Provider}:WebhookSecret"];
        if (string.IsNullOrWhiteSpace(secret))
        {
            return false;
        }

        var signedPayload = $"{request.Timestamp}.{request.Payload}";
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        var computed = Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(signedPayload))).ToLowerInvariant();
        var provided = request.Signature.Trim();
        var prefix = $"{request.SignatureHeaderPrefix}=";
        if (!string.IsNullOrWhiteSpace(request.SignatureHeaderPrefix) &&
            provided.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            provided = provided[prefix.Length..];
        }

        return FixedTimeEquals(computed, provided);
    }

    private int ReadInt(string key, int fallback) =>
        int.TryParse(_configuration[key], out var parsed) ? parsed : fallback;

    private static bool FixedTimeEquals(string left, string right)
    {
        var leftBytes = Encoding.UTF8.GetBytes(left);
        var rightBytes = Encoding.UTF8.GetBytes(right);
        return leftBytes.Length == rightBytes.Length && CryptographicOperations.FixedTimeEquals(leftBytes, rightBytes);
    }
}

public sealed class PaymentWebhookSignatureValidationRequest
{
    public string Provider { get; set; } = string.Empty;
    public string Payload { get; set; } = string.Empty;
    public string Timestamp { get; set; } = string.Empty;
    public string Signature { get; set; } = string.Empty;
    public string SignatureHeaderPrefix { get; set; } = "sha256";
}

