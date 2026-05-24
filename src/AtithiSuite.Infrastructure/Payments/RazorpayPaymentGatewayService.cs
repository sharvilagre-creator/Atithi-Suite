using System.Security.Cryptography;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using AtithiSuite.Application.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace AtithiSuite.Infrastructure.Payments;

public sealed class RazorpayPaymentGatewayService : IPaymentGatewayService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IConfiguration _configuration;
    private readonly ILogger<RazorpayPaymentGatewayService> _logger;
    private readonly HttpClient _httpClient;

    public RazorpayPaymentGatewayService(IConfiguration configuration, ILogger<RazorpayPaymentGatewayService> logger, HttpClient httpClient)
    {
        _configuration = configuration;
        _logger = logger;
        _httpClient = httpClient;
    }

    public async Task<CreateGatewayOrderResult> CreateOrderAsync(CreateGatewayOrderRequest request, CancellationToken cancellationToken = default)
    {
        var publicKey = ResolveSecret(request.ApiKeyReference) ?? _configuration["Payments:Razorpay:KeyId"] ?? string.Empty;
        var keySecret = ResolveSecret(request.SecretReference) ?? _configuration["Payments:Razorpay:KeySecret"] ?? string.Empty;
        if (string.IsNullOrWhiteSpace(publicKey))
        {
            throw Validation("Razorpay API key is not configured.", "apiKeyReference", "Configure the API key reference or Payments:Razorpay:KeyId.");
        }

        if (string.IsNullOrWhiteSpace(keySecret))
        {
            throw Validation("Razorpay API secret is not configured.", "secretReference", "Configure the secret reference or Payments:Razorpay:KeySecret.");
        }

        var payload = new
        {
            amount = request.AmountInSubUnits,
            currency = request.CurrencyCode,
            receipt = request.Receipt,
            notes = new Dictionary<string, string?>
            {
                ["bookingId"] = request.BookingId.ToString(),
                ["bookingNumber"] = request.BookingNumber,
                ["hotelId"] = request.HotelId.ToString()
            }
        };

        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, "v1/orders")
        {
            Content = new StringContent(JsonSerializer.Serialize(payload, JsonOptions), Encoding.UTF8, "application/json")
        };
        httpRequest.Headers.Authorization = new AuthenticationHeaderValue(
            "Basic",
            Convert.ToBase64String(Encoding.ASCII.GetBytes($"{publicKey}:{keySecret}")));

        using var httpResponse = await _httpClient.SendAsync(httpRequest, cancellationToken);
        var responseJson = await httpResponse.Content.ReadAsStringAsync(cancellationToken);
        if (!httpResponse.IsSuccessStatusCode)
        {
            _logger.LogWarning(
                "Razorpay order creation failed for booking {BookingId} receipt {Receipt}. Status {StatusCode}.",
                request.BookingId,
                request.Receipt,
                (int)httpResponse.StatusCode);
            throw Validation("Razorpay order creation failed.", "gateway", TryReadGatewayError(responseJson) ?? $"Razorpay returned HTTP {(int)httpResponse.StatusCode}.");
        }

        using var document = JsonDocument.Parse(string.IsNullOrWhiteSpace(responseJson) ? "{}" : responseJson);
        var root = document.RootElement;
        var orderId = ReadString(root, "id");
        if (string.IsNullOrWhiteSpace(orderId))
        {
            throw Validation("Razorpay order creation failed.", "gateway", "Razorpay response did not include an order id.");
        }

        var status = ReadString(root, "status") ?? "created";
        _logger.LogInformation("Created Razorpay payment order {GatewayOrderId} for booking {BookingId} receipt {Receipt}", orderId, request.BookingId, request.Receipt);
        return new CreateGatewayOrderResult
        {
            GatewayOrderId = orderId,
            Status = status,
            PublicKey = publicKey,
            RawResponseJson = responseJson
        };
    }

    public Task<VerifyPaymentResult> VerifyPaymentAsync(VerifyPaymentRequest request, CancellationToken cancellationToken = default)
    {
        var secret = ResolveSecret(request.SecretReference) ?? _configuration["Payments:Razorpay:KeySecret"];
        if (string.IsNullOrWhiteSpace(secret))
        {
            return Task.FromResult(new VerifyPaymentResult { IsVerified = false, ErrorMessage = "Gateway secret is not configured." });
        }

        var expected = HmacHex(secret, $"{request.GatewayOrderId}|{request.GatewayPaymentId}");
        return Task.FromResult(new VerifyPaymentResult
        {
            IsVerified = FixedTimeEquals(expected, request.GatewaySignature),
            ErrorMessage = FixedTimeEquals(expected, request.GatewaySignature) ? null : "Payment signature verification failed."
        });
    }

    public Task<VerifyWebhookResult> VerifyWebhookAsync(VerifyWebhookRequest request, CancellationToken cancellationToken = default)
    {
        var secret = ResolveSecret(request.WebhookSecretReference) ?? _configuration["Payments:Razorpay:WebhookSecret"];
        if (string.IsNullOrWhiteSpace(secret))
        {
            return Task.FromResult(new VerifyWebhookResult { IsVerified = false, ErrorMessage = "Webhook secret is not configured." });
        }

        if (string.IsNullOrWhiteSpace(request.SignatureHeader))
        {
            return Task.FromResult(new VerifyWebhookResult { IsVerified = false, ErrorMessage = "Webhook signature header is missing." });
        }

        var expected = HmacHex(secret, request.RawPayload);
        var verified = FixedTimeEquals(expected, request.SignatureHeader.Trim());
        return Task.FromResult(new VerifyWebhookResult
        {
            IsVerified = verified,
            ErrorMessage = verified ? null : "Webhook signature verification failed."
        });
    }

    public Task<RefundResult> CreateRefundAsync(CreateRefundRequest request, CancellationToken cancellationToken = default) =>
        Task.FromResult(new RefundResult
        {
            GatewayRefundId = $"rfnd_atithi_{Guid.NewGuid():N}"[..30],
            Status = "Processing",
            RawResponseJson = JsonSerializer.Serialize(new { status = "processing", request.GatewayPaymentId, amount = request.AmountInSubUnits })
        });

    public Task<GatewayPaymentStatusResult> GetPaymentStatusAsync(string gatewayPaymentId, CancellationToken cancellationToken = default) =>
        Task.FromResult(new GatewayPaymentStatusResult
        {
            GatewayPaymentId = gatewayPaymentId,
            Status = "unknown",
            IsPaid = false
        });

    private string? ResolveSecret(string? reference)
    {
        if (string.IsNullOrWhiteSpace(reference))
        {
            return null;
        }

        var trimmed = reference.Trim();
        if (trimmed.StartsWith("Env:", StringComparison.OrdinalIgnoreCase))
        {
            return Environment.GetEnvironmentVariable(trimmed[4..]);
        }

        if (trimmed.StartsWith("Config:", StringComparison.OrdinalIgnoreCase))
        {
            return _configuration[trimmed[7..]];
        }

        if (trimmed.StartsWith("KeyVault:", StringComparison.OrdinalIgnoreCase))
        {
            var secretName = trimmed[9..].Trim();
            return _configuration[$"KeyVault:{secretName}"] ??
                _configuration[$"Secrets:{secretName}"] ??
                _configuration[secretName] ??
                Environment.GetEnvironmentVariable(secretName) ??
                ResolveKnownLocalAlias(secretName);
        }

        return _configuration[trimmed];
    }

    private string? ResolveKnownLocalAlias(string secretName)
    {
        return secretName switch
        {
            "RazorpayKeyId" => _configuration["Payments:Razorpay:KeyId"],
            "RazorpayKeySecret" => _configuration["Payments:Razorpay:KeySecret"],
            "RazorpayWebhookSecret" => _configuration["Payments:Razorpay:WebhookSecret"],
            _ => null
        };
    }

    private static PaymentGatewayValidationException Validation(string message, string field, string error) =>
        new(message, new Dictionary<string, string[]> { [field] = [error] });

    private static string? ReadString(JsonElement element, string property) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(property, out var value) && value.ValueKind != JsonValueKind.Null
            ? value.ToString()
            : null;

    private static string? TryReadGatewayError(string responseJson)
    {
        if (string.IsNullOrWhiteSpace(responseJson))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(responseJson);
            var root = document.RootElement;
            var error = root.ValueKind == JsonValueKind.Object && root.TryGetProperty("error", out var errorValue)
                ? errorValue
                : root;
            return ReadString(error, "description") ?? ReadString(error, "reason") ?? ReadString(error, "message");
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string HmacHex(string secret, string value)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        return Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();
    }

    private static bool FixedTimeEquals(string left, string right)
    {
        var leftBytes = Encoding.UTF8.GetBytes(left);
        var rightBytes = Encoding.UTF8.GetBytes((right ?? string.Empty).Trim());
        return leftBytes.Length == rightBytes.Length && CryptographicOperations.FixedTimeEquals(leftBytes, rightBytes);
    }
}
