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
        var deluxe = payload.GetProperty("items").EnumerateArray().Single(x => x.GetProperty("roomTypeCode").GetString() == "DLX");
        Assert.Equal(2, deluxe.GetProperty("maxAdults").GetInt32());
        Assert.Equal(1, deluxe.GetProperty("maxChildren").GetInt32());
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
            maxAdults = 3,
            maxChildren = 2,
            baseRate = 4500,
            displayOrder = 5,
            status = "Active"
        });
        var created = await create.Content.ReadFromJsonAsync<JsonElement>();
        var id = created.GetProperty("roomTypeId").GetGuid();
        Assert.Equal(3, created.GetProperty("maxAdults").GetInt32());
        Assert.Equal(2, created.GetProperty("maxChildren").GetInt32());

        var update = await client.PutAsJsonAsync($"/api/v1/hotels/{RoomSetupTestData.HotelId}/room-types/{id}", new
        {
            roomTypeCode = "suite-plus",
            roomTypeName = "Suite Plus",
            baseOccupancy = 2,
            maxOccupancy = 5,
            maxAdults = 4,
            maxChildren = 2,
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
