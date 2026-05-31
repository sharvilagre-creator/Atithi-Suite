using System.Text.Json;
using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.Customer;

public class CustomerBookingOpenApiTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public CustomerBookingOpenApiTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task SwaggerJson_ExposesCustomerSelfServiceEndpoints()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/swagger/v1/swagger.json");
        var swagger = await response.Content.ReadAsStringAsync();

        response.EnsureSuccessStatusCode();
        var expectedPaths = new[]
        {
            "/api/v1/customer/bookings",
            "/api/v1/customer/bookings/online",
            "/api/v1/customer/bookings/{bookingId}",
            "/api/v1/customer/bookings/by-reference/{bookingNumber}",
            "/api/v1/customer/bookings/{bookingId}/cancellation-quote",
            "/api/v1/customer/bookings/{bookingId}/cancel-quote",
            "/api/v1/customer/bookings/{bookingId}/cancel",
            "/api/v1/customer/bookings/{bookingId}/payments/initiate",
            "/api/v1/customer/bookings/{bookingId}/payment-session",
            "/api/v1/customer/bookings/{bookingId}/pay-balance",
            "/api/v1/customer/bookings/{bookingId}/payments/confirm",
            "/api/v1/customer/bookings/{bookingId}/payment-status",
            "/api/v1/customer/bookings/{bookingId}/payments",
            "/api/v1/customer/payment-sessions/{paymentSessionId}",
            "/api/v1/customer/bookings/{bookingId}/review"
        };

        foreach (var path in expectedPaths)
        {
            Assert.Contains(path, swagger);
        }

        Assert.Contains("CustomerBookingCreateRequest", swagger);
        Assert.Contains("CustomerBookingDetailDto", swagger);
        Assert.Contains("CustomerReviewSubmitRequest", swagger);
    }

    [Fact]
    public async Task SwaggerJson_DocumentsCustomerBookingCreateContract()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/swagger/v1/swagger.json");
        var swagger = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(swagger);

        response.EnsureSuccessStatusCode();
        var post = document.RootElement
            .GetProperty("paths")
            .GetProperty("/api/v1/customer/bookings")
            .GetProperty("post");

        Assert.Equal("Customer APIs", post.GetProperty("x-api-audience").GetString());
        Assert.Equal("customer.self-service", post.GetProperty("x-authorization").GetString());
        Assert.Equal("BookingCreatePolicy", post.GetProperty("x-rate-limit-policy").GetString());
        Assert.True(post.GetProperty("x-standard-error-envelope").GetBoolean());

        var parameters = post.GetProperty("parameters").EnumerateArray().ToArray();
        Assert.Contains(parameters, parameter =>
            parameter.GetProperty("name").GetString() == "Idempotency-Key" &&
            parameter.GetProperty("in").GetString() == "header");
        Assert.Contains(parameters, parameter =>
            parameter.GetProperty("name").GetString() == "Accept-Language" &&
            parameter.GetProperty("in").GetString() == "header");

        var responses = post.GetProperty("responses");
        Assert.True(responses.TryGetProperty("201", out _));
        Assert.True(responses.TryGetProperty("400", out _));
        Assert.True(responses.TryGetProperty("401", out _));
        Assert.True(responses.TryGetProperty("403", out _));
        Assert.True(responses.TryGetProperty("409", out _));
        Assert.Contains("CustomerApiResponse", swagger);
        Assert.Contains("CustomerBookingResponse", swagger);
        Assert.Contains("CustomerApiErrorResponse", swagger);
    }
}
