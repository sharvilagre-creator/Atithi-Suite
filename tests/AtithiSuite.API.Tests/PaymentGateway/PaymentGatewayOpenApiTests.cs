using System.Net;
using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.PaymentGateway;

public sealed class PaymentGatewayOpenApiTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public PaymentGatewayOpenApiTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task SwaggerJson_ExposesPaymentGatewayEndpointPaths()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/swagger/v1/swagger.json");
        var swagger = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("/api/v1/customer/bookings/online", swagger);
        Assert.Contains("/api/v1/customer/bookings/{bookingId}/payment-session", swagger);
        Assert.Contains("/api/v1/customer/bookings/{bookingId}/payment-status", swagger);
        Assert.Contains("/api/v1/customer/payment-sessions/{paymentSessionId}", swagger);
        Assert.Contains("/api/v1/public/payments/webhooks/{providerCode}", swagger);
        Assert.Contains("/api/v1/admin/payment-gateway-providers", swagger);
        Assert.Contains("/api/v1/admin/payment-gateway-settings", swagger);
        Assert.Contains("/api/v1/admin/payment-sessions", swagger);
        Assert.Contains("/api/v1/admin/payment-sessions/{paymentSessionId}/reconcile", swagger);
        Assert.Contains("/api/v1/admin/payment-gateway-events", swagger);
        Assert.Contains("/api/v1/admin/payment-gateway-events/{eventId}", swagger);
        Assert.Contains("/api/v1/admin/bookings/{bookingId}/payment-gateway-refunds", swagger);
    }
}
