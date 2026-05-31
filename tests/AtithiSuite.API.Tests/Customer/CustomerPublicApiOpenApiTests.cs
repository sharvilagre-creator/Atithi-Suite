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
        var expectedPaths = new[]
        {
            "/api/v1/public/hotels",
            "/api/v1/public/hotels/{hotelId}",
            "/api/v1/public/hotels/{hotelId}/rooms",
            "/api/v1/public/hotels/{hotelId}/rooms/{roomTypeId}",
            "/api/v1/public/hotels/{hotelId}/amenities",
            "/api/v1/public/hotels/{hotelId}/policies",
            "/api/v1/public/hotels/{hotelId}/gallery",
            "/api/v1/public/hotels/{hotelId}/theme",
            "/api/v1/public/site-config",
            "/api/v1/public/languages",
            "/api/v1/public/theme",
            "/api/v1/public/hotels/{hotelId}/reviews",
            "/api/v1/public/availability/search",
            "/api/v1/public/bookings/quote"
        };

        foreach (var path in expectedPaths)
        {
            Assert.Contains(path, swagger);
        }

        Assert.Contains("PublicHotelSummaryDto", swagger);
        Assert.Contains("CustomerAvailabilityOptionDto", swagger);
        Assert.Contains("PublicSiteConfigDto", swagger);
        Assert.Contains("PublicReviewSummaryDto", swagger);
    }
}
