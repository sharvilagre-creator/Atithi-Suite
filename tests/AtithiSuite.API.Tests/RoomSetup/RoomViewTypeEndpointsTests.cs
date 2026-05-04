using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.RoomSetup;

public class RoomViewTypeEndpointsTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public RoomViewTypeEndpointsTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task GetRoomViewTypes_ReturnsPagedMasters()
    {
        await _factory.ResetDatabaseAsync(RoomSetupTestData.SeedRoomSetup);
        var client = _factory.CreateAuthorizedClient();

        var response = await client.GetAsync("/api/v1/room-view-types?page=1&size=10&search=sea");

        response.EnsureSuccessStatusCode();
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains(payload.GetProperty("items").EnumerateArray(), x => x.GetProperty("viewTypeCode").GetString() == "SEA");
    }

    [Fact]
    public async Task CreateRoomViewType_WithValidPayload_NormalizesCode()
    {
        await _factory.ResetDatabaseAsync(RoomSetupTestData.SeedRoomSetup);
        var client = _factory.CreateAuthorizedClient();

        var response = await client.PostAsJsonAsync("/api/v1/room-view-types", new
        {
            viewTypeCode = "garden",
            viewTypeName = "Garden View",
            displayOrder = 2,
            status = "Active"
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("GARDEN", payload.GetProperty("viewTypeCode").GetString());
    }

    [Fact]
    public async Task CreateRoomViewType_WithDuplicateCode_ReturnsConflict()
    {
        await _factory.ResetDatabaseAsync(RoomSetupTestData.SeedRoomSetup);
        var client = _factory.CreateAuthorizedClient();

        var response = await client.PostAsJsonAsync("/api/v1/room-view-types", new
        {
            viewTypeCode = "SEA",
            viewTypeName = "Sea Duplicate"
        });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task UpdateAndDeleteRoomViewType_UpdatesThenSoftDeletes()
    {
        await _factory.ResetDatabaseAsync(RoomSetupTestData.SeedRoomSetup);
        var client = _factory.CreateAuthorizedClient();

        var update = await client.PutAsJsonAsync($"/api/v1/room-view-types/{RoomSetupTestData.SeaViewTypeId}", new
        {
            viewTypeCode = "lagoon",
            viewTypeName = "Lagoon View",
            displayOrder = 4,
            status = "Inactive"
        });
        var delete = await client.DeleteAsync($"/api/v1/room-view-types/{RoomSetupTestData.SeaViewTypeId}");
        var list = await client.GetAsync("/api/v1/room-view-types?page=1&size=10&search=lagoon");

        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        var payload = await list.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Empty(payload.GetProperty("items").EnumerateArray());
    }
}
