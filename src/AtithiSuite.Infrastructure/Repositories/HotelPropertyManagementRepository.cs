using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AtithiSuite.Infrastructure.Repositories;

public sealed class HotelPropertyManagementRepository : IHotelPropertyManagementRepository
{
    private readonly AppDbContext _context;

    public HotelPropertyManagementRepository(AppDbContext context) => _context = context;

    public IQueryable<Hotel> Hotels => _context.Hotels;
    public IQueryable<PropertyType> PropertyTypes => _context.PropertyTypes;
    public IQueryable<Currency> Currencies => _context.Currencies;
    public IQueryable<HotelTimeZone> TimeZones => _context.TimeZones;
    public IQueryable<PaymentMethod> PaymentMethods => _context.PaymentMethods;
    public IQueryable<TaxProfile> TaxProfiles => _context.TaxProfiles;
    public IQueryable<CancellationPolicy> CancellationPolicies => _context.CancellationPolicies;
    public IQueryable<Amenity> Amenities => _context.Amenities;
    public IQueryable<HotelOperationalSettings> HotelOperationalSettings => _context.HotelOperationalSettings;
    public IQueryable<HotelBookingPolicySettings> HotelBookingPolicySettings => _context.HotelBookingPolicySettings;

    public async Task AddHotelAsync(Hotel hotel, CancellationToken cancellationToken = default) =>
        await _context.Hotels.AddAsync(hotel, cancellationToken);

    public async Task AddOperationalSettingsAsync(HotelOperationalSettings settings, CancellationToken cancellationToken = default) =>
        await _context.HotelOperationalSettings.AddAsync(settings, cancellationToken);

    public async Task AddBookingPolicySettingsAsync(HotelBookingPolicySettings settings, CancellationToken cancellationToken = default) =>
        await _context.HotelBookingPolicySettings.AddAsync(settings, cancellationToken);

    public async Task<bool> HotelCodeExistsAsync(string hotelCode, Guid? excludingHotelId = null, CancellationToken cancellationToken = default)
    {
        var normalized = hotelCode.Trim().ToUpperInvariant();
        return await _context.Hotels.AnyAsync(
            h => h.HotelCode == normalized && !h.IsDeleted && (!excludingHotelId.HasValue || h.HotelId != excludingHotelId),
            cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _context.SaveChangesAsync(cancellationToken);
}
