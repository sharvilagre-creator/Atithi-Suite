using System.Data;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;

namespace AtithiSuite.Infrastructure.Repositories;

public sealed class RateInventoryRepository : IRateInventoryRepository
{
    private readonly IDbConnectionFactory _db;

    public RateInventoryRepository(IDbConnectionFactory db) => _db = db;

    public Task<RateInventoryRepositoryPagedResult<MealPlan>> ListMealPlansAsync(RateInventorySimpleListQuery query, CancellationToken cancellationToken = default) =>
        QueryPagedAsync<MealPlan>("dbo.sp_RateInventory_MealPlans_List", query, cancellationToken);

    public Task<MealPlan?> GetMealPlanAsync(int id, CancellationToken cancellationToken = default) =>
        QuerySingleOrDefaultAsync<MealPlan>("dbo.sp_RateInventory_MealPlans_Get", new { Id = id }, cancellationToken);

    public Task<bool> MealPlanCodeExistsAsync(string code, int? excludeId = null, CancellationToken cancellationToken = default) =>
        QueryBoolAsync("dbo.sp_RateInventory_MealPlans_CodeExists", new { MealPlanCode = code, ExcludeId = excludeId }, cancellationToken);

    public Task<int> CreateMealPlanAsync(MealPlan mealPlan, CancellationToken cancellationToken = default) =>
        QueryIntAsync("dbo.sp_RateInventory_MealPlans_Create", ToMealPlanParameters(mealPlan), cancellationToken);

    public async Task<bool> UpdateMealPlanAsync(MealPlan mealPlan, CancellationToken cancellationToken = default) =>
        await QueryIntAsync("dbo.sp_RateInventory_MealPlans_Update", ToMealPlanParameters(mealPlan), cancellationToken) > 0;

    public async Task<bool> SoftDeleteMealPlanAsync(int id, CancellationToken cancellationToken = default) =>
        await QueryIntAsync("dbo.sp_RateInventory_MealPlans_Delete", new { Id = id }, cancellationToken) > 0;

    public Task<RateInventoryRepositoryPagedResult<CancellationPolicy>> ListCancellationPoliciesAsync(RateInventoryCancellationPolicyListQuery query, CancellationToken cancellationToken = default) =>
        QueryPagedAsync<CancellationPolicy>("dbo.sp_RateInventory_CancellationPolicies_List", query, cancellationToken);

    public Task<CancellationPolicy?> GetCancellationPolicyAsync(int id, CancellationToken cancellationToken = default) =>
        QuerySingleOrDefaultAsync<CancellationPolicy>("dbo.sp_RateInventory_CancellationPolicies_Get", new { Id = id }, cancellationToken);

    public Task<bool> CancellationPolicyCodeExistsAsync(string code, int? excludeId = null, CancellationToken cancellationToken = default) =>
        QueryBoolAsync("dbo.sp_RateInventory_CancellationPolicies_CodeExists", new { PolicyCode = code, ExcludeId = excludeId }, cancellationToken);

    public Task<int> CreateCancellationPolicyAsync(CancellationPolicy policy, CancellationToken cancellationToken = default) =>
        QueryIntAsync("dbo.sp_RateInventory_CancellationPolicies_Create", ToCancellationPolicyParameters(policy), cancellationToken);

    public async Task<bool> UpdateCancellationPolicyAsync(CancellationPolicy policy, CancellationToken cancellationToken = default) =>
        await QueryIntAsync("dbo.sp_RateInventory_CancellationPolicies_Update", ToCancellationPolicyParameters(policy), cancellationToken) > 0;

    public async Task<bool> DeactivateCancellationPolicyAsync(int id, CancellationToken cancellationToken = default) =>
        await QueryIntAsync("dbo.sp_RateInventory_CancellationPolicies_Deactivate", new { Id = id }, cancellationToken) > 0;

    public Task<RateInventoryRepositoryPagedResult<TaxProfile>> ListTaxProfilesAsync(RateInventorySimpleListQuery query, CancellationToken cancellationToken = default) =>
        QueryPagedAsync<TaxProfile>("dbo.sp_RateInventory_TaxProfiles_List", query, cancellationToken);

    public Task<TaxProfile?> GetTaxProfileAsync(int id, CancellationToken cancellationToken = default) =>
        QuerySingleOrDefaultAsync<TaxProfile>("dbo.sp_RateInventory_TaxProfiles_Get", new { Id = id }, cancellationToken);

    public Task<bool> TaxProfileCodeExistsAsync(string code, int? excludeId = null, CancellationToken cancellationToken = default) =>
        QueryBoolAsync("dbo.sp_RateInventory_TaxProfiles_CodeExists", new { TaxProfileCode = code, ExcludeId = excludeId }, cancellationToken);

    public Task<int> CreateTaxProfileAsync(TaxProfile taxProfile, CancellationToken cancellationToken = default) =>
        QueryIntAsync("dbo.sp_RateInventory_TaxProfiles_Create", ToTaxProfileParameters(taxProfile), cancellationToken);

    public async Task<bool> UpdateTaxProfileAsync(TaxProfile taxProfile, CancellationToken cancellationToken = default) =>
        await QueryIntAsync("dbo.sp_RateInventory_TaxProfiles_Update", ToTaxProfileParameters(taxProfile), cancellationToken) > 0;

    public async Task<bool> DeactivateTaxProfileAsync(int id, CancellationToken cancellationToken = default) =>
        await QueryIntAsync("dbo.sp_RateInventory_TaxProfiles_Deactivate", new { Id = id }, cancellationToken) > 0;

    public Task<RateInventoryRepositoryPagedResult<RatePlanRepositoryRow>> ListRatePlansAsync(RateInventoryRatePlanListQuery query, CancellationToken cancellationToken = default) =>
        QueryPagedAsync<RatePlanRepositoryRow>("dbo.sp_RateInventory_RatePlans_List", AccessParameters(query.AccessScope, new { query.HotelId, query.Search, query.Status, query.Page, query.Size }), cancellationToken);

    public Task<RatePlanRepositoryRow?> GetRatePlanAsync(Guid id, RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default) =>
        QuerySingleOrDefaultAsync<RatePlanRepositoryRow>("dbo.sp_RateInventory_RatePlans_Get", AccessParameters(accessScope, new { Id = id }), cancellationToken);

    public Task<bool> RatePlanCodeExistsAsync(Guid hotelId, string code, Guid? excludeId = null, CancellationToken cancellationToken = default) =>
        QueryBoolAsync("dbo.sp_RateInventory_RatePlans_CodeExists", new { HotelId = hotelId, RatePlanCode = code, ExcludeId = excludeId }, cancellationToken);

    public Task CreateRatePlanAsync(RatePlan ratePlan, CancellationToken cancellationToken = default) =>
        ExecuteAsync("dbo.sp_RateInventory_RatePlans_Create", ToRatePlanParameters(ratePlan), cancellationToken);

    public async Task<bool> UpdateRatePlanAsync(RatePlan ratePlan, CancellationToken cancellationToken = default) =>
        await QueryIntAsync("dbo.sp_RateInventory_RatePlans_Update", ToRatePlanParameters(ratePlan), cancellationToken) > 0;

    public async Task<bool> SoftDeleteRatePlanAsync(Guid id, DateTime modifiedOnUtc, RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default) =>
        await QueryIntAsync("dbo.sp_RateInventory_RatePlans_Delete", AccessParameters(accessScope, new { Id = id, ModifiedOnUtc = modifiedOnUtc }), cancellationToken) > 0;

    public Task<RateInventoryRepositoryPagedResult<RoomRateCalendarRepositoryRow>> ListRoomRateCalendarsAsync(RateInventoryCalendarListQuery query, CancellationToken cancellationToken = default) =>
        QueryPagedAsync<RoomRateCalendarRepositoryRow>("dbo.sp_RateInventory_RoomRateCalendars_List", AccessParameters(query.AccessScope, new { query.HotelId, query.RoomTypeId, query.RatePlanId, query.FromDate, query.ToDate, query.StopSell, query.Status, query.Page, query.Size }), cancellationToken);

    public Task<RoomRateCalendarRepositoryRow?> GetRoomRateCalendarAsync(Guid id, RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default) =>
        QuerySingleOrDefaultAsync<RoomRateCalendarRepositoryRow>("dbo.sp_RateInventory_RoomRateCalendars_Get", AccessParameters(accessScope, new { Id = id }), cancellationToken);

    public Task<RoomRateCalendar?> GetRoomRateCalendarByKeyAsync(Guid hotelId, Guid roomTypeId, Guid ratePlanId, DateOnly rateDate, CancellationToken cancellationToken = default) =>
        QuerySingleOrDefaultAsync<RoomRateCalendar>("dbo.sp_RateInventory_RoomRateCalendars_GetByKey", new { HotelId = hotelId, RoomTypeId = roomTypeId, RatePlanId = ratePlanId, RateDate = rateDate }, cancellationToken);

    public Task CreateRoomRateCalendarAsync(RoomRateCalendar row, CancellationToken cancellationToken = default) =>
        ExecuteAsync("dbo.sp_RateInventory_RoomRateCalendars_Create", ToRoomRateCalendarParameters(row), cancellationToken);

    public async Task<bool> UpdateRoomRateCalendarAsync(RoomRateCalendar row, CancellationToken cancellationToken = default) =>
        await QueryIntAsync("dbo.sp_RateInventory_RoomRateCalendars_Update", ToRoomRateCalendarParameters(row), cancellationToken) > 0;

    public async Task<bool> DeleteRoomRateCalendarAsync(Guid id, RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default) =>
        await QueryIntAsync("dbo.sp_RateInventory_RoomRateCalendars_Delete", AccessParameters(accessScope, new { Id = id }), cancellationToken) > 0;

    public Task<IReadOnlyList<RoomRateCalendarRepositoryRow>> ListRoomRateCalendarsByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default) =>
        QueryListAsync<RoomRateCalendarRepositoryRow>("dbo.sp_RateInventory_RoomRateCalendars_ListByIds", new { IdsCsv = ToCsv(ids) }, cancellationToken);

    public Task<RateInventoryRepositoryPagedResult<RoomInventoryRepositoryRow>> ListRoomInventoriesAsync(RateInventoryInventoryListQuery query, CancellationToken cancellationToken = default) =>
        QueryPagedAsync<RoomInventoryRepositoryRow>("dbo.sp_RateInventory_RoomInventories_List", AccessParameters(query.AccessScope, new { query.HotelId, query.RoomTypeId, query.FromDate, query.ToDate, query.StopSell, query.Status, query.Page, query.Size }), cancellationToken);

    public Task<RoomInventoryRepositoryRow?> GetRoomInventoryAsync(Guid id, RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default) =>
        QuerySingleOrDefaultAsync<RoomInventoryRepositoryRow>("dbo.sp_RateInventory_RoomInventories_Get", AccessParameters(accessScope, new { Id = id }), cancellationToken);

    public Task<RoomInventory?> GetRoomInventoryByKeyAsync(Guid hotelId, Guid roomTypeId, DateOnly inventoryDate, CancellationToken cancellationToken = default) =>
        QuerySingleOrDefaultAsync<RoomInventory>("dbo.sp_RateInventory_RoomInventories_GetByKey", new { HotelId = hotelId, RoomTypeId = roomTypeId, InventoryDate = inventoryDate }, cancellationToken);

    public Task CreateRoomInventoryAsync(RoomInventory row, CancellationToken cancellationToken = default) =>
        ExecuteAsync("dbo.sp_RateInventory_RoomInventories_Create", ToRoomInventoryParameters(row), cancellationToken);

    public async Task<bool> UpdateRoomInventoryAsync(RoomInventory row, CancellationToken cancellationToken = default) =>
        await QueryIntAsync("dbo.sp_RateInventory_RoomInventories_Update", ToRoomInventoryParameters(row), cancellationToken) > 0;

    public async Task<bool> DeleteRoomInventoryAsync(Guid id, RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default) =>
        await QueryIntAsync("dbo.sp_RateInventory_RoomInventories_Delete", AccessParameters(accessScope, new { Id = id }), cancellationToken) > 0;

    public Task<IReadOnlyList<RoomInventoryRepositoryRow>> ListRoomInventoriesByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default) =>
        QueryListAsync<RoomInventoryRepositoryRow>("dbo.sp_RateInventory_RoomInventories_ListByIds", new { IdsCsv = ToCsv(ids) }, cancellationToken);

    public Task<IReadOnlyList<RateInventoryLookupRow>> ListHotelsAsync(RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default) =>
        QueryListAsync<RateInventoryLookupRow>("dbo.sp_RateInventory_Hotels_List", AccessParameters(accessScope), cancellationToken);

    public Task<IReadOnlyList<RateInventoryLookupRow>> ListRoomTypesAsync(Guid? hotelId, RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default) =>
        QueryListAsync<RateInventoryLookupRow>("dbo.sp_RateInventory_RoomTypes_List", AccessParameters(accessScope, new { HotelId = hotelId }), cancellationToken);

    public Task<IReadOnlyList<RateInventoryRoomTypeBedTypeRow>> ListRoomTypeBedTypesAsync(IReadOnlyCollection<Guid> roomTypeIds, CancellationToken cancellationToken = default) =>
        QueryListAsync<RateInventoryRoomTypeBedTypeRow>("dbo.sp_RateInventory_RoomTypes_BedTypes_List", new { RoomTypeIdsCsv = ToCsv(roomTypeIds) }, cancellationToken);

    public Task<IReadOnlyList<RateInventoryLookupRow>> ListRatePlanLookupsAsync(Guid? hotelId, RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default) =>
        QueryListAsync<RateInventoryLookupRow>("dbo.sp_RateInventory_RatePlans_Lookup", AccessParameters(accessScope, new { HotelId = hotelId }), cancellationToken);

    public Task<IReadOnlyList<RateInventoryLookupRow>> ListMealPlanLookupsAsync(CancellationToken cancellationToken = default) =>
        QueryListAsync<RateInventoryLookupRow>("dbo.sp_RateInventory_MealPlans_Lookup", null, cancellationToken);

    public Task<IReadOnlyList<RateInventoryLookupRow>> ListCancellationPolicyLookupsAsync(string? policyType, CancellationToken cancellationToken = default) =>
        QueryListAsync<RateInventoryLookupRow>("dbo.sp_RateInventory_CancellationPolicies_Lookup", new { PolicyType = policyType }, cancellationToken);

    public Task<bool> HotelExistsAsync(Guid hotelId, RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default) =>
        QueryBoolAsync("dbo.sp_RateInventory_Hotels_Exists", AccessParameters(accessScope, new { HotelId = hotelId }), cancellationToken);

    public Task<bool> RoomTypeExistsAsync(Guid hotelId, Guid roomTypeId, RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default) =>
        QueryBoolAsync("dbo.sp_RateInventory_RoomTypes_Exists", AccessParameters(accessScope, new { HotelId = hotelId, RoomTypeId = roomTypeId }), cancellationToken);

    public Task<bool> RatePlanExistsAsync(Guid hotelId, Guid ratePlanId, RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default) =>
        QueryBoolAsync("dbo.sp_RateInventory_RatePlans_Exists", AccessParameters(accessScope, new { HotelId = hotelId, RatePlanId = ratePlanId }), cancellationToken);

    public Task<bool> MealPlanExistsAsync(int id, CancellationToken cancellationToken = default) =>
        QueryBoolAsync("dbo.sp_RateInventory_MealPlans_Exists", new { Id = id }, cancellationToken);

    public Task<bool> CancellationPolicyExistsAsync(int id, CancellationToken cancellationToken = default) =>
        QueryBoolAsync("dbo.sp_RateInventory_CancellationPolicies_Exists", new { Id = id }, cancellationToken);

    private async Task<RateInventoryRepositoryPagedResult<T>> QueryPagedAsync<T>(string procedure, object? parameters, CancellationToken cancellationToken)
    {
        using var connection = _db.CreateConnection();
        using var multi = await connection.QueryMultipleAsync(new CommandDefinition(procedure, parameters, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
        var rows = (await multi.ReadAsync<T>()).ToList();
        var total = await multi.ReadSingleAsync<int>();
        return new RateInventoryRepositoryPagedResult<T>(rows, total);
    }

    private async Task<IReadOnlyList<T>> QueryListAsync<T>(string procedure, object? parameters, CancellationToken cancellationToken)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<T>(new CommandDefinition(procedure, parameters, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
        return rows.ToList();
    }

    private async Task<T?> QuerySingleOrDefaultAsync<T>(string procedure, object parameters, CancellationToken cancellationToken)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<T>(new CommandDefinition(procedure, parameters, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }

    private async Task<bool> QueryBoolAsync(string procedure, object parameters, CancellationToken cancellationToken)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleAsync<bool>(new CommandDefinition(procedure, parameters, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }

    private async Task<int> QueryIntAsync(string procedure, object parameters, CancellationToken cancellationToken)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleAsync<int>(new CommandDefinition(procedure, parameters, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }

    private async Task ExecuteAsync(string procedure, object parameters, CancellationToken cancellationToken)
    {
        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(procedure, parameters, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }

    private static DynamicParameters AccessParameters(RateInventoryAccessScope accessScope, object? values = null)
    {
        var parameters = new DynamicParameters(values);
        parameters.Add("CurrentUserId", accessScope.CurrentUserId);
        parameters.Add("CanViewAll", accessScope.CanViewAll);
        parameters.Add("HotelAccessIdsCsv", ToCsv(accessScope.HotelAccessIds));
        return parameters;
    }

    private static string? ToCsv(IEnumerable<Guid>? values)
    {
        var ids = values?.Where(value => value != Guid.Empty).Distinct().Select(value => value.ToString("D")).ToArray();
        return ids is { Length: > 0 } ? string.Join(",", ids) : null;
    }

    private static object ToMealPlanParameters(MealPlan row) => new
    {
        row.Id,
        row.MealPlanCode,
        row.MealPlanName,
        row.Description,
        row.DisplayOrder,
        row.Status,
        row.CreatedOnUtc,
        row.IsDeleted
    };

    private static object ToCancellationPolicyParameters(CancellationPolicy row) => new
    {
        row.Id,
        row.PolicyCode,
        row.PolicyName,
        row.PolicyType,
        row.Description,
        row.FreeCancellationBeforeHours,
        row.CancellationChargeType,
        row.CancellationChargeValue,
        row.NoShowChargeType,
        row.NoShowChargeValue,
        row.RefundAllowed,
        row.DisplayOrder,
        row.Status
    };

    private static object ToTaxProfileParameters(TaxProfile row) => new
    {
        row.Id,
        row.TaxProfileCode,
        row.TaxProfileName,
        row.TaxType,
        row.TaxPercentage,
        row.EffectiveFrom,
        row.EffectiveTo,
        row.ApplicableOn,
        row.DisplayOrder,
        row.Status
    };

    private static object ToRatePlanParameters(RatePlan row) => new
    {
        row.Id,
        row.HotelId,
        row.RatePlanCode,
        row.RatePlanName,
        row.Description,
        row.MealPlanId,
        row.CancellationPolicyId,
        row.NoShowPolicyId,
        row.IsRefundable,
        row.PayAtHotelAllowed,
        row.OnlinePaymentRequired,
        row.MinimumStayNights,
        row.MaximumStayNights,
        row.DisplayOrder,
        row.Status,
        row.CreatedBy,
        row.CreatedOnUtc,
        row.ModifiedBy,
        row.ModifiedOnUtc,
        row.IsDeleted
    };

    private static object ToRoomRateCalendarParameters(RoomRateCalendar row) => new
    {
        row.Id,
        row.HotelId,
        row.RoomTypeId,
        row.RatePlanId,
        row.RateDate,
        row.BaseRate,
        row.ExtraAdultRate,
        row.ExtraChildRate,
        row.ExtraBedRate,
        row.MinimumStayNights,
        row.MaximumStayNights,
        row.StopSell,
        row.TaxProfileId,
        row.Status,
        row.CreatedBy,
        row.CreatedOnUtc,
        row.ModifiedBy,
        row.ModifiedOnUtc
    };

    private static object ToRoomInventoryParameters(RoomInventory row) => new
    {
        row.Id,
        row.HotelId,
        row.RoomTypeId,
        row.InventoryDate,
        row.TotalRooms,
        row.BookedRooms,
        row.BlockedRooms,
        row.StopSell,
        row.Status,
        row.Remarks,
        row.CreatedBy,
        row.CreatedOnUtc,
        row.ModifiedBy,
        row.ModifiedOnUtc
    };
}
