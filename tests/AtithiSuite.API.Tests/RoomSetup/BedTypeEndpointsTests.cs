using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.RoomSetup;

public class BedTypeEndpointsTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public BedTypeEndpointsTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task GetBedTypes_ReturnsPagedActiveMasters()
    {
        await _factory.ResetDatabaseAsync(RoomSetupTestData.SeedRoomSetup);
        var client = _factory.CreateAuthorizedClient();

        var response = await client.GetAsync("/api/v1/bed-types?page=1&size=10&search=king");

        response.EnsureSuccessStatusCode();
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains(payload.GetProperty("items").EnumerateArray(), x => x.GetProperty("bedTypeCode").GetString() == "KING");
    }

    [Fact]
    public async Task CreateBedType_WithValidPayload_NormalizesCode()
    {
        await _factory.ResetDatabaseAsync(RoomSetupTestData.SeedRoomSetup);
        var client = _factory.CreateAuthorizedClient();

        var response = await client.PostAsJsonAsync("/api/v1/bed-types", new
        {
            bedTypeCode = "queen",
            bedTypeName = "Queen",
            displayOrder = 2,
            status = "Active"
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("QUEEN", payload.GetProperty("bedTypeCode").GetString());
    }

    [Fact]
    public async Task CreateBedType_WithDuplicateCode_ReturnsConflict()
    {
        await _factory.ResetDatabaseAsync(RoomSetupTestData.SeedRoomSetup);
        var client = _factory.CreateAuthorizedClient();

        var response = await client.PostAsJsonAsync("/api/v1/bed-types", new
        {
            bedTypeCode = "king",
            bedTypeName = "King Duplicate"
        });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task UpdateAndDeleteBedType_UpdatesThenSoftDeletes()
    {
        await _factory.ResetDatabaseAsync(RoomSetupTestData.SeedRoomSetup);
        var client = _factory.CreateAuthorizedClient();

        var update = await client.PutAsJsonAsync($"/api/v1/bed-types/{RoomSetupTestData.KingBedTypeId}", new
        {
            bedTypeCode = "king-plus",
            bedTypeName = "King Plus",
            displayOrder = 5,
            status = "Inactive"
        });
        var delete = await client.DeleteAsync($"/api/v1/bed-types/{RoomSetupTestData.KingBedTypeId}");
        var list = await client.GetAsync("/api/v1/bed-types?page=1&size=10&search=king-plus");

        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        var payload = await list.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Empty(payload.GetProperty("items").EnumerateArray());
    }
}
