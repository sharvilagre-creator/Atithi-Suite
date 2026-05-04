using AtithiSuite.Core.Entities;
using AtithiSuite.Infrastructure.Data;

namespace AtithiSuite.API.Tests.TestSupport;

public static class AmenityTestData
{
    public static readonly Guid OwnerId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    public static readonly Guid HotelId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid MissingHotelId = Guid.Parse("99999999-9999-9999-9999-999999999999");
    public static readonly Guid RoomTypeId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    public static readonly Guid MissingRoomTypeId = Guid.Parse("88888888-8888-8888-8888-888888888888");
    public static readonly Guid RoomId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    public static readonly Guid MissingRoomId = Guid.Parse("77777777-7777-7777-7777-777777777777");

    public const int InternetCategoryId = 1;
    public const int WellnessCategoryId = 2;
    public const int RoomCategoryId = 3;
    public const int InactiveCategoryId = 4;

    public const int WifiAmenityId = 1;
    public const int PoolAmenityId = 2;
    public const int TvAmenityId = 3;
    public const int InactiveAmenityId = 4;
    public const int DeletedAmenityId = 5;

    public static void SeedBase(AppDbContext context)
    {
        var now = DateTime.UtcNow;

        context.Users.Add(new User
        {
            UserId = OwnerId,
            FirstName = "Test",
            LastName = "Owner",
            Email = "owner@example.test",
            PasswordHash = "not-used",
            IsActive = true,
            CreatedAt = now
        });

        context.Hotels.Add(new Hotel
        {
            HotelId = HotelId,
            OwnerId = OwnerId,
            HotelCode = "HTL-TEST",
            Name = "Test Hotel",
            Status = "Active",
            IsActive = true,
            CreatedAt = now,
            CreatedBy = OwnerId,
            IsDeleted = false
        });

        context.RoomTypes.Add(new RoomType
        {
            RoomTypeId = RoomTypeId,
            HotelId = HotelId,
            Name = "Deluxe Room",
            MaxAdults = 2,
            MaxChildren = 1,
            BasePrice = 2500,
            IsActive = true
        });

        context.Rooms.Add(new Room
        {
            RoomId = RoomId,
            RoomTypeId = RoomTypeId,
            RoomNumber = "101",
            Floor = 1,
            IsActive = true
        });

        context.AmenityCategories.AddRange(
            new AmenityCategory
            {
                Id = InternetCategoryId,
                CategoryCode = "INTERNET",
                CategoryName = "Internet",
                DisplayOrder = 1,
                Status = "Active",
                CreatedOnUtc = now
            },
            new AmenityCategory
            {
                Id = WellnessCategoryId,
                CategoryCode = "WELLNESS",
                CategoryName = "Wellness",
                DisplayOrder = 2,
                Status = "Active",
                CreatedOnUtc = now
            },
            new AmenityCategory
            {
                Id = RoomCategoryId,
                CategoryCode = "ROOM",
                CategoryName = "Room Facility",
                DisplayOrder = 3,
                Status = "Active",
                CreatedOnUtc = now
            },
            new AmenityCategory
            {
                Id = InactiveCategoryId,
                CategoryCode = "INACTIVE",
                CategoryName = "Inactive",
                DisplayOrder = 4,
                Status = "Inactive",
                CreatedOnUtc = now
            });

        context.Amenities.AddRange(
            new Amenity
            {
                AmenityId = WifiAmenityId,
                AmenityCode = "WIFI",
                Name = "Free Wi-Fi",
                AmenityCategoryId = InternetCategoryId,
                AmenityLevel = "Both",
                Icon = "fa-wifi",
                IsChargeable = false,
                DisplayOrder = 1,
                Status = "Active",
                CreatedOnUtc = now
            },
            new Amenity
            {
                AmenityId = PoolAmenityId,
                AmenityCode = "POOL",
                Name = "Swimming Pool",
                AmenityCategoryId = WellnessCategoryId,
                AmenityLevel = "Hotel",
                Icon = "fa-water",
                IsChargeable = false,
                DisplayOrder = 2,
                Status = "Active",
                CreatedOnUtc = now
            },
            new Amenity
            {
                AmenityId = TvAmenityId,
                AmenityCode = "TV",
                Name = "Television",
                AmenityCategoryId = RoomCategoryId,
                AmenityLevel = "RoomType",
                Icon = "fa-tv",
                IsChargeable = false,
                DisplayOrder = 3,
                Status = "Active",
                CreatedOnUtc = now
            },
            new Amenity
            {
                AmenityId = InactiveAmenityId,
                AmenityCode = "INACTIVE_AMENITY",
                Name = "Inactive Amenity",
                AmenityCategoryId = RoomCategoryId,
                AmenityLevel = "Both",
                IsChargeable = false,
                DisplayOrder = 4,
                Status = "Inactive",
                CreatedOnUtc = now
            },
            new Amenity
            {
                AmenityId = DeletedAmenityId,
                AmenityCode = "DELETED_AMENITY",
                Name = "Deleted Amenity",
                AmenityCategoryId = RoomCategoryId,
                AmenityLevel = "Both",
                IsChargeable = false,
                DisplayOrder = 5,
                Status = "Active",
                CreatedOnUtc = now,
                IsDeleted = true
            });
    }
}
