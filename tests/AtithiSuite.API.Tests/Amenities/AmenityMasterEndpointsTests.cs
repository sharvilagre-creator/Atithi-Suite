using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AtithiSuite.API.Tests.TestSupport;
using AtithiSuite.Core.Entities;
using AtithiSuite.Infrastructure.Data;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AtithiSuite.API.Tests.Amenities;

public class AmenityMasterEndpointsTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public AmenityMasterEndpointsTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task GetAmenities_WithCategoryAndLevelFilters_ReturnsCompatibleAmenities()
    {
        await _factory.ResetDatabaseAsync();
        var client = _factory.CreateClient();

        var response = await client.GetAsync($"/api/v1/amenities?categoryId={AmenityTestData.RoomCategoryId}&level=RoomType");

        response.EnsureSuccessStatusCode();
        var amenities = await response.Content.ReadFromJsonAsync<List<JsonElement>>();

        Assert.NotNull(amenities);
        Assert.Contains(amenities!, x => x.GetProperty("amenityCode").GetString() == "TV");
        Assert.DoesNotContain(amenities!, x => x.GetProperty("amenityCode").GetString() == "POOL");
    }

    [Fact]
    public async Task CreateAmenity_WithValidPayload_ReturnsCreatedAmenity()
    {
        await _factory.ResetDatabaseAsync();
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/v1/amenities", new
        {
            amenityCode = "spa",
            name = "Spa",
            amenityCategoryId = AmenityTestData.WellnessCategoryId,
            amenityLevel = "Hotel",
            icon = "fa-spa",
            description = "Paid spa services",
            isChargeable = true,
            defaultChargeAmount = 1500,
            displayOrder = 7,
            status = "Active"
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var amenity = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("SPA", amenity.GetProperty("amenityCode").GetString());
        Assert.Equal("Hotel", amenity.GetProperty("amenityLevel").GetString());
    }

    [Fact]
    public async Task CreateAmenity_WithInactiveCategory_ReturnsBadRequest()
    {
        await _factory.ResetDatabaseAsync();
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/v1/amenities", new
        {
            amenityCode = "BAD_CATEGORY",
            name = "Bad Category",
            amenityCategoryId = AmenityTestData.InactiveCategoryId,
            amenityLevel = "Both"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateAmenity_WithInvalidLevel_ReturnsBadRequest()
    {
        await _factory.ResetDatabaseAsync();
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/v1/amenities", new
        {
            amenityCode = "BAD_LEVEL",
            name = "Bad Level",
            amenityLevel = "Room"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateAmenity_WithDuplicateCode_ReturnsConflict()
    {
        await _factory.ResetDatabaseAsync();
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/v1/amenities", new
        {
            amenityCode = "WIFI",
            name = "Duplicate Wi-Fi",
            amenityLevel = "Both"
        });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task UpdateAmenity_ThenDeleteAmenity_UpdatesAndSoftDeletesRelatedAssignments()
    {
        await _factory.ResetDatabaseAsync(context =>
        {
            context.HotelAmenities.Add(new HotelAmenity
            {
                Id = Guid.NewGuid(),
                HotelId = AmenityTestData.HotelId,
                AmenityId = AmenityTestData.WifiAmenityId,
                Status = "Active",
                CreatedOnUtc = DateTime.UtcNow
            });
            context.RoomTypeAmenities.Add(new RoomTypeAmenity
            {
                Id = Guid.NewGuid(),
                RoomTypeId = AmenityTestData.RoomTypeId,
                AmenityId = AmenityTestData.WifiAmenityId,
                Status = "Active",
                CreatedOnUtc = DateTime.UtcNow
            });
        });
        var client = _factory.CreateClient();

        var update = await client.PutAsJsonAsync($"/api/v1/amenities/{AmenityTestData.WifiAmenityId}", new
        {
            name = "Premium Wi-Fi",
            isChargeable = true,
            defaultChargeAmount = 199
        });
        var delete = await client.DeleteAsync($"/api/v1/amenities/{AmenityTestData.WifiAmenityId}");

        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);

        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var amenity = await context.Amenities.FindAsync(AmenityTestData.WifiAmenityId);

        Assert.NotNull(amenity);
        Assert.True(amenity!.IsDeleted);
        Assert.All(context.HotelAmenities.Where(x => x.AmenityId == AmenityTestData.WifiAmenityId), x => Assert.True(x.IsDeleted));
        Assert.All(context.RoomTypeAmenities.Where(x => x.AmenityId == AmenityTestData.WifiAmenityId), x => Assert.True(x.IsDeleted));
    }
}
