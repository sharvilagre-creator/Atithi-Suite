using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.RoomSetup;

public class RoomAmenityMappingEndpointsTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public RoomAmenityMappingEndpointsTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task RoomAmenityMapping_ReplacesRoomSpecificAssignmentsWithoutChangingRoomTypeDefaults()
    {
        await _factory.ResetDatabaseAsync(RoomSetupTestData.SeedRoomSetup);
        var client = _factory.CreateAuthorizedClient();

        var roomTypeBefore = await client.GetAsync($"/api/v1/room-types/{RoomSetupTestData.RoomTypeId}/amenities?page=1&size=20");
        roomTypeBefore.EnsureSuccessStatusCode();
        var beforeCount = (await roomTypeBefore.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("totalCount").GetInt32();

        var put = await client.PutAsJsonAsync($"/api/v1/rooms/{RoomSetupTestData.RoomId}/amenities", new
        {
            amenities = new[]
            {
                new
                {
                    amenityId = AmenityTestData.TvAmenityId,
                    isAvailable = true,
                    isFree = true,
                    description = "Mounted smart TV",
                    status = "Active"
                }
            }
        });

        Assert.Equal(HttpStatusCode.NoContent, put.StatusCode);

        var roomAmenities = await client.GetAsync($"/api/v1/rooms/{RoomSetupTestData.RoomId}/amenities?page=1&size=20&search=tv");
        roomAmenities.EnsureSuccessStatusCode();
        var payload = await roomAmenities.Content.ReadFromJsonAsync<JsonElement>();
        var item = Assert.Single(payload.GetProperty("items").EnumerateArray());
        Assert.Equal("TV", item.GetProperty("amenityCode").GetString());
        Assert.Equal("Mounted smart TV", item.GetProperty("description").GetString());

        var roomTypeAfter = await client.GetAsync($"/api/v1/room-types/{RoomSetupTestData.RoomTypeId}/amenities?page=1&size=20");
        roomTypeAfter.EnsureSuccessStatusCode();
        var afterCount = (await roomTypeAfter.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("totalCount").GetInt32();
        Assert.Equal(beforeCount, afterCount);
    }

    [Theory]
    [InlineData(new[] { AmenityTestData.WifiAmenityId, AmenityTestData.WifiAmenityId })]
    [InlineData(new[] { 999 })]
    [InlineData(new[] { AmenityTestData.InactiveAmenityId })]
    [InlineData(new[] { AmenityTestData.PoolAmenityId })]
    public async Task RoomAmenityMapping_WithInvalidAssignments_ReturnsBadRequest(int[] amenityIds)
    {
        await _factory.ResetDatabaseAsync(RoomSetupTestData.SeedRoomSetup);
        var client = _factory.CreateAuthorizedClient();

        var response = await client.PutAsJsonAsync($"/api/v1/rooms/{RoomSetupTestData.RoomId}/amenities", new
        {
            amenityIds
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
