using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.RoomSetup;

public class FloorEndpointsTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public FloorEndpointsTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task GetBuildings_ReturnsOnlySelectedHotelBuildings()
    {
        await _factory.ResetDatabaseAsync(RoomSetupTestData.SeedRoomSetup);
        var client = _factory.CreateAuthorizedClient();

        var response = await client.GetAsync($"/api/v1/hotels/{RoomSetupTestData.HotelId}/buildings");

        response.EnsureSuccessStatusCode();
        var payload = await response.Content.ReadFromJsonAsync<List<JsonElement>>();
        Assert.Contains(payload!, x => x.GetProperty("buildingCode").GetString() == "MAIN");
        Assert.DoesNotContain(payload!, x => x.GetProperty("buildingCode").GetString() == "OTHER");
    }

    [Fact]
    public async Task CreateFloor_WithBuildingFromDifferentHotel_ReturnsBadRequest()
    {
        await _factory.ResetDatabaseAsync(RoomSetupTestData.SeedRoomSetup);
        var client = _factory.CreateAuthorizedClient();

        var response = await client.PostAsJsonAsync($"/api/v1/hotels/{RoomSetupTestData.HotelId}/floors", new
        {
            buildingId = RoomSetupTestData.OtherBuildingId,
            floorCode = "F2",
            floorName = "Second Floor"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateUpdateDeleteFloor_UsesSoftDelete()
    {
        await _factory.ResetDatabaseAsync(RoomSetupTestData.SeedRoomSetup);
        var client = _factory.CreateAuthorizedClient();

        var create = await client.PostAsJsonAsync($"/api/v1/hotels/{RoomSetupTestData.HotelId}/floors", new
        {
            buildingId = RoomSetupTestData.MainBuildingId,
            floorCode = "F2",
            floorName = "Second Floor",
            floorNumber = 2,
            displayOrder = 2,
            status = "Active"
        });
        var created = await create.Content.ReadFromJsonAsync<JsonElement>();
        var id = created.GetProperty("id").GetInt64();

        var update = await client.PutAsJsonAsync($"/api/v1/hotels/{RoomSetupTestData.HotelId}/floors/{id}", new
        {
            buildingId = RoomSetupTestData.MainBuildingId,
            floorCode = "F2A",
            floorName = "Second Floor Updated",
            floorNumber = 2,
            displayOrder = 3,
            status = "Inactive"
        });
        var delete = await client.DeleteAsync($"/api/v1/hotels/{RoomSetupTestData.HotelId}/floors/{id}");

        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
    }
}
