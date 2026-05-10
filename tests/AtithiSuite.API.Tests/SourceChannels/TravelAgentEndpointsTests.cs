using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.SourceChannels;

public class TravelAgentEndpointsTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public TravelAgentEndpointsTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task GetTravelAgents_ReturnsHotelScopedAgents()
    {
        await _factory.ResetDatabaseAsync(SourceChannelTestData.SeedSourceChannels);
        var client = _factory.CreateAuthorizedClient();

        var response = await client.GetAsync($"/api/v1/hotels/{AmenityTestData.HotelId}/travel-agents?agentType=OTA");

        response.EnsureSuccessStatusCode();
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        var agent = payload.GetProperty("items").EnumerateArray().Single();
        Assert.Equal("OTA-BOOKING", agent.GetProperty("agentCode").GetString());
        Assert.Equal("OTA", agent.GetProperty("agentType").GetString());
    }

    [Fact]
    public async Task CreateTravelAgent_WithDuplicateCodeInHotel_ReturnsConflict()
    {
        await _factory.ResetDatabaseAsync(SourceChannelTestData.SeedSourceChannels);
        var client = _factory.CreateAuthorizedClient();

        var response = await client.PostAsJsonAsync($"/api/v1/hotels/{AmenityTestData.HotelId}/travel-agents", new
        {
            agentCode = " ota-booking ",
            agentName = "Duplicate OTA",
            agentType = "OTA",
            commissionType = "Percentage",
            commissionValue = 10,
            paymentTermsDays = 15,
            status = "Active"
        });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task CreateUpdateDeleteTravelAgent_CompletesMasterFlow()
    {
        await _factory.ResetDatabaseAsync(SourceChannelTestData.SeedSourceChannels);
        var client = _factory.CreateAuthorizedClient();

        var create = await client.PostAsJsonAsync($"/api/v1/hotels/{AmenityTestData.HotelId}/travel-agents", new
        {
            agentCode = "TA-SKY",
            agentName = "Skyline Travels",
            agentType = "TravelAgent",
            contactEmail = "ops@skylinetravels.example",
            contactPhone = "+91-80000-30000",
            commissionType = "Percentage",
            commissionValue = 10,
            paymentTermsDays = 15,
            externalAgentCode = "SKY-001",
            status = "Active",
            remarks = "Local partner"
        });
        var created = await create.Content.ReadFromJsonAsync<JsonElement>();
        var id = created.GetProperty("id").GetGuid();

        var update = await client.PutAsJsonAsync($"/api/v1/hotels/{AmenityTestData.HotelId}/travel-agents/{id}", new
        {
            agentCode = "TA-SKY",
            agentName = "Skyline Travels Updated",
            agentType = "LocalAgent",
            contactEmail = "ops@skylinetravels.example",
            commissionType = "FixedAmount",
            commissionValue = 250,
            paymentTermsDays = 7,
            status = "Inactive",
            remarks = "Updated"
        });
        var delete = await client.DeleteAsync($"/api/v1/hotels/{AmenityTestData.HotelId}/travel-agents/{id}");

        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
    }
}
