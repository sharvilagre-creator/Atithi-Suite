using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Data;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Polly;

namespace AtithiSuite.Infrastructure.Repositories;

public class BookingRepository : IBookingRepository
{
    private readonly AppDbContext _context;
    private readonly IDbConnectionFactory _db;
    private readonly IAsyncPolicy _retry;

    public BookingRepository(AppDbContext context, IDbConnectionFactory db, IAsyncPolicy retry)
    {
        _context = context;
        _db      = db;
        _retry   = retry;
    }

    public async Task<Booking?> GetByIdAsync(Guid bookingId)
        => await _context.Bookings
            .Include(b => b.Hotel).ThenInclude(h => h.Addresses)
            .Include(b => b.User)
            .Include(b => b.BookingRooms).ThenInclude(br => br.Room).ThenInclude(r => r.RoomType)
            .Include(b => b.Payment)
            .Include(b => b.Review)
            .FirstOrDefaultAsync(b => b.BookingId == bookingId);

    public async Task<List<Booking>> GetByCustomerAsync(Guid customerId)
        => await _context.Bookings
            .Include(b => b.Hotel).ThenInclude(h => h.Addresses)
            .Include(b => b.BookingRooms).ThenInclude(br => br.Room).ThenInclude(r => r.RoomType)
            .Include(b => b.Payment)
            .Where(b => b.UserId == customerId)
            .OrderByDescending(b => b.CreatedAt)
            .ToListAsync();

    public async Task<List<Booking>> GetByHotelAsync(Guid hotelId)
        => await _context.Bookings
            .Include(b => b.User)
            .Include(b => b.BookingRooms).ThenInclude(br => br.Room).ThenInclude(r => r.RoomType)
            .Where(b => b.HotelId == hotelId)
            .OrderByDescending(b => b.CreatedAt)
            .ToListAsync();

    public async Task<Guid> CreateAsync(Booking booking, Guid roomTypeId)
    {
        // Use the stored procedure for overbooking-safe creation
        using var conn = _db.CreateConnection();
        try
        {
            await conn.ExecuteAsync("sp_CreateBooking", new
            {
                BookingId   = booking.BookingId,
                HotelId     = booking.HotelId,
                RoomTypeId  = roomTypeId,
                UserId      = booking.UserId,
                CheckIn     = booking.CheckInDate,
                CheckOut    = booking.CheckOutDate,
                BaseAmount  = booking.BaseAmount,
                GstAmount   = booking.GstAmount,
                TotalAmount = booking.TotalAmount
            }, commandType: System.Data.CommandType.StoredProcedure);
        }
        catch (SqlException ex) when (ex.Number is >= 51000 and <= 51099)
        {
            return Guid.Empty;
        }

        return booking.BookingId;
    }

    public async Task UpdateStatusAsync(Guid bookingId, string status)
    {
        var booking = await _context.Bookings.FindAsync(bookingId);
        if (booking is null) return;
        booking.BookingStatus = status;
        await _context.SaveChangesAsync();
    }

    public async Task UpdateStatusAndReleaseInventoryAsync(Guid bookingId, string status)
    {
        await using var tx = await _context.Database.BeginTransactionAsync();

        var booking = await _context.Bookings
            .Include(b => b.BookingRooms)
            .FirstOrDefaultAsync(b => b.BookingId == bookingId);

        if (booking is null) return;

        booking.BookingStatus = status;

        var roomIds = booking.BookingRooms.Select(br => br.RoomId).ToList();
        var rows = await _context.RoomAvailability
            .Where(ra =>
                roomIds.Contains(ra.RoomId) &&
                ra.Date >= booking.CheckInDate &&
                ra.Date < booking.CheckOutDate)
            .ToListAsync();

        foreach (var row in rows) row.IsBooked = false;

        await _context.SaveChangesAsync();
        await tx.CommitAsync();
    }

    public async Task<int> ExpirePendingBookingsAsync(DateTime olderThanUtc)
    {
        await using var tx = await _context.Database.BeginTransactionAsync();

        var bookings = await _context.Bookings
            .Include(b => b.BookingRooms)
            .Where(b => b.BookingStatus == "PendingPayment" && b.CreatedAt < olderThanUtc)
            .ToListAsync();

        foreach (var booking in bookings)
        {
            booking.BookingStatus = "Cancelled";

            var roomIds = booking.BookingRooms.Select(br => br.RoomId).ToList();
            var rows = await _context.RoomAvailability
                .Where(ra =>
                    roomIds.Contains(ra.RoomId) &&
                    ra.Date >= booking.CheckInDate &&
                    ra.Date < booking.CheckOutDate)
                .ToListAsync();

            foreach (var row in rows) row.IsBooked = false;
        }

        await _context.SaveChangesAsync();
        await tx.CommitAsync();

        return bookings.Count;
    }
}
