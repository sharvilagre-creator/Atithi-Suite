using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.API.Tests.TestSupport;

public sealed class InMemorySourceChannelRepository : ISourceChannelRepository
{
    private readonly TestDataStore _store;

    public InMemorySourceChannelRepository(TestDataStore store) => _store = store;

    public Task<IReadOnlyList<Hotel>> ListHotelsAsync(SourceChannelAccessScope accessScope, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Hotel>>(AccessibleHotels(accessScope).OrderBy(row => row.Name).ToList());

    public Task<bool> HotelExistsAsync(Guid hotelId, SourceChannelAccessScope accessScope, CancellationToken cancellationToken = default) =>
        Task.FromResult(AccessibleHotels(accessScope).Any(row => row.HotelId == hotelId));

    public Task<SourceChannelRepositoryPagedResult<BookingSource>> ListBookingSourcesAsync(SourceChannelBookingSourceListQuery query, CancellationToken cancellationToken = default)
    {
        var rows = _store.BookingSources
            .Where(row => !row.IsDeleted)
            .Where(row => string.IsNullOrWhiteSpace(query.SourceType) || Same(row.SourceType, query.SourceType))
            .Where(row => string.IsNullOrWhiteSpace(query.Status) || Same(row.Status, query.Status))
            .Where(row => MatchesSearch(query.Search, row.BookingSourceCode, row.BookingSourceName, row.SourceType, row.ExternalSourceCode))
            .OrderBy(row => row.DisplayOrder)
            .ThenBy(row => row.BookingSourceName)
            .ToList();

        return Task.FromResult(new SourceChannelRepositoryPagedResult<BookingSource>(
            Page(rows, query.Page, query.Size).ToList(),
            rows.Count));
    }

    public Task<BookingSource?> GetBookingSourceAsync(int id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.BookingSources.FirstOrDefault(row => row.Id == id && !row.IsDeleted));

    public Task<bool> BookingSourceCodeExistsAsync(string bookingSourceCode, int? excludeId = null, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.BookingSources.Any(row => !row.IsDeleted && Same(row.BookingSourceCode, bookingSourceCode) && row.Id != excludeId));

    public Task<int> CreateBookingSourceAsync(BookingSource bookingSource, CancellationToken cancellationToken = default)
    {
        bookingSource.Id = NextInt(_store.BookingSources.Select(row => row.Id));
        bookingSource.CreatedOnUtc = bookingSource.CreatedOnUtc == default ? DateTime.UtcNow : bookingSource.CreatedOnUtc;
        _store.BookingSources.Add(bookingSource);
        return Task.FromResult(bookingSource.Id);
    }

    public Task<bool> UpdateBookingSourceAsync(BookingSource bookingSource, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.BookingSources.Any(row => row.Id == bookingSource.Id && !row.IsDeleted));

    public Task<bool> SoftDeleteBookingSourceAsync(int id, DateTime modifiedOnUtc, CancellationToken cancellationToken = default)
    {
        var row = _store.BookingSources.FirstOrDefault(item => item.Id == id && !item.IsDeleted);
        if (row is null) return Task.FromResult(false);
        row.IsDeleted = true;
        row.Status = "Inactive";
        row.ModifiedOnUtc = modifiedOnUtc;
        return Task.FromResult(true);
    }

    public Task<SourceChannelRepositoryPagedResult<TravelAgentRepositoryRow>> ListTravelAgentsAsync(SourceChannelTravelAgentListQuery query, CancellationToken cancellationToken = default)
    {
        var allowedHotels = AccessibleHotels(query.AccessScope).Select(row => row.HotelId).ToHashSet();
        var rows = _store.TravelAgents
            .Where(row => row.HotelId == query.HotelId && allowedHotels.Contains(row.HotelId) && !row.IsDeleted)
            .Where(row => string.IsNullOrWhiteSpace(query.AgentType) || Same(row.AgentType, query.AgentType))
            .Where(row => string.IsNullOrWhiteSpace(query.Status) || Same(row.Status, query.Status))
            .Where(row => MatchesSearch(query.Search, row.AgentCode, row.AgentName, row.AgentType, row.Email, row.ExternalAgentCode))
            .OrderBy(row => row.AgentName)
            .Select(ToRow)
            .ToList();

        return Task.FromResult(new SourceChannelRepositoryPagedResult<TravelAgentRepositoryRow>(
            Page(rows, query.Page, query.Size).ToList(),
            rows.Count));
    }

    public Task<TravelAgentRepositoryRow?> GetTravelAgentAsync(Guid hotelId, Guid id, SourceChannelAccessScope accessScope, CancellationToken cancellationToken = default)
    {
        var allowed = AccessibleHotels(accessScope).Any(row => row.HotelId == hotelId);
        var agent = allowed ? _store.TravelAgents.FirstOrDefault(row => row.HotelId == hotelId && row.Id == id && !row.IsDeleted) : null;
        return Task.FromResult(agent is null ? null : ToRow(agent));
    }

    public Task<bool> TravelAgentCodeExistsAsync(Guid hotelId, string agentCode, Guid? excludeId = null, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.TravelAgents.Any(row =>
            row.HotelId == hotelId &&
            !row.IsDeleted &&
            Same(row.AgentCode, agentCode) &&
            row.Id != excludeId));

    public Task CreateTravelAgentAsync(TravelAgent travelAgent, CancellationToken cancellationToken = default)
    {
        travelAgent.CreatedOnUtc = travelAgent.CreatedOnUtc == default ? DateTime.UtcNow : travelAgent.CreatedOnUtc;
        _store.TravelAgents.Add(travelAgent);
        return Task.CompletedTask;
    }

    public Task<bool> UpdateTravelAgentAsync(TravelAgent travelAgent, CancellationToken cancellationToken = default)
    {
        var row = _store.TravelAgents.FirstOrDefault(item => item.HotelId == travelAgent.HotelId && item.Id == travelAgent.Id && !item.IsDeleted);
        if (row is null) return Task.FromResult(false);
        row.AgentCode = travelAgent.AgentCode;
        row.AgentName = travelAgent.AgentName;
        row.AgentType = travelAgent.AgentType;
        row.ContactPersonName = travelAgent.ContactPersonName;
        row.Email = travelAgent.Email;
        row.Phone = travelAgent.Phone;
        row.BillingAddress = travelAgent.BillingAddress;
        row.TaxRegistrationNumber = travelAgent.TaxRegistrationNumber;
        row.CommissionType = travelAgent.CommissionType;
        row.CommissionValue = travelAgent.CommissionValue;
        row.PaymentTermsDays = travelAgent.PaymentTermsDays;
        row.ExternalAgentCode = travelAgent.ExternalAgentCode;
        row.Status = travelAgent.Status;
        row.ModifiedOnUtc = DateTime.UtcNow;
        row.Remarks = travelAgent.Remarks;
        return Task.FromResult(true);
    }

    public Task<bool> SoftDeleteTravelAgentAsync(Guid hotelId, Guid id, DateTime modifiedOnUtc, SourceChannelAccessScope accessScope, CancellationToken cancellationToken = default)
    {
        var allowed = AccessibleHotels(accessScope).Any(row => row.HotelId == hotelId);
        var row = allowed ? _store.TravelAgents.FirstOrDefault(item => item.HotelId == hotelId && item.Id == id && !item.IsDeleted) : null;
        if (row is null) return Task.FromResult(false);
        row.IsDeleted = true;
        row.Status = "Inactive";
        row.ModifiedOnUtc = modifiedOnUtc;
        return Task.FromResult(true);
    }

    private IEnumerable<Hotel> AccessibleHotels(SourceChannelAccessScope accessScope)
    {
        var hotels = _store.Hotels.Where(row => !row.IsDeleted);
        if (accessScope.CanViewAll) return hotels;

        var accessIds = accessScope.HotelAccessIds?.ToHashSet() ?? [];
        return hotels.Where(row =>
            accessIds.Contains(row.HotelId) ||
            (accessScope.CurrentUserId.HasValue && row.OwnerId == accessScope.CurrentUserId.Value) ||
            _store.HotelStaffAssignments.Any(assignment =>
                accessScope.CurrentUserId.HasValue &&
                assignment.UserId == accessScope.CurrentUserId.Value &&
                assignment.HotelId == row.HotelId &&
                assignment.CanAccessHotel &&
                Same(assignment.Status, "Active")));
    }

    private TravelAgentRepositoryRow ToRow(TravelAgent row)
    {
        var hotel = _store.Hotels.FirstOrDefault(item => item.HotelId == row.HotelId);
        return new TravelAgentRepositoryRow
        {
            Id = row.Id,
            HotelId = row.HotelId,
            HotelName = hotel?.Name ?? string.Empty,
            AgentCode = row.AgentCode,
            AgentName = row.AgentName,
            AgentType = row.AgentType,
            ContactPersonName = row.ContactPersonName,
            Email = row.Email,
            Phone = row.Phone,
            BillingAddress = row.BillingAddress,
            TaxRegistrationNumber = row.TaxRegistrationNumber,
            CommissionType = row.CommissionType,
            CommissionValue = row.CommissionValue,
            PaymentTermsDays = row.PaymentTermsDays,
            ExternalAgentCode = row.ExternalAgentCode,
            Status = row.Status,
            CreatedBy = row.CreatedBy,
            CreatedOnUtc = row.CreatedOnUtc,
            ModifiedBy = row.ModifiedBy,
            ModifiedOnUtc = row.ModifiedOnUtc,
            IsDeleted = row.IsDeleted,
            Remarks = row.Remarks,
            RowVersion = row.RowVersion
        };
    }

    private static IEnumerable<T> Page<T>(IReadOnlyList<T> rows, int page, int size) =>
        rows.Skip((Math.Max(1, page) - 1) * Math.Clamp(size <= 0 ? 20 : size, 1, 100))
            .Take(Math.Clamp(size <= 0 ? 20 : size, 1, 100));

    private static int NextInt(IEnumerable<int> values) =>
        values.DefaultIfEmpty(0).Max() + 1;

    private static bool MatchesSearch(string? search, params string?[] values)
    {
        if (string.IsNullOrWhiteSpace(search)) return true;
        var term = search.Trim();
        return values.Any(value => value?.Contains(term, StringComparison.OrdinalIgnoreCase) == true);
    }

    private static bool Same(string? left, string? right) =>
        string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
}
