using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.RoomSetup;

public class RoomMasterEndpointsTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public RoomMasterEndpointsTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task GetRooms_ReturnsSelectedHotelRooms()
    {
        await _factory.ResetDatabaseAsync(RoomSetupTestData.SeedRoomSetup);
        var client = _factory.CreateAuthorizedClient();

        var response = await client.GetAsync($"/api/v1/hotels/{RoomSetupTestData.HotelId}/rooms?page=1&size=10&search=101");

        response.EnsureSuccessStatusCode();
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        var room = payload.GetProperty("items").EnumerateArray().Single();
        Assert.Equal("101", room.GetProperty("roomNumber").GetString());
        Assert.Equal("Main Building", room.GetProperty("buildingName").GetString());
        Assert.True(room.GetProperty("isAvailableForBooking").GetBoolean());
    }

    [Fact]
    public async Task CreateRoom_WithBuildingFromDifferentHotel_ReturnsBadRequest()
    {
        await _factory.ResetDatabaseAsync(RoomSetupTestData.SeedRoomSetup);
        var client = _factory.CreateAuthorizedClient();

        var response = await client.PostAsJsonAsync($"/api/v1/hotels/{RoomSetupTestData.HotelId}/rooms", new
        {
            buildingId = RoomSetupTestData.OtherBuildingId,
            floorId = RoomSetupTestData.FirstFloorId,
            roomTypeId = RoomSetupTestData.RoomTypeId,
            roomNumber = "102",
            occupancyStatus = "Vacant",
            housekeepingStatus = "Clean",
            maintenanceStatus = "None",
            operationalStatus = "Active",
            isAvailableForBooking = true
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateUpdateDeleteRoom_UsesRoomsTableFields()
    {
        await _factory.ResetDatabaseAsync(RoomSetupTestData.SeedRoomSetup);
        var client = _factory.CreateAuthorizedClient();

        var create = await client.PostAsJsonAsync($"/api/v1/hotels/{RoomSetupTestData.HotelId}/rooms", new
        {
            buildingId = RoomSetupTestData.MainBuildingId,
            floorId = RoomSetupTestData.FirstFloorId,
            roomTypeId = RoomSetupTestData.RoomTypeId,
            roomNumber = "102",
            roomName = "Deluxe 102",
            roomDisplayName = "Deluxe Room 102",
            roomDescription = "Physical room setup test",
            bedTypeId = RoomSetupTestData.KingBedTypeId,
            roomViewTypeId = RoomSetupTestData.SeaViewTypeId,
            phoneExtension = "1102",
            keyCardNumber = "KC-102",
            areaSqFt = 320,
            areaSqMtr = 29.73,
            smokingAllowed = false,
            extraBedAllowed = true,
            maxExtraBeds = 1,
            occupancyStatus = "Vacant",
            housekeepingStatus = "Clean",
            maintenanceStatus = "None",
            operationalStatus = "Active",
            isAvailableForBooking = true,
            isFeatured = true,
            displayOrder = 2,
            remarks = "Created from endpoint test"
        });
        var created = await create.Content.ReadFromJsonAsync<JsonElement>();
        var id = created.GetProperty("roomId").GetGuid();

        var update = await client.PutAsJsonAsync($"/api/v1/hotels/{RoomSetupTestData.HotelId}/rooms/{id}", new
        {
            buildingId = RoomSetupTestData.MainBuildingId,
            floorId = RoomSetupTestData.FirstFloorId,
            roomTypeId = RoomSetupTestData.RoomTypeId,
            roomNumber = "102A",
            occupancyStatus = "Reserved",
            housekeepingStatus = "Dirty",
            maintenanceStatus = "UnderMaintenance",
            operationalStatus = "Inactive",
            isAvailableForBooking = false,
            displayOrder = 3
        });
        var delete = await client.DeleteAsync($"/api/v1/hotels/{RoomSetupTestData.HotelId}/rooms/{id}");

        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        Assert.Equal("Vacant", created.GetProperty("occupancyStatus").GetString());
        Assert.Equal("Sea View", created.GetProperty("roomViewTypeName").GetString());
        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
    }
}
