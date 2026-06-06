using AtithiSuite.API.Tests.TestSupport;
using AtithiSuite.Application.DTOs.Hotel;
using AtithiSuite.Application.Services;
using AtithiSuite.Application.Services.Localization;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Repositories;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AtithiSuite.API.Tests.Hotels;

public sealed class HotelPropertyAccessScopeTests
{
    private static readonly Guid HotelAdminId = Guid.Parse("55555555-5555-5555-5555-555555555555");
    private static readonly Guid OwnerId = Guid.Parse("88888888-8888-8888-8888-888888888888");
    private static readonly Guid AssignedHotelId = Guid.Parse("66666666-6666-6666-6666-666666666666");
    private static readonly Guid UnassignedHotelId = Guid.Parse("77777777-7777-7777-7777-777777777777");

    [Fact]
    public async Task GetHotelsAsync_ForAssignedHotelAdmin_ReturnsHotelStaffAssignmentHotels()
    {
        await using var context = CreateContext();
        var service = new HotelPropertyManagementService(new ScopedHotelPropertyManagementRepository(context));
        SeedAssignedHotelAccessScope(context);
        await context.PersistAsync();

        var result = await service.GetHotelsAsync(new HotelPropertyListQuery { Page = 1, Size = 100 }, HotelAdminId, canViewAll: false);

        Assert.Contains(result.Items, item => item.HotelId == AssignedHotelId);
        Assert.DoesNotContain(result.Items, item => item.HotelId == UnassignedHotelId);
    }

    [Fact]
    public async Task GetRateInventoryHotelLookupsAsync_ForAssignedHotelAdmin_ReturnsAssignedHotelOnly()
    {
        await using var context = CreateContext();
        var service = new RateInventoryService(
            new ScopedRateInventoryRepository(context),
            new NoopMasterDataTranslationService());
        SeedAssignedHotelAccessScope(context);
        await context.PersistAsync();

        var result = await service.GetHotelsAsync(HotelAdminId, canViewAll: false);

        Assert.Contains(result, item => item.Id == AssignedHotelId.ToString());
        Assert.DoesNotContain(result, item => item.Id == UnassignedHotelId.ToString());
    }

    [Fact]
    public async Task GetGuestCustomerHotelLookupsAsync_ForAssignedHotelAdmin_ReturnsAssignedHotelOnly()
    {
        await using var context = CreateContext();
        var service = new GuestCustomerService(
            new ScopedGuestCustomerRepository(context),
            new NoopMasterDataTranslationService());
        SeedAssignedHotelAccessScope(context);
        await context.PersistAsync();

        var result = await service.GetHotelsAsync(HotelAdminId, canViewAll: false);

        Assert.Contains(result, item => item.Id == AssignedHotelId.ToString());
        Assert.DoesNotContain(result, item => item.Id == UnassignedHotelId.ToString());
    }

    [Fact]
    public async Task GetSourceChannelLookupsAsync_ForAssignedHotelAdmin_ReturnsAssignedHotelOnly()
    {
        await using var context = CreateContext();
        var service = new SourceChannelService(
            new ScopedSourceChannelRepository(context),
            new NoopMasterDataTranslationService(),
            NullLogger<SourceChannelService>.Instance);
        SeedAssignedHotelAccessScope(context);
        await context.PersistAsync();

        var result = await service.GetLookupsAsync(HotelAdminId, canViewAll: false);

        Assert.Contains(result.Hotels, item => item.Id == AssignedHotelId.ToString());
        Assert.DoesNotContain(result.Hotels, item => item.Id == UnassignedHotelId.ToString());
    }

    [Fact]
    public async Task GetBillingPromotionsLookupsAsync_ForAssignedHotelAdmin_ReturnsAssignedHotelOnly()
    {
        await using var context = CreateContext();
        var service = new BillingPromotionsService(
            new ScopedBillingPromotionsRepository(context),
            new NoopMasterDataTranslationService());
        SeedAssignedHotelAccessScope(context);
        await context.PersistAsync();

        var result = await service.GetLookupsAsync(HotelAdminId, canViewAll: false);

        Assert.Contains(result.Hotels, item => item.Id == AssignedHotelId.ToString());
        Assert.DoesNotContain(result.Hotels, item => item.Id == UnassignedHotelId.ToString());
    }

    [Fact]
    public async Task GetCommunicationLookupsAsync_ForAssignedHotelAdmin_ReturnsAssignedHotelOnly()
    {
        await using var context = CreateContext();
        var service = new CommunicationService(
            new ScopedCommunicationRepository(context),
            notificationRepository: null!,
            renderer: null!,
            eventPublisher: null!,
            NullLogger<CommunicationService>.Instance);
        SeedAssignedHotelAccessScope(context);
        await context.PersistAsync();

        var result = await service.GetLookupsAsync(HotelAdminId, canViewAll: false);

        Assert.Contains(result.Hotels, item => item.Id == AssignedHotelId.ToString());
        Assert.DoesNotContain(result.Hotels, item => item.Id == UnassignedHotelId.ToString());
    }

    [Fact]
    public async Task GetOperationalSettingsAsync_ForAssignedHotelAdmin_ReturnsAssignedHotelSettings()
    {
        await using var context = CreateContext();
        var service = new HotelOperationalSettingsService(new ScopedHotelPropertyManagementRepository(context));
        var (assignedHotel, unassignedHotel) = SeedAssignedHotelAccessScope(context);
        var now = DateTime.UtcNow;

        context.HotelOperationalSettings.AddRange(
            new HotelOperationalSettings
            {
                Id = Guid.NewGuid(),
                HotelId = AssignedHotelId,
                Hotel = assignedHotel,
                DefaultCheckInTime = new TimeOnly(14, 0),
                DefaultCheckoutTime = new TimeOnly(11, 0),
                MinimumBookingNights = 1,
                SameDayBookingAllowed = true,
                AutoRoomAssignment = true,
                DefaultRoomStatusOnCheckout = "Dirty",
                Status = "Active",
                CreatedOnUtc = now
            },
            new HotelOperationalSettings
            {
                Id = Guid.NewGuid(),
                HotelId = UnassignedHotelId,
                Hotel = unassignedHotel,
                DefaultCheckInTime = new TimeOnly(15, 0),
                DefaultCheckoutTime = new TimeOnly(10, 0),
                MinimumBookingNights = 1,
                SameDayBookingAllowed = true,
                AutoRoomAssignment = true,
                DefaultRoomStatusOnCheckout = "Dirty",
                Status = "Active",
                CreatedOnUtc = now
            });
        await context.PersistAsync();

        var result = await service.GetSettingsAsync(new HotelOperationalSettingsListQuery { Page = 1, Size = 100 }, HotelAdminId, canViewAll: false);

        Assert.Contains(result.Items, item => item.HotelId == AssignedHotelId);
        Assert.DoesNotContain(result.Items, item => item.HotelId == UnassignedHotelId);
    }

    [Fact]
    public async Task GetBookingPolicySettingsAsync_ForAssignedHotelAdmin_ReturnsAssignedHotelSettings()
    {
        await using var context = CreateContext();
        var service = new HotelBookingPolicySettingsService(new ScopedHotelPropertyManagementRepository(context));
        var (assignedHotel, unassignedHotel) = SeedAssignedHotelAccessScope(context);
        var now = DateTime.UtcNow;

        context.HotelBookingPolicySettings.AddRange(
            new HotelBookingPolicySettings
            {
                Id = Guid.NewGuid(),
                HotelId = AssignedHotelId,
                Hotel = assignedHotel,
                IdProofRequired = true,
                IdProofRequiredAt = "CheckIn",
                MinimumGuestAge = 18,
                ChildrenAllowed = true,
                LocalIdAllowed = true,
                Status = "Active",
                CreatedOnUtc = now
            },
            new HotelBookingPolicySettings
            {
                Id = Guid.NewGuid(),
                HotelId = UnassignedHotelId,
                Hotel = unassignedHotel,
                IdProofRequired = true,
                IdProofRequiredAt = "CheckIn",
                MinimumGuestAge = 18,
                ChildrenAllowed = true,
                LocalIdAllowed = true,
                Status = "Active",
                CreatedOnUtc = now
            });
        await context.PersistAsync();

        var result = await service.GetSettingsAsync(new HotelBookingPolicySettingsListQuery { Page = 1, Size = 100 }, HotelAdminId, canViewAll: false);

        Assert.Contains(result.Items, item => item.HotelId == AssignedHotelId);
        Assert.DoesNotContain(result.Items, item => item.HotelId == UnassignedHotelId);
    }

    private static (Hotel AssignedHotel, Hotel UnassignedHotel) SeedAssignedHotelAccessScope(TestDataStore context)
    {
        var now = DateTime.UtcNow;
        var assignedHotel = new Hotel
        {
            HotelId = AssignedHotelId,
            OwnerId = OwnerId,
            HotelCode = "ASSIGNED",
            Name = "Assigned Hotel",
            Status = "Active",
            IsActive = true,
            CreatedAt = now,
            CreatedBy = OwnerId
        };
        var unassignedHotel = new Hotel
        {
            HotelId = UnassignedHotelId,
            OwnerId = OwnerId,
            HotelCode = "UNASSIGNED",
            Name = "Unassigned Hotel",
            Status = "Active",
            IsActive = true,
            CreatedAt = now,
            CreatedBy = OwnerId
        };

        context.Users.AddRange(
            new User
            {
                UserId = HotelAdminId,
                FirstName = "Hotel",
                LastName = "Admin",
                Email = "hotel-admin@example.test",
                PasswordHash = "not-used",
                IsActive = true,
                CreatedAt = now
            },
            new User
            {
                UserId = OwnerId,
                FirstName = "Hotel",
                LastName = "Owner",
                Email = "owner@example.test",
                PasswordHash = "not-used",
                IsActive = true,
                CreatedAt = now
            });
        context.Hotels.AddRange(assignedHotel, unassignedHotel);
        context.HotelStaffAssignments.Add(new HotelStaffAssignment
        {
            Id = Guid.NewGuid(),
            HotelId = AssignedHotelId,
            Hotel = assignedHotel,
            UserId = HotelAdminId,
            CanAccessHotel = true,
            IsPrimaryHotel = true,
            Status = "Active",
            CreatedBy = OwnerId,
            CreatedOnUtc = now
        });

        return (assignedHotel, unassignedHotel);
    }

    private static TestDataStore CreateContext()
    {
        return new TestDataStore();
    }

    private sealed class NoopMasterDataTranslationService : IMasterDataTranslationService
    {
        public Task<string> TranslateOrDefaultAsync(
            string entityType,
            string entityId,
            string fieldName,
            string? fallback,
            string? languageCode = null,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(fallback ?? string.Empty);
    }

    private sealed class ScopedHotelPropertyManagementRepository : IHotelPropertyManagementRepository
    {
        private readonly TestDataStore _context;

        public ScopedHotelPropertyManagementRepository(TestDataStore context) => _context = context;

        public Task<PropertySetupRepositoryPagedResult<Hotel>> ListHotelsAsync(PropertySetupHotelListQuery query, CancellationToken cancellationToken = default)
        {
            var rows = ApplyHotelAccess(query.AccessScope)
                .Where(hotel => !query.OwnerId.HasValue || hotel.OwnerId == query.OwnerId.Value)
                .Where(hotel => !query.PropertyTypeId.HasValue || hotel.PropertyTypeId == query.PropertyTypeId.Value)
                .Where(hotel => string.IsNullOrWhiteSpace(query.Status) || hotel.Status == query.Status)
                .Where(hotel => !query.IsDefaultHotel.HasValue || hotel.IsDefaultHotel == query.IsDefaultHotel.Value)
                .Where(hotel => !query.StarRating.HasValue || hotel.StarRating == query.StarRating.Value)
                .OrderBy(hotel => hotel.DisplayOrder)
                .ThenBy(hotel => hotel.Name)
                .ToList();

            return Task.FromResult(new PropertySetupRepositoryPagedResult<Hotel>(rows, rows.Count));
        }

        public Task<PropertySetupRepositoryPagedResult<HotelOperationalSettings>> ListOperationalSettingsAsync(PropertySetupSettingsListQuery query, CancellationToken cancellationToken = default)
        {
            var hotelIds = ApplyHotelAccess(query.AccessScope).Select(hotel => hotel.HotelId).ToHashSet();
            var hotels = _context.Hotels.ToDictionary(hotel => hotel.HotelId);
            var rows = _context.HotelOperationalSettings
                .Where(settings => hotelIds.Contains(settings.HotelId))
                .Where(settings => !query.HotelId.HasValue || settings.HotelId == query.HotelId.Value)
                .Where(settings => string.IsNullOrWhiteSpace(query.Status) || settings.Status == query.Status)
                .ToList();

            foreach (var row in rows)
            {
                row.Hotel = hotels[row.HotelId];
            }

            return Task.FromResult(new PropertySetupRepositoryPagedResult<HotelOperationalSettings>(rows, rows.Count));
        }

        public Task<PropertySetupRepositoryPagedResult<HotelBookingPolicySettings>> ListBookingPolicySettingsAsync(PropertySetupSettingsListQuery query, CancellationToken cancellationToken = default)
        {
            var hotelIds = ApplyHotelAccess(query.AccessScope).Select(hotel => hotel.HotelId).ToHashSet();
            var hotels = _context.Hotels.ToDictionary(hotel => hotel.HotelId);
            var rows = _context.HotelBookingPolicySettings
                .Where(settings => hotelIds.Contains(settings.HotelId))
                .Where(settings => !query.HotelId.HasValue || settings.HotelId == query.HotelId.Value)
                .Where(settings => string.IsNullOrWhiteSpace(query.Status) || settings.Status == query.Status)
                .ToList();

            foreach (var row in rows)
            {
                row.Hotel = hotels[row.HotelId];
            }

            return Task.FromResult(new PropertySetupRepositoryPagedResult<HotelBookingPolicySettings>(rows, rows.Count));
        }

        public Task<Hotel?> GetHotelGraphAsync(Guid hotelId, PropertySetupAccessScope accessScope, CancellationToken cancellationToken = default) =>
            Task.FromResult(ApplyHotelAccess(accessScope).FirstOrDefault(hotel => hotel.HotelId == hotelId));

        public Task<Hotel?> GetManageableHotelAsync(Guid hotelId, PropertySetupAccessScope accessScope, CancellationToken cancellationToken = default) =>
            GetHotelGraphAsync(hotelId, accessScope, cancellationToken);

        public Task<IReadOnlyList<PropertyType>> ListPropertyTypesAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<PropertyType>>(_context.PropertyTypes.ToList());

        public Task<IReadOnlyList<Currency>> ListCurrenciesAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Currency>>(_context.Currencies.ToList());

        public Task<IReadOnlyList<HotelTimeZone>> ListTimeZonesAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<HotelTimeZone>>(_context.TimeZones.ToList());

        public Task<IReadOnlyList<PaymentMethod>> ListPaymentMethodsAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<PaymentMethod>>(_context.PaymentMethods.ToList());

        public Task<IReadOnlyList<TaxProfile>> ListTaxProfilesAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<TaxProfile>>(_context.TaxProfiles.ToList());

        public Task<IReadOnlyList<CancellationPolicy>> ListCancellationPoliciesAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<CancellationPolicy>>(_context.CancellationPolicies.ToList());

        public Task<IReadOnlyDictionary<int, string>> GetCancellationPolicyNamesAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyDictionary<int, string>>(_context.CancellationPolicies.Where(policy => ids.Contains(policy.Id)).ToDictionary(policy => policy.Id, policy => policy.PolicyName));

        public Task<bool> ActiveCancellationPoliciesExistAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken = default) =>
            Task.FromResult(ids.All(id => _context.CancellationPolicies.Any(policy => policy.Id == id && policy.Status == "Active")));

        public Task<bool> HotelCodeExistsAsync(string hotelCode, Guid? excludingHotelId = null, CancellationToken cancellationToken = default) =>
            Task.FromResult(_context.Hotels.Any(hotel => hotel.HotelCode == hotelCode && !hotel.IsDeleted && (!excludingHotelId.HasValue || hotel.HotelId != excludingHotelId.Value)));

        public Task<int?> GetTimeZoneIdByCodeAsync(string timeZoneCode, CancellationToken cancellationToken = default) =>
            Task.FromResult(_context.TimeZones.Where(timeZone => timeZone.TimeZoneCode == timeZoneCode).Select(timeZone => (int?)timeZone.Id).FirstOrDefault());

        public Task<string?> GetTimeZoneCodeByIdAsync(int? timeZoneId, CancellationToken cancellationToken = default) =>
            Task.FromResult(timeZoneId.HasValue ? _context.TimeZones.Where(timeZone => timeZone.Id == timeZoneId.Value).Select(timeZone => timeZone.TimeZoneCode).FirstOrDefault() : null);

        public Task SaveHotelGraphAsync(Hotel hotel, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<bool> ClearOtherDefaultHotelsAsync(Guid hotelId, Guid currentUserId, PropertySetupAccessScope accessScope, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<bool> SetHotelDefaultAsync(Guid hotelId, Guid currentUserId, PropertySetupAccessScope accessScope, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<bool> SetHotelStatusAsync(Guid hotelId, string status, bool isActive, bool isDeleted, Guid currentUserId, PropertySetupAccessScope accessScope, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<HotelOperationalSettings?> GetOperationalSettingsAsync(Guid id, PropertySetupAccessScope accessScope, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<bool> OperationalSettingsExistsForHotelAsync(Guid hotelId, Guid? excludingId = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task CreateOperationalSettingsAsync(HotelOperationalSettings settings, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<bool> UpdateOperationalSettingsAsync(HotelOperationalSettings settings, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<bool> SetOperationalSettingsStatusAsync(Guid id, string status, Guid currentUserId, PropertySetupAccessScope accessScope, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<HotelBookingPolicySettings?> GetBookingPolicySettingsAsync(Guid id, PropertySetupAccessScope accessScope, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<bool> BookingPolicySettingsExistsForHotelAsync(Guid hotelId, Guid? excludingId = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task CreateBookingPolicySettingsAsync(HotelBookingPolicySettings settings, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<bool> UpdateBookingPolicySettingsAsync(HotelBookingPolicySettings settings, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<bool> SetBookingPolicySettingsStatusAsync(Guid id, string status, Guid currentUserId, PropertySetupAccessScope accessScope, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        private IEnumerable<Hotel> ApplyHotelAccess(PropertySetupAccessScope accessScope)
        {
            var hotels = _context.Hotels.Where(hotel => !hotel.IsDeleted).ToList();
            if (accessScope.CanViewAll)
            {
                return hotels;
            }

            var userId = accessScope.CurrentUserId.GetValueOrDefault();
            if (userId == Guid.Empty)
            {
                return [];
            }

            var assignedHotelIds = _context.HotelStaffAssignments
                .Where(assignment =>
                    assignment.UserId == userId &&
                    assignment.CanAccessHotel &&
                    assignment.Status == "Active")
                .Select(assignment => assignment.HotelId)
                .ToHashSet();

            return hotels.Where(hotel => hotel.OwnerId == userId || assignedHotelIds.Contains(hotel.HotelId));
        }
    }

    private sealed class ScopedRateInventoryRepository : IRateInventoryRepository
    {
        private readonly TestDataStore _context;

        public ScopedRateInventoryRepository(TestDataStore context) => _context = context;

        public Task<IReadOnlyList<RateInventoryLookupRow>> ListHotelsAsync(RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<RateInventoryLookupRow>>(ApplyHotelAccess(accessScope)
                .OrderBy(hotel => hotel.Name)
                .Select(hotel => new RateInventoryLookupRow
                {
                    GuidId = hotel.HotelId,
                    Code = hotel.HotelCode,
                    Name = hotel.Name,
                    Status = hotel.Status
                })
                .ToList());

        public Task<bool> HotelExistsAsync(Guid hotelId, RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default) =>
            Task.FromResult(ApplyHotelAccess(accessScope).Any(hotel => hotel.HotelId == hotelId));

        public Task<RateInventoryRepositoryPagedResult<MealPlan>> ListMealPlansAsync(RateInventorySimpleListQuery query, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<MealPlan?> GetMealPlanAsync(int id, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<bool> MealPlanCodeExistsAsync(string code, int? excludeId = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<int> CreateMealPlanAsync(MealPlan mealPlan, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<bool> UpdateMealPlanAsync(MealPlan mealPlan, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<bool> SoftDeleteMealPlanAsync(int id, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<RateInventoryRepositoryPagedResult<CancellationPolicy>> ListCancellationPoliciesAsync(RateInventoryCancellationPolicyListQuery query, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CancellationPolicy?> GetCancellationPolicyAsync(int id, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<bool> CancellationPolicyCodeExistsAsync(string code, int? excludeId = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<int> CreateCancellationPolicyAsync(CancellationPolicy policy, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<bool> UpdateCancellationPolicyAsync(CancellationPolicy policy, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<bool> DeactivateCancellationPolicyAsync(int id, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<RateInventoryRepositoryPagedResult<TaxProfile>> ListTaxProfilesAsync(RateInventorySimpleListQuery query, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<TaxProfile?> GetTaxProfileAsync(int id, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<bool> TaxProfileCodeExistsAsync(string code, int? excludeId = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<int> CreateTaxProfileAsync(TaxProfile taxProfile, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<bool> UpdateTaxProfileAsync(TaxProfile taxProfile, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<bool> DeactivateTaxProfileAsync(int id, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<RateInventoryRepositoryPagedResult<RatePlanRepositoryRow>> ListRatePlansAsync(RateInventoryRatePlanListQuery query, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<RatePlanRepositoryRow?> GetRatePlanAsync(Guid id, RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<bool> RatePlanCodeExistsAsync(Guid hotelId, string code, Guid? excludeId = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task CreateRatePlanAsync(RatePlan ratePlan, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<bool> UpdateRatePlanAsync(RatePlan ratePlan, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<bool> SoftDeleteRatePlanAsync(Guid id, DateTime modifiedOnUtc, RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<RateInventoryRepositoryPagedResult<RoomRateCalendarRepositoryRow>> ListRoomRateCalendarsAsync(RateInventoryCalendarListQuery query, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<RoomRateCalendarRepositoryRow?> GetRoomRateCalendarAsync(Guid id, RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<RoomRateCalendar?> GetRoomRateCalendarByKeyAsync(Guid hotelId, Guid roomTypeId, Guid ratePlanId, DateOnly rateDate, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task CreateRoomRateCalendarAsync(RoomRateCalendar row, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<bool> UpdateRoomRateCalendarAsync(RoomRateCalendar row, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<bool> DeleteRoomRateCalendarAsync(Guid id, RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<RoomRateCalendarRepositoryRow>> ListRoomRateCalendarsByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<RateInventoryRepositoryPagedResult<RoomInventoryRepositoryRow>> ListRoomInventoriesAsync(RateInventoryInventoryListQuery query, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<RoomInventoryRepositoryRow?> GetRoomInventoryAsync(Guid id, RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<RoomInventory?> GetRoomInventoryByKeyAsync(Guid hotelId, Guid roomTypeId, DateOnly inventoryDate, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task CreateRoomInventoryAsync(RoomInventory row, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<bool> UpdateRoomInventoryAsync(RoomInventory row, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<bool> DeleteRoomInventoryAsync(Guid id, RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<RoomInventoryRepositoryRow>> ListRoomInventoriesByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<RateInventoryLookupRow>> ListRoomTypesAsync(Guid? hotelId, RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<RateInventoryRoomTypeBedTypeRow>> ListRoomTypeBedTypesAsync(IReadOnlyCollection<Guid> roomTypeIds, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<RateInventoryLookupRow>> ListRatePlanLookupsAsync(Guid? hotelId, RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<RateInventoryLookupRow>> ListMealPlanLookupsAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<RateInventoryLookupRow>> ListCancellationPolicyLookupsAsync(string? policyType, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<bool> RoomTypeExistsAsync(Guid hotelId, Guid roomTypeId, RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<bool> RatePlanExistsAsync(Guid hotelId, Guid ratePlanId, RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<bool> MealPlanExistsAsync(int id, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<bool> CancellationPolicyExistsAsync(int id, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        private IEnumerable<Hotel> ApplyHotelAccess(RateInventoryAccessScope accessScope)
        {
            var hotels = _context.Hotels.Where(hotel => !hotel.IsDeleted).ToList();
            if (accessScope.CanViewAll)
            {
                return hotels;
            }

            var claimHotelIds = (accessScope.HotelAccessIds ?? [])
                .Where(hotelId => hotelId != Guid.Empty)
                .ToHashSet();
            var userId = accessScope.CurrentUserId.GetValueOrDefault();
            var hasUserId = userId != Guid.Empty;
            var assignedHotelIds = hasUserId
                ? _context.HotelStaffAssignments
                    .Where(assignment =>
                        assignment.UserId == userId &&
                        assignment.CanAccessHotel &&
                        assignment.Status == "Active")
                    .Select(assignment => assignment.HotelId)
                    .ToHashSet()
                : [];

            return hotels.Where(hotel =>
                claimHotelIds.Contains(hotel.HotelId) ||
                (hasUserId && (hotel.OwnerId == userId || assignedHotelIds.Contains(hotel.HotelId))));
        }
    }

    private sealed class ScopedCommunicationRepository : ICommunicationRepository
    {
        private readonly TestDataStore _context;

        public ScopedCommunicationRepository(TestDataStore context) => _context = context;

        public Task<IReadOnlyList<Hotel>> ListHotelsAsync(Guid? currentUserId, bool canViewAll, CancellationToken cancellationToken = default)
        {
            var hotels = _context.Hotels.Where(hotel => !hotel.IsDeleted).ToList();
            if (canViewAll)
            {
                return Task.FromResult<IReadOnlyList<Hotel>>(hotels.OrderBy(hotel => hotel.Name).ToList());
            }

            if (currentUserId is null || currentUserId == Guid.Empty)
            {
                return Task.FromResult<IReadOnlyList<Hotel>>([]);
            }

            var accessibleHotelIds = _context.HotelStaffAssignments
                .Where(assignment =>
                    assignment.UserId == currentUserId.Value &&
                    assignment.CanAccessHotel &&
                    assignment.Status == "Active")
                .Select(assignment => assignment.HotelId)
                .ToHashSet();

            var scoped = hotels
                .Where(hotel => hotel.OwnerId == currentUserId.Value || accessibleHotelIds.Contains(hotel.HotelId))
                .OrderBy(hotel => hotel.Name)
                .ToList();

            return Task.FromResult<IReadOnlyList<Hotel>>(scoped);
        }

        public Task<bool> HotelExistsAsync(Guid hotelId, CancellationToken cancellationToken = default) =>
            Task.FromResult(_context.Hotels.Any(hotel => hotel.HotelId == hotelId && !hotel.IsDeleted));
    }

    private sealed class ScopedGuestCustomerRepository : IGuestCustomerRepository
    {
        private readonly TestDataStore _context;

        public ScopedGuestCustomerRepository(TestDataStore context) => _context = context;

        public Task<IReadOnlyList<Hotel>> ListHotelsAsync(GuestCustomerAccessScope accessScope, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Hotel>>(ApplyHotelAccess(accessScope).OrderBy(hotel => hotel.Name).ToList());

        public Task<IReadOnlyList<GuestCustomerLookupRow>> ListRatePlansAsync(Guid? hotelId, GuestCustomerAccessScope accessScope, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<GuestCustomerLookupRow>>([]);

        public Task<bool> HotelExistsAsync(Guid hotelId, GuestCustomerAccessScope accessScope, CancellationToken cancellationToken = default) =>
            Task.FromResult(ApplyHotelAccess(accessScope).Any(hotel => hotel.HotelId == hotelId));

        public Task<bool> RatePlanExistsAsync(Guid hotelId, Guid ratePlanId, GuestCustomerAccessScope accessScope, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<GuestCustomerRepositoryPagedResult<GuestCustomerSimpleMasterRow>> ListSimpleMastersAsync(GuestCustomerSimpleMasterListQuery query, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<GuestCustomerSimpleMasterRow?> GetSimpleMasterAsync(string masterType, int id, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<bool> SimpleMasterCodeExistsAsync(string masterType, string code, int? excludeId = null, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<int> CreateSimpleMasterAsync(GuestCustomerSimpleMasterRow row, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<bool> UpdateSimpleMasterAsync(GuestCustomerSimpleMasterRow row, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<bool> SoftDeleteSimpleMasterAsync(string masterType, int id, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<GuestCustomerRepositoryPagedResult<CorporateCustomerRepositoryRow>> ListCorporateCustomersAsync(GuestCustomerCorporateCustomerListQuery query, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<CorporateCustomerRepositoryRow?> GetCorporateCustomerAsync(Guid id, GuestCustomerAccessScope accessScope, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<bool> CorporateCustomerCodeExistsAsync(Guid hotelId, string code, Guid? excludeId = null, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task CreateCorporateCustomerAsync(CorporateCustomer corporateCustomer, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<bool> UpdateCorporateCustomerAsync(CorporateCustomer corporateCustomer, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<bool> SoftDeleteCorporateCustomerAsync(Guid id, DateTime modifiedOnUtc, GuestCustomerAccessScope accessScope, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        private IEnumerable<Hotel> ApplyHotelAccess(GuestCustomerAccessScope accessScope)
        {
            var hotels = _context.Hotels.Where(hotel => !hotel.IsDeleted).ToList();
            if (accessScope.CanViewAll)
            {
                return hotels;
            }

            var claimHotelIds = (accessScope.HotelAccessIds ?? [])
                .Where(hotelId => hotelId != Guid.Empty)
                .ToHashSet();
            var userId = accessScope.CurrentUserId.GetValueOrDefault();
            var hasUserId = userId != Guid.Empty;
            var assignedHotelIds = hasUserId
                ? _context.HotelStaffAssignments
                    .Where(assignment =>
                        assignment.UserId == userId &&
                        assignment.CanAccessHotel &&
                        assignment.Status == "Active")
                    .Select(assignment => assignment.HotelId)
                    .ToHashSet()
                : [];

            return hotels.Where(hotel =>
                claimHotelIds.Contains(hotel.HotelId) ||
                (hasUserId && (hotel.OwnerId == userId || assignedHotelIds.Contains(hotel.HotelId))));
        }
    }

    private sealed class ScopedSourceChannelRepository : ISourceChannelRepository
    {
        private readonly TestDataStore _context;

        public ScopedSourceChannelRepository(TestDataStore context) => _context = context;

        public Task<IReadOnlyList<Hotel>> ListHotelsAsync(SourceChannelAccessScope accessScope, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Hotel>>(ApplyHotelAccess(accessScope).OrderBy(hotel => hotel.Name).ToList());

        public Task<bool> HotelExistsAsync(Guid hotelId, SourceChannelAccessScope accessScope, CancellationToken cancellationToken = default) =>
            Task.FromResult(ApplyHotelAccess(accessScope).Any(hotel => hotel.HotelId == hotelId));

        public Task<SourceChannelRepositoryPagedResult<BookingSource>> ListBookingSourcesAsync(SourceChannelBookingSourceListQuery query, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<BookingSource?> GetBookingSourceAsync(int id, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<bool> BookingSourceCodeExistsAsync(string bookingSourceCode, int? excludeId = null, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<int> CreateBookingSourceAsync(BookingSource bookingSource, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<bool> UpdateBookingSourceAsync(BookingSource bookingSource, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<bool> SoftDeleteBookingSourceAsync(int id, DateTime modifiedOnUtc, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<SourceChannelRepositoryPagedResult<TravelAgentRepositoryRow>> ListTravelAgentsAsync(SourceChannelTravelAgentListQuery query, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<TravelAgentRepositoryRow?> GetTravelAgentAsync(Guid hotelId, Guid id, SourceChannelAccessScope accessScope, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<bool> TravelAgentCodeExistsAsync(Guid hotelId, string agentCode, Guid? excludeId = null, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task CreateTravelAgentAsync(TravelAgent travelAgent, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<bool> UpdateTravelAgentAsync(TravelAgent travelAgent, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<bool> SoftDeleteTravelAgentAsync(Guid hotelId, Guid id, DateTime modifiedOnUtc, SourceChannelAccessScope accessScope, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        private IEnumerable<Hotel> ApplyHotelAccess(SourceChannelAccessScope accessScope)
        {
            var hotels = _context.Hotels.Where(hotel => !hotel.IsDeleted).ToList();
            if (accessScope.CanViewAll)
            {
                return hotels;
            }

            var claimHotelIds = (accessScope.HotelAccessIds ?? [])
                .Where(hotelId => hotelId != Guid.Empty)
                .ToHashSet();
            var userId = accessScope.CurrentUserId.GetValueOrDefault();
            var hasUserId = userId != Guid.Empty;
            var assignedHotelIds = hasUserId
                ? _context.HotelStaffAssignments
                    .Where(assignment =>
                        assignment.UserId == userId &&
                        assignment.CanAccessHotel &&
                        assignment.Status == "Active")
                    .Select(assignment => assignment.HotelId)
                    .ToHashSet()
                : [];

            return hotels.Where(hotel =>
                claimHotelIds.Contains(hotel.HotelId) ||
                (hasUserId && (hotel.OwnerId == userId || assignedHotelIds.Contains(hotel.HotelId))));
        }
    }

    private sealed class ScopedBillingPromotionsRepository : IBillingPromotionsRepository
    {
        private readonly TestDataStore _context;

        public ScopedBillingPromotionsRepository(TestDataStore context) => _context = context;

        public Task<IReadOnlyList<Hotel>> ListHotelsAsync(BillingPromotionsAccessScope accessScope, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Hotel>>(ApplyHotelAccess(accessScope).OrderBy(hotel => hotel.Name).ToList());

        public Task<IReadOnlyList<BillingPromotionsLookupRow>> ListRoomTypesAsync(BillingPromotionsAccessScope accessScope, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<BillingPromotionsLookupRow>>([]);

        public Task<IReadOnlyList<BillingPromotionsLookupRow>> ListRatePlansAsync(BillingPromotionsAccessScope accessScope, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<BillingPromotionsLookupRow>>([]);

        public Task<bool> HotelExistsAsync(Guid hotelId, BillingPromotionsAccessScope accessScope, CancellationToken cancellationToken = default) =>
            Task.FromResult(ApplyHotelAccess(accessScope).Any(hotel => hotel.HotelId == hotelId));

        public Task<BillingPromotionsRepositoryPagedResult<PaymentMethod>> ListPaymentMethodsAsync(BillingPromotionsPaymentMethodListQuery query, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<PaymentMethod?> GetPaymentMethodAsync(int id, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<bool> PaymentMethodCodeExistsAsync(string paymentMethodCode, int? excludeId = null, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<int> CreatePaymentMethodAsync(PaymentMethod paymentMethod, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<bool> UpdatePaymentMethodAsync(PaymentMethod paymentMethod, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<bool> SoftDeletePaymentMethodAsync(int id, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<BillingPromotionsRepositoryPagedResult<PromoCodeRepositoryRow>> ListPromoCodesAsync(BillingPromotionsPromoCodeListQuery query, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<PromoCodeRepositoryRow?> GetPromoCodeAsync(Guid id, BillingPromotionsAccessScope accessScope, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<bool> PromoCodeExistsAsync(Guid hotelId, string code, Guid? excludeId = null, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<int> CountValidRoomTypesAsync(Guid hotelId, IReadOnlyCollection<Guid> roomTypeIds, BillingPromotionsAccessScope accessScope, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<int> CountValidRatePlansAsync(Guid hotelId, IReadOnlyCollection<Guid> ratePlanIds, BillingPromotionsAccessScope accessScope, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task CreatePromoCodeAsync(PromoCode promoCode, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<bool> UpdatePromoCodeAsync(PromoCode promoCode, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<bool> SoftDeletePromoCodeAsync(Guid id, DateTime modifiedOnUtc, BillingPromotionsAccessScope accessScope, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        private IEnumerable<Hotel> ApplyHotelAccess(BillingPromotionsAccessScope accessScope)
        {
            var hotels = _context.Hotels.Where(hotel => !hotel.IsDeleted).ToList();
            if (accessScope.CanViewAll)
            {
                return hotels;
            }

            var claimHotelIds = (accessScope.HotelAccessIds ?? [])
                .Where(hotelId => hotelId != Guid.Empty)
                .ToHashSet();
            var userId = accessScope.CurrentUserId.GetValueOrDefault();
            var hasUserId = userId != Guid.Empty;
            var assignedHotelIds = hasUserId
                ? _context.HotelStaffAssignments
                    .Where(assignment =>
                        assignment.UserId == userId &&
                        assignment.CanAccessHotel &&
                        assignment.Status == "Active")
                    .Select(assignment => assignment.HotelId)
                    .ToHashSet()
                : [];

            return hotels.Where(hotel =>
                claimHotelIds.Contains(hotel.HotelId) ||
                (hasUserId && (hotel.OwnerId == userId || assignedHotelIds.Contains(hotel.HotelId))));
        }
    }
}
