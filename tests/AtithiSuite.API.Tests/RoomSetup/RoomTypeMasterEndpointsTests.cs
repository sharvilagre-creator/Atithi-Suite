using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.RoomSetup;

public class RoomTypeMasterEndpointsTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public RoomTypeMasterEndpointsTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task GetRoomTypes_ReturnsSelectedHotelRoomTypes()
    {
        await _factory.ResetDatabaseAsync(RoomSetupTestData.SeedRoomSetup);
        var client = _factory.CreateAuthorizedClient();

        var response = await client.GetAsync($"/api/v1/hotels/{RoomSetupTestData.HotelId}/room-types?page=1&size=10&search=deluxe");

        response.EnsureSuccessStatusCode();
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains(payload.GetProperty("items").EnumerateArray(), x => x.GetProperty("roomTypeCode").GetString() == "DLX");
    }

    [Fact]
    public async Task CreateRoomType_WithDuplicateCodeInSameHotel_ReturnsConflict()
    {
        await _factory.ResetDatabaseAsync(RoomSetupTestData.SeedRoomSetup);
        var client = _factory.CreateAuthorizedClient();

        var response = await client.PostAsJsonAsync($"/api/v1/hotels/{RoomSetupTestData.HotelId}/room-types", new
        {
            roomTypeCode = "dlx",
            roomTypeName = "Duplicate Deluxe",
            baseOccupancy = 1,
            maxOccupancy = 2
        });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task CreateUpdateDeleteRoomType_UsesHotelScopedMaster()
    {
        await _factory.ResetDatabaseAsync(RoomSetupTestData.SeedRoomSetup);
        var client = _factory.CreateAuthorizedClient();

        var create = await client.PostAsJsonAsync($"/api/v1/hotels/{RoomSetupTestData.HotelId}/room-types", new
        {
            roomTypeCode = "suite",
            roomTypeName = "Suite",
            baseOccupancy = 2,
            maxOccupancy = 4,
            baseRate = 4500,
            displayOrder = 5,
            status = "Active"
        });
        var created = await create.Content.ReadFromJsonAsync<JsonElement>();
        var id = created.GetProperty("roomTypeId").GetGuid();

        var update = await client.PutAsJsonAsync($"/api/v1/hotels/{RoomSetupTestData.HotelId}/room-types/{id}", new
        {
            roomTypeCode = "suite-plus",
            roomTypeName = "Suite Plus",
            baseOccupancy = 2,
            maxOccupancy = 5,
            baseRate = 5000,
            displayOrder = 6,
            status = "Inactive"
        });
        var delete = await client.DeleteAsync($"/api/v1/hotels/{RoomSetupTestData.HotelId}/room-types/{id}");

        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
    }
}
