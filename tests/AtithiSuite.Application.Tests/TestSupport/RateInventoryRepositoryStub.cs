using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Tests.TestSupport;

public abstract class RateInventoryRepositoryStub : IRateInventoryRepository
{
    public virtual Task<RateInventoryRepositoryPagedResult<MealPlan>> ListMealPlansAsync(RateInventorySimpleListQuery query, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public virtual Task<MealPlan?> GetMealPlanAsync(int id, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public virtual Task<bool> MealPlanCodeExistsAsync(string code, int? excludeId = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public virtual Task<int> CreateMealPlanAsync(MealPlan mealPlan, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public virtual Task<bool> UpdateMealPlanAsync(MealPlan mealPlan, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public virtual Task<bool> SoftDeleteMealPlanAsync(int id, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public virtual Task<RateInventoryRepositoryPagedResult<CancellationPolicy>> ListCancellationPoliciesAsync(RateInventoryCancellationPolicyListQuery query, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public virtual Task<CancellationPolicy?> GetCancellationPolicyAsync(int id, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public virtual Task<bool> CancellationPolicyCodeExistsAsync(string code, int? excludeId = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public virtual Task<int> CreateCancellationPolicyAsync(CancellationPolicy policy, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public virtual Task<bool> UpdateCancellationPolicyAsync(CancellationPolicy policy, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public virtual Task<bool> DeactivateCancellationPolicyAsync(int id, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public virtual Task<RateInventoryRepositoryPagedResult<TaxProfile>> ListTaxProfilesAsync(RateInventorySimpleListQuery query, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public virtual Task<TaxProfile?> GetTaxProfileAsync(int id, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public virtual Task<bool> TaxProfileCodeExistsAsync(string code, int? excludeId = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public virtual Task<int> CreateTaxProfileAsync(TaxProfile taxProfile, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public virtual Task<bool> UpdateTaxProfileAsync(TaxProfile taxProfile, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public virtual Task<bool> DeactivateTaxProfileAsync(int id, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public virtual Task<RateInventoryRepositoryPagedResult<RatePlanRepositoryRow>> ListRatePlansAsync(RateInventoryRatePlanListQuery query, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public virtual Task<RatePlanRepositoryRow?> GetRatePlanAsync(Guid id, RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public virtual Task<bool> RatePlanCodeExistsAsync(Guid hotelId, string code, Guid? excludeId = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public virtual Task CreateRatePlanAsync(RatePlan ratePlan, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public virtual Task<bool> UpdateRatePlanAsync(RatePlan ratePlan, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public virtual Task<bool> SoftDeleteRatePlanAsync(Guid id, DateTime modifiedOnUtc, RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public virtual Task<RateInventoryRepositoryPagedResult<RoomRateCalendarRepositoryRow>> ListRoomRateCalendarsAsync(RateInventoryCalendarListQuery query, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public virtual Task<RoomRateCalendarRepositoryRow?> GetRoomRateCalendarAsync(Guid id, RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public virtual Task<RoomRateCalendar?> GetRoomRateCalendarByKeyAsync(Guid hotelId, Guid roomTypeId, Guid ratePlanId, DateOnly rateDate, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public virtual Task CreateRoomRateCalendarAsync(RoomRateCalendar row, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public virtual Task<bool> UpdateRoomRateCalendarAsync(RoomRateCalendar row, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public virtual Task<bool> DeleteRoomRateCalendarAsync(Guid id, RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public virtual Task<IReadOnlyList<RoomRateCalendarRepositoryRow>> ListRoomRateCalendarsByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public virtual Task<RateInventoryRepositoryPagedResult<RoomInventoryRepositoryRow>> ListRoomInventoriesAsync(RateInventoryInventoryListQuery query, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public virtual Task<RoomInventoryRepositoryRow?> GetRoomInventoryAsync(Guid id, RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public virtual Task<RoomInventory?> GetRoomInventoryByKeyAsync(Guid hotelId, Guid roomTypeId, DateOnly inventoryDate, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public virtual Task CreateRoomInventoryAsync(RoomInventory row, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public virtual Task<bool> UpdateRoomInventoryAsync(RoomInventory row, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public virtual Task<bool> DeleteRoomInventoryAsync(Guid id, RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public virtual Task<IReadOnlyList<RoomInventoryRepositoryRow>> ListRoomInventoriesByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public virtual Task<IReadOnlyList<RateInventoryLookupRow>> ListHotelsAsync(RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public virtual Task<IReadOnlyList<RateInventoryLookupRow>> ListRoomTypesAsync(Guid? hotelId, RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public virtual Task<IReadOnlyList<RateInventoryRoomTypeBedTypeRow>> ListRoomTypeBedTypesAsync(IReadOnlyCollection<Guid> roomTypeIds, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public virtual Task<IReadOnlyList<RateInventoryLookupRow>> ListRatePlanLookupsAsync(Guid? hotelId, RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public virtual Task<IReadOnlyList<RateInventoryLookupRow>> ListMealPlanLookupsAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public virtual Task<IReadOnlyList<RateInventoryLookupRow>> ListCancellationPolicyLookupsAsync(string? policyType, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public virtual Task<bool> HotelExistsAsync(Guid hotelId, RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public virtual Task<bool> RoomTypeExistsAsync(Guid hotelId, Guid roomTypeId, RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public virtual Task<bool> RatePlanExistsAsync(Guid hotelId, Guid ratePlanId, RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public virtual Task<bool> MealPlanExistsAsync(int id, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public virtual Task<bool> CancellationPolicyExistsAsync(int id, CancellationToken cancellationToken = default) => throw new NotSupportedException();
}

public sealed class InMemoryRateInventoryRepository : RateInventoryRepositoryStub
{
    private readonly IReadOnlyList<RoomInventoryRepositoryRow> _inventories;
    private readonly IReadOnlyList<RoomRateCalendarRepositoryRow> _rateCalendars;

    public InMemoryRateInventoryRepository(
        IReadOnlyList<RoomInventoryRepositoryRow>? inventories = null,
        IReadOnlyList<RoomRateCalendarRepositoryRow>? rateCalendars = null)
    {
        _inventories = inventories ?? [];
        _rateCalendars = rateCalendars ?? [];
    }

    public override Task<RateInventoryRepositoryPagedResult<RoomInventoryRepositoryRow>> ListRoomInventoriesAsync(RateInventoryInventoryListQuery query, CancellationToken cancellationToken = default)
    {
        var rows = _inventories
            .Where(row => !query.HotelId.HasValue || row.HotelId == query.HotelId.Value)
            .Where(row => !query.RoomTypeId.HasValue || row.RoomTypeId == query.RoomTypeId.Value)
            .Where(row => !query.FromDate.HasValue || row.InventoryDate >= query.FromDate.Value)
            .Where(row => !query.ToDate.HasValue || row.InventoryDate <= query.ToDate.Value)
            .Where(row => !query.StopSell.HasValue || row.StopSell == query.StopSell.Value)
            .Where(row => string.IsNullOrWhiteSpace(query.Status) || row.Status.Equals(query.Status, StringComparison.OrdinalIgnoreCase))
            .OrderBy(row => row.InventoryDate)
            .ToList();

        return Task.FromResult(new RateInventoryRepositoryPagedResult<RoomInventoryRepositoryRow>(rows, rows.Count));
    }

    public override Task<RateInventoryRepositoryPagedResult<RoomRateCalendarRepositoryRow>> ListRoomRateCalendarsAsync(RateInventoryCalendarListQuery query, CancellationToken cancellationToken = default)
    {
        var rows = _rateCalendars
            .Where(row => !query.HotelId.HasValue || row.HotelId == query.HotelId.Value)
            .Where(row => !query.RoomTypeId.HasValue || row.RoomTypeId == query.RoomTypeId.Value)
            .Where(row => !query.RatePlanId.HasValue || row.RatePlanId == query.RatePlanId.Value)
            .Where(row => !query.FromDate.HasValue || row.RateDate >= query.FromDate.Value)
            .Where(row => !query.ToDate.HasValue || row.RateDate <= query.ToDate.Value)
            .Where(row => !query.StopSell.HasValue || row.StopSell == query.StopSell.Value)
            .Where(row => string.IsNullOrWhiteSpace(query.Status) || row.Status.Equals(query.Status, StringComparison.OrdinalIgnoreCase))
            .OrderBy(row => row.RateDate)
            .ToList();

        return Task.FromResult(new RateInventoryRepositoryPagedResult<RoomRateCalendarRepositoryRow>(rows, rows.Count));
    }
}
