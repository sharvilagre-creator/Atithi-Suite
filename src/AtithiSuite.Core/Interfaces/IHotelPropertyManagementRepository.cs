using AtithiSuite.Core.Entities;

namespace AtithiSuite.Core.Interfaces;

public interface IHotelPropertyManagementRepository
{
    Task<PropertySetupRepositoryPagedResult<Hotel>> ListHotelsAsync(PropertySetupHotelListQuery query, CancellationToken cancellationToken = default);
    Task<Hotel?> GetHotelGraphAsync(Guid hotelId, PropertySetupAccessScope accessScope, CancellationToken cancellationToken = default);
    Task<Hotel?> GetManageableHotelAsync(Guid hotelId, PropertySetupAccessScope accessScope, CancellationToken cancellationToken = default);
    Task SaveHotelGraphAsync(Hotel hotel, CancellationToken cancellationToken = default);
    Task<bool> HotelCodeExistsAsync(string hotelCode, Guid? excludingHotelId = null, CancellationToken cancellationToken = default);
    Task<int?> GetTimeZoneIdByCodeAsync(string timeZoneCode, CancellationToken cancellationToken = default);
    Task<string?> GetTimeZoneCodeByIdAsync(int? timeZoneId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PropertyType>> ListPropertyTypesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Currency>> ListCurrenciesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<HotelTimeZone>> ListTimeZonesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PaymentMethod>> ListPaymentMethodsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TaxProfile>> ListTaxProfilesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CancellationPolicy>> ListCancellationPoliciesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyDictionary<int, string>> GetCancellationPolicyNamesAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken = default);
    Task<bool> ActiveCancellationPoliciesExistAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken = default);
    Task<bool> ClearOtherDefaultHotelsAsync(Guid hotelId, Guid currentUserId, PropertySetupAccessScope accessScope, CancellationToken cancellationToken = default);
    Task<bool> SetHotelDefaultAsync(Guid hotelId, Guid currentUserId, PropertySetupAccessScope accessScope, CancellationToken cancellationToken = default);
    Task<bool> SetHotelStatusAsync(Guid hotelId, string status, bool isActive, bool isDeleted, Guid currentUserId, PropertySetupAccessScope accessScope, CancellationToken cancellationToken = default);

    Task<PropertySetupRepositoryPagedResult<HotelOperationalSettings>> ListOperationalSettingsAsync(PropertySetupSettingsListQuery query, CancellationToken cancellationToken = default);
    Task<HotelOperationalSettings?> GetOperationalSettingsAsync(Guid id, PropertySetupAccessScope accessScope, CancellationToken cancellationToken = default);
    Task<bool> OperationalSettingsExistsForHotelAsync(Guid hotelId, Guid? excludingId = null, CancellationToken cancellationToken = default);
    Task CreateOperationalSettingsAsync(HotelOperationalSettings settings, CancellationToken cancellationToken = default);
    Task<bool> UpdateOperationalSettingsAsync(HotelOperationalSettings settings, CancellationToken cancellationToken = default);
    Task<bool> SetOperationalSettingsStatusAsync(Guid id, string status, Guid currentUserId, PropertySetupAccessScope accessScope, CancellationToken cancellationToken = default);

    Task<PropertySetupRepositoryPagedResult<HotelBookingPolicySettings>> ListBookingPolicySettingsAsync(PropertySetupSettingsListQuery query, CancellationToken cancellationToken = default);
    Task<HotelBookingPolicySettings?> GetBookingPolicySettingsAsync(Guid id, PropertySetupAccessScope accessScope, CancellationToken cancellationToken = default);
    Task<bool> BookingPolicySettingsExistsForHotelAsync(Guid hotelId, Guid? excludingId = null, CancellationToken cancellationToken = default);
    Task CreateBookingPolicySettingsAsync(HotelBookingPolicySettings settings, CancellationToken cancellationToken = default);
    Task<bool> UpdateBookingPolicySettingsAsync(HotelBookingPolicySettings settings, CancellationToken cancellationToken = default);
    Task<bool> SetBookingPolicySettingsStatusAsync(Guid id, string status, Guid currentUserId, PropertySetupAccessScope accessScope, CancellationToken cancellationToken = default);
}

public sealed record PropertySetupAccessScope(Guid? CurrentUserId, bool CanViewAll);

public sealed record PropertySetupHotelListQuery(
    string? Search,
    Guid? OwnerId,
    int? PropertyTypeId,
    string? City,
    string? Status,
    bool? IsDefaultHotel,
    int? StarRating,
    string? Sort,
    int Page,
    int Size,
    PropertySetupAccessScope AccessScope);

public sealed record PropertySetupSettingsListQuery(
    Guid? HotelId,
    string? Search,
    string? Status,
    string? Sort,
    int Page,
    int Size,
    PropertySetupAccessScope AccessScope);

public sealed record PropertySetupRepositoryPagedResult<T>(IReadOnlyList<T> Items, int TotalCount);
