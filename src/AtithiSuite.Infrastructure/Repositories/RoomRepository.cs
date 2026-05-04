using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Data;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;
using Microsoft.EntityFrameworkCore;
using Polly;

namespace AtithiSuite.Infrastructure.Repositories;

public class RoomRepository : IRoomRepository
{
    private readonly AppDbContext _context;
    private readonly IDbConnectionFactory _db;
    private readonly IAsyncPolicy _retry;

    public RoomRepository(AppDbContext context, IDbConnectionFactory db, IAsyncPolicy retry)
    {
        _context = context;
        _db      = db;
        _retry   = retry;
    }

    public async Task<RoomType?> GetRoomTypeByIdAsync(Guid roomTypeId)
        => await _context.RoomTypes
            .Include(rt => rt.Rooms)
            .FirstOrDefaultAsync(rt => rt.RoomTypeId == roomTypeId);

    public async Task<List<RoomType>> GetRoomTypesByHotelAsync(Guid hotelId)
        => await _context.RoomTypes
            .Include(rt => rt.Rooms)
            .Where(rt => rt.HotelId == hotelId && rt.IsActive)
            .ToListAsync();

    public async Task<Guid> CreateRoomTypeAsync(RoomType roomType)
    {
        _context.RoomTypes.Add(roomType);
        await _context.SaveChangesAsync();
        return roomType.RoomTypeId;
    }

    public async Task<Room?> GetRoomByIdAsync(Guid roomId)
        => await _context.Rooms.FindAsync(roomId);

    public async Task<Guid> CreateRoomAsync(Room room)
    {
        _context.Rooms.Add(room);
        await _context.SaveChangesAsync();
        return room.RoomId;
    }

    public async Task GenerateAvailabilityAsync(Guid roomId, int days = 365)
    {
        var sql = SqlLoader.Load("Rooms.GenerateAvailability");
        var rows = Enumerable.Range(0, days)
            .Select(i => new
            {
                RoomId   = roomId,
                Date     = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(i)),
                IsBooked = false
            });

        await _retry.ExecuteAsync(async () =>
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync(sql, rows);
        });
    }

    public async Task BlockDatesAsync(Guid roomId, IEnumerable<DateOnly> dates)
    {
        var rows = await _context.RoomAvailability
            .Where(ra => ra.RoomId == roomId && dates.Contains(ra.Date))
            .ToListAsync();

        foreach (var row in rows) row.IsBooked = true;
        await _context.SaveChangesAsync();
    }

    public async Task UnblockDatesAsync(Guid roomId, IEnumerable<DateOnly> dates)
    {
        var rows = await _context.RoomAvailability
            .Where(ra => ra.RoomId == roomId && dates.Contains(ra.Date))
            .ToListAsync();

        foreach (var row in rows) row.IsBooked = false;
        await _context.SaveChangesAsync();
    }
}
