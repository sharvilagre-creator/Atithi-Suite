using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AtithiSuite.API.Tests.TestSupport;
using AtithiSuite.Core.Entities;
using AtithiSuite.Infrastructure.Data;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AtithiSuite.API.Tests.Hotels;

public class HotelBookingPolicySettingsEndpointsTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public HotelBookingPolicySettingsEndpointsTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task GetBookingPolicySettings_WithSearch_ReturnsMatchingRows()
    {
        await _factory.ResetDatabaseAsync(HotelBookingPolicySettingsTestData.SeedSetting);
        var client = _factory.CreateAuthorizedClient("Admin");

        var response = await client.GetAsync("/api/v1/property/hotel-booking-policy-settings?search=Test&page=1&size=8");

        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, result.GetProperty("totalCount").GetInt32());
        var row = result.GetProperty("items")[0];
        Assert.Equal("Test Hotel", row.GetProperty("hotelName").GetString());
        Assert.True(row.GetProperty("idProofRequired").GetBoolean());
        Assert.Equal("Both", row.GetProperty("idProofRequiredAt").GetString());
        Assert.Equal("Flexible 24 Hours", row.GetProperty("defaultCancellationPolicyName").GetString());
    }

    [Fact]
    public async Task CreateBookingPolicySettings_WithValidPayload_ReturnsCreatedRow()
    {
        await _factory.ResetDatabaseAsync(HotelBookingPolicySettingsTestData.SeedPolicies);
        var client = _factory.CreateAuthorizedClient("Admin");

        var response = await client.PostAsJsonAsync("/api/v1/property/hotel-booking-policy-settings", new
        {
            hotelId = AmenityTestData.HotelId,
            idProofRequired = true,
            idProofRequiredAt = "CheckIn",
            minimumGuestAge = 18,
            childrenAllowed = true,
            childAgeLimit = 12,
            petsAllowed = false,
            smokingAllowed = false,
            unmarriedCouplesAllowed = true,
            localIdAllowed = true,
            defaultCancellationPolicyId = HotelBookingPolicySettingsTestData.CancellationPolicyId,
            defaultNoShowPolicyId = HotelBookingPolicySettingsTestData.NoShowPolicyId,
            termsAndConditions = "Standard terms",
            privacyPolicyText = "Privacy text",
            status = "Active"
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(AmenityTestData.HotelId, created.GetProperty("hotelId").GetGuid());
        Assert.Equal(18, created.GetProperty("minimumGuestAge").GetInt32());
        Assert.Equal("One Night No-show", created.GetProperty("defaultNoShowPolicyName").GetString());
    }

    [Fact]
    public async Task CreateBookingPolicySettings_WithDuplicateHotel_ReturnsConflict()
    {
        await _factory.ResetDatabaseAsync(HotelBookingPolicySettingsTestData.SeedSetting);
        var client = _factory.CreateAuthorizedClient("Admin");

        var response = await client.PostAsJsonAsync("/api/v1/property/hotel-booking-policy-settings", new
        {
            hotelId = AmenityTestData.HotelId,
            idProofRequired = true,
            idProofRequiredAt = "Booking",
            minimumGuestAge = 21,
            childrenAllowed = false,
            petsAllowed = false,
            smokingAllowed = false,
            unmarriedCouplesAllowed = false,
            localIdAllowed = true,
            status = "Active"
        });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task CreateBookingPolicySettings_WithInvalidIdProofAt_ReturnsBadRequest()
    {
        await _factory.ResetDatabaseAsync();
        var client = _factory.CreateAuthorizedClient("Admin");

        var response = await client.PostAsJsonAsync("/api/v1/property/hotel-booking-policy-settings", new
        {
            hotelId = AmenityTestData.HotelId,
            idProofRequired = true,
            idProofRequiredAt = "Arrival",
            minimumGuestAge = 18,
            childrenAllowed = true,
            childAgeLimit = 12,
            petsAllowed = false,
            smokingAllowed = false,
            unmarriedCouplesAllowed = true,
            localIdAllowed = true,
            status = "Active"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateBookingPolicySettings_WithInactivePolicy_ReturnsConflict()
    {
        await _factory.ResetDatabaseAsync(context =>
        {
            HotelBookingPolicySettingsTestData.SeedPolicies(context);
            context.CancellationPolicies.Add(new CancellationPolicy
            {
                Id = 103,
                PolicyCode = "OLD",
                PolicyName = "Inactive Old Policy",
                FreeCancellationBeforeHours = 0,
                Status = "Inactive"
            });
        });
        var client = _factory.CreateAuthorizedClient("Admin");

        var response = await client.PostAsJsonAsync("/api/v1/property/hotel-booking-policy-settings", new
        {
            hotelId = AmenityTestData.HotelId,
            idProofRequired = true,
            idProofRequiredAt = "CheckIn",
            minimumGuestAge = 18,
            childrenAllowed = true,
            childAgeLimit = 12,
            petsAllowed = false,
            smokingAllowed = false,
            unmarriedCouplesAllowed = true,
            localIdAllowed = true,
            defaultCancellationPolicyId = 103,
            status = "Active"
        });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task CreateBookingPolicySettings_WithInvalidAge_ReturnsBadRequest()
    {
        await _factory.ResetDatabaseAsync();
        var client = _factory.CreateAuthorizedClient("Admin");

        var response = await client.PostAsJsonAsync("/api/v1/property/hotel-booking-policy-settings", new
        {
            hotelId = AmenityTestData.HotelId,
            idProofRequired = true,
            idProofRequiredAt = "CheckIn",
            minimumGuestAge = -1,
            childrenAllowed = true,
            childAgeLimit = 12,
            petsAllowed = false,
            smokingAllowed = false,
            unmarriedCouplesAllowed = true,
            localIdAllowed = true,
            status = "Active"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateBookingPolicySettings_ForOutOfScopeOwnerHotel_ReturnsNotFound()
    {
        var otherOwnerId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbd");
        var otherHotelId = Guid.Parse("66666666-6666-6666-6666-666666666666");
        await _factory.ResetDatabaseAsync(context =>
        {
            context.Users.Add(new User
            {
                UserId = otherOwnerId,
                FirstName = "Other",
                LastName = "Owner",
                Email = "other-owner@example.test",
                PasswordHash = "not-used",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            });
            context.Hotels.Add(new Hotel
            {
                HotelId = otherHotelId,
                OwnerId = otherOwnerId,
                HotelCode = "HTL-OTHER",
                Name = "Other Hotel",
                Status = "Active",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            });
        });
        var client = _factory.CreateAuthorizedClient("Owner");

        var response = await client.PostAsJsonAsync("/api/v1/property/hotel-booking-policy-settings", new
        {
            hotelId = otherHotelId,
            idProofRequired = true,
            idProofRequiredAt = "CheckIn",
            minimumGuestAge = 18,
            childrenAllowed = true,
            childAgeLimit = 12,
            petsAllowed = false,
            smokingAllowed = false,
            unmarriedCouplesAllowed = true,
            localIdAllowed = true,
            status = "Active"
        });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task UpdateBookingPolicySettings_WithValidPayload_UpdatesRow()
    {
        await _factory.ResetDatabaseAsync(HotelBookingPolicySettingsTestData.SeedSetting);
        var client = _factory.CreateAuthorizedClient("Admin");

        var response = await client.PutAsJsonAsync($"/api/v1/property/hotel-booking-policy-settings/{HotelBookingPolicySettingsTestData.SettingId}", new
        {
            hotelId = AmenityTestData.HotelId,
            idProofRequired = false,
            idProofRequiredAt = "Booking",
            minimumGuestAge = 21,
            childrenAllowed = false,
            petsAllowed = true,
            smokingAllowed = false,
            unmarriedCouplesAllowed = false,
            localIdAllowed = false,
            defaultCancellationPolicyId = HotelBookingPolicySettingsTestData.CancellationPolicyId,
            defaultNoShowPolicyId = HotelBookingPolicySettingsTestData.NoShowPolicyId,
            termsAndConditions = "Updated terms",
            privacyPolicyText = "Updated privacy",
            status = "Active"
        });

        response.EnsureSuccessStatusCode();
        var updated = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(updated.GetProperty("idProofRequired").GetBoolean());
        Assert.Equal(21, updated.GetProperty("minimumGuestAge").GetInt32());
        Assert.True(updated.GetProperty("petsAllowed").GetBoolean());
    }

    [Fact]
    public async Task DeleteBookingPolicySettings_InactivatesRow()
    {
        await _factory.ResetDatabaseAsync(HotelBookingPolicySettingsTestData.SeedSetting);
        var client = _factory.CreateAuthorizedClient("Admin");

        var response = await client.DeleteAsync($"/api/v1/property/hotel-booking-policy-settings/{HotelBookingPolicySettingsTestData.SettingId}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var row = await context.HotelBookingPolicySettings.FindAsync(HotelBookingPolicySettingsTestData.SettingId);
        Assert.NotNull(row);
        Assert.Equal("Inactive", row!.Status);
    }
}
