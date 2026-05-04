using AtithiSuite.Core.Entities;

namespace AtithiSuite.Core.Interfaces;

public interface IReviewRepository
{
    Task<bool> ExistsForBookingAsync(Guid bookingId);
    Task CreateAsync(Review review);
    Task<IList<Review>> GetByHotelAsync(Guid hotelId);
}
