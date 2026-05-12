using AtithiSuite.Core.Entities;

namespace AtithiSuite.Core.Interfaces;

public interface IBookingQuoteRepository
{
    Task<BookingQuoteData> GetQuoteDataAsync(
        Guid hotelId,
        Guid roomTypeId,
        Guid ratePlanId,
        DateOnly checkInDate,
        DateOnly checkoutDate,
        string? promoCode,
        CancellationToken cancellationToken = default);
}

public sealed class BookingQuoteData
{
    public Hotel? Hotel { get; set; }
    public HotelOperationalSettings? OperationalSettings { get; set; }
    public HotelBookingPolicySettings? BookingPolicySettings { get; set; }
    public HotelBillingSettings? BillingSettings { get; set; }
    public RoomType? RoomType { get; set; }
    public RatePlan? RatePlan { get; set; }
    public IReadOnlyList<RoomRateCalendar> RateCalendars { get; set; } = Array.Empty<RoomRateCalendar>();
    public IReadOnlyList<TaxProfile> TaxProfiles { get; set; } = Array.Empty<TaxProfile>();
    public PromoCode? PromoCode { get; set; }
    public IReadOnlyList<CancellationPolicy> CancellationPolicies { get; set; } = Array.Empty<CancellationPolicy>();
}
