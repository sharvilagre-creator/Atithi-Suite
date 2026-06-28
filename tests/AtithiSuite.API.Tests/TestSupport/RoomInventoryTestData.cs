using AtithiSuite.Core.Entities;

namespace AtithiSuite.API.Tests.TestSupport;

public static class RoomInventoryTestData
{
    public static RoomInventory FutureInventory(
        Guid hotelId,
        Guid roomTypeId,
        DateOnly inventoryDate,
        int totalRooms = 1,
        int bookedRooms = 0,
        int blockedRooms = 0) =>
        new()
        {
            Id = Guid.NewGuid(),
            HotelId = hotelId,
            RoomTypeId = roomTypeId,
            InventoryDate = inventoryDate,
            TotalRooms = totalRooms,
            BookedRooms = bookedRooms,
            BlockedRooms = blockedRooms,
            Status = "Active",
            CreatedOnUtc = DateTime.UtcNow
        };
}
