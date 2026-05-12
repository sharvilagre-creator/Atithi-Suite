using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AtithiSuite.Infrastructure.Repositories;

public sealed class BookingQuoteRepository : IBookingQuoteRepository
{
    private readonly AppDbContext _context;

    public BookingQuoteRepository(AppDbContext context) => _context = context;

    public async Task<BookingQuoteData> GetQuoteDataAsync(
        Guid hotelId,
        Guid roomTypeId,
        Guid ratePlanId,
        DateOnly checkInDate,
        DateOnly checkoutDate,
        string? promoCode,
        CancellationToken cancellationToken = default)
    {
        var hotel = await _context.Hotels
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.HotelId == hotelId, cancellationToken);

        var roomType = await _context.RoomTypes
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.HotelId == hotelId && x.RoomTypeId == roomTypeId, cancellationToken);

        var ratePlan = await _context.RatePlans
            .AsNoTracking()
            .Include(x => x.CancellationPolicy)
            .Include(x => x.NoShowPolicy)
            .FirstOrDefaultAsync(x => x.HotelId == hotelId && x.Id == ratePlanId, cancellationToken);

        var normalizedPromo = NormalizePromoCode(promoCode);
        var promo = string.IsNullOrWhiteSpace(normalizedPromo)
            ? null
            : await _context.PromoCodes
                .AsNoTracking()
                .Include(x => x.RoomTypes)
                .Include(x => x.RatePlans)
                .FirstOrDefaultAsync(x => x.HotelId == hotelId && x.Code.ToUpper() == normalizedPromo, cancellationToken);

        return new BookingQuoteData
        {
            Hotel = hotel,
            OperationalSettings = await _context.HotelOperationalSettings
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.HotelId == hotelId, cancellationToken),
            BookingPolicySettings = await _context.HotelBookingPolicySettings
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.HotelId == hotelId, cancellationToken),
            BillingSettings = await _context.HotelBillingSettings
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.HotelId == hotelId, cancellationToken),
            RoomType = roomType,
            RatePlan = ratePlan,
            RateCalendars = await _context.RoomRateCalendars
                .AsNoTracking()
                .Where(x =>
                    x.HotelId == hotelId &&
                    x.RoomTypeId == roomTypeId &&
                    x.RatePlanId == ratePlanId &&
                    x.RateDate >= checkInDate &&
                    x.RateDate < checkoutDate)
                .ToListAsync(cancellationToken),
            TaxProfiles = await _context.TaxProfiles
                .AsNoTracking()
                .ToListAsync(cancellationToken),
            PromoCode = promo,
            CancellationPolicies = await _context.CancellationPolicies
                .AsNoTracking()
                .ToListAsync(cancellationToken),
        };
    }

    private static string? NormalizePromoCode(string? promoCode) =>
        string.IsNullOrWhiteSpace(promoCode) ? null : promoCode.Trim().ToUpperInvariant();
}
