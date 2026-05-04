using AtithiSuite.Core.Entities;
using AtithiSuite.Infrastructure.Data;

namespace AtithiSuite.API.Tests.TestSupport;

public static class RoomSetupTestData
{
    public static readonly Guid HotelId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid OtherHotelId = Guid.Parse("44444444-4444-4444-4444-444444444444");
    public static readonly Guid RoomTypeId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    public static readonly Guid RoomId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    public const long KingBedTypeId = 10;
    public const long SeaViewTypeId = 20;
    public const long MainBuildingId = 30;
    public const long OtherBuildingId = 31;
    public const long FirstFloorId = 40;

    public static void SeedRoomSetup(AppDbContext context)
    {
        var now = DateTime.UtcNow;
        if (!context.BedTypes.Any(x => x.Id == KingBedTypeId))
        {
            context.BedTypes.Add(new BedType
            {
                Id = KingBedTypeId,
                BedTypeCode = "KING",
                BedTypeName = "King",
                DisplayOrder = 1,
                Status = "Active",
                CreatedOnUtc = now
            });
        }

        if (!context.RoomViewTypes.Any(x => x.Id == SeaViewTypeId))
        {
            context.RoomViewTypes.Add(new RoomViewType
            {
                Id = SeaViewTypeId,
                ViewTypeCode = "SEA",
                ViewTypeName = "Sea View",
                DisplayOrder = 1,
                Status = "Active",
                CreatedOnUtc = now
            });
        }

        if (!context.Hotels.Any(x => x.HotelId == OtherHotelId))
        {
            context.Hotels.Add(new Hotel
            {
                HotelId = OtherHotelId,
                OwnerId = AmenityTestData.OwnerId,
                HotelCode = "HTL-OTHER",
                Name = "Other Test Hotel",
                Status = "Active",
                IsActive = true,
                CreatedAt = now,
                CreatedBy = AmenityTestData.OwnerId
            });
        }

        if (!context.Buildings.Any(x => x.Id == MainBuildingId))
        {
            context.Buildings.Add(new Building
            {
                Id = MainBuildingId,
                HotelId = HotelId,
                BuildingCode = "MAIN",
                BuildingName = "Main Building",
                DisplayOrder = 1,
                Status = "Active",
                CreatedOnUtc = now
            });
        }

        if (!context.Buildings.Any(x => x.Id == OtherBuildingId))
        {
            context.Buildings.Add(new Building
            {
                Id = OtherBuildingId,
                HotelId = OtherHotelId,
                BuildingCode = "OTHER",
                BuildingName = "Other Building",
                DisplayOrder = 1,
                Status = "Active",
                CreatedOnUtc = now
            });
        }

        if (!context.Floors.Any(x => x.Id == FirstFloorId))
        {
            context.Floors.Add(new Floor
            {
                Id = FirstFloorId,
                HotelId = HotelId,
                BuildingId = MainBuildingId,
                FloorCode = "F1",
                FloorName = "First Floor",
                FloorNumber = 1,
                DisplayOrder = 1,
                Status = "Active",
                CreatedOnUtc = now
            });
        }

        var roomType = context.RoomTypes.Local.FirstOrDefault(x => x.RoomTypeId == RoomTypeId)
            ?? context.RoomTypes.FirstOrDefault(x => x.RoomTypeId == RoomTypeId);
        if (roomType is null)
        {
            context.RoomTypes.Add(new RoomType
            {
                RoomTypeId = RoomTypeId,
                HotelId = HotelId,
                Name = "Deluxe",
                RoomTypeCode = "DLX",
                RoomTypeName = "Deluxe",
                MaxAdults = 2,
                MaxChildren = 1,
                BasePrice = 2500,
                BaseOccupancy = 1,
                MaxOccupancy = 3,
                BaseRate = 2500,
                Status = "Active",
                IsActive = true,
                CreatedOnUtc = now
            });
        }
        else
        {
            roomType.HotelId = HotelId;
            roomType.Name = "Deluxe";
            roomType.RoomTypeCode = "DLX";
            roomType.RoomTypeName = "Deluxe";
            roomType.MaxAdults = 2;
            roomType.MaxChildren = 1;
            roomType.BasePrice = 2500;
            roomType.BaseOccupancy = 1;
            roomType.MaxOccupancy = 3;
            roomType.BaseRate = 2500;
            roomType.Status = "Active";
            roomType.IsActive = true;
            roomType.CreatedOnUtc = roomType.CreatedOnUtc == default ? now : roomType.CreatedOnUtc;
        }
    }
}
