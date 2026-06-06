using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.API.Tests.TestSupport;

public sealed class InMemoryAvailabilitySearchRepository : IAvailabilitySearchRepository
{
    private readonly TestDataStore _store;

    public InMemoryAvailabilitySearchRepository(TestDataStore store) => _store = store;

    public Task<AvailabilitySearchData> GetSearchDataAsync(
        Guid hotelId,
        DateOnly checkInDate,
        DateOnly checkoutDate,
        Guid? roomTypeId,
        Guid? ratePlanId,
        string? promoCode,
        CancellationToken cancellationToken = default)
    {
        var data = new AvailabilitySearchData
        {
            Hotel = _store.Hotels.FirstOrDefault(row => row.HotelId == hotelId),
            OperationalSettings = _store.HotelOperationalSettings.FirstOrDefault(row => row.HotelId == hotelId),
            BookingPolicySettings = _store.HotelBookingPolicySettings.FirstOrDefault(row => row.HotelId == hotelId),
            RoomTypes = _store.RoomTypes
                .Where(row => row.HotelId == hotelId && (!roomTypeId.HasValue || row.RoomTypeId == roomTypeId.Value))
                .ToList(),
            RatePlans = _store.RatePlans
                .Where(row => row.HotelId == hotelId && (!ratePlanId.HasValue || row.Id == ratePlanId.Value))
                .Select(AttachRatePlanPolicy)
                .ToList(),
            Inventories = _store.RoomInventories
                .Where(row => row.HotelId == hotelId && row.InventoryDate >= checkInDate && row.InventoryDate < checkoutDate)
                .ToList(),
            RateCalendars = _store.RoomRateCalendars
                .Where(row => row.HotelId == hotelId && row.RateDate >= checkInDate && row.RateDate < checkoutDate)
                .ToList(),
            TaxProfiles = _store.TaxProfiles.ToList(),
            PromoCode = FindPromo(hotelId, promoCode),
            CancellationPolicies = _store.CancellationPolicies.ToList()
        };

        return Task.FromResult(data);
    }

    private RatePlan AttachRatePlanPolicy(RatePlan ratePlan)
    {
        if (ratePlan.CancellationPolicyId.HasValue)
        {
            ratePlan.CancellationPolicy = _store.CancellationPolicies.FirstOrDefault(row => row.Id == ratePlan.CancellationPolicyId.Value);
        }

        if (ratePlan.NoShowPolicyId.HasValue)
        {
            ratePlan.NoShowPolicy = _store.CancellationPolicies.FirstOrDefault(row => row.Id == ratePlan.NoShowPolicyId.Value);
        }

        return ratePlan;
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
