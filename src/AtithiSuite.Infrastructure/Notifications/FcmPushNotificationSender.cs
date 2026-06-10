using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AtithiSuite.Infrastructure.Notifications;

public sealed class FcmPushNotificationSender : IPushNotificationSender
{
    private const string ProviderName = "FCM";
    private const string FcmScope = "https://www.googleapis.com/auth/firebase.messaging";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _httpClient;
    private readonly IOptions<NotificationPushOptions> _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<FcmPushNotificationSender> _logger;
    private string? _accessToken;
    private DateTimeOffset _accessTokenExpiresAt;

    public FcmPushNotificationSender(
        HttpClient httpClient,
        IOptions<NotificationPushOptions> options,
        TimeProvider timeProvider,
        ILogger<FcmPushNotificationSender> logger)
    {
        _httpClient = httpClient;
        _options = options;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<PushNotificationSendResult> SendAsync(
        PushNotificationSendCommand command,
        CancellationToken cancellationToken = default)
    {
        var options = _options.Value;
        if (!options.PushEnabled)
        {
            return PushNotificationSendResult.Failed(ProviderName, "Push delivery is disabled.");
        }

        if (string.IsNullOrWhiteSpace(command.DeviceToken))
        {
            return PushNotificationSendResult.Failed(ProviderName, "Device token is missing.", invalidToken: true);
        }

        var credential = ResolveCredential(options);
        if (credential is null)
        {
            return PushNotificationSendResult.Failed(ProviderName, "Firebase service account credential is not configured.");
        }

        var projectId = FirstNonEmpty(options.FirebaseProjectId, credential.ProjectId);
        if (string.IsNullOrWhiteSpace(projectId))
        {
            return PushNotificationSendResult.Failed(ProviderName, "Firebase project id is not configured.");
        }

        try
        {
            var token = await GetAccessTokenAsync(credential, cancellationToken);
            using var request = new HttpRequestMessage(HttpMethod.Post, $"https://fcm.googleapis.com/v1/projects/{projectId}/messages:send");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            request.Content = new StringContent(JsonSerializer.Serialize(BuildRequest(command), JsonOptions), Encoding.UTF8, "application/json");

            using var response = await _httpClient.SendAsync(request, cancellationToken);
            var responseText = await response.Content.ReadAsStringAsync(cancellationToken);
            if (response.IsSuccessStatusCode)
            {
                var providerMessageId = ReadProviderMessageId(responseText);
                return PushNotificationSendResult.Sent(ProviderName, providerMessageId);
            }

            var invalidToken = IsInvalidTokenResponse(responseText);
            _logger.LogWarning(
                "FCM send failed with status {StatusCode}. InvalidToken={InvalidToken}. Response={Response}",
                response.StatusCode,
                invalidToken,
                Truncate(responseText, 500));

            return PushNotificationSendResult.Failed(
                ProviderName,
                $"FCM rejected the push notification with HTTP {(int)response.StatusCode}.",
                invalidToken: invalidToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "FCM push send failed");
            return PushNotificationSendResult.Failed(ProviderName, ex.Message);
        }
    }

    private async Task<string> GetAccessTokenAsync(FirebaseServiceAccountCredential credential, CancellationToken cancellationToken)
    {
        var now = _timeProvider.GetUtcNow();
        if (!string.IsNullOrWhiteSpace(_accessToken) && _accessTokenExpiresAt > now.AddMinutes(5))
        {
            return _accessToken;
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, credential.TokenUri);
        var assertion = CreateJwtAssertion(credential, now);
        request.Content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "urn:ietf:params:oauth:grant-type:jwt-bearer",
            ["assertion"] = assertion
        });

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        var responseText = await response.Content.ReadAsStringAsync(cancellationToken);
        response.EnsureSuccessStatusCode();

        using var document = JsonDocument.Parse(responseText);
        _accessToken = document.RootElement.GetProperty("access_token").GetString()
            ?? throw new InvalidOperationException("Firebase OAuth response did not include access_token.");
        var expiresIn = document.RootElement.TryGetProperty("expires_in", out var expires)
            ? expires.GetInt32()
            : 3600;
        _accessTokenExpiresAt = now.AddSeconds(expiresIn);
        return _accessToken;
    }

    private static string CreateJwtAssertion(FirebaseServiceAccountCredential credential, DateTimeOffset now)
    {
        var header = Base64Url(JsonSerializer.SerializeToUtf8Bytes(new { alg = "RS256", typ = "JWT" }));
        var payload = Base64Url(JsonSerializer.SerializeToUtf8Bytes(new Dictionary<string, object?>
        {
            ["iss"] = credential.ClientEmail,
            ["scope"] = FcmScope,
            ["aud"] = credential.TokenUri,
            ["iat"] = now.ToUnixTimeSeconds(),
            ["exp"] = now.AddMinutes(55).ToUnixTimeSeconds()
        }));
        var unsigned = $"{header}.{payload}";

        using var rsa = RSA.Create();
        rsa.ImportFromPem(credential.PrivateKey);
        var signature = rsa.SignData(Encoding.UTF8.GetBytes(unsigned), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        return $"{unsigned}.{Base64Url(signature)}";
    }

    private static object BuildRequest(PushNotificationSendCommand command)
    {
        var data = command.Data
            .Where(item => !string.IsNullOrWhiteSpace(item.Key) && item.Value is not null)
            .ToDictionary(item => item.Key, item => item.Value ?? string.Empty, StringComparer.Ordinal);

        data["eventCode"] = command.EventCode ?? "PUSH";
        if (command.NotificationId.HasValue)
        {
            data["notificationId"] = command.NotificationId.Value.ToString("D");
        }
        if (!string.IsNullOrWhiteSpace(command.DeepLink))
        {
            data["deepLink"] = command.DeepLink;
        }

        return new
        {
            message = new
            {
                token = command.DeviceToken,
                notification = new
                {
                    title = SafePushText(command.Title, 120),
                    body = SafePushText(command.Body, 220)
                },
                data,
                webpush = new
                {
                    fcm_options = new
                    {
                        link = data.TryGetValue("deepLink", out var deepLink) && !string.IsNullOrWhiteSpace(deepLink)
                            ? deepLink
                            : "/"
                    }
                }
            }
        };
    }

    private static FirebaseServiceAccountCredential? ResolveCredential(NotificationPushOptions options)
    {
        var json = FirstNonEmpty(options.FirebaseServiceAccountJson, ResolveCredentialFromEnvironment(options));
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        return new FirebaseServiceAccountCredential(
            ReadRequired(root, "client_email"),
            ReadRequired(root, "private_key"),
            ReadOptional(root, "project_id"),
            ReadOptional(root, "token_uri") ?? "https://oauth2.googleapis.com/token");
    }

    private static string? ResolveCredentialFromEnvironment(NotificationPushOptions options)
    {
        var envName = FirstNonEmpty(
            options.FirebaseCredentialEnvironmentVariable,
            options.FirebaseCredentialSecretReference?.StartsWith("env:", StringComparison.OrdinalIgnoreCase) == true
                ? options.FirebaseCredentialSecretReference[4..]
                : null,
            options.FirebaseCredentialSecretReference is { Length: > 0 } reference &&
            !reference.StartsWith("secret://", StringComparison.OrdinalIgnoreCase)
                ? reference
                : null);

        return string.IsNullOrWhiteSpace(envName) ? null : Environment.GetEnvironmentVariable(envName);
    }

    private static string ReadRequired(JsonElement root, string propertyName) =>
        ReadOptional(root, propertyName) ?? throw new InvalidOperationException($"Firebase service account is missing {propertyName}.");

    private static string? ReadOptional(JsonElement root, string propertyName) =>
        root.TryGetProperty(propertyName, out var property) ? property.GetString() : null;

    private static string? ReadProviderMessageId(string responseText)
    {
        if (string.IsNullOrWhiteSpace(responseText))
        {
            return null;
        }

        using var document = JsonDocument.Parse(responseText);
        return document.RootElement.TryGetProperty("name", out var name) ? name.GetString() : null;
    }

    private static bool IsInvalidTokenResponse(string responseText)
    {
        if (responseText.Contains("UNREGISTERED", StringComparison.OrdinalIgnoreCase) ||
            responseText.Contains("registration-token-not-registered", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (string.IsNullOrWhiteSpace(responseText))
        {
            return false;
        }

        try
        {
            using var document = JsonDocument.Parse(responseText);
            if (!document.RootElement.TryGetProperty("error", out var error) ||
                error.ValueKind != JsonValueKind.Object ||
                !error.TryGetProperty("details", out var details) ||
                details.ValueKind != JsonValueKind.Array)
            {
                return false;
            }

            foreach (var detail in details.EnumerateArray())
            {
                var type = ReadOptional(detail, "@type");
                var errorCode = ReadOptional(detail, "errorCode");
                if (type?.Contains("google.firebase.fcm.v1.FcmError", StringComparison.OrdinalIgnoreCase) == true &&
                    errorCode?.Equals("INVALID_ARGUMENT", StringComparison.OrdinalIgnoreCase) == true)
                {
                    return true;
                }
            }
        }
        catch (JsonException)
        {
            return false;
        }

        return false;
    }

    private static string SafePushText(string value, int maxLength)
    {
        var cleaned = value
            .Replace('\r', ' ')
            .Replace('\n', ' ')
            .Trim();

        return cleaned.Length <= maxLength ? cleaned : cleaned[..maxLength];
    }

    private static string Base64Url(byte[] value) =>
        Convert.ToBase64String(value).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static string? FirstNonEmpty(params string?[] values) =>
        values.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value))?.Trim();

    private static string Truncate(string value, int maxLength) =>
        value.Length <= maxLength ? value : value[..maxLength];

    private sealed record FirebaseServiceAccountCredential(
        string ClientEmail,
        string PrivateKey,
        string? ProjectId,
        string TokenUri);
}
