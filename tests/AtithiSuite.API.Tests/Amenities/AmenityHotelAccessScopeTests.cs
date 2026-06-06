using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AtithiSuite.API.Auth;
using AtithiSuite.API.Tests.TestSupport;
using AtithiSuite.Core.Entities;
using Xunit;

namespace AtithiSuite.API.Tests.Amenities;

public sealed class AmenityHotelAccessScopeTests : IClassFixture<AtithiSuiteApiFactory>
{
    private static readonly Guid HotelAdminId = Guid.Parse("44444444-4444-4444-4444-444444444444");
    private static readonly Guid OtherHotelId = Guid.Parse("55555555-5555-5555-5555-555555555555");
    private static readonly Guid OtherRoomTypeId = Guid.Parse("66666666-6666-6666-6666-666666666666");
    private static readonly Guid OtherRoomId = Guid.Parse("77777777-7777-7777-7777-777777777777");

    private readonly AtithiSuiteApiFactory _factory;

    public AmenityHotelAccessScopeTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task AmenityTargets_ForAssignedHotelAdmin_ReturnAssignedHotelOnly()
    {
        await _factory.ResetDatabaseAsync(SeedScopedHotelAccess);
        var client = CreateHotelAdminClient();

        var hotels = await GetTargetIdsAsync(client, "/api/v1/amenity-targets/hotels");
        var roomTypes = await GetTargetIdsAsync(client, "/api/v1/amenity-targets/room-types");
        var rooms = await GetTargetIdsAsync(client, "/api/v1/amenity-targets/rooms");

        Assert.Contains(AmenityTestData.HotelId, hotels);
        Assert.DoesNotContain(OtherHotelId, hotels);
        Assert.Contains(AmenityTestData.RoomTypeId, roomTypes);
        Assert.DoesNotContain(OtherRoomTypeId, roomTypes);
        Assert.Contains(AmenityTestData.RoomId, rooms);
        Assert.DoesNotContain(OtherRoomId, rooms);
    }

    [Fact]
    public async Task AmenityAssignments_ForAssignedHotelAdmin_BlockUnassignedTargets()
    {
        await _factory.ResetDatabaseAsync(SeedScopedHotelAccess);
        var client = CreateHotelAdminClient();

        var accessibleHotel = await client.GetAsync($"/api/v1/hotels/{AmenityTestData.HotelId}/amenities");
        var inaccessibleHotel = await client.GetAsync($"/api/v1/hotels/{OtherHotelId}/amenities");
        var inaccessibleRoomType = await client.GetAsync($"/api/v1/room-types/{OtherRoomTypeId}/amenities");
        var inaccessibleRoom = await client.GetAsync($"/api/v1/rooms/{OtherRoomId}/amenities");

        Assert.Equal(HttpStatusCode.OK, accessibleHotel.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, inaccessibleHotel.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, inaccessibleRoomType.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, inaccessibleRoom.StatusCode);
    }

    [Fact]
    public async Task AmenityAssignmentSaves_ForAssignedHotelAdmin_BlockUnassignedTargets()
    {
        await _factory.ResetDatabaseAsync(SeedScopedHotelAccess);
        var client = CreateHotelAdminClient();

        var hotelSave = await client.PutAsJsonAsync($"/api/v1/hotels/{OtherHotelId}/amenities", new
        {
            amenityIds = new[] { AmenityTestData.PoolAmenityId }
        });
        var roomTypeSave = await client.PutAsJsonAsync($"/api/v1/room-types/{OtherRoomTypeId}/amenities", new
        {
            amenityIds = new[] { AmenityTestData.TvAmenityId }
        });
        var roomSave = await client.PutAsJsonAsync($"/api/v1/rooms/{OtherRoomId}/amenities", new
        {
            amenityIds = new[] { AmenityTestData.TvAmenityId }
        });

        Assert.Equal(HttpStatusCode.NotFound, hotelSave.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, roomTypeSave.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, roomSave.StatusCode);
    }

    private HttpClient CreateHotelAdminClient()
    {
        var client = _factory.CreateAuthorizedClient("Hotel Admin").WithPermissions(ProductionPermissions.AdminManage);
        client.DefaultRequestHeaders.Remove(TestAuthHandler.UserIdHeader);
        client.DefaultRequestHeaders.Add(TestAuthHandler.UserIdHeader, HotelAdminId.ToString());
        return client;
    }

    private static async Task<Guid[]> GetTargetIdsAsync(HttpClient client, string url)
    {
        var response = await client.GetAsync(url);
        response.EnsureSuccessStatusCode();
        var targets = await response.Content.ReadFromJsonAsync<JsonElement>();
        return targets.EnumerateArray()
            .Select(item => item.GetProperty("id").GetGuid())
            .ToArray();
    }

    private static void SeedScopedHotelAccess(TestDataStore context)
    {
        var now = DateTime.UtcNow;
        context.Users.Add(new User
        {
            UserId = HotelAdminId,
            FirstName = "Hotel",
            LastName = "Admin",
            Email = "hotel-admin@example.test",
            PasswordHash = "not-used",
            IsActive = true,
            CreatedAt = now
        });

        context.Hotels.Add(new Hotel
        {
            HotelId = OtherHotelId,
            OwnerId = AmenityTestData.OwnerId,
            HotelCode = "HTL-OTHER",
            Name = "Other Hotel",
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
            Name = "Other Deluxe Room",
            RoomTypeName = "Other Deluxe Room",
            RoomTypeCode = "ODLX",
            MaxAdults = 2,
            MaxChildren = 1,
            BasePrice = 2500,
            IsActive = true,
            Status = "Active",
            CreatedOnUtc = now
        });

        context.Rooms.Add(new Room
        {
            RoomId = OtherRoomId,
            HotelId = OtherHotelId,
            RoomTypeId = OtherRoomTypeId,
            RoomNumber = "201",
            Floor = 2,
            IsActive = true,
            OperationalStatus = "Active",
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
    }
}
