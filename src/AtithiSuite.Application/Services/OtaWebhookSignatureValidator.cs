using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;

namespace AtithiSuite.Application.Services;

public interface IOtaWebhookSignatureValidator
{
    OtaWebhookSignatureValidationResult Validate(OtaWebhookSignatureValidationRequest request);
}

public sealed class OtaWebhookSignatureValidator : IOtaWebhookSignatureValidator
{
    private readonly IConfiguration? _configuration;

    public OtaWebhookSignatureValidator(IConfiguration? configuration = null) =>
        _configuration = configuration;

    public OtaWebhookSignatureValidationResult Validate(OtaWebhookSignatureValidationRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.SecretReference))
        {
            return OtaWebhookSignatureValidationResult.Success();
        }

        if (string.IsNullOrWhiteSpace(request.RawPayload) || string.IsNullOrWhiteSpace(request.SignatureHeader))
        {
            return OtaWebhookSignatureValidationResult.Fail("OTA_SIGNATURE_MISSING", "Webhook signature is required for this connection.");
        }

        var secret = ResolveSecret(request.SecretReference);
        if (string.IsNullOrWhiteSpace(secret))
        {
            return OtaWebhookSignatureValidationResult.Fail("OTA_SIGNATURE_SECRET_UNAVAILABLE", "Webhook signature secret could not be resolved.");
        }

        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(request.RawPayload));
        var expectedHex = Convert.ToHexString(hash).ToLowerInvariant();
        var expectedBase64 = Convert.ToBase64String(hash);

        foreach (var candidate in SignatureCandidates(request.SignatureHeader))
        {
            if ((IsHexSignature(candidate, expectedHex.Length) && FixedTimeEquals(expectedHex, candidate.ToLowerInvariant())) ||
                FixedTimeEquals(expectedBase64, candidate))
            {
                return OtaWebhookSignatureValidationResult.Success();
            }
        }

        return OtaWebhookSignatureValidationResult.Fail("OTA_SIGNATURE_INVALID", "Webhook signature verification failed.");
    }

    private string? ResolveSecret(string reference)
    {
        var trimmed = reference.Trim();
        if (trimmed.StartsWith("Env:", StringComparison.OrdinalIgnoreCase))
        {
            return Environment.GetEnvironmentVariable(trimmed[4..].Trim());
        }

        if (trimmed.StartsWith("Config:", StringComparison.OrdinalIgnoreCase))
        {
            return _configuration?[trimmed[7..].Trim()];
        }

        if (trimmed.StartsWith("KeyVault:", StringComparison.OrdinalIgnoreCase))
        {
            return ResolveNamedSecret(trimmed[9..].Trim());
        }

        if (trimmed.StartsWith("vault://", StringComparison.OrdinalIgnoreCase))
        {
            return ResolveNamedSecret(trimmed[8..].Trim('/'));
        }

        if (trimmed.Contains(":", StringComparison.Ordinal))
        {
            return _configuration?[trimmed] ?? ResolveNamedSecret(trimmed);
        }

        return _configuration?[trimmed] ?? ResolveNamedSecret(trimmed);
    }

    private string? ResolveNamedSecret(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        var normalized = name.Trim().Trim('/');
        var configPath = normalized.Replace("/", ":", StringComparison.Ordinal).Replace("\\", ":", StringComparison.Ordinal);
        var envName = normalized
            .Replace("/", "_", StringComparison.Ordinal)
            .Replace("\\", "_", StringComparison.Ordinal)
            .Replace("-", "_", StringComparison.Ordinal);
        var lastSegment = normalized.Split('/', '\\', ':').LastOrDefault();

        return _configuration?[$"KeyVault:{normalized}"] ??
               _configuration?[$"KeyVault:{configPath}"] ??
               _configuration?[$"Secrets:{normalized}"] ??
               _configuration?[$"Secrets:{configPath}"] ??
               _configuration?[normalized] ??
               _configuration?[configPath] ??
               Environment.GetEnvironmentVariable(normalized) ??
               Environment.GetEnvironmentVariable(envName) ??
               (string.IsNullOrWhiteSpace(lastSegment) ? null : Environment.GetEnvironmentVariable(lastSegment));
    }

    private static IEnumerable<string> SignatureCandidates(string signatureHeader)
    {
        foreach (var rawPart in signatureHeader.Split(',', ';'))
        {
            var candidate = rawPart.Trim();
            if (string.IsNullOrWhiteSpace(candidate))
            {
                continue;
            }

            var equalsIndex = candidate.IndexOf('=', StringComparison.Ordinal);
            if (equalsIndex > 0)
            {
                var prefix = candidate[..equalsIndex].Trim();
                if (prefix.Equals("sha256", StringComparison.OrdinalIgnoreCase) ||
                    prefix.Equals("v1", StringComparison.OrdinalIgnoreCase) ||
                    prefix.Equals("signature", StringComparison.OrdinalIgnoreCase) ||
                    prefix.Equals("sig", StringComparison.OrdinalIgnoreCase) ||
                    prefix.Equals("hmac", StringComparison.OrdinalIgnoreCase))
                {
                    candidate = candidate[(equalsIndex + 1)..].Trim();
                }
            }
            else if (candidate.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase))
            {
                candidate = candidate[7..].Trim();
            }

            if (!string.IsNullOrWhiteSpace(candidate))
            {
                yield return candidate;
            }
        }
    }

    private static bool FixedTimeEquals(string left, string right)
    {
        var leftBytes = Encoding.UTF8.GetBytes(left);
        var rightBytes = Encoding.UTF8.GetBytes(right);
        return leftBytes.Length == rightBytes.Length && CryptographicOperations.FixedTimeEquals(leftBytes, rightBytes);
    }

    private static bool IsHexSignature(string value, int expectedLength) =>
        value.Length == expectedLength && value.All(Uri.IsHexDigit);
}

public sealed class OtaWebhookSignatureValidationRequest
{
    public string? ChannelCode { get; set; }
    public string RawPayload { get; set; } = string.Empty;
    public string? SignatureHeader { get; set; }
    public string? SecretReference { get; set; }
}

public sealed class OtaWebhookSignatureValidationResult
{
    public bool IsValid { get; init; }
    public string? ErrorCode { get; init; }
    public string? ErrorMessage { get; init; }

    public static OtaWebhookSignatureValidationResult Success() => new() { IsValid = true };

    public static OtaWebhookSignatureValidationResult Fail(string code, string message) => new()
    {
        IsValid = false,
        ErrorCode = code,
        ErrorMessage = message
    };
}
