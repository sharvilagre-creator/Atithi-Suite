using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Data;

namespace AtithiSuite.Infrastructure.Repositories;

public sealed class SourceChannelRepository : ISourceChannelRepository
{
    private readonly AppDbContext _context;

    public SourceChannelRepository(AppDbContext context) => _context = context;

    public IQueryable<BookingSource> BookingSources => _context.BookingSources;
    public IQueryable<TravelAgent> TravelAgents => _context.TravelAgents;
    public IQueryable<Hotel> Hotels => _context.Hotels;

    public void AddBookingSource(BookingSource bookingSource) => _context.BookingSources.Add(bookingSource);
    public void AddTravelAgent(TravelAgent travelAgent) => _context.TravelAgents.Add(travelAgent);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _context.SaveChangesAsync(cancellationToken);
}
