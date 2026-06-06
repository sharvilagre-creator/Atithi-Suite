using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.API.Tests.TestSupport;

public sealed class InMemoryBookingQuoteRepository : IBookingQuoteRepository
{
    private readonly TestDataStore _store;

    public InMemoryBookingQuoteRepository(TestDataStore store) => _store = store;

    public Task<BookingQuoteData> GetQuoteDataAsync(
        Guid hotelId,
        Guid roomTypeId,
        Guid ratePlanId,
        DateOnly checkInDate,
        DateOnly checkoutDate,
        string? promoCode,
        CancellationToken cancellationToken = default)
    {
        var ratePlan = _store.RatePlans.FirstOrDefault(row => row.HotelId == hotelId && row.Id == ratePlanId);
        if (ratePlan is not null)
        {
            AttachRatePlanPolicy(ratePlan);
        }

        var data = new BookingQuoteData
        {
            Hotel = _store.Hotels.FirstOrDefault(row => row.HotelId == hotelId),
            OperationalSettings = _store.HotelOperationalSettings.FirstOrDefault(row => row.HotelId == hotelId),
            BookingPolicySettings = _store.HotelBookingPolicySettings.FirstOrDefault(row => row.HotelId == hotelId),
            BillingSettings = _store.HotelBillingSettings.FirstOrDefault(row => row.HotelId == hotelId),
            RoomType = _store.RoomTypes.FirstOrDefault(row => row.HotelId == hotelId && row.RoomTypeId == roomTypeId),
            RatePlan = ratePlan,
            RateCalendars = _store.RoomRateCalendars
                .Where(row =>
                    row.HotelId == hotelId &&
                    row.RoomTypeId == roomTypeId &&
                    row.RatePlanId == ratePlanId &&
                    row.RateDate >= checkInDate &&
                    row.RateDate < checkoutDate)
                .ToList(),
            TaxProfiles = _store.TaxProfiles.ToList(),
            PromoCode = FindPromo(hotelId, promoCode),
            CancellationPolicies = _store.CancellationPolicies.ToList()
        };

        return Task.FromResult(data);
    }

    private void AttachRatePlanPolicy(RatePlan ratePlan)
    {
        if (ratePlan.CancellationPolicyId.HasValue)
        {
            ratePlan.CancellationPolicy = _store.CancellationPolicies.FirstOrDefault(row => row.Id == ratePlan.CancellationPolicyId.Value);
        }

        if (ratePlan.NoShowPolicyId.HasValue)
        {
            ratePlan.NoShowPolicy = _store.CancellationPolicies.FirstOrDefault(row => row.Id == ratePlan.NoShowPolicyId.Value);
        }
    }

    private PromoCode? FindPromo(Guid hotelId, string? promoCode)
    {
        if (string.IsNullOrWhiteSpace(promoCode)) return null;
        var normalized = promoCode.Trim().ToUpperInvariant();
        var promo = _store.PromoCodes.FirstOrDefault(row => row.HotelId == hotelId && string.Equals(row.Code, normalized, StringComparison.OrdinalIgnoreCase));
        return promo is null ? null : AttachPromoAssignments(promo);
    }

    private PromoCode AttachPromoAssignments(PromoCode promo)
    {
        promo.RoomTypes = _store.PromoCodeRoomTypes.Where(row => row.PromoCodeId == promo.Id).ToList();
        promo.RatePlans = _store.PromoCodeRatePlans.Where(row => row.PromoCodeId == promo.Id).ToList();
        return promo;
    }
}
