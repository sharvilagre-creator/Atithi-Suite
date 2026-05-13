using AtithiSuite.Core.Entities;
using AtithiSuite.Infrastructure.Data;

namespace AtithiSuite.API.Tests.TestSupport;

public static class RoomSetupTestData
{
    public static readonly Guid HotelId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid OtherHotelId = Guid.Parse("44444444-4444-4444-4444-444444444444");
    public static readonly Guid RoomTypeId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    public static readonly Guid AlternateRoomTypeId = Guid.Parse("22222222-2222-2222-2222-222222222223");
    public static readonly Guid OtherHotelRoomTypeId = Guid.Parse("55555555-5555-5555-5555-555555555555");
    public static readonly Guid RoomId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    public static readonly Guid BookingId = Guid.Parse("66666666-6666-6666-6666-666666666666");
    public static readonly Guid BookingRoomId = Guid.Parse("77777777-7777-7777-7777-777777777777");
    public const long KingBedTypeId = 10;
    public const long SeaViewTypeId = 20;
    public const long MainBuildingId = 30;
    public const long OtherBuildingId = 31;
    public const long FirstFloorId = 40;
    public const long OtherFloorId = 41;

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

        if (!context.Floors.Any(x => x.Id == OtherFloorId))
        {
            context.Floors.Add(new Floor
            {
                Id = OtherFloorId,
                HotelId = OtherHotelId,
                BuildingId = OtherBuildingId,
                FloorCode = "OF1",
                FloorName = "Other First Floor",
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

        EnsureRoomType(context, AlternateRoomTypeId, HotelId, "STD", "Standard", now);
        EnsureRoomType(context, OtherHotelRoomTypeId, OtherHotelId, "OTH", "Other Hotel Room", now);

        var room = context.Rooms.Local.FirstOrDefault(x => x.RoomId == RoomId)
            ?? context.Rooms.FirstOrDefault(x => x.RoomId == RoomId);
        if (room is null)
        {
            context.Rooms.Add(new Room
            {
                RoomId = RoomId,
                HotelId = HotelId,
                BuildingId = MainBuildingId,
                FloorId = FirstFloorId,
                RoomTypeId = RoomTypeId,
                RoomNumber = "101",
                Floor = 1,
                RoomName = "Deluxe 101",
                BedTypeId = KingBedTypeId,
                RoomViewTypeId = SeaViewTypeId,
                OccupancyStatus = "Vacant",
                HousekeepingStatus = "Clean",
                MaintenanceStatus = "None",
                OperationalStatus = "Active",
                IsAvailableForBooking = true,
                IsActive = true,
                CreatedOnUtc = now
            });
        }
        else
        {
            room.HotelId = HotelId;
            room.BuildingId = MainBuildingId;
            room.FloorId = FirstFloorId;
            room.RoomTypeId = RoomTypeId;
            room.RoomNumber = "101";
            room.Floor = 1;
            room.RoomName = "Deluxe 101";
            room.BedTypeId = KingBedTypeId;
            room.RoomViewTypeId = SeaViewTypeId;
            room.OccupancyStatus = "Vacant";
            room.HousekeepingStatus = "Clean";
            room.MaintenanceStatus = "None";
            room.OperationalStatus = "Active";
            room.IsAvailableForBooking = true;
            room.IsActive = true;
            room.CreatedOnUtc = room.CreatedOnUtc == default ? now : room.CreatedOnUtc;
        }
    }

    public static void SeedRoomSetupWithBookingHistory(AppDbContext context)
    {
        SeedRoomSetup(context);
        var now = DateTime.UtcNow;
        if (!context.Bookings.Any(x => x.BookingId == BookingId))
        {
            context.Bookings.Add(new Booking
            {
                BookingId = BookingId,
                HotelId = HotelId,
                UserId = AmenityTestData.OwnerId,
                CheckInDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(3)),
                CheckOutDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(5)),
                BookingStatus = "Confirmed",
                BaseAmount = 2500,
                GstAmount = 450,
                TotalAmount = 2950,
                CreatedAt = now
            });
        }

        if (!context.BookingRooms.Any(x => x.BookingRoomId == BookingRoomId))
        {
            context.BookingRooms.Add(new BookingRoom
            {
                BookingRoomId = BookingRoomId,
                BookingId = BookingId,
                RoomId = RoomId,
                PricePerNight = 2500
            });
        }
    }

    private static void EnsureRoomType(AppDbContext context, Guid roomTypeId, Guid hotelId, string code, string name, DateTime now)
    {
        var roomType = context.RoomTypes.Local.FirstOrDefault(x => x.RoomTypeId == roomTypeId)
            ?? context.RoomTypes.FirstOrDefault(x => x.RoomTypeId == roomTypeId);
        if (roomType is null)
        {
            context.RoomTypes.Add(new RoomType
            {
                RoomTypeId = roomTypeId,
                HotelId = hotelId,
                Name = name,
                RoomTypeCode = code,
                RoomTypeName = name,
                MaxAdults = 2,
                MaxChildren = 1,
                BasePrice = 2000,
                BaseOccupancy = 1,
                MaxOccupancy = 3,
                BaseRate = 2000,
                Status = "Active",
                IsActive = true,
                CreatedOnUtc = now
            });
        }
        else
        {
            roomType.HotelId = hotelId;
            roomType.Name = name;
            roomType.RoomTypeCode = code;
            roomType.RoomTypeName = name;
            roomType.Status = "Active";
            roomType.IsActive = true;
        }
    }
}
