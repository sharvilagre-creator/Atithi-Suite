using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.Amenities;

public class AmenityCategoryEndpointsTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public AmenityCategoryEndpointsTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task GetAmenityCategories_ReturnsNonDeletedCategoriesInDisplayOrder()
    {
        await _factory.ResetDatabaseAsync();
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/v1/amenity-categories");

        response.EnsureSuccessStatusCode();
        var categories = await response.Content.ReadFromJsonAsync<List<JsonElement>>();

        Assert.NotNull(categories);
        Assert.Equal("INTERNET", categories![0].GetProperty("categoryCode").GetString());
        Assert.Contains(categories, x => x.GetProperty("categoryCode").GetString() == "WELLNESS");
    }

    [Fact]
    public async Task CreateAmenityCategory_WithValidPayload_ReturnsCreatedCategory()
    {
        await _factory.ResetDatabaseAsync();
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/v1/amenity-categories", new
        {
            categoryCode = "parking",
            categoryName = "Parking",
            description = "Parking and vehicle services",
            displayOrder = 9,
            status = "Active"
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var category = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("PARKING", category.GetProperty("categoryCode").GetString());
        Assert.Equal("Parking", category.GetProperty("categoryName").GetString());
    }

    [Fact]
    public async Task CreateAmenityCategory_WithMissingName_ReturnsBadRequest()
    {
        await _factory.ResetDatabaseAsync();
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/v1/amenity-categories", new
        {
            categoryCode = "PARKING",
            categoryName = ""
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateAmenityCategory_WithDuplicateCode_ReturnsConflict()
    {
        await _factory.ResetDatabaseAsync();
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/v1/amenity-categories", new
        {
            categoryCode = "INTERNET",
            categoryName = "Internet Duplicate"
        });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task UpdateAmenityCategory_WithValidPayload_ReturnsNoContent()
    {
        await _factory.ResetDatabaseAsync();
        var client = _factory.CreateClient();

        var response = await client.PutAsJsonAsync($"/api/v1/amenity-categories/{AmenityTestData.InternetCategoryId}", new
        {
            categoryCode = "WEB",
            categoryName = "Web Access",
            description = "Updated connectivity category",
            displayOrder = 8,
            status = "Inactive"
        });
        var get = await client.GetAsync("/api/v1/amenity-categories?search=web&page=1&size=10");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        get.EnsureSuccessStatusCode();
        var payload = await get.Content.ReadFromJsonAsync<JsonElement>();
        var category = Assert.Single(payload.GetProperty("items").EnumerateArray());
        Assert.Equal("WEB", category.GetProperty("categoryCode").GetString());
        Assert.Equal("Inactive", category.GetProperty("status").GetString());
    }
}
