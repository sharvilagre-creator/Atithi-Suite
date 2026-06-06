using System.Text.RegularExpressions;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Infrastructure.Distribution;

public sealed class ExpediaErrorMapper
{
    private const RegexOptions MaskOptions = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    private const string SensitiveKeyPattern = "password|apiKey|api_key|secret|webhookSecret|token|accessToken|cvv|cvc|cardNumber|card_number";

    public OtaProviderSyncParseResult ParseSyncResponse(string? responsePayload, int? httpStatusCode = null)
    {
        if (httpStatusCode is 401 or 403)
        {
            return Failed("EXPEDIA_AUTH_FAILED", "Expedia rejected the configured credential reference.");
        }

        if (httpStatusCode is 404)
        {
            return Failed("EXPEDIA_PROPERTY_OR_MAPPING_NOT_FOUND", "Expedia could not find the property, room, or rate mapping.");
        }

        if (httpStatusCode is 429)
        {
            return Failed("EXPEDIA_RATE_LIMITED", "Expedia throttled the request.");
        }

        if (httpStatusCode is 413)
        {
            return Failed("EXPEDIA_REQUEST_TOO_LARGE", "Expedia rejected the ARI request because it exceeded the size limit.");
        }

        if (httpStatusCode is >= 400)
        {
            return Failed($"EXPEDIA_HTTP_{httpStatusCode}", "Expedia returned an HTTP error.");
        }

        if (string.IsNullOrWhiteSpace(responsePayload))
        {
            return new OtaProviderSyncParseResult { Success = true, SyncStatus = "Success" };
        }

        if (responsePayload.Contains("PartialSuccess", StringComparison.OrdinalIgnoreCase) ||
            responsePayload.Contains("Warning", StringComparison.OrdinalIgnoreCase))
        {
            return new OtaProviderSyncParseResult
            {
                Success = true,
                SyncStatus = "PartialSuccess",
                ErrorCode = "EXPEDIA_PARTIAL_SUCCESS",
                ErrorMessage = "Expedia accepted part of the request or returned warnings."
            };
        }

        if (responsePayload.Contains("RequestTooLarge", StringComparison.OrdinalIgnoreCase))
        {
            return Failed("EXPEDIA_REQUEST_TOO_LARGE", "Expedia rejected the ARI request because it exceeded the size limit.");
        }

        if (responsePayload.Contains("RatePlan", StringComparison.OrdinalIgnoreCase) &&
            responsePayload.Contains("Invalid", StringComparison.OrdinalIgnoreCase))
        {
            return Failed("EXPEDIA_RATE_MAPPING_INVALID", "Expedia rejected a rate plan mapping.");
        }

        if (responsePayload.Contains("RoomType", StringComparison.OrdinalIgnoreCase) &&
            responsePayload.Contains("Invalid", StringComparison.OrdinalIgnoreCase))
        {
            return Failed("EXPEDIA_ROOM_MAPPING_INVALID", "Expedia rejected a room type mapping.");
        }

        return responsePayload.Contains("Error", StringComparison.OrdinalIgnoreCase) ||
            responsePayload.Contains("Rejected", StringComparison.OrdinalIgnoreCase) ||
            responsePayload.Contains("Failed", StringComparison.OrdinalIgnoreCase)
            ? Failed("EXPEDIA_PROVIDER_ERROR", "Expedia returned an error response.")
            : new OtaProviderSyncParseResult { Success = true, SyncStatus = "Success" };
    }

    public OtaSyncResult ToSyncResult(string operation, string requestPayload, string responsePayload, int? httpStatusCode = null)
    {
        var parsed = ParseSyncResponse(responsePayload, httpStatusCode);
        return new OtaSyncResult
        {
            Success = parsed.Success,
            SyncStatus = parsed.SyncStatus,
            ProviderCorrelationId = $"expedia-{operation.ToLowerInvariant()}-{Guid.NewGuid():N}",
            ProviderErrorCode = parsed.ErrorCode,
            ProviderErrorMessage = parsed.ErrorMessage,
            RequestPayload = Mask(requestPayload),
            ResponsePayload = Mask(responsePayload)
        };
    }

    public static string? Mask(string? payload)
    {
        if (string.IsNullOrWhiteSpace(payload))
        {
            return payload;
        }

        var masked = Regex.Replace(
            payload,
            $"(\"?(?:{SensitiveKeyPattern})\"?\\s*[:=]\\s*\")([^\"]*)(\")",
            "$1***$3",
            MaskOptions);

        return Regex.Replace(
            masked,
            $"(\"?(?:{SensitiveKeyPattern})\"?\\s*[:=]\\s*)([^\",}}\\]\\s]+)(?=[,}}\\]\\s]|$)",
            "$1***",
            MaskOptions);
    }

    private static OtaProviderSyncParseResult Failed(string code, string message) => new()
    {
        Success = false,
        SyncStatus = "Failed",
        ErrorCode = code,
        ErrorMessage = message
    };
}
