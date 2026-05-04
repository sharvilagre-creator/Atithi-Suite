using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Core.Queries;
using AtithiSuite.Infrastructure.Data;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Polly;

namespace AtithiSuite.Infrastructure.Repositories;

public class HotelRepository : IHotelRepository
{
    private readonly AppDbContext _context;
    private readonly IDbConnectionFactory _db;
    private readonly IAsyncPolicy _retry;
    private readonly ILogger<HotelRepository> _logger;

    public HotelRepository(
        AppDbContext context,
        IDbConnectionFactory db,
        IAsyncPolicy retry,
        ILogger<HotelRepository> logger)
    {
        _context = context;
        _db      = db;
        _retry   = retry;
        _logger  = logger;
    }

    public async Task<Hotel?> GetByIdAsync(Guid hotelId)
        => await _context.Hotels
            .Include(h => h.Addresses)
            .Include(h => h.OperationalSettings)
            .Include(h => h.HotelAmenities).ThenInclude(ha => ha.Amenity)
            .Include(h => h.RoomTypes)
            .FirstOrDefaultAsync(h => h.HotelId == hotelId && !h.IsDeleted);

    public async Task<List<Hotel>> GetByOwnerAsync(Guid ownerId)
        => await _context.Hotels
            .Include(h => h.Addresses)
            .Include(h => h.OperationalSettings)
            .Where(h => h.OwnerId == ownerId && !h.IsDeleted)
            .ToListAsync();

    public async Task<Guid> CreateAsync(Hotel hotel)
    {
        hotel.CreatedAt = DateTime.UtcNow;
        _context.Hotels.Add(hotel);
        await _context.SaveChangesAsync();
        _logger.LogInformation("Hotel created {HotelId}", hotel.HotelId);
        return hotel.HotelId;
    }

    public async Task UpdateAsync(Hotel hotel)
    {
        _context.Hotels.Update(hotel);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid hotelId)
    {
        var hotel = await _context.Hotels.FindAsync(hotelId);
        if (hotel is null) return;
        _context.Hotels.Remove(hotel);
        await _context.SaveChangesAsync();
    }

    public async Task<bool> DeactivateAsync(Guid hotelId)
    {
        var hotel = await _context.Hotels.FindAsync(hotelId);
        if (hotel is null) return false;
        hotel.Status = "Inactive";
        hotel.IsActive = false;
        hotel.IsDeleted = true;
        hotel.DeletedOnUtc = DateTime.UtcNow;
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<int?> GetPropertyTypeIdByCodeAsync(string propertyTypeCode)
    {
        var normalizedCode = NormalizeCode(propertyTypeCode);
        return await _context.PropertyTypes
            .Where(x => x.PropertyTypeCode == normalizedCode || x.PropertyTypeName == propertyTypeCode)
            .Select(x => (int?)x.Id)
            .FirstOrDefaultAsync();
    }

    public async Task<int?> GetTimeZoneIdByCodeAsync(string timeZoneCode)
        => await _context.TimeZones
            .Where(x => x.TimeZoneCode == timeZoneCode)
            .Select(x => (int?)x.Id)
            .FirstOrDefaultAsync();

    public async Task<List<HotelSearchResult>> SearchAsync(HotelSearchRequest request)
    {
        var sql = SqlLoader.Load("Hotels.SearchHotels");
        var param = new
        {
            City      = request.City,
            CheckIn   = request.CheckIn,
            CheckOut  = request.CheckOut,
            Adults    = request.Adults,
            RoomCount = request.Rooms
        };

        return await _retry.ExecuteAsync(async () =>
        {
            using var conn = _db.CreateConnection();
            var results = await conn.QueryAsync<HotelSearchResult>(sql, param);
            return results.ToList();
        });
    }

    private static string NormalizeCode(string value)
        => value.Trim().Replace(" ", "_").Replace("-", "_").ToUpperInvariant();
}


