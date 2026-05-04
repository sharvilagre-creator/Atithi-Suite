using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.Amenities;

public class HotelAmenityEndpointsTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public HotelAmenityEndpointsTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task GetHotelAmenities_ReturnsAssignmentsOrNotFound()
    {
        await _factory.ResetDatabaseAsync();
        var client = _factory.CreateClient();

        var ok = await client.GetAsync($"/api/v1/hotels/{AmenityTestData.HotelId}/amenities");
        var missing = await client.GetAsync($"/api/v1/hotels/{AmenityTestData.MissingHotelId}/amenities");

        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task PutHotelAmenities_WithAmenityIds_ReplacesAssignments()
    {
        await _factory.ResetDatabaseAsync();
        var client = _factory.CreateClient();

        var put = await client.PutAsJsonAsync($"/api/v1/hotels/{AmenityTestData.HotelId}/amenities", new
        {
            amenityIds = new[] { AmenityTestData.WifiAmenityId, AmenityTestData.PoolAmenityId }
        });
        var get = await client.GetAsync($"/api/v1/hotels/{AmenityTestData.HotelId}/amenities");

        Assert.Equal(HttpStatusCode.NoContent, put.StatusCode);
        get.EnsureSuccessStatusCode();
        var amenities = await get.Content.ReadFromJsonAsync<List<JsonElement>>();
        Assert.Equal(2, amenities!.Count);
        Assert.Contains(amenities, x => x.GetProperty("amenityCode").GetString() == "WIFI");
        Assert.Contains(amenities, x => x.GetProperty("amenityCode").GetString() == "POOL");
    }

    [Fact]
    public async Task PutHotelAmenities_WithDetailedAssignments_PersistsMetadata()
    {
        await _factory.ResetDatabaseAsync();
        var client = _factory.CreateClient();

        var put = await client.PutAsJsonAsync($"/api/v1/hotels/{AmenityTestData.HotelId}/amenities", new
        {
            amenities = new[]
            {
                new
                {
                    amenityId = AmenityTestData.PoolAmenityId,
                    isAvailable = true,
                    isFree = false,
                    chargeAmount = 750,
                    description = "Pool access pass",
                    displayOrder = 4,
                    status = "Active"
                }
            }
        });
        var get = await client.GetAsync($"/api/v1/hotels/{AmenityTestData.HotelId}/amenities");

        Assert.Equal(HttpStatusCode.NoContent, put.StatusCode);
        var amenities = await get.Content.ReadFromJsonAsync<List<JsonElement>>();
        var pool = Assert.Single(amenities!);
        Assert.False(pool.GetProperty("isFree").GetBoolean());
        Assert.Equal(750m, pool.GetProperty("chargeAmount").GetDecimal());
        Assert.Equal("Pool access pass", pool.GetProperty("description").GetString());
        Assert.Equal(4, pool.GetProperty("displayOrder").GetInt32());
    }

    [Theory]
    [InlineData(new[] { AmenityTestData.WifiAmenityId, AmenityTestData.WifiAmenityId })]
    [InlineData(new[] { 999 })]
    [InlineData(new[] { AmenityTestData.InactiveAmenityId })]
    [InlineData(new[] { AmenityTestData.TvAmenityId })]
    public async Task PutHotelAmenities_WithInvalidAssignments_ReturnsBadRequest(int[] amenityIds)
    {
        await _factory.ResetDatabaseAsync();
        var client = _factory.CreateClient();

        var response = await client.PutAsJsonAsync($"/api/v1/hotels/{AmenityTestData.HotelId}/amenities", new
        {
            amenityIds
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
