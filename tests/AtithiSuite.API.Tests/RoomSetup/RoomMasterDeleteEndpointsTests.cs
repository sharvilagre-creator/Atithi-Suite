using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.RoomSetup;

public class RoomMasterDeleteEndpointsTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public RoomMasterDeleteEndpointsTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task DeleteRoom_WithoutBookingHistory_SoftDeletes()
    {
        await _factory.ResetDatabaseAsync(RoomSetupTestData.SeedRoomSetup);
        var client = _factory.CreateAuthorizedClient();
        var create = await client.PostAsJsonAsync("/api/v1/rooms", new
        {
            hotelId = RoomSetupTestData.HotelId,
            buildingId = RoomSetupTestData.MainBuildingId,
            floorId = RoomSetupTestData.FirstFloorId,
            roomTypeId = RoomSetupTestData.RoomTypeId,
            roomNumber = "105"
        });
        var created = await create.Content.ReadFromJsonAsync<JsonElement>();
        var roomId = created.GetProperty("roomId").GetGuid();

        var response = await client.DeleteAsync($"/api/v1/rooms/{roomId}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task DeleteRoom_WithBookingHistory_ReturnsConflict()
    {
        await _factory.ResetDatabaseAsync(RoomSetupTestData.SeedRoomSetupWithBookingHistory);
        var client = _factory.CreateAuthorizedClient();

        var response = await client.DeleteAsync($"/api/v1/rooms/{RoomSetupTestData.RoomId}");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }
}
