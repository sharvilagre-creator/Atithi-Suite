using AtithiSuite.Core.Entities;

namespace AtithiSuite.Core.Interfaces;

public interface ISourceChannelRepository
{
    Task<IReadOnlyList<Hotel>> ListHotelsAsync(SourceChannelAccessScope accessScope, CancellationToken cancellationToken = default);
    Task<bool> HotelExistsAsync(Guid hotelId, SourceChannelAccessScope accessScope, CancellationToken cancellationToken = default);

    Task<SourceChannelRepositoryPagedResult<BookingSource>> ListBookingSourcesAsync(SourceChannelBookingSourceListQuery query, CancellationToken cancellationToken = default);
    Task<BookingSource?> GetBookingSourceAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> BookingSourceCodeExistsAsync(string bookingSourceCode, int? excludeId = null, CancellationToken cancellationToken = default);
    Task<int> CreateBookingSourceAsync(BookingSource bookingSource, CancellationToken cancellationToken = default);
    Task<bool> UpdateBookingSourceAsync(BookingSource bookingSource, CancellationToken cancellationToken = default);
    Task<bool> SoftDeleteBookingSourceAsync(int id, DateTime modifiedOnUtc, CancellationToken cancellationToken = default);

    Task<SourceChannelRepositoryPagedResult<TravelAgentRepositoryRow>> ListTravelAgentsAsync(SourceChannelTravelAgentListQuery query, CancellationToken cancellationToken = default);
    Task<TravelAgentRepositoryRow?> GetTravelAgentAsync(Guid hotelId, Guid id, SourceChannelAccessScope accessScope, CancellationToken cancellationToken = default);
    Task<bool> TravelAgentCodeExistsAsync(Guid hotelId, string agentCode, Guid? excludeId = null, CancellationToken cancellationToken = default);
    Task CreateTravelAgentAsync(TravelAgent travelAgent, CancellationToken cancellationToken = default);
    Task<bool> UpdateTravelAgentAsync(TravelAgent travelAgent, CancellationToken cancellationToken = default);
    Task<bool> SoftDeleteTravelAgentAsync(Guid hotelId, Guid id, DateTime modifiedOnUtc, SourceChannelAccessScope accessScope, CancellationToken cancellationToken = default);
}

public sealed record SourceChannelAccessScope(
    Guid? CurrentUserId,
    bool CanViewAll,
    IReadOnlyCollection<Guid>? HotelAccessIds);

public sealed record SourceChannelBookingSourceListQuery(
    string? Search,
    string? SourceType,
    string? Status,
    string? Sort,
    int Page,
    int Size);

public sealed record SourceChannelTravelAgentListQuery(
    Guid HotelId,
    string? Search,
    string? AgentType,
    string? Status,
    string? Sort,
    int Page,
    int Size,
    SourceChannelAccessScope AccessScope);

public sealed record SourceChannelRepositoryPagedResult<T>(
    IReadOnlyList<T> Items,
    int TotalCount);

public sealed class TravelAgentRepositoryRow
{
    public Guid Id { get; set; }
    public Guid HotelId { get; set; }
    public string HotelName { get; set; } = string.Empty;
    public string AgentCode { get; set; } = string.Empty;
    public string AgentName { get; set; } = string.Empty;
    public string AgentType { get; set; } = "TravelAgent";
    public string? ContactPersonName { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? BillingAddress { get; set; }
    public string? TaxRegistrationNumber { get; set; }
    public string? CommissionType { get; set; }
    public decimal? CommissionValue { get; set; }
    public int? PaymentTermsDays { get; set; }
    public string? ExternalAgentCode { get; set; }
    public string Status { get; set; } = "Active";
    public Guid? CreatedBy { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public Guid? ModifiedBy { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }
    public bool IsDeleted { get; set; }
    public string? Remarks { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}
