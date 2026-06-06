using AtithiSuite.Core.Entities;

namespace AtithiSuite.Core.Interfaces;

public interface ICommunicationRepository
{
    Task<IReadOnlyList<Hotel>> ListHotelsAsync(Guid? currentUserId, bool canViewAll, CancellationToken cancellationToken = default);
    Task<bool> HotelExistsAsync(Guid hotelId, CancellationToken cancellationToken = default);
}
