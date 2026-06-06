using AtithiSuite.Core.Entities;

namespace AtithiSuite.Core.Interfaces;

public interface IBookingRepository
{
    Task<Booking?> GetByIdAsync(Guid bookingId);
    Task<List<Booking>> GetByCustomerAsync(Guid customerId);
    Task<List<Booking>> GetByHotelAsync(Guid hotelId);
    Task<Guid> CreateAsync(Booking booking, Guid roomTypeId);
    Task UpdateStatusAsync(Guid bookingId, string status);
    Task UpdateStatusAndReleaseInventoryAsync(Guid bookingId, string status);
    Task RecordPaymentAndUpdateStatusAsync(Payment payment, string bookingStatus);
    Task RecordPaymentCancelAndReleaseInventoryAsync(Payment payment, string bookingStatus);
    Task<int> ExpirePendingBookingsAsync(DateTime olderThanUtc);
}
