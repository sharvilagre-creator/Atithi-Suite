using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.Customer;

public class CustomerReviewOpenApiTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public CustomerReviewOpenApiTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task SwaggerJson_ExposesCustomerAndPublicReviewEndpoints()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/swagger/v1/swagger.json");
        var swagger = await response.Content.ReadAsStringAsync();

        response.EnsureSuccessStatusCode();
        Assert.Contains("/api/v1/customer/bookings/{bookingId}/review", swagger);
        Assert.Contains("/api/v1/public/hotels/{hotelId}/reviews", swagger);
        Assert.Contains("CustomerReviewSubmitRequest", swagger);
        Assert.Contains("CustomerReviewDto", swagger);
        Assert.Contains("PublicReviewSummaryDto", swagger);
    }
}
