using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.Customer;

public class CustomerPublicApiOpenApiTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public CustomerPublicApiOpenApiTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task SwaggerJson_ExposesPublicCustomerEndpoints()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/swagger/v1/swagger.json");
        var swagger = await response.Content.ReadAsStringAsync();

        response.EnsureSuccessStatusCode();
        Assert.Contains("/api/v1/public/hotels", swagger);
        Assert.Contains("/api/v1/public/hotels/{hotelId}", swagger);
        Assert.Contains("/api/v1/public/hotels/{hotelId}/rooms/{roomTypeId}", swagger);
        Assert.Contains("/api/v1/public/availability/search", swagger);
        Assert.Contains("/api/v1/public/bookings/quote", swagger);
        Assert.Contains("PublicHotelSummaryDto", swagger);
        Assert.Contains("CustomerAvailabilityOptionDto", swagger);
    }
}
