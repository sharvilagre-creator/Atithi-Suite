using System.Net.Http.Json;
using System.Text.Json;
using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.Amenities;

public class AmenityListQueryEndpointsTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public AmenityListQueryEndpointsTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task GetAmenityCategories_WithListQuery_ReturnsPagedResults()
    {
        await _factory.ResetDatabaseAsync();
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/v1/amenity-categories?page=1&size=2&sort=categoryName:desc&search=internet");

        response.EnsureSuccessStatusCode();
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(1, payload.GetProperty("page").GetInt32());
        Assert.Equal(2, payload.GetProperty("size").GetInt32());
        Assert.True(payload.GetProperty("totalCount").GetInt32() >= 1);
        Assert.Contains(payload.GetProperty("items").EnumerateArray(), x => x.GetProperty("categoryCode").GetString() == "INTERNET");
    }

    [Fact]
    public async Task GetAmenities_WithListQuery_ReturnsPagedResults()
    {
        await _factory.ResetDatabaseAsync();
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/v1/amenities?page=1&size=2&sort=name:asc&search=wifi");

        response.EnsureSuccessStatusCode();
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(1, payload.GetProperty("page").GetInt32());
        Assert.Equal(2, payload.GetProperty("size").GetInt32());
        Assert.Contains(payload.GetProperty("items").EnumerateArray(), x => x.GetProperty("amenityCode").GetString() == "WIFI");
    }
}
