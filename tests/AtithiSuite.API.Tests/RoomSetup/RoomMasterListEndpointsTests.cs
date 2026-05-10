using System.Net.Http.Json;
using System.Text.Json;
using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.RoomSetup;

public class RoomMasterListEndpointsTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public RoomMasterListEndpointsTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task GetRooms_FiltersBySearchBuildingAndStatuses()
    {
        await _factory.ResetDatabaseAsync(RoomSetupTestData.SeedRoomSetup);
        var client = _factory.CreateAuthorizedClient();

        var response = await client.GetAsync(
            $"/api/v1/hotels/{RoomSetupTestData.HotelId}/rooms?page=1&size=10&search=101&buildingId={RoomSetupTestData.MainBuildingId}&occupancyStatus=Vacant&housekeepingStatus=Clean&maintenanceStatus=None&operationalStatus=Active&isAvailableForBooking=true");

        response.EnsureSuccessStatusCode();
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        var room = payload.GetProperty("items").EnumerateArray().Single();
        Assert.Equal("101", room.GetProperty("roomNumber").GetString());
        Assert.Equal("Deluxe", room.GetProperty("roomTypeName").GetString());
        Assert.Equal("Main Building", room.GetProperty("buildingName").GetString());
    }
}
