using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.RoomSetup;

public class RoomMasterCreateEndpointsTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public RoomMasterCreateEndpointsTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task CreateRoom_WithMinimumPayload_AppliesDefaults()
    {
        await _factory.ResetDatabaseAsync(RoomSetupTestData.SeedRoomSetup);
        var client = _factory.CreateAuthorizedClient();

        var response = await client.PostAsJsonAsync("/api/v1/rooms", new
        {
            hotelId = RoomSetupTestData.HotelId,
            buildingId = RoomSetupTestData.MainBuildingId,
            floorId = RoomSetupTestData.FirstFloorId,
            roomTypeId = RoomSetupTestData.RoomTypeId,
            roomNumber = "104",
            isAvailableForBooking = true
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Vacant", created.GetProperty("occupancyStatus").GetString());
        Assert.Equal("Clean", created.GetProperty("housekeepingStatus").GetString());
        Assert.Equal("None", created.GetProperty("maintenanceStatus").GetString());
        Assert.Equal("Active", created.GetProperty("operationalStatus").GetString());
        Assert.True(created.GetProperty("isAvailableForBooking").GetBoolean());
    }

    [Fact]
    public async Task CreateRoom_WithoutRequiredRoomNumber_ReturnsBadRequest()
    {
        await _factory.ResetDatabaseAsync(RoomSetupTestData.SeedRoomSetup);
        var client = _factory.CreateAuthorizedClient();

        var response = await client.PostAsJsonAsync("/api/v1/rooms", new
        {
            hotelId = RoomSetupTestData.HotelId,
            buildingId = RoomSetupTestData.MainBuildingId,
            floorId = RoomSetupTestData.FirstFloorId,
            roomTypeId = RoomSetupTestData.RoomTypeId,
            roomNumber = ""
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateRoom_WithDuplicateRoomNumberInSameHotel_ReturnsConflict()
    {
        await _factory.ResetDatabaseAsync(RoomSetupTestData.SeedRoomSetup);
        var client = _factory.CreateAuthorizedClient();

        var response = await client.PostAsJsonAsync("/api/v1/rooms", new
        {
            hotelId = RoomSetupTestData.HotelId,
            buildingId = RoomSetupTestData.MainBuildingId,
            floorId = RoomSetupTestData.FirstFloorId,
            roomTypeId = RoomSetupTestData.RoomTypeId,
            roomNumber = "101"
        });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }
}
