using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AtithiSuite.API.Auth;
using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.Availability;

public class AvailabilitySearchEndpointsTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public AvailabilitySearchEndpointsTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Search_ReturnsBookableOption_WhenEveryStayedNightHasInventoryAndRate()
    {
        await _factory.ResetDatabaseAsync(AvailabilitySearchTestData.SeedAvailableStay);
        var client = OperationalAvailabilityClient();

        var response = await client.PostAsJsonAsync("/api/v1/availability/search", ValidRequest());
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        var item = payload.GetProperty("items").EnumerateArray().Single();

        response.EnsureSuccessStatusCode();
        Assert.Equal(3, payload.GetProperty("nights").GetInt32());
        Assert.Equal("Deluxe Room", item.GetProperty("roomTypeName").GetString());
        Assert.Equal(4, item.GetProperty("availableRooms").GetInt32());
    }

    [Fact]
    public async Task Search_ExcludesOption_WhenInventoryStopSellFallsInsideStayedNights()
    {
        await _factory.ResetDatabaseAsync(context =>
        {
            AvailabilitySearchTestData.SeedAvailableStay(context);
            var stopped = context.RoomInventories.Local.First(x => x.InventoryDate == AvailabilitySearchTestData.CheckIn.AddDays(1));
            stopped.StopSell = true;
        });
        var client = OperationalAvailabilityClient();

        var response = await client.PostAsJsonAsync("/api/v1/availability/search", ValidRequest());
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();

        response.EnsureSuccessStatusCode();
        Assert.Empty(payload.GetProperty("items").EnumerateArray());
    }

    [Fact]
    public async Task Search_ExcludesOption_WhenRateStopSellFallsInsideStayedNights()
    {
        await _factory.ResetDatabaseAsync(context =>
        {
            AvailabilitySearchTestData.SeedAvailableStay(context);
            var stopped = context.RoomRateCalendars.Local.First(x => x.RateDate == AvailabilitySearchTestData.CheckIn.AddDays(1));
            stopped.StopSell = true;
        });
        var client = OperationalAvailabilityClient();

        var response = await client.PostAsJsonAsync("/api/v1/availability/search", ValidRequest());
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();

        response.EnsureSuccessStatusCode();
        Assert.Empty(payload.GetProperty("items").EnumerateArray());
    }

    [Fact]
    public async Task Search_ExcludesOption_WhenInventoryRowIsMissingForStayedNight()
    {
        await _factory.ResetDatabaseAsync(context =>
        {
            AvailabilitySearchTestData.SeedAvailableStay(context);
            var missing = context.RoomInventories.Local.First(x => x.InventoryDate == AvailabilitySearchTestData.CheckIn.AddDays(1));
            context.RoomInventories.Remove(missing);
        });
        var client = OperationalAvailabilityClient();

        var response = await client.PostAsJsonAsync("/api/v1/availability/search", ValidRequest());
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();

        response.EnsureSuccessStatusCode();
        Assert.Empty(payload.GetProperty("items").EnumerateArray());
    }

    [Fact]
    public async Task Search_ExcludesOption_WhenRateRowIsMissingForStayedNight()
    {
        await _factory.ResetDatabaseAsync(context =>
        {
            AvailabilitySearchTestData.SeedAvailableStay(context);
            var missing = context.RoomRateCalendars.Local.First(x => x.RateDate == AvailabilitySearchTestData.CheckIn.AddDays(1));
            context.RoomRateCalendars.Remove(missing);
        });
        var client = OperationalAvailabilityClient();

        var response = await client.PostAsJsonAsync("/api/v1/availability/search", ValidRequest());
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();

        response.EnsureSuccessStatusCode();
        Assert.Empty(payload.GetProperty("items").EnumerateArray());
    }

    [Fact]
    public async Task Search_ExcludesOption_WhenAnyStayedNightHasInsufficientRooms()
    {
        await _factory.ResetDatabaseAsync(context =>
        {
            AvailabilitySearchTestData.SeedAvailableStay(context);
            var constrained = context.RoomInventories.Local.First(x => x.InventoryDate == AvailabilitySearchTestData.CheckIn.AddDays(1));
            constrained.TotalRooms = 2;
            constrained.BookedRooms = 2;
        });
        var client = OperationalAvailabilityClient();

        var response = await client.PostAsJsonAsync("/api/v1/availability/search", ValidRequest());
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();

        response.EnsureSuccessStatusCode();
        Assert.Empty(payload.GetProperty("items").EnumerateArray());
    }

    [Fact]
    public async Task Search_RejectsCheckoutBeforeCheckin()
    {
        await _factory.ResetDatabaseAsync(AvailabilitySearchTestData.SeedAvailableStay);
        var client = OperationalAvailabilityClient();

        var response = await client.PostAsJsonAsync("/api/v1/availability/search", ValidRequest(checkoutDate: "2026-06-01"));
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Checkout date must be after check-in date", payload.GetProperty("errors").GetProperty("checkoutDate")[0].GetString());
    }

    [Fact]
    public void Availability_search_sql_uses_room_type_inventory()
    {
        var sql = RepositorySourceAssertions.ReadSource("src", "AtithiSuite.Infrastructure", "Persistence", "Sql", "Availability", "availability-stored-procedures.sql");

        Assert.Contains("RoomInventories", sql, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Room" + "Availability", sql, StringComparison.OrdinalIgnoreCase);
    }

    private static object ValidRequest(string checkoutDate = "2026-06-04") => new
    {
        hotelId = AvailabilitySearchTestData.HotelId,
        checkInDate = "2026-06-01",
        checkoutDate,
        adults = 2,
        children = 1,
        rooms = 1
    };

    private HttpClient OperationalAvailabilityClient() =>
        _factory.CreateAuthorizedClient("Staff")
            .WithPermissions(ProductionPermissions.BookingView)
            .WithHotelAccess(AvailabilitySearchTestData.HotelId);
}
