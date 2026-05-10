using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AtithiSuite.API.Tests.TestSupport;
using AtithiSuite.Infrastructure.Data;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AtithiSuite.API.Tests.Hotels;

public class HotelOperationalSettingsEndpointsTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public HotelOperationalSettingsEndpointsTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task GetOperationalSettings_WithSearch_ReturnsMatchingRows()
    {
        await _factory.ResetDatabaseAsync(HotelOperationalSettingsTestData.SeedSetting);
        var client = _factory.CreateAuthorizedClient("Admin");

        var response = await client.GetAsync("/api/v1/property/hotel-operational-settings?search=Test&page=1&size=8");

        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, result.GetProperty("totalCount").GetInt32());
        var row = result.GetProperty("items")[0];
        Assert.Equal("Test Hotel", row.GetProperty("hotelName").GetString());
        Assert.Equal("14:00", row.GetProperty("defaultCheckInTime").GetString());
        Assert.True(row.GetProperty("sameDayBookingAllowed").GetBoolean());
    }

    [Fact]
    public async Task CreateOperationalSettings_WithDefaults_ReturnsCreatedRow()
    {
        await _factory.ResetDatabaseAsync();
        var client = _factory.CreateAuthorizedClient("Admin");

        var response = await client.PostAsJsonAsync("/api/v1/property/hotel-operational-settings", new
        {
            hotelId = AmenityTestData.HotelId,
            defaultCheckInTime = "14:00",
            defaultCheckoutTime = "11:00",
            minimumBookingNights = 1,
            sameDayBookingAllowed = true,
            autoRoomAssignment = true,
            overbookingAllowed = false,
            housekeepingRequiredBeforeCheckIn = true,
            defaultRoomStatusOnCheckout = "Dirty",
            status = "Active"
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(AmenityTestData.HotelId, created.GetProperty("hotelId").GetGuid());
        Assert.Equal("11:00", created.GetProperty("defaultCheckoutTime").GetString());
        Assert.Equal("Dirty", created.GetProperty("defaultRoomStatusOnCheckout").GetString());
    }

    [Fact]
    public async Task CreateOperationalSettings_WithDuplicateHotel_ReturnsConflict()
    {
        await _factory.ResetDatabaseAsync(HotelOperationalSettingsTestData.SeedSetting);
        var client = _factory.CreateAuthorizedClient("Admin");

        var response = await client.PostAsJsonAsync("/api/v1/property/hotel-operational-settings", new
        {
            hotelId = AmenityTestData.HotelId,
            defaultCheckInTime = "14:00",
            defaultCheckoutTime = "11:00",
            minimumBookingNights = 1,
            sameDayBookingAllowed = true,
            autoRoomAssignment = true,
            overbookingAllowed = false,
            housekeepingRequiredBeforeCheckIn = true,
            defaultRoomStatusOnCheckout = "Dirty",
            status = "Active"
        });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task CreateOperationalSettings_WithInvalidNights_ReturnsBadRequest()
    {
        await _factory.ResetDatabaseAsync();
        var client = _factory.CreateAuthorizedClient("Admin");

        var response = await client.PostAsJsonAsync("/api/v1/property/hotel-operational-settings", new
        {
            hotelId = AmenityTestData.HotelId,
            defaultCheckInTime = "14:00",
            defaultCheckoutTime = "11:00",
            minimumBookingNights = 0,
            sameDayBookingAllowed = true,
            autoRoomAssignment = true,
            overbookingAllowed = false,
            housekeepingRequiredBeforeCheckIn = true,
            defaultRoomStatusOnCheckout = "Dirty",
            status = "Active"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UpdateOperationalSettings_WithValidPayload_UpdatesRow()
    {
        await _factory.ResetDatabaseAsync(HotelOperationalSettingsTestData.SeedSetting);
        var client = _factory.CreateAuthorizedClient("Admin");

        var response = await client.PutAsJsonAsync($"/api/v1/property/hotel-operational-settings/{HotelOperationalSettingsTestData.SettingId}", new
        {
            hotelId = AmenityTestData.HotelId,
            defaultCheckInTime = "15:00",
            defaultCheckoutTime = "12:00",
            minimumBookingNights = 2,
            maximumBookingNights = 10,
            advanceBookingDays = 90,
            sameDayBookingAllowed = false,
            autoRoomAssignment = false,
            overbookingAllowed = true,
            housekeepingRequiredBeforeCheckIn = true,
            defaultRoomStatusOnCheckout = "Inspection",
            status = "Active"
        });

        response.EnsureSuccessStatusCode();
        var updated = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("15:00", updated.GetProperty("defaultCheckInTime").GetString());
        Assert.Equal(2, updated.GetProperty("minimumBookingNights").GetInt32());
        Assert.True(updated.GetProperty("overbookingAllowed").GetBoolean());
    }

    [Fact]
    public async Task DeleteOperationalSettings_InactivatesRow()
    {
        await _factory.ResetDatabaseAsync(HotelOperationalSettingsTestData.SeedSetting);
        var client = _factory.CreateAuthorizedClient("Admin");

        var response = await client.DeleteAsync($"/api/v1/property/hotel-operational-settings/{HotelOperationalSettingsTestData.SettingId}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var row = await context.HotelOperationalSettings.FindAsync(HotelOperationalSettingsTestData.SettingId);
        Assert.NotNull(row);
        Assert.Equal("Inactive", row!.Status);
    }
}
