using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.API.Tests.TestSupport;

public sealed class InMemoryCommunicationRepository : ICommunicationRepository
{
    private readonly TestDataStore _store;

    public InMemoryCommunicationRepository(TestDataStore store) => _store = store;

    public Task<IReadOnlyList<Hotel>> ListHotelsAsync(Guid? currentUserId, bool canViewAll, CancellationToken cancellationToken = default)
    {
        var rows = _store.Hotels
            .Where(hotel => !hotel.IsDeleted && hotel.Status.Equals("Active", StringComparison.OrdinalIgnoreCase))
            .OrderBy(hotel => hotel.Name)
            .ToList();

        return Task.FromResult<IReadOnlyList<Hotel>>(rows);
    }

    public Task<bool> HotelExistsAsync(Guid hotelId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.Hotels.Any(hotel => hotel.HotelId == hotelId && !hotel.IsDeleted));
}
