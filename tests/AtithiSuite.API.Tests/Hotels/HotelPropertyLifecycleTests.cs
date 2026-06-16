using AtithiSuite.API.Tests.TestSupport;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Entities;
using Xunit;

namespace AtithiSuite.API.Tests.Hotels;

public sealed class HotelPropertyLifecycleTests
{
    private static readonly Guid OwnerId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid DefaultHotelId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid ActiveHotelId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
    private static readonly Guid InactiveHotelId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");

    [Fact]
    public async Task SetDefaultAsync_ForActiveHotel_ClearsPreviousDefault()
    {
        await using var store = SeedHotels();
        var service = CreateService(store);

        var updated = await service.SetDefaultAsync(ActiveHotelId, OwnerId, canManageAll: true);

        Assert.True(updated);
        Assert.False(store.Hotels.Single(hotel => hotel.HotelId == DefaultHotelId).IsDefaultHotel);
        Assert.True(store.Hotels.Single(hotel => hotel.HotelId == ActiveHotelId).IsDefaultHotel);
    }

    [Fact]
    public async Task SetDefaultAsync_ForInactiveHotel_IsRejected()
    {
        await using var store = SeedHotels();
        var service = CreateService(store);

        var exception = await Assert.ThrowsAsync<HotelPropertyValidationException>(() =>
            service.SetDefaultAsync(InactiveHotelId, OwnerId, canManageAll: true));

        Assert.Equal("Only active hotels can be set as default.", exception.Message);
        Assert.False(store.Hotels.Single(hotel => hotel.HotelId == InactiveHotelId).IsDefaultHotel);
        Assert.True(store.Hotels.Single(hotel => hotel.HotelId == DefaultHotelId).IsDefaultHotel);
    }

    [Fact]
    public async Task InactivateAsync_ForDefaultHotelWithAnotherActiveHotel_IsRejected()
    {
        await using var store = SeedHotels();
        var service = CreateService(store);

        var exception = await Assert.ThrowsAsync<HotelPropertyValidationException>(() =>
            service.InactivateAsync(DefaultHotelId, OwnerId, canManageAll: true));

        Assert.Equal("Set another active hotel as default before inactivating this hotel.", exception.Message);
        var defaultHotel = store.Hotels.Single(hotel => hotel.HotelId == DefaultHotelId);
        Assert.True(defaultHotel.IsDefaultHotel);
        Assert.True(defaultHotel.IsActive);
        Assert.Equal("Active", defaultHotel.Status);
    }

    [Fact]
    public async Task InactivateAsync_ForOnlyActiveDefaultHotel_ClearsDefaultFlag()
    {
        await using var store = SeedHotels(includeOtherActiveHotel: false);
        var service = CreateService(store);

        var updated = await service.InactivateAsync(DefaultHotelId, OwnerId, canManageAll: true);

        Assert.True(updated);
        var defaultHotel = store.Hotels.Single(hotel => hotel.HotelId == DefaultHotelId);
        Assert.False(defaultHotel.IsDefaultHotel);
        Assert.False(defaultHotel.IsActive);
        Assert.Equal("Inactive", defaultHotel.Status);
    }

    private static HotelPropertyManagementService CreateService(TestDataStore store) =>
        new(new InMemoryHotelPropertyManagementRepository(store));

    private static TestDataStore SeedHotels(bool includeOtherActiveHotel = true)
    {
        var store = new TestDataStore();
        store.Hotels.Add(Hotel(DefaultHotelId, "DEF", "Default Hotel", "Active", isDefault: true));
        if (includeOtherActiveHotel)
        {
            store.Hotels.Add(Hotel(ActiveHotelId, "ACT", "Active Hotel", "Active"));
        }

        store.Hotels.Add(Hotel(InactiveHotelId, "INA", "Inactive Hotel", "Inactive"));
        return store;
    }

    private static Hotel Hotel(Guid hotelId, string code, string name, string status, bool isDefault = false)
    {
        var isActive = string.Equals(status, "Active", StringComparison.OrdinalIgnoreCase);
        return new Hotel
        {
            HotelId = hotelId,
            OwnerId = OwnerId,
            HotelCode = code,
            Name = name,
            DefaultCurrencyCode = "INR",
            DefaultLanguageCode = "en-IN",
            Status = status,
            IsActive = isActive,
            IsDefaultHotel = isDefault,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = OwnerId
        };
    }
}
