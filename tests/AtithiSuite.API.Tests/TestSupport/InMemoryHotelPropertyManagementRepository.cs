using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.API.Tests.TestSupport;

public sealed class InMemoryHotelPropertyManagementRepository : IHotelPropertyManagementRepository
{
    private readonly TestDataStore _store;

    public InMemoryHotelPropertyManagementRepository(TestDataStore store) => _store = store;

    public Task<PropertySetupRepositoryPagedResult<Hotel>> ListHotelsAsync(PropertySetupHotelListQuery query, CancellationToken cancellationToken = default)
    {
        var rows = AccessibleHotels(query.AccessScope)
            .Where(row => !query.OwnerId.HasValue || row.OwnerId == query.OwnerId.Value)
            .Where(row => !query.PropertyTypeId.HasValue || row.PropertyTypeId == query.PropertyTypeId.Value)
            .Where(row => string.IsNullOrWhiteSpace(query.City) || row.PrimaryAddress?.City?.Contains(query.City, StringComparison.OrdinalIgnoreCase) == true)
            .Where(row => string.IsNullOrWhiteSpace(query.Status) || Same(row.Status, query.Status))
            .Where(row => !query.IsDefaultHotel.HasValue || row.IsDefaultHotel == query.IsDefaultHotel.Value)
            .Where(row => !query.StarRating.HasValue || row.StarRating == query.StarRating.Value)
            .Where(row => MatchesSearch(query.Search, row.HotelCode, row.Name, row.LegalName, row.PrimaryAddress?.City))
            .ToList();

        rows = SortHotels(rows, query.Sort);
        return Task.FromResult(Paged(rows, query.Page, query.Size));
    }

    public Task<Hotel?> GetHotelGraphAsync(Guid hotelId, PropertySetupAccessScope accessScope, CancellationToken cancellationToken = default)
    {
        var hotel = AccessibleHotels(accessScope).FirstOrDefault(row => row.HotelId == hotelId);
        return Task.FromResult(hotel is null ? null : AttachGraph(hotel));
    }

    public Task<Hotel?> GetManageableHotelAsync(Guid hotelId, PropertySetupAccessScope accessScope, CancellationToken cancellationToken = default) =>
        GetHotelGraphAsync(hotelId, accessScope, cancellationToken);

    public Task SaveHotelGraphAsync(Hotel hotel, CancellationToken cancellationToken = default)
    {
        var existing = _store.Hotels.FirstOrDefault(row => row.HotelId == hotel.HotelId);
        if (existing is null)
        {
            _store.Hotels.Add(hotel);
        }

        SaveChildren(hotel);
        return Task.CompletedTask;
    }

    public Task<bool> HotelCodeExistsAsync(string hotelCode, Guid? excludingHotelId = null, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.Hotels.Any(row =>
            !row.IsDeleted &&
            Same(row.HotelCode, hotelCode) &&
            row.HotelId != excludingHotelId));

    public Task<int?> GetTimeZoneIdByCodeAsync(string timeZoneCode, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.TimeZones.Where(row => Same(row.TimeZoneCode, timeZoneCode)).Select(row => (int?)row.Id).FirstOrDefault());

    public Task<string?> GetTimeZoneCodeByIdAsync(int? timeZoneId, CancellationToken cancellationToken = default) =>
        Task.FromResult(timeZoneId.HasValue
            ? _store.TimeZones.Where(row => row.Id == timeZoneId.Value).Select(row => row.TimeZoneCode).FirstOrDefault()
            : null);

    public Task<IReadOnlyList<PropertyType>> ListPropertyTypesAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<PropertyType>>(_store.PropertyTypes.ToList());

    public Task<IReadOnlyList<Currency>> ListCurrenciesAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Currency>>(_store.Currencies.ToList());

    public Task<IReadOnlyList<HotelTimeZone>> ListTimeZonesAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<HotelTimeZone>>(_store.TimeZones.ToList());

    public Task<IReadOnlyList<PaymentMethod>> ListPaymentMethodsAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<PaymentMethod>>(_store.PaymentMethods.ToList());

    public Task<IReadOnlyList<TaxProfile>> ListTaxProfilesAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<TaxProfile>>(_store.TaxProfiles.ToList());

    public Task<IReadOnlyList<CancellationPolicy>> ListCancellationPoliciesAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<CancellationPolicy>>(_store.CancellationPolicies.ToList());

    public Task<IReadOnlyDictionary<int, string>> GetCancellationPolicyNamesAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyDictionary<int, string>>(_store.CancellationPolicies
            .Where(row => ids.Contains(row.Id))
            .ToDictionary(row => row.Id, row => row.PolicyName));

    public Task<bool> ActiveCancellationPoliciesExistAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken = default) =>
        Task.FromResult(ids.All(id => _store.CancellationPolicies.Any(row => row.Id == id && Same(row.Status, "Active"))));

    public Task<bool> ClearOtherDefaultHotelsAsync(Guid hotelId, Guid currentUserId, PropertySetupAccessScope accessScope, CancellationToken cancellationToken = default)
    {
        var accessibleIds = AccessibleHotels(accessScope).Select(row => row.HotelId).ToHashSet();
        foreach (var row in _store.Hotels.Where(row => row.HotelId != hotelId && accessibleIds.Contains(row.HotelId)))
        {
            row.IsDefaultHotel = false;
            row.ModifiedBy = currentUserId;
            row.ModifiedOnUtc = DateTime.UtcNow;
        }

        return Task.FromResult(true);
    }

    public Task<bool> SetHotelDefaultAsync(Guid hotelId, Guid currentUserId, PropertySetupAccessScope accessScope, CancellationToken cancellationToken = default)
    {
        var hotel = AccessibleHotels(accessScope).FirstOrDefault(row => row.HotelId == hotelId);
        if (hotel is null) return Task.FromResult(false);
        if (!hotel.IsActive || !Same(hotel.Status, "Active") || hotel.IsDeleted) return Task.FromResult(false);

        foreach (var row in AccessibleHotels(accessScope))
        {
            row.IsDefaultHotel = row.HotelId == hotelId;
            row.ModifiedBy = currentUserId;
            row.ModifiedOnUtc = DateTime.UtcNow;
        }

        return Task.FromResult(true);
    }

    public Task<bool> SetHotelStatusAsync(Guid hotelId, string status, bool isActive, bool isDeleted, Guid currentUserId, PropertySetupAccessScope accessScope, CancellationToken cancellationToken = default)
    {
        var hotel = AccessibleHotels(accessScope).FirstOrDefault(row => row.HotelId == hotelId);
        if (hotel is null) return Task.FromResult(false);
        hotel.Status = status;
        hotel.IsActive = isActive;
        hotel.IsDeleted = isDeleted;
        if (!isActive || isDeleted || !Same(status, "Active"))
        {
            hotel.IsDefaultHotel = false;
        }
        hotel.ModifiedBy = currentUserId;
        hotel.ModifiedOnUtc = DateTime.UtcNow;
        hotel.DeletedBy = isDeleted ? currentUserId : null;
        hotel.DeletedOnUtc = isDeleted ? DateTime.UtcNow : null;
        return Task.FromResult(true);
    }

    public Task<PropertySetupRepositoryPagedResult<HotelOperationalSettings>> ListOperationalSettingsAsync(PropertySetupSettingsListQuery query, CancellationToken cancellationToken = default)
    {
        var hotelIds = AccessibleHotels(query.AccessScope).Select(row => row.HotelId).ToHashSet();
        var rows = _store.HotelOperationalSettings
            .Where(row => hotelIds.Contains(row.HotelId))
            .Where(row => !query.HotelId.HasValue || row.HotelId == query.HotelId.Value)
            .Where(row => string.IsNullOrWhiteSpace(query.Status) || Same(row.Status, query.Status))
            .Where(row => MatchesSearch(query.Search, HotelFor(row.HotelId)?.Name, HotelFor(row.HotelId)?.HotelCode, row.DefaultRoomStatusOnCheckout))
            .OrderBy(row => HotelFor(row.HotelId)?.Name)
            .Select(AttachHotel)
            .ToList();

        return Task.FromResult(Paged(rows, query.Page, query.Size));
    }

    public Task<HotelOperationalSettings?> GetOperationalSettingsAsync(Guid id, PropertySetupAccessScope accessScope, CancellationToken cancellationToken = default)
    {
        var hotelIds = AccessibleHotels(accessScope).Select(row => row.HotelId).ToHashSet();
        var row = _store.HotelOperationalSettings.FirstOrDefault(item => item.Id == id && hotelIds.Contains(item.HotelId));
        return Task.FromResult(row is null ? null : AttachHotel(row));
    }

    public Task<bool> OperationalSettingsExistsForHotelAsync(Guid hotelId, Guid? excludingId = null, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.HotelOperationalSettings.Any(row => row.HotelId == hotelId && row.Id != excludingId && !Same(row.Status, "Inactive")));

    public Task CreateOperationalSettingsAsync(HotelOperationalSettings settings, CancellationToken cancellationToken = default)
    {
        settings.Hotel = HotelFor(settings.HotelId) ?? settings.Hotel;
        _store.HotelOperationalSettings.Add(settings);
        return Task.CompletedTask;
    }

    public Task<bool> UpdateOperationalSettingsAsync(HotelOperationalSettings settings, CancellationToken cancellationToken = default)
    {
        var row = _store.HotelOperationalSettings.FirstOrDefault(item => item.Id == settings.Id);
        if (row is null) return Task.FromResult(false);
        return Task.FromResult(true);
    }

    public Task<bool> SetOperationalSettingsStatusAsync(Guid id, string status, Guid currentUserId, PropertySetupAccessScope accessScope, CancellationToken cancellationToken = default)
    {
        var hotelIds = AccessibleHotels(accessScope).Select(row => row.HotelId).ToHashSet();
        var row = _store.HotelOperationalSettings.FirstOrDefault(item => item.Id == id && hotelIds.Contains(item.HotelId));
        if (row is null) return Task.FromResult(false);
        row.Status = status;
        row.ModifiedBy = currentUserId;
        row.ModifiedOnUtc = DateTime.UtcNow;
        return Task.FromResult(true);
    }

    public Task<PropertySetupRepositoryPagedResult<HotelBookingPolicySettings>> ListBookingPolicySettingsAsync(PropertySetupSettingsListQuery query, CancellationToken cancellationToken = default)
    {
        var hotelIds = AccessibleHotels(query.AccessScope).Select(row => row.HotelId).ToHashSet();
        var rows = _store.HotelBookingPolicySettings
            .Where(row => hotelIds.Contains(row.HotelId))
            .Where(row => !query.HotelId.HasValue || row.HotelId == query.HotelId.Value)
            .Where(row => string.IsNullOrWhiteSpace(query.Status) || Same(row.Status, query.Status))
            .Where(row => MatchesSearch(query.Search, HotelFor(row.HotelId)?.Name, HotelFor(row.HotelId)?.HotelCode, row.TermsAndConditions, row.PrivacyPolicyText))
            .OrderBy(row => HotelFor(row.HotelId)?.Name)
            .Select(AttachHotel)
            .ToList();

        return Task.FromResult(Paged(rows, query.Page, query.Size));
    }

    public Task<HotelBookingPolicySettings?> GetBookingPolicySettingsAsync(Guid id, PropertySetupAccessScope accessScope, CancellationToken cancellationToken = default)
    {
        var hotelIds = AccessibleHotels(accessScope).Select(row => row.HotelId).ToHashSet();
        var row = _store.HotelBookingPolicySettings.FirstOrDefault(item => item.Id == id && hotelIds.Contains(item.HotelId));
        return Task.FromResult(row is null ? null : AttachHotel(row));
    }

    public Task<bool> BookingPolicySettingsExistsForHotelAsync(Guid hotelId, Guid? excludingId = null, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.HotelBookingPolicySettings.Any(row => row.HotelId == hotelId && row.Id != excludingId && !Same(row.Status, "Inactive")));

    public Task CreateBookingPolicySettingsAsync(HotelBookingPolicySettings settings, CancellationToken cancellationToken = default)
    {
        settings.Hotel = HotelFor(settings.HotelId) ?? settings.Hotel;
        _store.HotelBookingPolicySettings.Add(settings);
        return Task.CompletedTask;
    }

    public Task<bool> UpdateBookingPolicySettingsAsync(HotelBookingPolicySettings settings, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.HotelBookingPolicySettings.Any(row => row.Id == settings.Id));

    public Task<bool> SetBookingPolicySettingsStatusAsync(Guid id, string status, Guid currentUserId, PropertySetupAccessScope accessScope, CancellationToken cancellationToken = default)
    {
        var hotelIds = AccessibleHotels(accessScope).Select(row => row.HotelId).ToHashSet();
        var row = _store.HotelBookingPolicySettings.FirstOrDefault(item => item.Id == id && hotelIds.Contains(item.HotelId));
        if (row is null) return Task.FromResult(false);
        row.Status = status;
        row.ModifiedBy = currentUserId;
        row.ModifiedOnUtc = DateTime.UtcNow;
        return Task.FromResult(true);
    }

    private Hotel AttachGraph(Hotel hotel)
    {
        hotel.Addresses = _store.HotelAddresses.Where(row => row.HotelId == hotel.HotelId).ToList();
        hotel.Contacts = _store.HotelContacts.Where(row => row.HotelId == hotel.HotelId).ToList();
        hotel.TaxRegistrations = _store.HotelTaxRegistrations.Where(row => row.HotelId == hotel.HotelId).ToList();
        hotel.OperationalSettings = _store.HotelOperationalSettings.FirstOrDefault(row => row.HotelId == hotel.HotelId);
        hotel.BookingPolicySettings = _store.HotelBookingPolicySettings.FirstOrDefault(row => row.HotelId == hotel.HotelId);
        hotel.BillingSettings = _store.HotelBillingSettings.FirstOrDefault(row => row.HotelId == hotel.HotelId);
        hotel.NumberSequences = _store.HotelNumberSequences.Where(row => row.HotelId == hotel.HotelId).ToList();
        hotel.Buildings = _store.Buildings.Where(row => row.HotelId == hotel.HotelId).ToList();
        hotel.HotelAmenities = _store.HotelAmenities.Where(row => row.HotelId == hotel.HotelId).ToList();
        if (hotel.OperationalSettings is not null) hotel.OperationalSettings.Hotel = hotel;
        if (hotel.BookingPolicySettings is not null) hotel.BookingPolicySettings.Hotel = hotel;
        if (hotel.BillingSettings is not null) hotel.BillingSettings.Hotel = hotel;
        return hotel;
    }

    private void SaveChildren(Hotel hotel)
    {
        AssignBuildingIds(hotel.Buildings);
        ReplaceByHotel(_store.HotelAddresses, hotel.HotelId, hotel.Addresses);
        ReplaceByHotel(_store.HotelContacts, hotel.HotelId, hotel.Contacts);
        ReplaceByHotel(_store.HotelTaxRegistrations, hotel.HotelId, hotel.TaxRegistrations);
        ReplaceSingle(_store.HotelOperationalSettings, hotel.HotelId, hotel.OperationalSettings);
        ReplaceSingle(_store.HotelBookingPolicySettings, hotel.HotelId, hotel.BookingPolicySettings);
        ReplaceSingle(_store.HotelBillingSettings, hotel.HotelId, hotel.BillingSettings);
        ReplaceByHotel(_store.HotelNumberSequences, hotel.HotelId, hotel.NumberSequences);
        ReplaceByHotel(_store.Buildings, hotel.HotelId, hotel.Buildings);
        ReplaceByHotel(_store.HotelAmenities, hotel.HotelId, hotel.HotelAmenities);
    }

    private void AssignBuildingIds(IEnumerable<Building> buildings)
    {
        var next = _store.Buildings.Select(row => row.Id).DefaultIfEmpty(0).Max() + 1;
        foreach (var row in buildings.Where(row => row.Id <= 0))
        {
            row.Id = next++;
        }
    }

    private static void ReplaceByHotel<T>(ICollection<T> target, Guid hotelId, IEnumerable<T> source)
    {
        var property = typeof(T).GetProperty(nameof(Hotel.HotelId));
        foreach (var row in target.Where(item => Equals(property?.GetValue(item), hotelId)).ToList())
        {
            target.Remove(row);
        }

        foreach (var row in source)
        {
            target.Add(row);
        }
    }

    private static void ReplaceSingle<T>(ICollection<T> target, Guid hotelId, T? source)
    {
        var property = typeof(T).GetProperty(nameof(Hotel.HotelId));
        foreach (var row in target.Where(item => Equals(property?.GetValue(item), hotelId)).ToList())
        {
            target.Remove(row);
        }

        if (source is not null)
        {
            target.Add(source);
        }
    }

    private IEnumerable<Hotel> AccessibleHotels(PropertySetupAccessScope accessScope)
    {
        var hotels = _store.Hotels.Where(row => !row.IsDeleted).Select(AttachGraph);
        if (accessScope.CanViewAll) return hotels;

        var currentUserId = accessScope.CurrentUserId.GetValueOrDefault();
        if (currentUserId == Guid.Empty) return [];

        var assignedHotelIds = _store.HotelStaffAssignments
            .Where(row => row.UserId == currentUserId && row.CanAccessHotel && Same(row.Status, "Active"))
            .Select(row => row.HotelId)
            .ToHashSet();
        return hotels.Where(row => row.OwnerId == currentUserId || assignedHotelIds.Contains(row.HotelId));
    }

    private HotelOperationalSettings AttachHotel(HotelOperationalSettings row)
    {
        row.Hotel = HotelFor(row.HotelId) ?? new Hotel { HotelId = row.HotelId };
        return row;
    }

    private HotelBookingPolicySettings AttachHotel(HotelBookingPolicySettings row)
    {
        row.Hotel = HotelFor(row.HotelId) ?? new Hotel { HotelId = row.HotelId };
        return row;
    }

    private Hotel? HotelFor(Guid hotelId) =>
        _store.Hotels.FirstOrDefault(row => row.HotelId == hotelId);

    private static PropertySetupRepositoryPagedResult<T> Paged<T>(IReadOnlyList<T> rows, int page, int size)
    {
        var pageSize = Math.Clamp(size <= 0 ? 20 : size, 1, 100);
        var pageNumber = Math.Max(1, page);
        return new(rows.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToList(), rows.Count);
    }

    private static List<Hotel> SortHotels(List<Hotel> rows, string? sort) =>
        (sort?.Trim().ToLowerInvariant()) switch
        {
            "name_desc" => rows.OrderByDescending(row => row.Name).ToList(),
            "code" => rows.OrderBy(row => row.HotelCode).ToList(),
            "code_desc" => rows.OrderByDescending(row => row.HotelCode).ToList(),
            _ => rows.OrderBy(row => row.DisplayOrder).ThenBy(row => row.Name).ToList()
        };

    private static bool MatchesSearch(string? search, params string?[] values)
    {
        if (string.IsNullOrWhiteSpace(search)) return true;
        var term = search.Trim();
        return values.Any(value => value?.Contains(term, StringComparison.OrdinalIgnoreCase) == true);
    }

    private static bool Same(string? left, string? right) =>
        string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
}
