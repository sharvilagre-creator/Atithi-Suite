using AtithiSuite.Core.Entities;

namespace AtithiSuite.Core.Interfaces;

public interface IAvailabilitySearchRepository
{
    Task<AvailabilitySearchData> GetSearchDataAsync(
        Guid hotelId,
        DateOnly checkInDate,
        DateOnly checkoutDate,
        Guid? roomTypeId,
        Guid? ratePlanId,
        string? promoCode,
        CancellationToken cancellationToken = default);
}

public sealed class AvailabilitySearchData
{
    public Hotel? Hotel { get; set; }
    public HotelOperationalSettings? OperationalSettings { get; set; }
    public HotelBookingPolicySettings? BookingPolicySettings { get; set; }
    public IReadOnlyList<RoomType> RoomTypes { get; set; } = Array.Empty<RoomType>();
    public IReadOnlyList<RatePlan> RatePlans { get; set; } = Array.Empty<RatePlan>();
    public IReadOnlyList<RoomInventory> Inventories { get; set; } = Array.Empty<RoomInventory>();
    public IReadOnlyList<RoomRateCalendar> RateCalendars { get; set; } = Array.Empty<RoomRateCalendar>();
    public IReadOnlyList<TaxProfile> TaxProfiles { get; set; } = Array.Empty<TaxProfile>();
    public PromoCode? PromoCode { get; set; }
    public IReadOnlyList<CancellationPolicy> CancellationPolicies { get; set; } = Array.Empty<CancellationPolicy>();
}
