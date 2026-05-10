using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Data;

namespace AtithiSuite.Infrastructure.Repositories;

public class RoomSetupRepository : IRoomSetupRepository
{
    private readonly AppDbContext _context;

    public RoomSetupRepository(AppDbContext context) => _context = context;

    public IQueryable<BedType> BedTypes => _context.BedTypes;
    public IQueryable<RoomViewType> RoomViewTypes => _context.RoomViewTypes;
    public IQueryable<Building> Buildings => _context.Buildings;
    public IQueryable<Floor> Floors => _context.Floors;
    public IQueryable<RoomType> RoomTypes => _context.RoomTypes;
    public IQueryable<Room> Rooms => _context.Rooms;
    public IQueryable<BookingRoom> BookingRooms => _context.BookingRooms;

    public void AddBedType(BedType bedType) => _context.BedTypes.Add(bedType);

    public void AddRoomViewType(RoomViewType roomViewType) => _context.RoomViewTypes.Add(roomViewType);

    public void AddFloor(Floor floor) => _context.Floors.Add(floor);

    public void AddRoomType(RoomType roomType) => _context.RoomTypes.Add(roomType);

    public void AddRoom(Room room) => _context.Rooms.Add(room);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _context.SaveChangesAsync(cancellationToken);
}
