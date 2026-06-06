using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Infrastructure.Distribution;

public sealed class AgodaErrorMapper
{
    public OtaProviderSyncParseResult ParseSyncResponse(string? responsePayload, int? httpStatusCode = null)
    {
        if (httpStatusCode is 429)
        {
            return Failed("AGODA_RATE_LIMITED", "Agoda throttled the request.");
        }

        if (httpStatusCode is 413)
        {
            return Failed("AGODA_REQUEST_TOO_LARGE", "Agoda rejected the ARI request because it exceeded the size limit.");
        }

        if (httpStatusCode is >= 400)
        {
            return Failed($"AGODA_HTTP_{httpStatusCode}", "Agoda returned an HTTP error.");
        }

        if (string.IsNullOrWhiteSpace(responsePayload))
        {
            return new OtaProviderSyncParseResult { Success = true, SyncStatus = "Success" };
        }

        if (responsePayload.Contains("PartialSuccess", StringComparison.OrdinalIgnoreCase))
        {
            return new OtaProviderSyncParseResult
            {
                Success = true,
                SyncStatus = "PartialSuccess",
                ErrorCode = "AGODA_PARTIAL_SUCCESS",
                ErrorMessage = "Agoda accepted part of the ARI request."
            };
        }

        if (responsePayload.Contains("RequestTooLarge", StringComparison.OrdinalIgnoreCase))
        {
            return Failed("AGODA_REQUEST_TOO_LARGE", "Agoda rejected the ARI request because it exceeded the size limit.");
        }

        if (responsePayload.Contains("Throttle", StringComparison.OrdinalIgnoreCase) ||
            responsePayload.Contains("RateLimit", StringComparison.OrdinalIgnoreCase))
        {
            return Failed("AGODA_RATE_LIMITED", "Agoda throttled the request.");
        }

        return responsePayload.Contains("Error", StringComparison.OrdinalIgnoreCase) ||
            responsePayload.Contains("Failed", StringComparison.OrdinalIgnoreCase)
            ? Failed("AGODA_PROVIDER_ERROR", "Agoda returned an error response.")
            : new OtaProviderSyncParseResult { Success = true, SyncStatus = "Success" };
    }

    public OtaSyncResult ToSyncResult(string operation, string requestPayload, string responsePayload, int? httpStatusCode = null)
    {
        var parsed = ParseSyncResponse(responsePayload, httpStatusCode);
        return new OtaSyncResult
        {
            Success = parsed.Success,
            SyncStatus = parsed.SyncStatus,
            ProviderCorrelationId = $"agoda-{operation.ToLowerInvariant()}-{Guid.NewGuid():N}",
            ProviderErrorCode = parsed.ErrorCode,
            ProviderErrorMessage = parsed.ErrorMessage,
            RequestPayload = Mask(requestPayload),
            ResponsePayload = Mask(responsePayload)
        };
    }

    public static string? Mask(string? payload) =>
        string.IsNullOrWhiteSpace(payload)
            ? payload
            : payload.Replace("access_token", "access_token_masked", StringComparison.OrdinalIgnoreCase)
                .Replace("client_secret", "client_secret_masked", StringComparison.OrdinalIgnoreCase);

    private static OtaProviderSyncParseResult Failed(string code, string message) => new()
    {
        Success = false,
        SyncStatus = "Failed",
        ErrorCode = code,
        ErrorMessage = message
    };
}
