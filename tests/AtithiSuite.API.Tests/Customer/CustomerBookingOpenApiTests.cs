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
        Assert.Contains("/api/v1/customer/bookings", swagger);
        Assert.Contains("/api/v1/customer/bookings/{bookingId}", swagger);
        Assert.Contains("/api/v1/customer/bookings/by-reference/{bookingNumber}", swagger);
        Assert.Contains("/api/v1/customer/bookings/{bookingId}/cancellation-quote", swagger);
        Assert.Contains("/api/v1/customer/bookings/{bookingId}/cancel", swagger);
        Assert.Contains("/api/v1/customer/bookings/{bookingId}/payments/initiate", swagger);
        Assert.Contains("/api/v1/customer/bookings/{bookingId}/payments/confirm", swagger);
        Assert.Contains("/api/v1/customer/bookings/{bookingId}/payments", swagger);
        Assert.Contains("CustomerBookingCreateRequest", swagger);
        Assert.Contains("CustomerBookingDetailDto", swagger);
    }
}
