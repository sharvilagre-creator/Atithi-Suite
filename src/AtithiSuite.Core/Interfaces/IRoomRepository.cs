using AtithiSuite.Core.Entities;

namespace AtithiSuite.Core.Interfaces;

public interface IRoomRepository
{
    Task<RoomType?> GetRoomTypeByIdAsync(Guid roomTypeId);
    Task<List<RoomType>> GetRoomTypesByHotelAsync(Guid hotelId);
    Task<Guid> CreateRoomTypeAsync(RoomType roomType);
    Task<Room?> GetRoomByIdAsync(Guid roomId);
    Task<Guid> CreateRoomAsync(Room room);
    Task GenerateAvailabilityAsync(Guid roomId, int days = 365);
    Task BlockDatesAsync(Guid roomId, IEnumerable<DateOnly> dates);
    Task UnblockDatesAsync(Guid roomId, IEnumerable<DateOnly> dates);
}
