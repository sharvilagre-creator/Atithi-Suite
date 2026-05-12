using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AtithiSuite.Infrastructure.Repositories;

public sealed class AvailabilitySearchRepository : IAvailabilitySearchRepository
{
    private readonly AppDbContext _context;

    public AvailabilitySearchRepository(AppDbContext context) => _context = context;

    public async Task<AvailabilitySearchData> GetSearchDataAsync(
        Guid hotelId,
        DateOnly checkInDate,
        DateOnly checkoutDate,
        Guid? roomTypeId,
        Guid? ratePlanId,
        string? promoCode,
        CancellationToken cancellationToken = default)
    {
        var hotel = await _context.Hotels
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.HotelId == hotelId, cancellationToken);

        var operationalSettings = await _context.HotelOperationalSettings
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.HotelId == hotelId, cancellationToken);

        var bookingPolicySettings = await _context.HotelBookingPolicySettings
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.HotelId == hotelId, cancellationToken);

        var roomTypesQuery = _context.RoomTypes
            .AsNoTracking()
            .Where(x => x.HotelId == hotelId);
        if (roomTypeId.HasValue)
        {
            roomTypesQuery = roomTypesQuery.Where(x => x.RoomTypeId == roomTypeId.Value);
        }

        var ratePlansQuery = _context.RatePlans
            .AsNoTracking()
            .Include(x => x.CancellationPolicy)
            .Where(x => x.HotelId == hotelId);
        if (ratePlanId.HasValue)
        {
            ratePlansQuery = ratePlansQuery.Where(x => x.Id == ratePlanId.Value);
        }

        var inventoriesQuery = _context.RoomInventories
            .AsNoTracking()
            .Where(x => x.HotelId == hotelId && x.InventoryDate >= checkInDate && x.InventoryDate < checkoutDate);
        if (roomTypeId.HasValue)
        {
            inventoriesQuery = inventoriesQuery.Where(x => x.RoomTypeId == roomTypeId.Value);
        }

        var rateCalendarQuery = _context.RoomRateCalendars
            .AsNoTracking()
            .Where(x => x.HotelId == hotelId && x.RateDate >= checkInDate && x.RateDate < checkoutDate);
        if (roomTypeId.HasValue)
        {
            rateCalendarQuery = rateCalendarQuery.Where(x => x.RoomTypeId == roomTypeId.Value);
        }
        if (ratePlanId.HasValue)
        {
            rateCalendarQuery = rateCalendarQuery.Where(x => x.RatePlanId == ratePlanId.Value);
        }

        var normalizedPromo = NormalizePromoCode(promoCode);
        var promo = string.IsNullOrWhiteSpace(normalizedPromo)
            ? null
            : await _context.PromoCodes
                .AsNoTracking()
                .Include(x => x.RoomTypes)
                .Include(x => x.RatePlans)
                .FirstOrDefaultAsync(x => x.HotelId == hotelId && x.Code.ToUpper() == normalizedPromo, cancellationToken);

        return new AvailabilitySearchData
        {
            Hotel = hotel,
            OperationalSettings = operationalSettings,
            BookingPolicySettings = bookingPolicySettings,
            RoomTypes = await roomTypesQuery.ToListAsync(cancellationToken),
            RatePlans = await ratePlansQuery.ToListAsync(cancellationToken),
            Inventories = await inventoriesQuery.ToListAsync(cancellationToken),
            RateCalendars = await rateCalendarQuery.ToListAsync(cancellationToken),
            TaxProfiles = await _context.TaxProfiles.AsNoTracking().ToListAsync(cancellationToken),
            PromoCode = promo,
            CancellationPolicies = await _context.CancellationPolicies.AsNoTracking().ToListAsync(cancellationToken),
        };
    }

    private static string? NormalizePromoCode(string? promoCode) =>
        string.IsNullOrWhiteSpace(promoCode) ? null : promoCode.Trim().ToUpperInvariant();
}
