using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Infrastructure.Distribution;

public sealed class ExpediaAuthHandler
{
    public ExpediaCredentialCheckResult Check(ExpediaConnectionSettingsRecord settings)
    {
        if (!settings.ChannelCode.Equals("EXPEDIA", StringComparison.OrdinalIgnoreCase))
        {
            return Failed("EXPEDIA_CONNECTION_NOT_FOUND", "Expedia credentials can only be checked for Expedia connections.");
        }

        if (string.IsNullOrWhiteSpace(settings.CredentialReference))
        {
            return Failed("EXPEDIA_CREDENTIAL_REFERENCE_REQUIRED", "Expedia credential reference is required.");
        }

        if (settings.Environment.Equals("Production", StringComparison.OrdinalIgnoreCase) &&
            string.IsNullOrWhiteSpace(settings.ApiBaseUrl))
        {
            return Failed("EXPEDIA_ENDPOINT_REQUIRED", "Production Expedia traffic requires an API base URL.");
        }

        return new ExpediaCredentialCheckResult
        {
            Success = true,
            Status = "Configured",
            CredentialReferenceConfigured = true,
            WebhookSecretConfigured = !string.IsNullOrWhiteSpace(settings.WebhookSecretReference)
        };
    }

    public ExpediaCredentialCheckResult Check(OtaConnectionContext context)
    {
        if (string.IsNullOrWhiteSpace(context.ExternalHotelCode))
        {
            return Failed("EXPEDIA_HOTEL_CODE_REQUIRED", "Expedia hotel id is required.");
        }

        if (string.IsNullOrWhiteSpace(context.ProviderMode))
        {
            return Failed("EXPEDIA_PROVIDER_MODE_REQUIRED", "Expedia provider mode is required.");
        }

        if (string.IsNullOrWhiteSpace(context.CredentialReference))
        {
            return Failed("EXPEDIA_CREDENTIAL_REFERENCE_REQUIRED", "Expedia credential reference is required.");
        }

        if (context.Environment.Equals("Production", StringComparison.OrdinalIgnoreCase) &&
            string.IsNullOrWhiteSpace(context.ApiBaseUrl))
        {
            return Failed("EXPEDIA_ENDPOINT_REQUIRED", "Production Expedia traffic requires an API base URL.");
        }

        return new ExpediaCredentialCheckResult
        {
            Success = true,
            Status = "Configured",
            CredentialReferenceConfigured = true,
            WebhookSecretConfigured = !string.IsNullOrWhiteSpace(context.WebhookSecretReference)
        };
    }

    private static ExpediaCredentialCheckResult Failed(string code, string message) => new()
    {
        Success = false,
        Status = "Missing",
        ErrorCode = code,
        ErrorMessage = message
    };
}

public sealed class ExpediaCredentialCheckResult
{
    public bool Success { get; set; }
    public string Status { get; set; } = "Missing";
    public bool CredentialReferenceConfigured { get; set; }
    public bool WebhookSecretConfigured { get; set; }
    public string? ErrorCode { get; set; }
    public string? ErrorMessage { get; set; }
}
