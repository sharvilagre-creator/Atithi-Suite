using AtithiSuite.Core.Entities;

namespace AtithiSuite.Core.Interfaces;

public interface IRoomRepository
{
    Task<RoomType?> GetRoomTypeByIdAsync(Guid roomTypeId);
    Task<List<RoomType>> GetRoomTypesByHotelAsync(Guid hotelId);
    Task<Guid> CreateRoomTypeAsync(RoomType roomType);
    Task<Room?> GetRoomByIdAsync(Guid roomId);
    Task<Guid> CreateRoomAsync(Room room);
    Task AdjustFutureRoomInventoryAsync(Guid hotelId, Guid roomTypeId, int totalRoomsDelta, DateOnly fromDate);
}
