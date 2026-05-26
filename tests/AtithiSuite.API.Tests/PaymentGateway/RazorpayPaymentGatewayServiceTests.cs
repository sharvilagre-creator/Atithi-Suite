using System.Security.Cryptography;
using System.Net;
using System.Text;
using System.Text.Json;
using AtithiSuite.Application.Services;
using AtithiSuite.Infrastructure.Payments;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AtithiSuite.API.Tests.PaymentGateway;

public sealed class RazorpayPaymentGatewayServiceTests
{
    [Fact]
    public async Task VerifyPaymentAsync_ValidatesOrderPaymentSignature()
    {
        const string secret = "test-secret";
        const string orderId = "order_123";
        const string paymentId = "pay_123";
        var service = CreateService(secret: secret);

        var result = await service.VerifyPaymentAsync(new VerifyPaymentRequest
        {
            SecretReference = "Payments:Razorpay:KeySecret",
            GatewayOrderId = orderId,
            GatewayPaymentId = paymentId,
            GatewaySignature = HmacHex(secret, $"{orderId}|{paymentId}")
        });

        Assert.True(result.IsVerified);
        Assert.Null(result.ErrorMessage);
    }

    [Fact]
    public async Task VerifyWebhookAsync_RequiresRawPayloadSignature()
    {
        const string secret = "webhook-secret";
        const string payload = """{"event":"payment.captured","payload":{"payment":{"entity":{"id":"pay_123"}}}}""";
        var service = CreateService(webhookSecret: secret);

        var result = await service.VerifyWebhookAsync(new VerifyWebhookRequest
        {
            ProviderCode = "RAZORPAY",
            RawPayload = payload,
            WebhookSecretReference = "Payments:Razorpay:WebhookSecret",
            SignatureHeader = HmacHex(secret, payload)
        });

        Assert.True(result.IsVerified);
    }

    [Fact]
    public async Task VerifyWebhookAsync_RejectsTamperedPayload()
    {
        const string secret = "webhook-secret";
        var service = CreateService(webhookSecret: secret);

        var result = await service.VerifyWebhookAsync(new VerifyWebhookRequest
        {
            ProviderCode = "RAZORPAY",
            RawPayload = """{"event":"payment.failed"}""",
            WebhookSecretReference = "Payments:Razorpay:WebhookSecret",
            SignatureHeader = HmacHex(secret, """{"event":"payment.captured"}""")
        });

        Assert.False(result.IsVerified);
        Assert.Equal("Webhook signature verification failed.", result.ErrorMessage);
    }

    [Fact]
    public async Task CreateOrderAsync_CreatesRazorpayOrderWithConfiguredCredentials()
    {
        var handler = new RecordingHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("""{"id":"order_test_real","status":"created","amount":200000,"currency":"INR"}""", Encoding.UTF8, "application/json")
        });
        var service = CreateService(keyId: "rzp_test_key", secret: "test-secret", httpClient: new HttpClient(handler)
        {
            BaseAddress = new Uri("https://api.razorpay.com/")
        });

        var result = await service.CreateOrderAsync(new CreateGatewayOrderRequest
        {
            ApiKeyReference = "Payments:Razorpay:KeyId",
            SecretReference = "Payments:Razorpay:KeySecret",
            Amount = 2000m,
            AmountInSubUnits = 200000,
            CurrencyCode = "INR",
            Receipt = "PS-20260524120000-1234",
            BookingId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            BookingNumber = "BK-2026-000101",
            HotelId = Guid.Parse("22222222-2222-2222-2222-222222222222")
        });

        Assert.Equal("order_test_real", result.GatewayOrderId);
        Assert.Equal("created", result.Status);
        Assert.Equal("rzp_test_key", result.PublicKey);
        Assert.Equal(HttpMethod.Post, handler.Request?.Method);
        Assert.Equal(new Uri("https://api.razorpay.com/v1/orders"), handler.Request?.RequestUri);
        Assert.Equal("Basic", handler.Request?.Headers.Authorization?.Scheme);
        Assert.Equal("rzp_test_key:test-secret", Encoding.ASCII.GetString(Convert.FromBase64String(handler.Request!.Headers.Authorization!.Parameter!)));

        using var body = JsonDocument.Parse(handler.RequestBody);
        Assert.Equal(200000, body.RootElement.GetProperty("amount").GetInt64());
        Assert.Equal("INR", body.RootElement.GetProperty("currency").GetString());
        Assert.Equal("PS-20260524120000-1234", body.RootElement.GetProperty("receipt").GetString());
        Assert.Equal("BK-2026-000101", body.RootElement.GetProperty("notes").GetProperty("bookingNumber").GetString());
    }

    [Fact]
    public async Task CreateRefundAsync_CallsRazorpayRefundEndpoint()
    {
        var handler = new RecordingHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("""{"id":"rfnd_test_real","status":"pending","amount":50000,"currency":"INR"}""", Encoding.UTF8, "application/json")
        });
        var service = CreateService(keyId: "rzp_test_key", secret: "test-secret", httpClient: new HttpClient(handler)
        {
            BaseAddress = new Uri("https://api.razorpay.com/")
        });

        var result = await service.CreateRefundAsync(new CreateRefundRequest
        {
            ApiKeyReference = "Payments:Razorpay:KeyId",
            SecretReference = "Payments:Razorpay:KeySecret",
            GatewayPaymentId = "pay_123",
            Amount = 500m,
            AmountInSubUnits = 50000,
            CurrencyCode = "INR",
            Reason = "Cancellation refund",
            Receipt = "RF-test"
        });

        Assert.Equal("rfnd_test_real", result.GatewayRefundId);
        Assert.Equal("pending", result.Status);
        Assert.Equal(HttpMethod.Post, handler.Request?.Method);
        Assert.Equal(new Uri("https://api.razorpay.com/v1/payments/pay_123/refund"), handler.Request?.RequestUri);
        Assert.Equal("rzp_test_key:test-secret", Encoding.ASCII.GetString(Convert.FromBase64String(handler.Request!.Headers.Authorization!.Parameter!)));

        using var body = JsonDocument.Parse(handler.RequestBody);
        Assert.Equal(50000, body.RootElement.GetProperty("amount").GetInt64());
        Assert.Equal("normal", body.RootElement.GetProperty("speed").GetString());
        Assert.Equal("RF-test", body.RootElement.GetProperty("receipt").GetString());
        Assert.Equal("Cancellation refund", body.RootElement.GetProperty("notes").GetProperty("reason").GetString());
    }

    private static RazorpayPaymentGatewayService CreateService(
        string keyId = "rzp_test_key",
        string secret = "secret",
        string webhookSecret = "webhook-secret",
        HttpClient? httpClient = null)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Payments:Razorpay:KeyId"] = keyId,
                ["Payments:Razorpay:KeySecret"] = secret,
                ["Payments:Razorpay:WebhookSecret"] = webhookSecret
            })
            .Build();

        return new RazorpayPaymentGatewayService(
            configuration,
            NullLogger<RazorpayPaymentGatewayService>.Instance,
            httpClient ?? new HttpClient(new RecordingHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)))
            {
                BaseAddress = new Uri("https://api.razorpay.com/")
            });
    }

    private static string HmacHex(string secret, string value)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        return Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();
    }

    private sealed class RecordingHttpMessageHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _responseFactory;

        public RecordingHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responseFactory) => _responseFactory = responseFactory;

        public HttpRequestMessage? Request { get; private set; }
        public string RequestBody { get; private set; } = string.Empty;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Request = request;
            RequestBody = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
            return _responseFactory(request);
        }
    }
}
