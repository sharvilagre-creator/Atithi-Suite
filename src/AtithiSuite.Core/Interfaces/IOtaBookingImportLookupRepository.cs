namespace AtithiSuite.Core.Interfaces;

public interface IOtaBookingImportLookupRepository
{
    Task<int?> ResolveBookingSourceIdAsync(CancellationToken cancellationToken = default);
    Task<int?> ResolveCustomerTypeIdAsync(CancellationToken cancellationToken = default);
    Task<int?> ResolveGuestTypeIdAsync(CancellationToken cancellationToken = default);
    Task<Guid?> ResolveTravelAgentIdAsync(
        Guid hotelId,
        string? channelCode,
        string? channelName,
        string? externalHotelCode,
        CancellationToken cancellationToken = default);
}
