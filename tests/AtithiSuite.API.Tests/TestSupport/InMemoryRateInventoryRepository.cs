using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.API.Tests.TestSupport;

public sealed class InMemoryRateInventoryRepository : IRateInventoryRepository
{
    private readonly TestDataStore _store;

    public InMemoryRateInventoryRepository(TestDataStore store) => _store = store;

    public Task<RateInventoryRepositoryPagedResult<MealPlan>> ListMealPlansAsync(RateInventorySimpleListQuery query, CancellationToken cancellationToken = default) =>
        Task.FromResult(Paged(_store.MealPlans.Where(row => !row.IsDeleted && MatchesStatus(row.Status, query.Status) && MatchesSearch(query.Search, row.MealPlanCode, row.MealPlanName, row.Description)).OrderBy(row => row.DisplayOrder).ToList(), query.Page, query.Size));

    public Task<MealPlan?> GetMealPlanAsync(int id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.MealPlans.FirstOrDefault(row => row.Id == id && !row.IsDeleted));

    public Task<bool> MealPlanCodeExistsAsync(string code, int? excludeId = null, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.MealPlans.Any(row => !row.IsDeleted && Same(row.MealPlanCode, code) && row.Id != excludeId));

    public Task<int> CreateMealPlanAsync(MealPlan mealPlan, CancellationToken cancellationToken = default)
    {
        mealPlan.Id = NextInt(_store.MealPlans.Select(row => row.Id));
        _store.MealPlans.Add(mealPlan);
        return Task.FromResult(mealPlan.Id);
    }

    public Task<bool> UpdateMealPlanAsync(MealPlan mealPlan, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.MealPlans.Any(row => row.Id == mealPlan.Id && !row.IsDeleted));

    public Task<bool> SoftDeleteMealPlanAsync(int id, CancellationToken cancellationToken = default)
    {
        var row = _store.MealPlans.FirstOrDefault(item => item.Id == id && !item.IsDeleted);
        if (row is null) return Task.FromResult(false);
        row.IsDeleted = true;
        row.Status = "Inactive";
        return Task.FromResult(true);
    }

    public Task<RateInventoryRepositoryPagedResult<CancellationPolicy>> ListCancellationPoliciesAsync(RateInventoryCancellationPolicyListQuery query, CancellationToken cancellationToken = default) =>
        Task.FromResult(Paged(_store.CancellationPolicies.Where(row => MatchesStatus(row.Status, query.Status) && (string.IsNullOrWhiteSpace(query.PolicyType) || Same(row.PolicyType, query.PolicyType)) && MatchesSearch(query.Search, row.PolicyCode, row.PolicyName, row.Description)).OrderBy(row => row.DisplayOrder).ToList(), query.Page, query.Size));

    public Task<CancellationPolicy?> GetCancellationPolicyAsync(int id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.CancellationPolicies.FirstOrDefault(row => row.Id == id));

    public Task<bool> CancellationPolicyCodeExistsAsync(string code, int? excludeId = null, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.CancellationPolicies.Any(row => Same(row.PolicyCode, code) && row.Id != excludeId));

    public Task<int> CreateCancellationPolicyAsync(CancellationPolicy policy, CancellationToken cancellationToken = default)
    {
        policy.Id = NextInt(_store.CancellationPolicies.Select(row => row.Id));
        _store.CancellationPolicies.Add(policy);
        return Task.FromResult(policy.Id);
    }

    public Task<bool> UpdateCancellationPolicyAsync(CancellationPolicy policy, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.CancellationPolicies.Any(row => row.Id == policy.Id));

    public Task<bool> DeactivateCancellationPolicyAsync(int id, CancellationToken cancellationToken = default)
    {
        var row = _store.CancellationPolicies.FirstOrDefault(item => item.Id == id);
        if (row is null) return Task.FromResult(false);
        row.Status = "Inactive";
        return Task.FromResult(true);
    }

    public Task<RateInventoryRepositoryPagedResult<TaxProfile>> ListTaxProfilesAsync(RateInventorySimpleListQuery query, CancellationToken cancellationToken = default) =>
        Task.FromResult(Paged(_store.TaxProfiles.Where(row => MatchesStatus(row.Status, query.Status) && MatchesSearch(query.Search, row.TaxProfileCode, row.TaxProfileName)).OrderBy(row => row.DisplayOrder).ToList(), query.Page, query.Size));

    public Task<TaxProfile?> GetTaxProfileAsync(int id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.TaxProfiles.FirstOrDefault(row => row.Id == id));

    public Task<bool> TaxProfileCodeExistsAsync(string code, int? excludeId = null, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.TaxProfiles.Any(row => Same(row.TaxProfileCode, code) && row.Id != excludeId));

    public Task<int> CreateTaxProfileAsync(TaxProfile taxProfile, CancellationToken cancellationToken = default)
    {
        taxProfile.Id = NextInt(_store.TaxProfiles.Select(row => row.Id));
        _store.TaxProfiles.Add(taxProfile);
        return Task.FromResult(taxProfile.Id);
    }

    public Task<bool> UpdateTaxProfileAsync(TaxProfile taxProfile, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.TaxProfiles.Any(row => row.Id == taxProfile.Id));

    public Task<bool> DeactivateTaxProfileAsync(int id, CancellationToken cancellationToken = default)
    {
        var row = _store.TaxProfiles.FirstOrDefault(item => item.Id == id);
        if (row is null) return Task.FromResult(false);
        row.Status = "Inactive";
        return Task.FromResult(true);
    }

    public Task<RateInventoryRepositoryPagedResult<RatePlanRepositoryRow>> ListRatePlansAsync(RateInventoryRatePlanListQuery query, CancellationToken cancellationToken = default)
    {
        var hotelIds = AccessibleHotels(query.AccessScope).Select(row => row.HotelId).ToHashSet();
        var rows = _store.RatePlans
            .Where(row => hotelIds.Contains(row.HotelId) && !row.IsDeleted)
            .Where(row => !query.HotelId.HasValue || row.HotelId == query.HotelId.Value)
            .Where(row => MatchesStatus(row.Status, query.Status))
            .Where(row => MatchesSearch(query.Search, row.RatePlanCode, row.RatePlanName, row.Description))
            .OrderBy(row => row.DisplayOrder)
            .ThenBy(row => row.RatePlanName)
            .Select(ToRatePlanRow)
            .ToList();
        return Task.FromResult(Paged(rows, query.Page, query.Size));
    }

    public Task<RatePlanRepositoryRow?> GetRatePlanAsync(Guid id, RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default)
    {
        var hotelIds = AccessibleHotels(accessScope).Select(row => row.HotelId).ToHashSet();
        var row = _store.RatePlans.FirstOrDefault(item => item.Id == id && hotelIds.Contains(item.HotelId) && !item.IsDeleted);
        return Task.FromResult(row is null ? null : ToRatePlanRow(row));
    }

    public Task<bool> RatePlanCodeExistsAsync(Guid hotelId, string code, Guid? excludeId = null, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.RatePlans.Any(row => row.HotelId == hotelId && !row.IsDeleted && Same(row.RatePlanCode, code) && row.Id != excludeId));

    public Task CreateRatePlanAsync(RatePlan ratePlan, CancellationToken cancellationToken = default)
    {
        _store.RatePlans.Add(ratePlan);
        return Task.CompletedTask;
    }

    public Task<bool> UpdateRatePlanAsync(RatePlan ratePlan, CancellationToken cancellationToken = default)
    {
        var row = _store.RatePlans.FirstOrDefault(item => item.Id == ratePlan.Id && !item.IsDeleted);
        if (row is null) return Task.FromResult(false);
        row.HotelId = ratePlan.HotelId;
        row.RatePlanCode = ratePlan.RatePlanCode;
        row.RatePlanName = ratePlan.RatePlanName;
        row.Status = ratePlan.Status;
        row.ModifiedOnUtc = DateTime.UtcNow;
        return Task.FromResult(true);
    }

    public Task<bool> SoftDeleteRatePlanAsync(Guid id, DateTime modifiedOnUtc, RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default)
    {
        var hotelIds = AccessibleHotels(accessScope).Select(row => row.HotelId).ToHashSet();
        var row = _store.RatePlans.FirstOrDefault(item => item.Id == id && hotelIds.Contains(item.HotelId) && !item.IsDeleted);
        if (row is null) return Task.FromResult(false);
        row.IsDeleted = true;
        row.Status = "Inactive";
        row.ModifiedOnUtc = modifiedOnUtc;
        return Task.FromResult(true);
    }

    public Task<RateInventoryRepositoryPagedResult<RoomRateCalendarRepositoryRow>> ListRoomRateCalendarsAsync(RateInventoryCalendarListQuery query, CancellationToken cancellationToken = default)
    {
        var hotelIds = AccessibleHotels(query.AccessScope).Select(row => row.HotelId).ToHashSet();
        var rows = _store.RoomRateCalendars
            .Where(row => hotelIds.Contains(row.HotelId))
            .Where(row => !query.HotelId.HasValue || row.HotelId == query.HotelId.Value)
            .Where(row => !query.RoomTypeId.HasValue || row.RoomTypeId == query.RoomTypeId.Value)
            .Where(row => !query.RatePlanId.HasValue || row.RatePlanId == query.RatePlanId.Value)
            .Where(row => !query.FromDate.HasValue || row.RateDate >= query.FromDate.Value)
            .Where(row => !query.ToDate.HasValue || row.RateDate <= query.ToDate.Value)
            .Where(row => !query.StopSell.HasValue || row.StopSell == query.StopSell.Value)
            .Where(row => MatchesStatus(row.Status, query.Status))
            .OrderBy(row => row.RateDate)
            .Select(ToRateCalendarRow)
            .ToList();
        return Task.FromResult(Paged(rows, query.Page, query.Size));
    }

    public Task<RoomRateCalendarRepositoryRow?> GetRoomRateCalendarAsync(Guid id, RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default)
    {
        var hotelIds = AccessibleHotels(accessScope).Select(row => row.HotelId).ToHashSet();
        var row = _store.RoomRateCalendars.FirstOrDefault(item => item.Id == id && hotelIds.Contains(item.HotelId));
        return Task.FromResult(row is null ? null : ToRateCalendarRow(row));
    }

    public Task<RoomRateCalendar?> GetRoomRateCalendarByKeyAsync(Guid hotelId, Guid roomTypeId, Guid ratePlanId, DateOnly rateDate, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.RoomRateCalendars.FirstOrDefault(row => row.HotelId == hotelId && row.RoomTypeId == roomTypeId && row.RatePlanId == ratePlanId && row.RateDate == rateDate));

    public Task CreateRoomRateCalendarAsync(RoomRateCalendar row, CancellationToken cancellationToken = default)
    {
        _store.RoomRateCalendars.Add(row);
        return Task.CompletedTask;
    }

    public Task<bool> UpdateRoomRateCalendarAsync(RoomRateCalendar row, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.RoomRateCalendars.Any(item => item.Id == row.Id));

    public Task<bool> DeleteRoomRateCalendarAsync(Guid id, RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default)
    {
        var hotelIds = AccessibleHotels(accessScope).Select(row => row.HotelId).ToHashSet();
        var row = _store.RoomRateCalendars.FirstOrDefault(item => item.Id == id && hotelIds.Contains(item.HotelId));
        if (row is null) return Task.FromResult(false);
        _store.RoomRateCalendars.Remove(row);
        return Task.FromResult(true);
    }

    public Task<IReadOnlyList<RoomRateCalendarRepositoryRow>> ListRoomRateCalendarsByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default)
    {
        var set = ids.ToHashSet();
        IReadOnlyList<RoomRateCalendarRepositoryRow> rows = _store.RoomRateCalendars.Where(row => set.Contains(row.Id)).Select(ToRateCalendarRow).ToList();
        return Task.FromResult(rows);
    }

    public Task<RateInventoryRepositoryPagedResult<RoomInventoryRepositoryRow>> ListRoomInventoriesAsync(RateInventoryInventoryListQuery query, CancellationToken cancellationToken = default)
    {
        var hotelIds = AccessibleHotels(query.AccessScope).Select(row => row.HotelId).ToHashSet();
        var rows = _store.RoomInventories
            .Where(row => hotelIds.Contains(row.HotelId))
            .Where(row => !query.HotelId.HasValue || row.HotelId == query.HotelId.Value)
            .Where(row => !query.RoomTypeId.HasValue || row.RoomTypeId == query.RoomTypeId.Value)
            .Where(row => !query.FromDate.HasValue || row.InventoryDate >= query.FromDate.Value)
            .Where(row => !query.ToDate.HasValue || row.InventoryDate <= query.ToDate.Value)
            .Where(row => !query.StopSell.HasValue || row.StopSell == query.StopSell.Value)
            .Where(row => MatchesStatus(row.Status, query.Status))
            .OrderBy(row => row.InventoryDate)
            .Select(ToInventoryRow)
            .ToList();
        return Task.FromResult(Paged(rows, query.Page, query.Size));
    }

    public Task<RoomInventoryRepositoryRow?> GetRoomInventoryAsync(Guid id, RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default)
    {
        var hotelIds = AccessibleHotels(accessScope).Select(row => row.HotelId).ToHashSet();
        var row = _store.RoomInventories.FirstOrDefault(item => item.Id == id && hotelIds.Contains(item.HotelId));
        return Task.FromResult(row is null ? null : ToInventoryRow(row));
    }

    public Task<RoomInventory?> GetRoomInventoryByKeyAsync(Guid hotelId, Guid roomTypeId, DateOnly inventoryDate, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.RoomInventories.FirstOrDefault(row => row.HotelId == hotelId && row.RoomTypeId == roomTypeId && row.InventoryDate == inventoryDate));

    public Task CreateRoomInventoryAsync(RoomInventory row, CancellationToken cancellationToken = default)
    {
        _store.RoomInventories.Add(row);
        return Task.CompletedTask;
    }

    public Task<bool> UpdateRoomInventoryAsync(RoomInventory row, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.RoomInventories.Any(item => item.Id == row.Id));

    public Task<bool> DeleteRoomInventoryAsync(Guid id, RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default)
    {
        var hotelIds = AccessibleHotels(accessScope).Select(row => row.HotelId).ToHashSet();
        var row = _store.RoomInventories.FirstOrDefault(item => item.Id == id && hotelIds.Contains(item.HotelId));
        if (row is null) return Task.FromResult(false);
        _store.RoomInventories.Remove(row);
        return Task.FromResult(true);
    }

    public Task<IReadOnlyList<RoomInventoryRepositoryRow>> ListRoomInventoriesByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default)
    {
        var set = ids.ToHashSet();
        IReadOnlyList<RoomInventoryRepositoryRow> rows = _store.RoomInventories.Where(row => set.Contains(row.Id)).Select(ToInventoryRow).ToList();
        return Task.FromResult(rows);
    }

    public Task<IReadOnlyList<RateInventoryLookupRow>> ListHotelsAsync(RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<RateInventoryLookupRow>>(AccessibleHotels(accessScope)
            .OrderBy(row => row.Name)
            .Select(row => new RateInventoryLookupRow { GuidId = row.HotelId, Code = row.HotelCode, Name = row.Name, Status = row.Status })
            .ToList());

    public Task<IReadOnlyList<RateInventoryLookupRow>> ListRoomTypesAsync(Guid? hotelId, RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default)
    {
        var hotelIds = AccessibleHotels(accessScope).Select(row => row.HotelId).ToHashSet();
        IReadOnlyList<RateInventoryLookupRow> rows = _store.RoomTypes
            .Where(row => !row.IsDeleted && hotelIds.Contains(row.HotelId))
            .Where(row => !hotelId.HasValue || row.HotelId == hotelId.Value)
            .OrderBy(row => row.RoomTypeName)
            .Select(row => new RateInventoryLookupRow { GuidId = row.RoomTypeId, ParentId = row.HotelId, Code = row.RoomTypeCode, Name = row.RoomTypeName, Status = row.Status })
            .ToList();
        return Task.FromResult(rows);
    }

    public Task<IReadOnlyList<RateInventoryRoomTypeBedTypeRow>> ListRoomTypeBedTypesAsync(IReadOnlyCollection<Guid> roomTypeIds, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<RateInventoryRoomTypeBedTypeRow>>([]);

    public Task<IReadOnlyList<RateInventoryLookupRow>> ListRatePlanLookupsAsync(Guid? hotelId, RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default)
    {
        var hotelIds = AccessibleHotels(accessScope).Select(row => row.HotelId).ToHashSet();
        IReadOnlyList<RateInventoryLookupRow> rows = _store.RatePlans
            .Where(row => !row.IsDeleted && hotelIds.Contains(row.HotelId))
            .Where(row => !hotelId.HasValue || row.HotelId == hotelId.Value)
            .OrderBy(row => row.RatePlanName)
            .Select(row => new RateInventoryLookupRow { GuidId = row.Id, ParentId = row.HotelId, Code = row.RatePlanCode, Name = row.RatePlanName, Status = row.Status })
            .ToList();
        return Task.FromResult(rows);
    }

    public Task<IReadOnlyList<RateInventoryLookupRow>> ListMealPlanLookupsAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<RateInventoryLookupRow>>(_store.MealPlans.Where(row => !row.IsDeleted).Select(row => new RateInventoryLookupRow { IntId = row.Id, Code = row.MealPlanCode, Name = row.MealPlanName, Status = row.Status }).ToList());

    public Task<IReadOnlyList<RateInventoryLookupRow>> ListCancellationPolicyLookupsAsync(string? policyType, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<RateInventoryLookupRow>>(_store.CancellationPolicies.Where(row => string.IsNullOrWhiteSpace(policyType) || Same(row.PolicyType, policyType)).Select(row => new RateInventoryLookupRow { IntId = row.Id, Code = row.PolicyCode, Name = row.PolicyName, Status = row.Status }).ToList());

    public Task<bool> HotelExistsAsync(Guid hotelId, RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default) =>
        Task.FromResult(AccessibleHotels(accessScope).Any(row => row.HotelId == hotelId));

    public Task<bool> RoomTypeExistsAsync(Guid hotelId, Guid roomTypeId, RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default) =>
        Task.FromResult(AccessibleHotels(accessScope).Any(row => row.HotelId == hotelId) && _store.RoomTypes.Any(row => row.HotelId == hotelId && row.RoomTypeId == roomTypeId && !row.IsDeleted));

    public Task<bool> RatePlanExistsAsync(Guid hotelId, Guid ratePlanId, RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default) =>
        Task.FromResult(AccessibleHotels(accessScope).Any(row => row.HotelId == hotelId) && _store.RatePlans.Any(row => row.HotelId == hotelId && row.Id == ratePlanId && !row.IsDeleted));

    public Task<bool> MealPlanExistsAsync(int id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.MealPlans.Any(row => row.Id == id && !row.IsDeleted));

    public Task<bool> CancellationPolicyExistsAsync(int id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.CancellationPolicies.Any(row => row.Id == id));

    private IEnumerable<Hotel> AccessibleHotels(RateInventoryAccessScope accessScope)
    {
        var hotels = _store.Hotels.Where(row => !row.IsDeleted);
        if (accessScope.CanViewAll) return hotels;

        var accessIds = accessScope.HotelAccessIds?.ToHashSet() ?? [];
        return hotels.Where(row =>
            accessIds.Contains(row.HotelId) ||
            (accessScope.CurrentUserId.HasValue && row.OwnerId == accessScope.CurrentUserId.Value) ||
            _store.HotelStaffAssignments.Any(assignment =>
                accessScope.CurrentUserId.HasValue &&
                assignment.UserId == accessScope.CurrentUserId.Value &&
                assignment.HotelId == row.HotelId &&
                assignment.CanAccessHotel &&
                Same(assignment.Status, "Active")));
    }

    private RatePlanRepositoryRow ToRatePlanRow(RatePlan row)
    {
        var hotel = _store.Hotels.FirstOrDefault(item => item.HotelId == row.HotelId);
        return new RatePlanRepositoryRow
        {
            Id = row.Id,
            HotelId = row.HotelId,
            HotelName = hotel?.Name ?? string.Empty,
            RatePlanCode = row.RatePlanCode,
            RatePlanName = row.RatePlanName,
            MealPlanId = row.MealPlanId,
            CancellationPolicyId = row.CancellationPolicyId,
            NoShowPolicyId = row.NoShowPolicyId,
            Description = row.Description,
            IsRefundable = row.IsRefundable,
            PayAtHotelAllowed = row.PayAtHotelAllowed,
            OnlinePaymentRequired = row.OnlinePaymentRequired,
            MinimumStayNights = row.MinimumStayNights,
            MaximumStayNights = row.MaximumStayNights,
            DisplayOrder = row.DisplayOrder,
            Status = row.Status,
            CreatedBy = row.CreatedBy,
            CreatedOnUtc = row.CreatedOnUtc,
            ModifiedBy = row.ModifiedBy,
            ModifiedOnUtc = row.ModifiedOnUtc,
            IsDeleted = row.IsDeleted,
            RowVersion = row.RowVersion
        };
    }

    private RoomRateCalendarRepositoryRow ToRateCalendarRow(RoomRateCalendar row)
    {
        var hotel = _store.Hotels.FirstOrDefault(item => item.HotelId == row.HotelId);
        var roomType = _store.RoomTypes.FirstOrDefault(item => item.RoomTypeId == row.RoomTypeId);
        var ratePlan = _store.RatePlans.FirstOrDefault(item => item.Id == row.RatePlanId);
        return new RoomRateCalendarRepositoryRow
        {
            Id = row.Id,
            HotelId = row.HotelId,
            HotelName = hotel?.Name ?? string.Empty,
            RoomTypeId = row.RoomTypeId,
            RoomTypeName = roomType?.RoomTypeName ?? string.Empty,
            RatePlanId = row.RatePlanId,
            RatePlanName = ratePlan?.RatePlanName ?? string.Empty,
            RateDate = row.RateDate,
            BaseRate = row.BaseRate,
            ExtraAdultRate = row.ExtraAdultRate,
            ExtraChildRate = row.ExtraChildRate,
            ExtraBedRate = row.ExtraBedRate,
            MinimumStayNights = row.MinimumStayNights,
            MaximumStayNights = row.MaximumStayNights,
            StopSell = row.StopSell,
            TaxProfileId = row.TaxProfileId,
            Status = row.Status,
            CreatedBy = row.CreatedBy,
            CreatedOnUtc = row.CreatedOnUtc,
            ModifiedBy = row.ModifiedBy,
            ModifiedOnUtc = row.ModifiedOnUtc,
            RowVersion = row.RowVersion
        };
    }

    private RoomInventoryRepositoryRow ToInventoryRow(RoomInventory row)
    {
        var hotel = _store.Hotels.FirstOrDefault(item => item.HotelId == row.HotelId);
        var roomType = _store.RoomTypes.FirstOrDefault(item => item.RoomTypeId == row.RoomTypeId);
        return new RoomInventoryRepositoryRow
        {
            Id = row.Id,
            HotelId = row.HotelId,
            HotelName = hotel?.Name ?? string.Empty,
            RoomTypeId = row.RoomTypeId,
            RoomTypeName = roomType?.RoomTypeName ?? string.Empty,
            InventoryDate = row.InventoryDate,
            TotalRooms = row.TotalRooms,
            BookedRooms = row.BookedRooms,
            BlockedRooms = row.BlockedRooms,
            AvailableRooms = row.TotalRooms - row.BookedRooms - row.BlockedRooms,
            StopSell = row.StopSell,
            Status = row.Status,
            Remarks = row.Remarks,
            CreatedBy = row.CreatedBy,
            CreatedOnUtc = row.CreatedOnUtc,
            ModifiedBy = row.ModifiedBy,
            ModifiedOnUtc = row.ModifiedOnUtc,
            RowVersion = row.RowVersion
        };
    }

    private static RateInventoryRepositoryPagedResult<T> Paged<T>(IReadOnlyList<T> rows, int page, int size) =>
        new(rows.Skip((Math.Max(1, page) - 1) * Math.Clamp(size <= 0 ? 20 : size, 1, 100)).Take(Math.Clamp(size <= 0 ? 20 : size, 1, 100)).ToList(), rows.Count);

    private static int NextInt(IEnumerable<int> values) =>
        values.DefaultIfEmpty(0).Max() + 1;

    private static bool MatchesStatus(string? value, string? expected) =>
        string.IsNullOrWhiteSpace(expected) || Same(value, expected);

    private static bool MatchesSearch(string? search, params string?[] values)
    {
        if (string.IsNullOrWhiteSpace(search)) return true;
        var term = search.Trim();
        return values.Any(value => value?.Contains(term, StringComparison.OrdinalIgnoreCase) == true);
    }

    private static bool Same(string? left, string? right) =>
        string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
}
