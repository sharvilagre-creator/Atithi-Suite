using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.RoomSetup;

public class RoomBulkCreateEndpointsTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public RoomBulkCreateEndpointsTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task BulkCreate_CreatesRequestedRoomsAndReturnsPerRoomResults()
    {
        await _factory.ResetDatabaseAsync(RoomSetupTestData.SeedRoomSetup);
        var client = _factory.CreateAuthorizedClient();

        var response = await client.PostAsJsonAsync("/api/v1/rooms/bulk-create", new
        {
            hotelId = RoomSetupTestData.HotelId,
            buildingId = RoomSetupTestData.MainBuildingId,
            floorId = RoomSetupTestData.FirstFloorId,
            roomTypeId = RoomSetupTestData.RoomTypeId,
            roomNamePrefix = "Deluxe",
            startNumber = 201,
            endNumber = 202,
            numberPadding = 0,
            occupancyStatus = "Vacant",
            housekeepingStatus = "Clean",
            maintenanceStatus = "None",
            operationalStatus = "Active",
            isAvailableForBooking = true,
            displayOrderStart = 20
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(2, payload.GetProperty("requestedCount").GetInt32());
        Assert.Equal(2, payload.GetProperty("createdCount").GetInt32());
        Assert.Equal(0, payload.GetProperty("skippedCount").GetInt32());
        Assert.Equal(2, payload.GetProperty("createdRooms").GetArrayLength());

        var list = await client.GetAsync($"/api/v1/hotels/{RoomSetupTestData.HotelId}/rooms?page=1&size=10&search=201");
        list.EnsureSuccessStatusCode();
        var listPayload = await list.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("201", listPayload.GetProperty("items").EnumerateArray().Single().GetProperty("roomNumber").GetString());
    }
}
