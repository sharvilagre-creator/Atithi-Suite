using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AtithiSuite.Infrastructure.Repositories;

public class ReviewRepository : IReviewRepository
{
    private readonly AppDbContext _context;

    public ReviewRepository(AppDbContext context) => _context = context;

    public Task<bool> ExistsForBookingAsync(Guid bookingId)
        => _context.Reviews.AnyAsync(r => r.BookingId == bookingId);

    public async Task CreateAsync(Review review)
    {
        _context.Reviews.Add(review);
        await _context.SaveChangesAsync();
    }

    public async Task<IList<Review>> GetByHotelAsync(Guid hotelId)
        => await _context.Reviews
            .Include(r => r.User)
            .Where(r => r.HotelId == hotelId)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();
}
