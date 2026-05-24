using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AtithiSuite.Application.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace AtithiSuite.Infrastructure.Payments;

public sealed class RazorpayPaymentGatewayService : IPaymentGatewayService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<RazorpayPaymentGatewayService> _logger;

    public RazorpayPaymentGatewayService(IConfiguration configuration, ILogger<RazorpayPaymentGatewayService> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public Task<CreateGatewayOrderResult> CreateOrderAsync(CreateGatewayOrderRequest request, CancellationToken cancellationToken = default)
    {
        var publicKey = ResolveSecret(request.ApiKeyReference) ?? _configuration["Payments:Razorpay:KeyId"] ?? string.Empty;
        var orderId = $"order_atithi_{Guid.NewGuid():N}"[..30];
        var response = new
        {
            id = orderId,
            entity = "order",
            amount = request.AmountInSubUnits,
            amount_paid = 0,
            amount_due = request.AmountInSubUnits,
            currency = request.CurrencyCode,
            receipt = request.Receipt,
            status = "created",
            notes = new
            {
                bookingId = request.BookingId,
                bookingNumber = request.BookingNumber,
                hotelId = request.HotelId
            }
        };

        _logger.LogInformation("Created Razorpay-compatible payment order for booking {BookingId} receipt {Receipt}", request.BookingId, request.Receipt);
        return Task.FromResult(new CreateGatewayOrderResult
        {
            GatewayOrderId = orderId,
            Status = "created",
            PublicKey = publicKey,
            RawResponseJson = JsonSerializer.Serialize(response, new JsonSerializerOptions(JsonSerializerDefaults.Web))
        });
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

        return _configuration[trimmed];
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
