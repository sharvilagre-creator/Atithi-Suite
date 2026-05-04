using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.Amenities;

public class RoomTypeAmenityEndpointsTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public RoomTypeAmenityEndpointsTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task GetRoomTypeAmenities_ReturnsAssignmentsOrNotFound()
    {
        await _factory.ResetDatabaseAsync();
        var client = _factory.CreateClient();

        var ok = await client.GetAsync($"/api/v1/room-types/{AmenityTestData.RoomTypeId}/amenities");
        var missing = await client.GetAsync($"/api/v1/room-types/{AmenityTestData.MissingRoomTypeId}/amenities");

        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task PutRoomTypeAmenities_WithAmenityIds_ReplacesAssignments()
    {
        await _factory.ResetDatabaseAsync();
        var client = _factory.CreateClient();

        var put = await client.PutAsJsonAsync($"/api/v1/room-types/{AmenityTestData.RoomTypeId}/amenities", new
        {
            amenityIds = new[] { AmenityTestData.WifiAmenityId, AmenityTestData.TvAmenityId }
        });
        var get = await client.GetAsync($"/api/v1/room-types/{AmenityTestData.RoomTypeId}/amenities");

        Assert.Equal(HttpStatusCode.NoContent, put.StatusCode);
        get.EnsureSuccessStatusCode();
        var amenities = await get.Content.ReadFromJsonAsync<List<JsonElement>>();
        Assert.Equal(2, amenities!.Count);
        Assert.Contains(amenities, x => x.GetProperty("amenityCode").GetString() == "WIFI");
        Assert.Contains(amenities, x => x.GetProperty("amenityCode").GetString() == "TV");
    }

    [Fact]
    public async Task PutRoomTypeAmenities_WithDetailedAssignments_PersistsMetadata()
    {
        await _factory.ResetDatabaseAsync();
        var client = _factory.CreateClient();

        var put = await client.PutAsJsonAsync($"/api/v1/room-types/{AmenityTestData.RoomTypeId}/amenities", new
        {
            amenities = new[]
            {
                new
                {
                    amenityId = AmenityTestData.TvAmenityId,
                    isAvailable = true,
                    isFree = false,
                    chargeAmount = 125,
                    description = "Premium entertainment package",
                    displayOrder = 3,
                    status = "Active"
                }
            }
        });
        var get = await client.GetAsync($"/api/v1/room-types/{AmenityTestData.RoomTypeId}/amenities");

        Assert.Equal(HttpStatusCode.NoContent, put.StatusCode);
        var amenities = await get.Content.ReadFromJsonAsync<List<JsonElement>>();
        var tv = Assert.Single(amenities!);
        Assert.False(tv.GetProperty("isFree").GetBoolean());
        Assert.Equal(125m, tv.GetProperty("chargeAmount").GetDecimal());
        Assert.Equal("Premium entertainment package", tv.GetProperty("description").GetString());
        Assert.Equal(3, tv.GetProperty("displayOrder").GetInt32());
    }

    [Theory]
    [InlineData(new[] { AmenityTestData.WifiAmenityId, AmenityTestData.WifiAmenityId })]
    [InlineData(new[] { 999 })]
    [InlineData(new[] { AmenityTestData.InactiveAmenityId })]
    [InlineData(new[] { AmenityTestData.PoolAmenityId })]
    public async Task PutRoomTypeAmenities_WithInvalidAssignments_ReturnsBadRequest(int[] amenityIds)
    {
        await _factory.ResetDatabaseAsync();
        var client = _factory.CreateClient();

        var response = await client.PutAsJsonAsync($"/api/v1/room-types/{AmenityTestData.RoomTypeId}/amenities", new
        {
            amenityIds
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
