using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AtithiSuite.API.Auth;
using AtithiSuite.API.Tests.TestSupport;
using AtithiSuite.Core.Entities;
using Xunit;

namespace AtithiSuite.API.Tests.RateInventory;

public sealed class RateInventoryHotelAccessScopeTests : IClassFixture<AtithiSuiteApiFactory>
{
    private static readonly Guid HotelAdminId = Guid.Parse("88888888-1111-4444-aaaa-111111111111");
    private static readonly Guid OtherHotelId = Guid.Parse("88888888-2222-4444-aaaa-222222222222");
    private static readonly Guid OtherRoomTypeId = Guid.Parse("88888888-3333-4444-aaaa-333333333333");
    private static readonly Guid AssignedRatePlanId = Guid.Parse("88888888-4444-4444-aaaa-444444444444");
    private static readonly Guid OtherRatePlanId = Guid.Parse("88888888-5555-4444-aaaa-555555555555");
    private static readonly Guid AssignedRoomRateCalendarId = Guid.Parse("88888888-6666-4444-aaaa-666666666666");
    private static readonly Guid OtherRoomRateCalendarId = Guid.Parse("88888888-7777-4444-aaaa-777777777777");
    private static readonly Guid AssignedRoomInventoryId = Guid.Parse("88888888-8888-4444-aaaa-888888888888");
    private static readonly Guid OtherRoomInventoryId = Guid.Parse("88888888-9999-4444-aaaa-999999999999");
    private static readonly DateOnly StayDate = new(2026, 6, 10);

    private readonly AtithiSuiteApiFactory _factory;

    public RateInventoryHotelAccessScopeTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task RateInventoryLookups_ForAssignedHotelAdmin_ReturnAssignedHotelOnly()
    {
        await _factory.ResetDatabaseAsync(SeedScopedRateInventory);
        var client = CreateHotelAdminClient();

        var hotels = await ReadLookupIdsAsync(client, "/api/v1/rate-inventory/lookups/hotels");
        var roomTypes = await ReadLookupIdsAsync(client, "/api/v1/rate-inventory/lookups/room-types");
        var ratePlans = await ReadLookupIdsAsync(client, "/api/v1/rate-inventory/lookups/rate-plans");

        Assert.Contains(AmenityTestData.HotelId, hotels);
        Assert.DoesNotContain(OtherHotelId, hotels);
        Assert.Contains(AmenityTestData.RoomTypeId, roomTypes);
        Assert.DoesNotContain(OtherRoomTypeId, roomTypes);
        Assert.Contains(AssignedRatePlanId, ratePlans);
        Assert.DoesNotContain(OtherRatePlanId, ratePlans);
    }

    [Fact]
    public async Task RateInventoryLists_ForAssignedHotelAdmin_ReturnAssignedHotelOnly()
    {
        await _factory.ResetDatabaseAsync(SeedScopedRateInventory);
        var client = CreateHotelAdminClient();

        var ratePlans = await ReadPagedIdsAsync(client, "/api/v1/rate-inventory/rate-plans?page=1&size=100");
        var roomRates = await ReadPagedIdsAsync(client, "/api/v1/rate-inventory/room-rate-calendars?page=1&size=100");
        var inventories = await ReadPagedIdsAsync(client, "/api/v1/rate-inventory/room-inventories?page=1&size=100");

        Assert.Contains(AssignedRatePlanId, ratePlans);
        Assert.DoesNotContain(OtherRatePlanId, ratePlans);
        Assert.Contains(AssignedRoomRateCalendarId, roomRates);
        Assert.DoesNotContain(OtherRoomRateCalendarId, roomRates);
        Assert.Contains(AssignedRoomInventoryId, inventories);
        Assert.DoesNotContain(OtherRoomInventoryId, inventories);
    }

    [Fact]
    public async Task RateInventoryWrites_ForAssignedHotelAdmin_BlockUnassignedHotelTargets()
    {
        await _factory.ResetDatabaseAsync(SeedScopedRateInventory);
        var client = CreateHotelAdminClient();

        var createRatePlan = await client.PostAsJsonAsync("/api/v1/rate-inventory/rate-plans", new
        {
            hotelId = OtherHotelId,
            ratePlanCode = "BAD_OTHER",
            ratePlanName = "Bad Other Hotel Rate",
            status = "Active"
        });
        var updateRatePlan = await client.PutAsJsonAsync($"/api/v1/rate-inventory/rate-plans/{OtherRatePlanId}", new
        {
            hotelId = OtherHotelId,
            ratePlanCode = "OTHER_BAR",
            ratePlanName = "Other BAR",
            status = "Active"
        });
        var deleteRatePlan = await client.DeleteAsync($"/api/v1/rate-inventory/rate-plans/{OtherRatePlanId}");

        var createRoomRate = await client.PostAsJsonAsync("/api/v1/rate-inventory/room-rate-calendars", OtherRoomRateRequest());
        var updateRoomRate = await client.PutAsJsonAsync($"/api/v1/rate-inventory/room-rate-calendars/{OtherRoomRateCalendarId}", OtherRoomRateRequest());
        var deleteRoomRate = await client.DeleteAsync($"/api/v1/rate-inventory/room-rate-calendars/{OtherRoomRateCalendarId}");

        var createInventory = await client.PostAsJsonAsync("/api/v1/rate-inventory/room-inventories", OtherInventoryRequest());
        var updateInventory = await client.PutAsJsonAsync($"/api/v1/rate-inventory/room-inventories/{OtherRoomInventoryId}", OtherInventoryRequest());
        var deleteInventory = await client.DeleteAsync($"/api/v1/rate-inventory/room-inventories/{OtherRoomInventoryId}");

        Assert.Equal(HttpStatusCode.BadRequest, createRatePlan.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, updateRatePlan.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, deleteRatePlan.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, createRoomRate.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, updateRoomRate.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, deleteRoomRate.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, createInventory.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, updateInventory.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, deleteInventory.StatusCode);
    }

    private HttpClient CreateHotelAdminClient()
    {
        var client = _factory.CreateAuthorizedClient("Hotel Admin").WithPermissions(ProductionPermissions.AdminManage);
        client.DefaultRequestHeaders.Remove(TestAuthHandler.UserIdHeader);
        client.DefaultRequestHeaders.Add(TestAuthHandler.UserIdHeader, HotelAdminId.ToString());
        return client;
    }

    private static async Task<Guid[]> ReadLookupIdsAsync(HttpClient client, string url)
    {
        var response = await client.GetAsync(url);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return body.EnumerateArray()
            .Select(item => Guid.Parse(item.GetProperty("id").GetString()!))
            .ToArray();
    }

    private static async Task<Guid[]> ReadPagedIdsAsync(HttpClient client, string url)
    {
        var response = await client.GetAsync(url);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return body.GetProperty("items")
            .EnumerateArray()
            .Select(item => item.GetProperty("id").GetGuid())
            .ToArray();
    }

    private static object OtherRoomRateRequest() => new
    {
        hotelId = OtherHotelId,
        roomTypeId = OtherRoomTypeId,
        ratePlanId = OtherRatePlanId,
        fromDate = StayDate,
        toDate = StayDate,
        baseRate = 2500m,
        extraAdultRate = 500m,
        extraChildRate = 250m,
        extraBedRate = 300m,
        stopSell = false,
        status = "Active"
    };

    private static object OtherInventoryRequest() => new
    {
        hotelId = OtherHotelId,
        roomTypeId = OtherRoomTypeId,
        fromDate = StayDate,
        toDate = StayDate,
        totalRooms = 10,
        bookedRooms = 0,
        blockedRooms = 1,
        stopSell = false,
        status = "Active"
    };

    private static void SeedScopedRateInventory(TestDataStore context)
    {
        var now = DateTime.UtcNow;
        context.Users.Add(new User
        {
            UserId = HotelAdminId,
            FirstName = "Hotel",
            LastName = "Admin",
            Email = "rate-inventory-admin@example.test",
            PasswordHash = "not-used",
            IsActive = true,
            CreatedAt = now
        });

        context.Hotels.Add(new Hotel
        {
            HotelId = OtherHotelId,
            OwnerId = AmenityTestData.OwnerId,
            HotelCode = "RI-OTHER",
            Name = "Rate Inventory Other Hotel",
            Status = "Active",
            IsActive = true,
            CreatedAt = now,
            CreatedBy = AmenityTestData.OwnerId,
            IsDeleted = false
        });

        context.RoomTypes.Add(new RoomType
        {
            RoomTypeId = OtherRoomTypeId,
            HotelId = OtherHotelId,
            Name = "Other Suite",
            RoomTypeCode = "OSUITE",
            RoomTypeName = "Other Suite",
            MaxAdults = 2,
            MaxChildren = 1,
            BasePrice = 3000,
            IsActive = true,
            Status = "Active",
            CreatedOnUtc = now
        });

        context.HotelStaffAssignments.Add(new HotelStaffAssignment
        {
            Id = Guid.NewGuid(),
            HotelId = AmenityTestData.HotelId,
            UserId = HotelAdminId,
            CanAccessHotel = true,
            IsPrimaryHotel = true,
            Status = "Active",
            CreatedBy = AmenityTestData.OwnerId,
            CreatedOnUtc = now
        });

        context.RatePlans.AddRange(
            new RatePlan
            {
                Id = AssignedRatePlanId,
                HotelId = AmenityTestData.HotelId,
                RatePlanCode = "RI_ASSIGNED",
                RatePlanName = "Assigned Hotel Rate",
                Status = "Active",
                CreatedOnUtc = now
            },
            new RatePlan
            {
                Id = OtherRatePlanId,
                HotelId = OtherHotelId,
                RatePlanCode = "RI_OTHER",
                RatePlanName = "Other Hotel Rate",
                Status = "Active",
                CreatedOnUtc = now
            });

        context.RoomRateCalendars.AddRange(
            new RoomRateCalendar
            {
                Id = AssignedRoomRateCalendarId,
                HotelId = AmenityTestData.HotelId,
                RoomTypeId = AmenityTestData.RoomTypeId,
                RatePlanId = AssignedRatePlanId,
                RateDate = StayDate,
                BaseRate = 2000,
                Status = "Active",
                CreatedOnUtc = now
            },
            new RoomRateCalendar
            {
                Id = OtherRoomRateCalendarId,
                HotelId = OtherHotelId,
                RoomTypeId = OtherRoomTypeId,
                RatePlanId = OtherRatePlanId,
                RateDate = StayDate,
                BaseRate = 2500,
                Status = "Active",
                CreatedOnUtc = now
            });

        context.RoomInventories.AddRange(
            new RoomInventory
            {
                Id = AssignedRoomInventoryId,
                HotelId = AmenityTestData.HotelId,
                RoomTypeId = AmenityTestData.RoomTypeId,
                InventoryDate = StayDate,
                TotalRooms = 10,
                BookedRooms = 0,
                BlockedRooms = 1,
                Status = "Active",
                CreatedOnUtc = now
            },
            new RoomInventory
            {
                Id = OtherRoomInventoryId,
                HotelId = OtherHotelId,
                RoomTypeId = OtherRoomTypeId,
                InventoryDate = StayDate,
                TotalRooms = 10,
                BookedRooms = 0,
                BlockedRooms = 1,
                Status = "Active",
                CreatedOnUtc = now
            });
    }
}
