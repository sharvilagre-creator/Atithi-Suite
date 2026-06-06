using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.API.Tests.TestSupport;

public sealed class TestDataStore : IDisposable, IAsyncDisposable
{
    public TestDataSet<User> Users { get; } = [];
    public TestDataSet<Role> Roles { get; } = [];
    public TestDataSet<UserRole> UserRoles { get; } = [];
    public TestDataSet<RefreshToken> RefreshTokens { get; } = [];
    public TestDataSet<StaffMfaChallengeRecord> StaffMfaChallenges { get; } = [];
    public TestDataSet<UserSessionRecord> UserSessions { get; } = [];
    public TestDataSet<CustomerOtpRecord> CustomerOtps { get; } = [];
    public TestDataSet<CustomerAccountRecord> CustomerAccounts { get; } = [];
    public TestDataSet<PasswordResetTokenRecord> PasswordResetTokens { get; } = [];
    public TestDataSet<LoginActivityRecord> LoginActivities { get; } = [];
    public TestDataSet<AtithiSuite.Core.Interfaces.AuditLogRecord> SecurityAuditLogs { get; } = [];
    public TestDataSet<Hotel> Hotels { get; } = [];
    public TestDataSet<HotelAddress> HotelAddresses { get; } = [];
    public TestDataSet<HotelContact> HotelContacts { get; } = [];
    public TestDataSet<HotelTaxRegistration> HotelTaxRegistrations { get; } = [];
    public TestDataSet<HotelOperationalSettings> HotelOperationalSettings { get; } = [];
    public TestDataSet<HotelBookingPolicySettings> HotelBookingPolicySettings { get; } = [];
    public TestDataSet<HotelBillingSettings> HotelBillingSettings { get; } = [];
    public TestDataSet<HotelNumberSequence> HotelNumberSequences { get; } = [];
    public TestDataSet<HotelMediaAsset> HotelMediaAssets { get; } = [];
    public TestDataSet<HotelNotificationSettings> HotelNotificationSettings { get; } = [];
    public TestDataSet<HotelIntegrationSettings> HotelIntegrationSettings { get; } = [];
    public TestDataSet<HotelDepartment> HotelDepartments { get; } = [];
    public TestDataSet<HotelStaffAssignment> HotelStaffAssignments { get; } = [];
    public TestDataSet<PropertyType> PropertyTypes { get; } = [];
    public TestDataSet<Currency> Currencies { get; } = [];
    public TestDataSet<HotelTimeZone> TimeZones { get; } = [];
    public TestDataSet<PaymentMethod> PaymentMethods { get; } = [];
    public TestDataSet<PromoCode> PromoCodes { get; } = [];
    public TestDataSet<PromoCodeRoomType> PromoCodeRoomTypes { get; } = [];
    public TestDataSet<PromoCodeRatePlan> PromoCodeRatePlans { get; } = [];
    public TestDataSet<CustomerType> CustomerTypes { get; } = [];
    public TestDataSet<GuestType> GuestTypes { get; } = [];
    public TestDataSet<GuestCategory> GuestCategories { get; } = [];
    public TestDataSet<DocumentType> DocumentTypes { get; } = [];
    public TestDataSet<CorporateCustomer> CorporateCustomers { get; } = [];
    public TestDataSet<BookingSource> BookingSources { get; } = [];
    public TestDataSet<TravelAgent> TravelAgents { get; } = [];
    public TestDataSet<NotificationTemplate> NotificationTemplates { get; } = [];
    public TestDataSet<Theme> Themes { get; } = [];
    public TestDataSet<ThemeSetting> ThemeSettings { get; } = [];
    public TestDataSet<ThemeVisualAsset> ThemeVisualAssets { get; } = [];
    public TestDataSet<CurrentThemeSelection> CurrentThemeSelections { get; } = [];
    public TestDataSet<TaxProfile> TaxProfiles { get; } = [];
    public TestDataSet<CancellationPolicy> CancellationPolicies { get; } = [];
    public TestDataSet<MealPlan> MealPlans { get; } = [];
    public TestDataSet<RatePlan> RatePlans { get; } = [];
    public TestDataSet<RoomRateCalendar> RoomRateCalendars { get; } = [];
    public TestDataSet<RoomInventory> RoomInventories { get; } = [];
    public TestDataSet<AmenityCategory> AmenityCategories { get; } = [];
    public TestDataSet<Amenity> Amenities { get; } = [];
    public TestDataSet<HotelAmenity> HotelAmenities { get; } = [];
    public TestDataSet<RoomTypeAmenity> RoomTypeAmenities { get; } = [];
    public TestDataSet<RoomAmenity> RoomAmenities { get; } = [];
    public TestDataSet<BedType> BedTypes { get; } = [];
    public TestDataSet<Building> Buildings { get; } = [];
    public TestDataSet<Floor> Floors { get; } = [];
    public TestDataSet<RoomViewType> RoomViewTypes { get; } = [];
    public TestDataSet<RoomType> RoomTypes { get; } = [];
    public TestDataSet<Room> Rooms { get; } = [];
    public TestDataSet<RoomAvailability> RoomAvailability { get; } = [];
    public TestDataSet<RoomStatusHistory> RoomStatusHistory { get; } = [];
    public TestDataSet<RoomMediaAsset> RoomMediaAssets { get; } = [];
    public TestDataSet<RoomImportBatch> RoomImportBatches { get; } = [];
    public TestDataSet<RoomImportRow> RoomImportRows { get; } = [];
    public TestDataSet<Booking> Bookings { get; } = [];
    public TestDataSet<BookingRoom> BookingRooms { get; } = [];
    public TestDataSet<Payment> Payments { get; } = [];
    public TestDataSet<Review> Reviews { get; } = [];

    public void Reset()
    {
        foreach (var set in EnumerateSets())
        {
            set.Clear();
        }
    }

    public Task PersistAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

    public void Dispose()
    {
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private IEnumerable<IList<object>> EnumerateSets()
    {
        yield return Users.AsObjects();
        yield return Roles.AsObjects();
        yield return UserRoles.AsObjects();
        yield return RefreshTokens.AsObjects();
        yield return StaffMfaChallenges.AsObjects();
        yield return UserSessions.AsObjects();
        yield return CustomerOtps.AsObjects();
        yield return CustomerAccounts.AsObjects();
        yield return PasswordResetTokens.AsObjects();
        yield return LoginActivities.AsObjects();
        yield return SecurityAuditLogs.AsObjects();
        yield return Hotels.AsObjects();
        yield return HotelAddresses.AsObjects();
        yield return HotelContacts.AsObjects();
        yield return HotelTaxRegistrations.AsObjects();
        yield return HotelOperationalSettings.AsObjects();
        yield return HotelBookingPolicySettings.AsObjects();
        yield return HotelBillingSettings.AsObjects();
        yield return HotelNumberSequences.AsObjects();
        yield return HotelMediaAssets.AsObjects();
        yield return HotelNotificationSettings.AsObjects();
        yield return HotelIntegrationSettings.AsObjects();
        yield return HotelDepartments.AsObjects();
        yield return HotelStaffAssignments.AsObjects();
        yield return PropertyTypes.AsObjects();
        yield return Currencies.AsObjects();
        yield return TimeZones.AsObjects();
        yield return PaymentMethods.AsObjects();
        yield return PromoCodes.AsObjects();
        yield return PromoCodeRoomTypes.AsObjects();
        yield return PromoCodeRatePlans.AsObjects();
        yield return CustomerTypes.AsObjects();
        yield return GuestTypes.AsObjects();
        yield return GuestCategories.AsObjects();
        yield return DocumentTypes.AsObjects();
        yield return CorporateCustomers.AsObjects();
        yield return BookingSources.AsObjects();
        yield return TravelAgents.AsObjects();
        yield return NotificationTemplates.AsObjects();
        yield return Themes.AsObjects();
        yield return ThemeSettings.AsObjects();
        yield return ThemeVisualAssets.AsObjects();
        yield return CurrentThemeSelections.AsObjects();
        yield return TaxProfiles.AsObjects();
        yield return CancellationPolicies.AsObjects();
        yield return MealPlans.AsObjects();
        yield return RatePlans.AsObjects();
        yield return RoomRateCalendars.AsObjects();
        yield return RoomInventories.AsObjects();
        yield return AmenityCategories.AsObjects();
        yield return Amenities.AsObjects();
        yield return HotelAmenities.AsObjects();
        yield return RoomTypeAmenities.AsObjects();
        yield return RoomAmenities.AsObjects();
        yield return BedTypes.AsObjects();
        yield return Buildings.AsObjects();
        yield return Floors.AsObjects();
        yield return RoomViewTypes.AsObjects();
        yield return RoomTypes.AsObjects();
        yield return Rooms.AsObjects();
        yield return RoomAvailability.AsObjects();
        yield return RoomStatusHistory.AsObjects();
        yield return RoomMediaAssets.AsObjects();
        yield return RoomImportBatches.AsObjects();
        yield return RoomImportRows.AsObjects();
        yield return Bookings.AsObjects();
        yield return BookingRooms.AsObjects();
        yield return Payments.AsObjects();
        yield return Reviews.AsObjects();
    }
}

public sealed class TestDataSet<T> : List<T>
{
    public TestDataSet<T> Local => this;

    public void AddRange(params T[] items) => AddRange((IEnumerable<T>)items);

    public ValueTask<T?> FindAsync(params object?[] keyValues) => ValueTask.FromResult(FindByKey(keyValues));

    public ValueTask<T?> FindAsync(object?[] keyValues, CancellationToken cancellationToken) =>
        ValueTask.FromResult(FindByKey(keyValues));

    internal IList<object> AsObjects() => new ObjectListAdapter<T>(this);

    private T? FindByKey(IReadOnlyList<object?> keyValues)
    {
        if (keyValues.Count == 0 || keyValues[0] is null)
        {
            return default;
        }

        var key = keyValues[0];
        var keyProperties = typeof(T)
            .GetProperties()
            .Where(property => property.Name is "Id" or "UserId" or "HotelId" or "RoomId" or "RoomTypeId")
            .ToList();

        foreach (var item in this)
        {
            if (keyProperties.Any(property => Equals(property.GetValue(item), key)))
            {
                return item;
            }
        }

        return default;
    }

    private sealed class ObjectListAdapter<TItem> : IList<object>
    {
        private readonly ICollection<TItem> _items;

        public ObjectListAdapter(ICollection<TItem> items) => _items = items;

        public object this[int index]
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public int Count => _items.Count;
        public bool IsReadOnly => false;
        public void Add(object item) => _items.Add((TItem)item);
        public void Clear() => _items.Clear();
        public bool Contains(object item) => item is TItem typed && _items.Contains(typed);
        public void CopyTo(object[] array, int arrayIndex) => throw new NotSupportedException();
        public IEnumerator<object> GetEnumerator() => _items.Cast<object>().GetEnumerator();
        public int IndexOf(object item) => throw new NotSupportedException();
        public void Insert(int index, object item) => throw new NotSupportedException();
        public bool Remove(object item) => item is TItem typed && _items.Remove(typed);
        public void RemoveAt(int index) => throw new NotSupportedException();
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
