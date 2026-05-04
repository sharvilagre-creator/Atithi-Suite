using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.Amenities;

public class RoomAmenityEndpointsTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public RoomAmenityEndpointsTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task GetRoomAmenities_ReturnsAssignmentsOrNotFound()
    {
        await _factory.ResetDatabaseAsync();
        var client = _factory.CreateClient();

        var ok = await client.GetAsync($"/api/v1/rooms/{AmenityTestData.RoomId}/amenities");
        var missing = await client.GetAsync($"/api/v1/rooms/{AmenityTestData.MissingRoomId}/amenities");

        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task PutRoomAmenities_WithDetailedAssignments_ReplacesAssignments()
    {
        await _factory.ResetDatabaseAsync();
        var client = _factory.CreateClient();

        var put = await client.PutAsJsonAsync($"/api/v1/rooms/{AmenityTestData.RoomId}/amenities", new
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
        var get = await client.GetAsync($"/api/v1/rooms/{AmenityTestData.RoomId}/amenities?page=1&size=20&search=tv");

        Assert.Equal(HttpStatusCode.NoContent, put.StatusCode);
        get.EnsureSuccessStatusCode();
        var payload = await get.Content.ReadFromJsonAsync<JsonElement>();
        var item = Assert.Single(payload.GetProperty("items").EnumerateArray());
        Assert.Equal("TV", item.GetProperty("amenityCode").GetString());
        Assert.Equal("Mounted smart TV", item.GetProperty("description").GetString());
    }

    [Theory]
    [InlineData(new[] { AmenityTestData.WifiAmenityId, AmenityTestData.WifiAmenityId })]
    [InlineData(new[] { 999 })]
    [InlineData(new[] { AmenityTestData.InactiveAmenityId })]
    [InlineData(new[] { AmenityTestData.PoolAmenityId })]
    public async Task PutRoomAmenities_WithInvalidAssignments_ReturnsBadRequest(int[] amenityIds)
    {
        await _factory.ResetDatabaseAsync();
        var client = _factory.CreateClient();

        var response = await client.PutAsJsonAsync($"/api/v1/rooms/{AmenityTestData.RoomId}/amenities", new
        {
            amenityIds
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
