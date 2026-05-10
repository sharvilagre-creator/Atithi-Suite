using AtithiSuite.Core.Entities;

namespace AtithiSuite.Core.Interfaces;

public interface ISourceChannelRepository
{
    IQueryable<BookingSource> BookingSources { get; }
    IQueryable<TravelAgent> TravelAgents { get; }
    IQueryable<Hotel> Hotels { get; }

    void AddBookingSource(BookingSource bookingSource);
    void AddTravelAgent(TravelAgent travelAgent);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
