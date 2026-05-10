using AtithiSuite.Core.Entities;

namespace AtithiSuite.Core.Interfaces;

public interface IHotelPropertyManagementRepository
{
    IQueryable<Hotel> Hotels { get; }
    IQueryable<PropertyType> PropertyTypes { get; }
    IQueryable<Currency> Currencies { get; }
    IQueryable<HotelTimeZone> TimeZones { get; }
    IQueryable<PaymentMethod> PaymentMethods { get; }
    IQueryable<TaxProfile> TaxProfiles { get; }
    IQueryable<CancellationPolicy> CancellationPolicies { get; }
    IQueryable<Amenity> Amenities { get; }
    IQueryable<HotelOperationalSettings> HotelOperationalSettings { get; }
    IQueryable<HotelBookingPolicySettings> HotelBookingPolicySettings { get; }
    Task AddHotelAsync(Hotel hotel, CancellationToken cancellationToken = default);
    Task AddOperationalSettingsAsync(HotelOperationalSettings settings, CancellationToken cancellationToken = default);
    Task AddBookingPolicySettingsAsync(HotelBookingPolicySettings settings, CancellationToken cancellationToken = default);
    Task<bool> HotelCodeExistsAsync(string hotelCode, Guid? excludingHotelId = null, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
