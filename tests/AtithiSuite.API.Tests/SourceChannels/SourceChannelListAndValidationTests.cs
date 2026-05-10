using System.Net;
using System.Net.Http.Json;
using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.SourceChannels;

public class SourceChannelListAndValidationTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public SourceChannelListAndValidationTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task CreateBookingSource_WithInvalidPercentage_ReturnsBadRequest()
    {
        await _factory.ResetDatabaseAsync(SourceChannelTestData.SeedSourceChannels);
        var client = _factory.CreateAuthorizedClient();

        var response = await client.PostAsJsonAsync("/api/v1/booking-sources", new
        {
            bookingSourceCode = "OTA_BAD",
            bookingSourceName = "Bad OTA",
            sourceType = "OTA",
            commissionApplicable = true,
            defaultCommissionType = "Percentage",
            defaultCommissionValue = 101,
            status = "Active"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateTravelAgent_WithInvalidEmail_ReturnsBadRequest()
    {
        await _factory.ResetDatabaseAsync(SourceChannelTestData.SeedSourceChannels);
        var client = _factory.CreateAuthorizedClient();

        var response = await client.PostAsJsonAsync($"/api/v1/hotels/{AmenityTestData.HotelId}/travel-agents", new
        {
            agentCode = "TA-BAD",
            agentName = "Bad Agent",
            agentType = "TravelAgent",
            contactEmail = "not-an-email",
            commissionType = "None",
            status = "Active"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
