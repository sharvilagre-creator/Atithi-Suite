using AtithiSuite.Core.Entities;

namespace AtithiSuite.Core.Interfaces;

public interface IRoomSetupRepository
{
    IQueryable<BedType> BedTypes { get; }
    IQueryable<RoomViewType> RoomViewTypes { get; }
    IQueryable<Building> Buildings { get; }
    IQueryable<Floor> Floors { get; }
    IQueryable<RoomType> RoomTypes { get; }
    IQueryable<Room> Rooms { get; }
    IQueryable<BookingRoom> BookingRooms { get; }
    void AddBedType(BedType bedType);
    void AddRoomViewType(RoomViewType roomViewType);
    void AddFloor(Floor floor);
    void AddRoomType(RoomType roomType);
    void AddRoom(Room room);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
