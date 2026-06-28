using System.Globalization;
using AtithiSuite.Application.Caching;
using AtithiSuite.Application.DTOs.RateInventory;
using AtithiSuite.Application.Services.Localization;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Services;

public interface IRateInventoryService
{
    Task<RateInventoryPagedResult<MealPlanDto>> GetMealPlansAsync(RateInventoryListQuery query, CancellationToken cancellationToken = default);
    Task<MealPlanDto> CreateMealPlanAsync(UpsertMealPlanRequest request, CancellationToken cancellationToken = default);
    Task<bool> UpdateMealPlanAsync(int id, UpsertMealPlanRequest request, CancellationToken cancellationToken = default);
    Task<bool> DeleteMealPlanAsync(int id, CancellationToken cancellationToken = default);
    Task<RateInventoryPagedResult<CancellationPolicyDto>> GetCancellationPoliciesAsync(RateInventoryListQuery query, CancellationToken cancellationToken = default);
    Task<CancellationPolicyDto> CreateCancellationPolicyAsync(UpsertCancellationPolicyRequest request, CancellationToken cancellationToken = default);
    Task<bool> UpdateCancellationPolicyAsync(int id, UpsertCancellationPolicyRequest request, CancellationToken cancellationToken = default);
    Task<bool> DeleteCancellationPolicyAsync(int id, CancellationToken cancellationToken = default);
    Task<RateInventoryPagedResult<RatePlanDto>> GetRatePlansAsync(RateInventoryListQuery query, Guid? currentUserId = null, bool canViewAll = true, IReadOnlyCollection<Guid>? hotelAccessIds = null, CancellationToken cancellationToken = default);
    Task<RatePlanDto> CreateRatePlanAsync(UpsertRatePlanRequest request, Guid? currentUserId = null, bool canViewAll = true, IReadOnlyCollection<Guid>? hotelAccessIds = null, CancellationToken cancellationToken = default);
    Task<bool> UpdateRatePlanAsync(Guid id, UpsertRatePlanRequest request, Guid? currentUserId = null, bool canViewAll = true, IReadOnlyCollection<Guid>? hotelAccessIds = null, CancellationToken cancellationToken = default);
    Task<bool> DeleteRatePlanAsync(Guid id, Guid? currentUserId = null, bool canViewAll = true, IReadOnlyCollection<Guid>? hotelAccessIds = null, CancellationToken cancellationToken = default);
    Task<RateInventoryPagedResult<TaxProfileDto>> GetTaxProfilesAsync(RateInventoryListQuery query, CancellationToken cancellationToken = default);
    Task<TaxProfileDto> CreateTaxProfileAsync(UpsertTaxProfileRequest request, CancellationToken cancellationToken = default);
    Task<bool> UpdateTaxProfileAsync(int id, UpsertTaxProfileRequest request, CancellationToken cancellationToken = default);
    Task<bool> DeleteTaxProfileAsync(int id, CancellationToken cancellationToken = default);
    Task<RateInventoryPagedResult<RoomRateCalendarDto>> GetRoomRateCalendarsAsync(RateInventoryListQuery query, Guid? currentUserId = null, bool canViewAll = true, IReadOnlyCollection<Guid>? hotelAccessIds = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RoomRateCalendarDto>> UpsertRoomRateCalendarRangeAsync(UpsertRoomRateCalendarRequest request, Guid? currentUserId = null, bool canViewAll = true, IReadOnlyCollection<Guid>? hotelAccessIds = null, CancellationToken cancellationToken = default);
    Task<bool> UpdateRoomRateCalendarAsync(Guid id, UpsertRoomRateCalendarRequest request, Guid? currentUserId = null, bool canViewAll = true, IReadOnlyCollection<Guid>? hotelAccessIds = null, CancellationToken cancellationToken = default);
    Task<bool> DeleteRoomRateCalendarAsync(Guid id, Guid? currentUserId = null, bool canViewAll = true, IReadOnlyCollection<Guid>? hotelAccessIds = null, CancellationToken cancellationToken = default);
    Task<RateInventoryPagedResult<RoomInventoryDto>> GetRoomInventoriesAsync(RateInventoryListQuery query, Guid? currentUserId = null, bool canViewAll = true, IReadOnlyCollection<Guid>? hotelAccessIds = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RoomInventoryDto>> UpsertRoomInventoryRangeAsync(UpsertRoomInventoryRequest request, Guid? currentUserId = null, bool canViewAll = true, IReadOnlyCollection<Guid>? hotelAccessIds = null, CancellationToken cancellationToken = default);
    Task<bool> UpdateRoomInventoryAsync(Guid id, UpsertRoomInventoryRequest request, Guid? currentUserId = null, bool canViewAll = true, IReadOnlyCollection<Guid>? hotelAccessIds = null, CancellationToken cancellationToken = default);
    Task<bool> DeleteRoomInventoryAsync(Guid id, Guid? currentUserId = null, bool canViewAll = true, IReadOnlyCollection<Guid>? hotelAccessIds = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RateInventoryLookupDto>> GetHotelsAsync(Guid? currentUserId = null, bool canViewAll = true, IReadOnlyCollection<Guid>? hotelAccessIds = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RateInventoryLookupDto>> GetRoomTypesAsync(Guid? hotelId, Guid? currentUserId = null, bool canViewAll = true, IReadOnlyCollection<Guid>? hotelAccessIds = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RateInventoryLookupDto>> GetRatePlanLookupsAsync(Guid? hotelId, Guid? currentUserId = null, bool canViewAll = true, IReadOnlyCollection<Guid>? hotelAccessIds = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RateInventoryLookupDto>> GetMealPlanLookupsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RateInventoryLookupDto>> GetCancellationPolicyLookupsAsync(string? policyType, CancellationToken cancellationToken = default);
}

public sealed class RateInventoryService : IRateInventoryService
{
    private static readonly string[] Statuses = ["Active", "Inactive"];
    private static readonly string[] PolicyTypes = ["Cancellation", "NoShow", "Both"];
    private static readonly string[] ChargeTypes = ["None", "FixedAmount", "Percentage", "OneNight", "FullAmount", "AdvanceAmount"];
    private static readonly string[] TaxTypes = ["GST", "VAT", "SalesTax", "ServiceTax", "CityTax", "TourismTax", "Other"];
    private static readonly string[] ApplicableOnValues = ["RoomAmount", "ExtraCharges", "TotalAmount", "ServiceAmount"];

    private readonly IRateInventoryRepository _repo;
    private readonly IMasterDataTranslationService _translations;
    private readonly IAuditLogService? _auditLogService;
    private readonly IOtaAriChangePublisher? _otaAriChangePublisher;
    private readonly IAppCache? _cache;
    private readonly ICacheInvalidator? _cacheInvalidator;

    public RateInventoryService(
        IRateInventoryRepository repo,
        IMasterDataTranslationService translations,
        IAuditLogService? auditLogService = null,
        IOtaAriChangePublisher? otaAriChangePublisher = null,
        IAppCache? cache = null,
        ICacheInvalidator? cacheInvalidator = null)
    {
        _repo = repo;
        _translations = translations;
        _auditLogService = auditLogService;
        _otaAriChangePublisher = otaAriChangePublisher;
        _cache = cache;
        _cacheInvalidator = cacheInvalidator;
    }

    private Task<T> CachedLookupAsync<T>(
        string valueKey,
        Func<CancellationToken, Task<T>> factory,
        CancellationToken cancellationToken) =>
        _cache is null
            ? factory(cancellationToken)
            : _cache.GetOrCreateAsync(CacheDomain.RateInventoryLookups, CacheKeyScope.Global, valueKey, factory, cancellationToken: cancellationToken);

    private Task InvalidateLookupAsync(string reason, CancellationToken cancellationToken) =>
        _cacheInvalidator?.InvalidateAsync(CacheDomain.RateInventoryLookups, CacheKeyScope.Global, reason, cancellationToken)
        ?? Task.CompletedTask;

    public async Task<RateInventoryPagedResult<MealPlanDto>> GetMealPlansAsync(RateInventoryListQuery query, CancellationToken cancellationToken = default)
    {
        var (page, size) = PageAndSize(query);
        var rows = await _repo.ListMealPlansAsync(new RateInventorySimpleListQuery(TrimToNull(query.Search), NormalizeOptionalStatus(query.Status), page, size), cancellationToken);
        var result = ToPagedResult(rows.Items.Select(ToDto).ToList(), rows.TotalCount, page, size);
        await LocalizeMealPlansAsync(result.Items, cancellationToken);
        return result;
    }

    public async Task<MealPlanDto> CreateMealPlanAsync(UpsertMealPlanRequest request, CancellationToken cancellationToken = default)
    {
        ValidateRequired(request.MealPlanCode, "Meal plan code is required.");
        ValidateRequired(request.MealPlanName, "Meal plan name is required.");
        var code = NormalizeCode(request.MealPlanCode);
        if (await _repo.MealPlanCodeExistsAsync(code, cancellationToken: cancellationToken))
        {
            throw RateInventoryConflictException.For("mealPlanCode", $"Meal plan code '{code}' already exists.");
        }

        var mealPlan = new MealPlan
        {
            MealPlanCode = code,
            MealPlanName = request.MealPlanName!.Trim(),
            Description = TrimToNull(request.Description),
            DisplayOrder = Math.Max(0, request.DisplayOrder),
            Status = NormalizeStatus(request.Status),
            CreatedOnUtc = DateTime.UtcNow
        };
        mealPlan.Id = await _repo.CreateMealPlanAsync(mealPlan, cancellationToken);
        await InvalidateLookupAsync("meal-plan-created", cancellationToken);
        return ToDto(mealPlan);
    }

    public async Task<bool> UpdateMealPlanAsync(int id, UpsertMealPlanRequest request, CancellationToken cancellationToken = default)
    {
        var mealPlan = await _repo.GetMealPlanAsync(id, cancellationToken);
        if (mealPlan is null) return false;
        ValidateRequired(request.MealPlanCode, "Meal plan code is required.");
        ValidateRequired(request.MealPlanName, "Meal plan name is required.");
        var code = NormalizeCode(request.MealPlanCode);
        if (await _repo.MealPlanCodeExistsAsync(code, id, cancellationToken))
        {
            throw RateInventoryConflictException.For("mealPlanCode", $"Meal plan code '{code}' already exists.");
        }

        mealPlan.MealPlanCode = code;
        mealPlan.MealPlanName = request.MealPlanName!.Trim();
        mealPlan.Description = TrimToNull(request.Description);
        mealPlan.DisplayOrder = Math.Max(0, request.DisplayOrder);
        mealPlan.Status = NormalizeStatus(request.Status);
        var updated = await _repo.UpdateMealPlanAsync(mealPlan, cancellationToken);
        if (updated)
        {
            await InvalidateLookupAsync("meal-plan-updated", cancellationToken);
        }

        return updated;
    }

    public async Task<bool> DeleteMealPlanAsync(int id, CancellationToken cancellationToken = default)
    {
        var deleted = await _repo.SoftDeleteMealPlanAsync(id, cancellationToken);
        if (deleted)
        {
            await InvalidateLookupAsync("meal-plan-deleted", cancellationToken);
        }

        return deleted;
    }

    public async Task<RateInventoryPagedResult<CancellationPolicyDto>> GetCancellationPoliciesAsync(RateInventoryListQuery query, CancellationToken cancellationToken = default)
    {
        var (page, size) = PageAndSize(query);
        var rows = await _repo.ListCancellationPoliciesAsync(new RateInventoryCancellationPolicyListQuery(
            TrimToNull(query.Search),
            NormalizeOptionalStatus(query.Status),
            null,
            page,
            size), cancellationToken);
        var result = ToPagedResult(rows.Items.Select(ToDto).ToList(), rows.TotalCount, page, size);
        await LocalizeCancellationPoliciesAsync(result.Items, cancellationToken);
        return result;
    }

    public async Task<CancellationPolicyDto> CreateCancellationPolicyAsync(UpsertCancellationPolicyRequest request, CancellationToken cancellationToken = default)
    {
        ValidateCancellationPolicy(request);
        var code = NormalizeCode(request.PolicyCode);
        if (await _repo.CancellationPolicyCodeExistsAsync(code, cancellationToken: cancellationToken))
        {
            throw RateInventoryConflictException.For("policyCode", $"Policy code '{code}' already exists.");
        }

        var policy = new CancellationPolicy();
        Apply(policy, request);
        policy.Id = await _repo.CreateCancellationPolicyAsync(policy, cancellationToken);
        await InvalidateLookupAsync("cancellation-policy-created", cancellationToken);
        return ToDto(policy);
    }

    public async Task<bool> UpdateCancellationPolicyAsync(int id, UpsertCancellationPolicyRequest request, CancellationToken cancellationToken = default)
    {
        var policy = await _repo.GetCancellationPolicyAsync(id, cancellationToken);
        if (policy is null) return false;
        ValidateCancellationPolicy(request);
        var code = NormalizeCode(request.PolicyCode);
        if (await _repo.CancellationPolicyCodeExistsAsync(code, id, cancellationToken))
        {
            throw RateInventoryConflictException.For("policyCode", $"Policy code '{code}' already exists.");
        }

        Apply(policy, request);
        var updated = await _repo.UpdateCancellationPolicyAsync(policy, cancellationToken);
        if (updated)
        {
            await InvalidateLookupAsync("cancellation-policy-updated", cancellationToken);
        }

        return updated;
    }

    public async Task<bool> DeleteCancellationPolicyAsync(int id, CancellationToken cancellationToken = default)
    {
        var deleted = await _repo.DeactivateCancellationPolicyAsync(id, cancellationToken);
        if (deleted)
        {
            await InvalidateLookupAsync("cancellation-policy-deleted", cancellationToken);
        }

        return deleted;
    }

    public async Task<RateInventoryPagedResult<RatePlanDto>> GetRatePlansAsync(
        RateInventoryListQuery query,
        Guid? currentUserId = null,
        bool canViewAll = true,
        IReadOnlyCollection<Guid>? hotelAccessIds = null,
        CancellationToken cancellationToken = default)
    {
        var (page, size) = PageAndSize(query);
        var rows = await _repo.ListRatePlansAsync(new RateInventoryRatePlanListQuery(
            query.HotelId is { } hotelId && hotelId != Guid.Empty ? hotelId : null,
            TrimToNull(query.Search),
            NormalizeOptionalStatus(query.Status),
            page,
            size,
            AccessScope(currentUserId, canViewAll, hotelAccessIds)), cancellationToken);
        var result = ToPagedResult(rows.Items.Select(ToDto).ToList(), rows.TotalCount, page, size);
        await LocalizeRatePlansAsync(result.Items, cancellationToken);
        return result;
    }

    public async Task<RatePlanDto> CreateRatePlanAsync(
        UpsertRatePlanRequest request,
        Guid? currentUserId = null,
        bool canViewAll = true,
        IReadOnlyCollection<Guid>? hotelAccessIds = null,
        CancellationToken cancellationToken = default)
    {
        var accessScope = AccessScope(currentUserId, canViewAll, hotelAccessIds);
        await ValidateRatePlanRequestAsync(request, null, accessScope, cancellationToken);
        var ratePlan = new RatePlan { Id = Guid.NewGuid(), CreatedOnUtc = DateTime.UtcNow };
        Apply(ratePlan, request);
        await _repo.CreateRatePlanAsync(ratePlan, cancellationToken);
        await AuditLogWriter.WriteAsync(_auditLogService, "RatePlan", AuditLogWriter.Create, hotelId: ratePlan.HotelId, entityId: ratePlan.Id, newValue: new { ratePlan.Id, ratePlan.HotelId, ratePlan.RatePlanCode, ratePlan.RatePlanName, ratePlan.IsRefundable, ratePlan.Status }, cancellationToken: cancellationToken);
        await InvalidateLookupAsync("rate-plan-created", cancellationToken);
        var created = await _repo.GetRatePlanAsync(ratePlan.Id, accessScope, cancellationToken);
        return ToDto(created ?? ToRow(ratePlan));
    }

    public async Task<bool> UpdateRatePlanAsync(
        Guid id,
        UpsertRatePlanRequest request,
        Guid? currentUserId = null,
        bool canViewAll = true,
        IReadOnlyCollection<Guid>? hotelAccessIds = null,
        CancellationToken cancellationToken = default)
    {
        var accessScope = AccessScope(currentUserId, canViewAll, hotelAccessIds);
        var existing = await _repo.GetRatePlanAsync(id, accessScope, cancellationToken);
        if (existing is null) return false;
        var before = new { existing.Id, existing.HotelId, existing.RatePlanCode, existing.RatePlanName, existing.IsRefundable, existing.Status };
        await ValidateRatePlanRequestAsync(request, id, accessScope, cancellationToken);
        var ratePlan = ToEntity(existing);
        Apply(ratePlan, request);
        ratePlan.ModifiedOnUtc = DateTime.UtcNow;
        var updated = await _repo.UpdateRatePlanAsync(ratePlan, cancellationToken);
        if (updated)
        {
            await AuditLogWriter.WriteAsync(_auditLogService, "RatePlan", AuditLogWriter.Update, hotelId: ratePlan.HotelId, entityId: id, oldValue: before, newValue: new { ratePlan.Id, ratePlan.HotelId, ratePlan.RatePlanCode, ratePlan.RatePlanName, ratePlan.IsRefundable, ratePlan.Status }, cancellationToken: cancellationToken);
            await InvalidateLookupAsync("rate-plan-updated", cancellationToken);
        }
        return updated;
    }

    public async Task<bool> DeleteRatePlanAsync(
        Guid id,
        Guid? currentUserId = null,
        bool canViewAll = true,
        IReadOnlyCollection<Guid>? hotelAccessIds = null,
        CancellationToken cancellationToken = default)
    {
        var accessScope = AccessScope(currentUserId, canViewAll, hotelAccessIds);
        var existing = await _repo.GetRatePlanAsync(id, accessScope, cancellationToken);
        if (existing is null) return false;
        var before = new { existing.Id, existing.HotelId, existing.RatePlanCode, existing.RatePlanName, existing.IsRefundable, existing.Status };
        var deleted = await _repo.SoftDeleteRatePlanAsync(id, DateTime.UtcNow, accessScope, cancellationToken);
        if (deleted)
        {
            await AuditLogWriter.WriteAsync(_auditLogService, "RatePlan", AuditLogWriter.Delete, hotelId: existing.HotelId, entityId: id, oldValue: before, newValue: new { existing.Id, existing.HotelId, Status = "Inactive", IsDeleted = true }, cancellationToken: cancellationToken);
            await InvalidateLookupAsync("rate-plan-deleted", cancellationToken);
        }
        return deleted;
    }

    public async Task<RateInventoryPagedResult<TaxProfileDto>> GetTaxProfilesAsync(RateInventoryListQuery query, CancellationToken cancellationToken = default)
    {
        var (page, size) = PageAndSize(query);
        var rows = await _repo.ListTaxProfilesAsync(new RateInventorySimpleListQuery(TrimToNull(query.Search), NormalizeOptionalStatus(query.Status), page, size), cancellationToken);
        var result = ToPagedResult(rows.Items.Select(ToDto).ToList(), rows.TotalCount, page, size);
        await LocalizeTaxProfilesAsync(result.Items, cancellationToken);
        return result;
    }

    public async Task<TaxProfileDto> CreateTaxProfileAsync(UpsertTaxProfileRequest request, CancellationToken cancellationToken = default)
    {
        ValidateTaxProfile(request);
        var code = NormalizeCode(request.TaxProfileCode);
        if (await _repo.TaxProfileCodeExistsAsync(code, cancellationToken: cancellationToken))
        {
            throw RateInventoryConflictException.For("taxProfileCode", $"Tax profile code '{code}' already exists.");
        }

        var taxProfile = new TaxProfile();
        Apply(taxProfile, request);
        taxProfile.Id = await _repo.CreateTaxProfileAsync(taxProfile, cancellationToken);
        return ToDto(taxProfile);
    }

    public async Task<bool> UpdateTaxProfileAsync(int id, UpsertTaxProfileRequest request, CancellationToken cancellationToken = default)
    {
        var taxProfile = await _repo.GetTaxProfileAsync(id, cancellationToken);
        if (taxProfile is null) return false;
        ValidateTaxProfile(request);
        var code = NormalizeCode(request.TaxProfileCode);
        if (await _repo.TaxProfileCodeExistsAsync(code, id, cancellationToken))
        {
            throw RateInventoryConflictException.For("taxProfileCode", $"Tax profile code '{code}' already exists.");
        }

        Apply(taxProfile, request);
        return await _repo.UpdateTaxProfileAsync(taxProfile, cancellationToken);
    }

    public async Task<bool> DeleteTaxProfileAsync(int id, CancellationToken cancellationToken = default) =>
        await _repo.DeactivateTaxProfileAsync(id, cancellationToken);

    public async Task<RateInventoryPagedResult<RoomRateCalendarDto>> GetRoomRateCalendarsAsync(
        RateInventoryListQuery query,
        Guid? currentUserId = null,
        bool canViewAll = true,
        IReadOnlyCollection<Guid>? hotelAccessIds = null,
        CancellationToken cancellationToken = default)
    {
        var (page, size) = PageAndSize(query);
        var rows = await _repo.ListRoomRateCalendarsAsync(new RateInventoryCalendarListQuery(
            NormalizeGuid(query.HotelId),
            NormalizeGuid(query.RoomTypeId),
            NormalizeGuid(query.RatePlanId),
            query.FromDate,
            query.ToDate,
            query.StopSell,
            NormalizeOptionalStatus(query.Status),
            page,
            size,
            AccessScope(currentUserId, canViewAll, hotelAccessIds)), cancellationToken);
        var result = ToPagedResult(rows.Items.Select(ToDto).ToList(), rows.TotalCount, page, size);
        await LocalizeRoomRateCalendarsAsync(result.Items, cancellationToken);
        return result;
    }

    public async Task<IReadOnlyList<RoomRateCalendarDto>> UpsertRoomRateCalendarRangeAsync(
        UpsertRoomRateCalendarRequest request,
        Guid? currentUserId = null,
        bool canViewAll = true,
        IReadOnlyCollection<Guid>? hotelAccessIds = null,
        CancellationToken cancellationToken = default)
    {
        var accessScope = AccessScope(currentUserId, canViewAll, hotelAccessIds);
        await ValidateRateCalendarRequestAsync(request, accessScope, cancellationToken);
        var rows = new List<RoomRateCalendar>();
        foreach (var date in EnumerateDates(request.FromDate, request.ToDate))
        {
            var row = await _repo.GetRoomRateCalendarByKeyAsync(request.HotelId, request.RoomTypeId, request.RatePlanId, date, cancellationToken)
                ?? new RoomRateCalendar
                {
                    Id = Guid.NewGuid(),
                    HotelId = request.HotelId,
                    RoomTypeId = request.RoomTypeId,
                    RatePlanId = request.RatePlanId,
                    RateDate = date,
                    CreatedOnUtc = DateTime.UtcNow
                };
            var isNew = row.CreatedOnUtc == default || row.Id == Guid.Empty;
            Apply(row, request);
            row.RateDate = date;
            if (isNew)
            {
                row.Id = row.Id == Guid.Empty ? Guid.NewGuid() : row.Id;
                row.CreatedOnUtc = row.CreatedOnUtc == default ? DateTime.UtcNow : row.CreatedOnUtc;
                await _repo.CreateRoomRateCalendarAsync(row, cancellationToken);
            }
            else
            {
                row.ModifiedOnUtc = DateTime.UtcNow;
                await _repo.UpdateRoomRateCalendarAsync(row, cancellationToken);
            }
            rows.Add(row);
        }

        await AuditLogWriter.WriteAsync(_auditLogService, "RoomRate", AuditLogWriter.Update, hotelId: request.HotelId, entityId: "range", newValue: new { request.HotelId, request.RoomTypeId, request.RatePlanId, request.FromDate, request.ToDate, request.BaseRate, request.ExtraAdultRate, request.ExtraChildRate, Count = rows.Count }, cancellationToken: cancellationToken);
        await PublishRateAndRestrictionAsync(request.HotelId, request.RoomTypeId, request.RatePlanId, request.FromDate, request.ToDate, rows.FirstOrDefault()?.Id, cancellationToken);
        var result = await _repo.ListRoomRateCalendarsByIdsAsync(rows.Select(x => x.Id).ToArray(), cancellationToken);
        return result.Select(ToDto).ToList();
    }

    public async Task<bool> UpdateRoomRateCalendarAsync(
        Guid id,
        UpsertRoomRateCalendarRequest request,
        Guid? currentUserId = null,
        bool canViewAll = true,
        IReadOnlyCollection<Guid>? hotelAccessIds = null,
        CancellationToken cancellationToken = default)
    {
        var accessScope = AccessScope(currentUserId, canViewAll, hotelAccessIds);
        var existing = await _repo.GetRoomRateCalendarAsync(id, accessScope, cancellationToken);
        if (existing is null) return false;
        var before = new { existing.Id, existing.HotelId, existing.RoomTypeId, existing.RatePlanId, existing.RateDate, existing.BaseRate, existing.Status };
        request.ToDate = request.FromDate;
        await ValidateRateCalendarRequestAsync(request, accessScope, cancellationToken);
        var row = ToEntity(existing);
        Apply(row, request);
        row.RateDate = request.FromDate;
        row.ModifiedOnUtc = DateTime.UtcNow;
        var updated = await _repo.UpdateRoomRateCalendarAsync(row, cancellationToken);
        if (updated)
        {
            await AuditLogWriter.WriteAsync(_auditLogService, "RoomRate", AuditLogWriter.Update, hotelId: row.HotelId, entityId: id, oldValue: before, newValue: new { row.Id, row.HotelId, row.RoomTypeId, row.RatePlanId, row.RateDate, row.BaseRate, row.Status }, cancellationToken: cancellationToken);
            await PublishRateAndRestrictionAsync(row.HotelId, row.RoomTypeId, row.RatePlanId, row.RateDate, row.RateDate, id, cancellationToken);
        }
        return updated;
    }

    public async Task<bool> DeleteRoomRateCalendarAsync(
        Guid id,
        Guid? currentUserId = null,
        bool canViewAll = true,
        IReadOnlyCollection<Guid>? hotelAccessIds = null,
        CancellationToken cancellationToken = default)
    {
        var accessScope = AccessScope(currentUserId, canViewAll, hotelAccessIds);
        var row = await _repo.GetRoomRateCalendarAsync(id, accessScope, cancellationToken);
        if (row is null) return false;
        var deleted = await _repo.DeleteRoomRateCalendarAsync(id, accessScope, cancellationToken);
        if (deleted)
        {
            await AuditLogWriter.WriteAsync(_auditLogService, "RoomRate", AuditLogWriter.Delete, hotelId: row.HotelId, entityId: id, oldValue: new { row.Id, row.HotelId, row.RoomTypeId, row.RatePlanId, row.RateDate, row.BaseRate, row.Status }, cancellationToken: cancellationToken);
            await PublishRateAndRestrictionAsync(row.HotelId, row.RoomTypeId, row.RatePlanId, row.RateDate, row.RateDate, id, cancellationToken);
        }
        return deleted;
    }

    public async Task<RateInventoryPagedResult<RoomInventoryDto>> GetRoomInventoriesAsync(
        RateInventoryListQuery query,
        Guid? currentUserId = null,
        bool canViewAll = true,
        IReadOnlyCollection<Guid>? hotelAccessIds = null,
        CancellationToken cancellationToken = default)
    {
        var (page, size) = PageAndSize(query);
        var rows = await _repo.ListRoomInventoriesAsync(new RateInventoryInventoryListQuery(
            NormalizeGuid(query.HotelId),
            NormalizeGuid(query.RoomTypeId),
            query.FromDate,
            query.ToDate,
            query.StopSell,
            NormalizeOptionalStatus(query.Status),
            page,
            size,
            AccessScope(currentUserId, canViewAll, hotelAccessIds)), cancellationToken);
        var result = ToPagedResult(rows.Items.Select(ToDto).ToList(), rows.TotalCount, page, size);
        await LocalizeRoomInventoriesAsync(result.Items, cancellationToken);
        return result;
    }

    public async Task<IReadOnlyList<RoomInventoryDto>> UpsertRoomInventoryRangeAsync(
        UpsertRoomInventoryRequest request,
        Guid? currentUserId = null,
        bool canViewAll = true,
        IReadOnlyCollection<Guid>? hotelAccessIds = null,
        CancellationToken cancellationToken = default)
    {
        var accessScope = AccessScope(currentUserId, canViewAll, hotelAccessIds);
        await ValidateInventoryRequestAsync(request, accessScope, cancellationToken);
        var rows = new List<RoomInventory>();
        foreach (var date in EnumerateDates(request.FromDate, request.ToDate))
        {
            var row = await _repo.GetRoomInventoryByKeyAsync(request.HotelId, request.RoomTypeId, date, cancellationToken)
                ?? new RoomInventory
                {
                    Id = Guid.NewGuid(),
                    HotelId = request.HotelId,
                    RoomTypeId = request.RoomTypeId,
                    InventoryDate = date,
                    BookedRooms = Math.Max(0, request.BookedRooms),
                    CreatedOnUtc = DateTime.UtcNow
                };
            var isNew = row.CreatedOnUtc == default || row.Id == Guid.Empty;
            Apply(row, request);
            row.InventoryDate = date;
            if (isNew)
            {
                row.Id = row.Id == Guid.Empty ? Guid.NewGuid() : row.Id;
                row.CreatedOnUtc = row.CreatedOnUtc == default ? DateTime.UtcNow : row.CreatedOnUtc;
                await _repo.CreateRoomInventoryAsync(row, cancellationToken);
            }
            else
            {
                row.ModifiedOnUtc = DateTime.UtcNow;
                await _repo.UpdateRoomInventoryAsync(row, cancellationToken);
            }
            rows.Add(row);
        }

        await AuditLogWriter.WriteAsync(_auditLogService, "RoomInventory", AuditLogWriter.Update, hotelId: request.HotelId, entityId: "range", newValue: new { request.HotelId, request.RoomTypeId, request.FromDate, request.ToDate, request.TotalRooms, request.BlockedRooms, request.StopSell, Count = rows.Count }, cancellationToken: cancellationToken);
        await PublishAvailabilityAsync(request.HotelId, request.RoomTypeId, request.FromDate, request.ToDate, rows.FirstOrDefault()?.Id, cancellationToken);
        var result = await _repo.ListRoomInventoriesByIdsAsync(rows.Select(x => x.Id).ToArray(), cancellationToken);
        return result.Select(ToDto).ToList();
    }

    public async Task<bool> UpdateRoomInventoryAsync(
        Guid id,
        UpsertRoomInventoryRequest request,
        Guid? currentUserId = null,
        bool canViewAll = true,
        IReadOnlyCollection<Guid>? hotelAccessIds = null,
        CancellationToken cancellationToken = default)
    {
        var accessScope = AccessScope(currentUserId, canViewAll, hotelAccessIds);
        var existing = await _repo.GetRoomInventoryAsync(id, accessScope, cancellationToken);
        if (existing is null) return false;
        request.ToDate = request.FromDate;
        await ValidateInventoryRequestAsync(request, accessScope, cancellationToken);
        if (request.TotalRooms < existing.BookedRooms + request.BlockedRooms)
        {
            throw RateInventoryValidationException.For("totalRooms", "Total rooms cannot be less than booked plus blocked rooms.");
        }

        var row = ToEntity(existing);
        Apply(row, request);
        row.InventoryDate = request.FromDate;
        row.BookedRooms = existing.BookedRooms;
        row.ModifiedOnUtc = DateTime.UtcNow;
        var updated = await _repo.UpdateRoomInventoryAsync(row, cancellationToken);
        if (updated)
        {
            await AuditLogWriter.WriteAsync(_auditLogService, "RoomInventory", AuditLogWriter.Update, hotelId: row.HotelId, entityId: id, oldValue: new { existing.Id, existing.HotelId, existing.RoomTypeId, existing.InventoryDate, existing.TotalRooms, existing.BookedRooms, existing.BlockedRooms, existing.StopSell, existing.Status }, newValue: new { row.Id, row.HotelId, row.RoomTypeId, row.InventoryDate, row.TotalRooms, row.BookedRooms, row.BlockedRooms, row.StopSell, row.Status }, cancellationToken: cancellationToken);
            await PublishAvailabilityAsync(row.HotelId, row.RoomTypeId, row.InventoryDate, row.InventoryDate, id, cancellationToken);
        }
        return updated;
    }

    public async Task<bool> DeleteRoomInventoryAsync(
        Guid id,
        Guid? currentUserId = null,
        bool canViewAll = true,
        IReadOnlyCollection<Guid>? hotelAccessIds = null,
        CancellationToken cancellationToken = default)
    {
        var accessScope = AccessScope(currentUserId, canViewAll, hotelAccessIds);
        var row = await _repo.GetRoomInventoryAsync(id, accessScope, cancellationToken);
        if (row is null) return false;
        var deleted = await _repo.DeleteRoomInventoryAsync(id, accessScope, cancellationToken);
        if (deleted)
        {
            await AuditLogWriter.WriteAsync(_auditLogService, "RoomInventory", AuditLogWriter.Delete, hotelId: row.HotelId, entityId: id, oldValue: new { row.Id, row.HotelId, row.RoomTypeId, row.InventoryDate, row.TotalRooms, row.BookedRooms, row.BlockedRooms, row.StopSell, row.Status }, cancellationToken: cancellationToken);
            await PublishAvailabilityAsync(row.HotelId, row.RoomTypeId, row.InventoryDate, row.InventoryDate, id, cancellationToken);
        }
        return deleted;
    }

    public async Task<IReadOnlyList<RateInventoryLookupDto>> GetHotelsAsync(Guid? currentUserId = null, bool canViewAll = true, IReadOnlyCollection<Guid>? hotelAccessIds = null, CancellationToken cancellationToken = default)
    {
        return await CachedLookupAsync($"hotels:{CurrentLanguageCode()}:{AccessScopeKey(currentUserId, canViewAll, hotelAccessIds)}", LoadAsync, cancellationToken);

        async Task<IReadOnlyList<RateInventoryLookupDto>> LoadAsync(CancellationToken token)
        {
        var rows = await _repo.ListHotelsAsync(AccessScope(currentUserId, canViewAll, hotelAccessIds), token);
        var items = rows.Select(ToLookupDto).ToList();
        await LocalizeLookupNamesAsync(items, "Hotels", "DisplayName", token);
        return items;
        }
    }

    public async Task<IReadOnlyList<RateInventoryLookupDto>> GetRoomTypesAsync(Guid? hotelId, Guid? currentUserId = null, bool canViewAll = true, IReadOnlyCollection<Guid>? hotelAccessIds = null, CancellationToken cancellationToken = default)
    {
        return await CachedLookupAsync($"room-types:{CurrentLanguageCode()}:{NormalizeGuid(hotelId):N}:{AccessScopeKey(currentUserId, canViewAll, hotelAccessIds)}", LoadAsync, cancellationToken);

        async Task<IReadOnlyList<RateInventoryLookupDto>> LoadAsync(CancellationToken token)
        {
        var rows = await _repo.ListRoomTypesAsync(NormalizeGuid(hotelId), AccessScope(currentUserId, canViewAll, hotelAccessIds), token);
        var items = rows.Select(ToLookupDto).ToList();
        if (items.Count == 0) return items;

        var roomTypeIds = items.Select(x => Guid.TryParse(x.Id, out var id) ? id : Guid.Empty).Where(x => x != Guid.Empty).ToArray();
        var bedTypeRows = await _repo.ListRoomTypeBedTypesAsync(roomTypeIds, token);
        var languageCode = CurrentLanguageCode();
        var localizedBedTypes = new List<(Guid RoomTypeId, string BedTypeName, int DisplayOrder)>();
        foreach (var row in bedTypeRows)
        {
            localizedBedTypes.Add((row.RoomTypeId, await _translations.TranslateOrDefaultAsync("BedTypes", row.BedTypeId.ToString(CultureInfo.InvariantCulture), "BedTypeName", row.BedTypeName, languageCode, token), row.DisplayOrder));
        }

        var bedTypesByRoomType = localizedBedTypes
            .GroupBy(x => x.RoomTypeId)
            .ToDictionary(group => group.Key, group => string.Join(" / ", group.OrderBy(x => x.DisplayOrder).ThenBy(x => x.BedTypeName).Select(x => x.BedTypeName).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.OrdinalIgnoreCase)));

        foreach (var item in items)
        {
            item.Name = await _translations.TranslateOrDefaultAsync("RoomTypes", item.Id, "RoomTypeName", item.Name, languageCode, token);
            if (Guid.TryParse(item.Id, out var roomTypeId) && bedTypesByRoomType.TryGetValue(roomTypeId, out var bedTypeName))
            {
                item.BedTypeName = bedTypeName;
            }
        }

        return items;
        }
    }

    public async Task<IReadOnlyList<RateInventoryLookupDto>> GetRatePlanLookupsAsync(Guid? hotelId, Guid? currentUserId = null, bool canViewAll = true, IReadOnlyCollection<Guid>? hotelAccessIds = null, CancellationToken cancellationToken = default)
    {
        return await CachedLookupAsync($"rate-plans:{CurrentLanguageCode()}:{NormalizeGuid(hotelId):N}:{AccessScopeKey(currentUserId, canViewAll, hotelAccessIds)}", LoadAsync, cancellationToken);

        async Task<IReadOnlyList<RateInventoryLookupDto>> LoadAsync(CancellationToken token)
        {
        var rows = await _repo.ListRatePlanLookupsAsync(NormalizeGuid(hotelId), AccessScope(currentUserId, canViewAll, hotelAccessIds), token);
        var items = rows.Select(ToLookupDto).ToList();
        await LocalizeLookupNamesAsync(items, "RatePlans", "RatePlanName", token);
        return items;
        }
    }

    public async Task<IReadOnlyList<RateInventoryLookupDto>> GetMealPlanLookupsAsync(CancellationToken cancellationToken = default)
    {
        return await CachedLookupAsync($"meal-plans:{CurrentLanguageCode()}", LoadAsync, cancellationToken);

        async Task<IReadOnlyList<RateInventoryLookupDto>> LoadAsync(CancellationToken token)
        {
        var rows = await _repo.ListMealPlanLookupsAsync(token);
        var items = rows.Select(ToLookupDto).ToList();
        await LocalizeLookupNamesAsync(items, "MealPlans", "MealPlanName", token);
        return items;
        }
    }

    public async Task<IReadOnlyList<RateInventoryLookupDto>> GetCancellationPolicyLookupsAsync(string? policyType, CancellationToken cancellationToken = default)
    {
        var normalized = string.IsNullOrWhiteSpace(policyType) ? null : NormalizeChoice(policyType, PolicyTypes, "policyType");
        return await CachedLookupAsync($"cancellation-policies:{CurrentLanguageCode()}:{normalized}", LoadAsync, cancellationToken);

        async Task<IReadOnlyList<RateInventoryLookupDto>> LoadAsync(CancellationToken token)
        {
        var rows = await _repo.ListCancellationPolicyLookupsAsync(normalized, token);
        var items = rows.Select(ToLookupDto).ToList();
        await LocalizeLookupNamesAsync(items, "CancellationPolicies", "PolicyName", token);
        return items;
        }
    }

    private async Task LocalizeMealPlansAsync(IEnumerable<MealPlanDto> items, CancellationToken cancellationToken)
    {
        var languageCode = CurrentLanguageCode();
        foreach (var item in items)
        {
            var entityId = item.Id.ToString(CultureInfo.InvariantCulture);
            item.MealPlanName = await _translations.TranslateOrDefaultAsync("MealPlans", entityId, "MealPlanName", item.MealPlanName, languageCode, cancellationToken);
            item.Description = await _translations.TranslateOrDefaultAsync("MealPlans", entityId, "Description", item.Description, languageCode, cancellationToken);
        }
    }

    private async Task LocalizeCancellationPoliciesAsync(IEnumerable<CancellationPolicyDto> items, CancellationToken cancellationToken)
    {
        var languageCode = CurrentLanguageCode();
        foreach (var item in items)
        {
            var entityId = item.Id.ToString(CultureInfo.InvariantCulture);
            item.PolicyName = await _translations.TranslateOrDefaultAsync("CancellationPolicies", entityId, "PolicyName", item.PolicyName, languageCode, cancellationToken);
            item.Description = await _translations.TranslateOrDefaultAsync("CancellationPolicies", entityId, "Description", item.Description, languageCode, cancellationToken);
        }
    }

    private async Task LocalizeRatePlansAsync(IEnumerable<RatePlanDto> items, CancellationToken cancellationToken)
    {
        var languageCode = CurrentLanguageCode();
        foreach (var item in items)
        {
            item.RatePlanName = await _translations.TranslateOrDefaultAsync("RatePlans", item.Id.ToString(), "RatePlanName", item.RatePlanName, languageCode, cancellationToken);
            item.Description = await _translations.TranslateOrDefaultAsync("RatePlans", item.Id.ToString(), "Description", item.Description, languageCode, cancellationToken);
            if (item.MealPlanId is { } mealPlanId) item.MealPlanName = await _translations.TranslateOrDefaultAsync("MealPlans", mealPlanId.ToString(CultureInfo.InvariantCulture), "MealPlanName", item.MealPlanName, languageCode, cancellationToken);
            if (item.CancellationPolicyId is { } cancellationPolicyId) item.CancellationPolicyName = await _translations.TranslateOrDefaultAsync("CancellationPolicies", cancellationPolicyId.ToString(CultureInfo.InvariantCulture), "PolicyName", item.CancellationPolicyName, languageCode, cancellationToken);
            if (item.NoShowPolicyId is { } noShowPolicyId) item.NoShowPolicyName = await _translations.TranslateOrDefaultAsync("CancellationPolicies", noShowPolicyId.ToString(CultureInfo.InvariantCulture), "PolicyName", item.NoShowPolicyName, languageCode, cancellationToken);
        }
    }

    private async Task LocalizeTaxProfilesAsync(IEnumerable<TaxProfileDto> items, CancellationToken cancellationToken)
    {
        var languageCode = CurrentLanguageCode();
        foreach (var item in items)
        {
            item.TaxProfileName = await _translations.TranslateOrDefaultAsync("TaxProfiles", item.Id.ToString(CultureInfo.InvariantCulture), "TaxProfileName", item.TaxProfileName, languageCode, cancellationToken);
        }
    }

    private async Task LocalizeRoomRateCalendarsAsync(IEnumerable<RoomRateCalendarDto> items, CancellationToken cancellationToken)
    {
        var languageCode = CurrentLanguageCode();
        foreach (var item in items)
        {
            item.HotelName = await _translations.TranslateOrDefaultAsync("Hotels", item.HotelId.ToString(), "DisplayName", item.HotelName, languageCode, cancellationToken);
            item.RoomTypeName = await _translations.TranslateOrDefaultAsync("RoomTypes", item.RoomTypeId.ToString(), "RoomTypeName", item.RoomTypeName, languageCode, cancellationToken);
            item.RatePlanName = await _translations.TranslateOrDefaultAsync("RatePlans", item.RatePlanId.ToString(), "RatePlanName", item.RatePlanName, languageCode, cancellationToken);
        }
    }

    private async Task LocalizeRoomInventoriesAsync(IEnumerable<RoomInventoryDto> items, CancellationToken cancellationToken)
    {
        var languageCode = CurrentLanguageCode();
        foreach (var item in items)
        {
            item.HotelName = await _translations.TranslateOrDefaultAsync("Hotels", item.HotelId.ToString(), "DisplayName", item.HotelName, languageCode, cancellationToken);
            item.RoomTypeName = await _translations.TranslateOrDefaultAsync("RoomTypes", item.RoomTypeId.ToString(), "RoomTypeName", item.RoomTypeName, languageCode, cancellationToken);
        }
    }

    private async Task LocalizeLookupNamesAsync(IEnumerable<RateInventoryLookupDto> items, string entityType, string fieldName, CancellationToken cancellationToken)
    {
        var languageCode = CurrentLanguageCode();
        foreach (var item in items)
        {
            item.Name = await _translations.TranslateOrDefaultAsync(entityType, item.Id, fieldName, item.Name, languageCode, cancellationToken);
        }
    }

    private async Task ValidateRatePlanRequestAsync(UpsertRatePlanRequest request, Guid? id, RateInventoryAccessScope accessScope, CancellationToken cancellationToken)
    {
        if (request.HotelId == Guid.Empty) throw RateInventoryValidationException.For("hotelId", "Hotel is required.");
        ValidateRequired(request.RatePlanCode, "Rate plan code is required.");
        ValidateRequired(request.RatePlanName, "Rate plan name is required.");
        ValidateStayNights(request.MinimumStayNights, request.MaximumStayNights);

        if (!await _repo.HotelExistsAsync(request.HotelId, accessScope, cancellationToken)) throw RateInventoryValidationException.For("hotelId", "Hotel is invalid.");
        if (request.MealPlanId is > 0 && !await _repo.MealPlanExistsAsync(request.MealPlanId.Value, cancellationToken)) throw RateInventoryValidationException.For("mealPlanId", "Meal plan is invalid.");
        if (request.CancellationPolicyId is > 0 && !await _repo.CancellationPolicyExistsAsync(request.CancellationPolicyId.Value, cancellationToken)) throw RateInventoryValidationException.For("cancellationPolicyId", "Cancellation policy is invalid.");
        if (request.NoShowPolicyId is > 0 && !await _repo.CancellationPolicyExistsAsync(request.NoShowPolicyId.Value, cancellationToken)) throw RateInventoryValidationException.For("noShowPolicyId", "No-show policy is invalid.");

        var code = NormalizeCode(request.RatePlanCode);
        if (await _repo.RatePlanCodeExistsAsync(request.HotelId, code, id, cancellationToken))
        {
            throw RateInventoryConflictException.For("ratePlanCode", $"Rate plan code '{code}' already exists for this hotel.");
        }
    }

    private async Task ValidateRateCalendarRequestAsync(UpsertRoomRateCalendarRequest request, RateInventoryAccessScope accessScope, CancellationToken cancellationToken)
    {
        ValidateDateRange(request.FromDate, request.ToDate);
        ValidateStayNights(request.MinimumStayNights, request.MaximumStayNights);
        if (request.HotelId == Guid.Empty) throw RateInventoryValidationException.For("hotelId", "Hotel is required.");
        if (request.RoomTypeId == Guid.Empty) throw RateInventoryValidationException.For("roomTypeId", "Room type is required.");
        if (request.RatePlanId == Guid.Empty) throw RateInventoryValidationException.For("ratePlanId", "Rate plan is required.");
        if (request.BaseRate < 0 || request.ExtraAdultRate < 0 || request.ExtraChildRate < 0 || request.ExtraBedRate < 0) throw RateInventoryValidationException.For("baseRate", "Rates cannot be negative.");
        if (!await _repo.HotelExistsAsync(request.HotelId, accessScope, cancellationToken)) throw RateInventoryValidationException.For("hotelId", "Hotel is invalid.");
        if (!await _repo.RoomTypeExistsAsync(request.HotelId, request.RoomTypeId, accessScope, cancellationToken)) throw RateInventoryValidationException.For("roomTypeId", "Room type must belong to the selected hotel.");
        if (!await _repo.RatePlanExistsAsync(request.HotelId, request.RatePlanId, accessScope, cancellationToken)) throw RateInventoryValidationException.For("ratePlanId", "Rate plan must belong to the selected hotel.");
    }

    private async Task ValidateInventoryRequestAsync(UpsertRoomInventoryRequest request, RateInventoryAccessScope accessScope, CancellationToken cancellationToken)
    {
        ValidateDateRange(request.FromDate, request.ToDate);
        if (request.HotelId == Guid.Empty) throw RateInventoryValidationException.For("hotelId", "Hotel is required.");
        if (request.RoomTypeId == Guid.Empty) throw RateInventoryValidationException.For("roomTypeId", "Room type is required.");
        if (request.TotalRooms < 0 || request.BookedRooms < 0 || request.BlockedRooms < 0) throw RateInventoryValidationException.For("totalRooms", "Room counts cannot be negative.");
        if (request.BookedRooms + request.BlockedRooms > request.TotalRooms) throw RateInventoryValidationException.For("totalRooms", "Booked plus blocked rooms cannot exceed total rooms.");
        if (!await _repo.HotelExistsAsync(request.HotelId, accessScope, cancellationToken)) throw RateInventoryValidationException.For("hotelId", "Hotel is invalid.");
        if (!await _repo.RoomTypeExistsAsync(request.HotelId, request.RoomTypeId, accessScope, cancellationToken)) throw RateInventoryValidationException.For("roomTypeId", "Room type must belong to the selected hotel.");
    }

    private static void ValidateCancellationPolicy(UpsertCancellationPolicyRequest request)
    {
        ValidateRequired(request.PolicyCode, "Policy code is required.");
        ValidateRequired(request.PolicyName, "Policy name is required.");
        _ = NormalizeChoice(request.PolicyType, PolicyTypes, "policyType");
        _ = NormalizeChoice(request.CancellationChargeType, ChargeTypes, "cancellationChargeType");
        _ = NormalizeChoice(request.NoShowChargeType, ChargeTypes, "noShowChargeType");
        if (request.FreeCancellationBeforeHours < 0 || request.CancellationChargeValue < 0 || request.NoShowChargeValue < 0) throw RateInventoryValidationException.For("chargeValue", "Cancellation policy numeric values cannot be negative.");
    }

    private static void ValidateTaxProfile(UpsertTaxProfileRequest request)
    {
        ValidateRequired(request.TaxProfileCode, "Tax profile code is required.");
        ValidateRequired(request.TaxProfileName, "Tax profile name is required.");
        _ = NormalizeChoice(request.TaxType, TaxTypes, "taxType");
        _ = NormalizeChoice(request.ApplicableOn, ApplicableOnValues, "applicableOn");
        if (request.TaxPercentage < 0) throw RateInventoryValidationException.For("taxPercentage", "Tax percentage cannot be negative.");
        if (request.EffectiveTo.HasValue && request.EffectiveTo.Value < request.EffectiveFrom) throw RateInventoryValidationException.For("effectiveTo", "Effective to must be on or after effective from.");
    }

    private static void ValidateDateRange(DateOnly fromDate, DateOnly toDate)
    {
        if (fromDate == default) throw RateInventoryValidationException.For("fromDate", "From date is required.");
        if (toDate == default) throw RateInventoryValidationException.For("toDate", "To date is required.");
        if (toDate < fromDate) throw RateInventoryValidationException.For("toDate", "To date must be on or after from date.");
        if (toDate.DayNumber - fromDate.DayNumber > 366) throw RateInventoryValidationException.For("toDate", "Date range cannot exceed 366 days.");
    }

    private static void ValidateStayNights(int? minimum, int? maximum)
    {
        if (minimum is < 1) throw RateInventoryValidationException.For("minimumStayNights", "Minimum stay must be at least 1.");
        if (maximum.HasValue && minimum.HasValue && maximum.Value < minimum.Value) throw RateInventoryValidationException.For("maximumStayNights", "Maximum stay must be greater than or equal to minimum stay.");
    }

    private static void Apply(CancellationPolicy policy, UpsertCancellationPolicyRequest request)
    {
        policy.PolicyCode = NormalizeCode(request.PolicyCode);
        policy.PolicyName = request.PolicyName!.Trim();
        policy.PolicyType = NormalizeChoice(request.PolicyType, PolicyTypes, "policyType");
        policy.Description = TrimToNull(request.Description);
        policy.FreeCancellationBeforeHours = Math.Max(0, request.FreeCancellationBeforeHours);
        policy.CancellationChargeType = NormalizeChoice(request.CancellationChargeType, ChargeTypes, "cancellationChargeType");
        policy.CancellationChargeValue = Math.Max(0, request.CancellationChargeValue);
        policy.NoShowChargeType = NormalizeChoice(request.NoShowChargeType, ChargeTypes, "noShowChargeType");
        policy.NoShowChargeValue = Math.Max(0, request.NoShowChargeValue);
        policy.RefundAllowed = request.RefundAllowed;
        policy.DisplayOrder = Math.Max(0, request.DisplayOrder);
        policy.Status = NormalizeStatus(request.Status);
    }

    private static void Apply(RatePlan ratePlan, UpsertRatePlanRequest request)
    {
        ratePlan.HotelId = request.HotelId;
        ratePlan.RatePlanCode = NormalizeCode(request.RatePlanCode);
        ratePlan.RatePlanName = request.RatePlanName!.Trim();
        ratePlan.MealPlanId = request.MealPlanId is > 0 ? request.MealPlanId : null;
        ratePlan.CancellationPolicyId = request.CancellationPolicyId is > 0 ? request.CancellationPolicyId : null;
        ratePlan.NoShowPolicyId = request.NoShowPolicyId is > 0 ? request.NoShowPolicyId : null;
        ratePlan.Description = TrimToNull(request.Description);
        ratePlan.IsRefundable = request.IsRefundable;
        ratePlan.PayAtHotelAllowed = request.PayAtHotelAllowed;
        ratePlan.OnlinePaymentRequired = request.OnlinePaymentRequired;
        ratePlan.MinimumStayNights = request.MinimumStayNights;
        ratePlan.MaximumStayNights = request.MaximumStayNights;
        ratePlan.DisplayOrder = Math.Max(0, request.DisplayOrder);
        ratePlan.Status = NormalizeStatus(request.Status);
    }

    private static void Apply(TaxProfile taxProfile, UpsertTaxProfileRequest request)
    {
        taxProfile.TaxProfileCode = NormalizeCode(request.TaxProfileCode);
        taxProfile.TaxProfileName = request.TaxProfileName!.Trim();
        taxProfile.TaxType = NormalizeChoice(request.TaxType, TaxTypes, "taxType");
        taxProfile.TaxPercentage = Math.Max(0, request.TaxPercentage);
        taxProfile.EffectiveFrom = request.EffectiveFrom;
        taxProfile.EffectiveTo = request.EffectiveTo;
        taxProfile.ApplicableOn = NormalizeChoice(request.ApplicableOn, ApplicableOnValues, "applicableOn");
        taxProfile.DisplayOrder = Math.Max(0, request.DisplayOrder);
        taxProfile.Status = NormalizeStatus(request.Status);
    }

    private static void Apply(RoomRateCalendar row, UpsertRoomRateCalendarRequest request)
    {
        row.HotelId = request.HotelId;
        row.RoomTypeId = request.RoomTypeId;
        row.RatePlanId = request.RatePlanId;
        row.BaseRate = Math.Max(0, request.BaseRate);
        row.ExtraAdultRate = Math.Max(0, request.ExtraAdultRate);
        row.ExtraChildRate = Math.Max(0, request.ExtraChildRate);
        row.ExtraBedRate = Math.Max(0, request.ExtraBedRate);
        row.MinimumStayNights = request.MinimumStayNights;
        row.MaximumStayNights = request.MaximumStayNights;
        row.StopSell = request.StopSell;
        row.Status = NormalizeStatus(request.Status);
    }

    private static void Apply(RoomInventory row, UpsertRoomInventoryRequest request)
    {
        row.HotelId = request.HotelId;
        row.RoomTypeId = request.RoomTypeId;
        row.TotalRooms = Math.Max(0, request.TotalRooms);
        row.BookedRooms = Math.Max(0, request.BookedRooms);
        row.BlockedRooms = Math.Max(0, request.BlockedRooms);
        row.StopSell = request.StopSell;
        row.Status = NormalizeStatus(request.Status);
        row.Remarks = TrimToNull(request.Remarks);
    }

    private static RateInventoryAccessScope AccessScope(Guid? currentUserId, bool canViewAll, IReadOnlyCollection<Guid>? hotelAccessIds) =>
        new(currentUserId, canViewAll, hotelAccessIds);

    private static string AccessScopeKey(Guid? currentUserId, bool canViewAll, IReadOnlyCollection<Guid>? hotelAccessIds) =>
        canViewAll
            ? "all"
            : $"{currentUserId:N}:{string.Join(',', (hotelAccessIds ?? Array.Empty<Guid>()).OrderBy(id => id).Select(id => id.ToString("N")))}";

    private static (int Page, int Size) PageAndSize(RateInventoryListQuery query) =>
        (Math.Max(1, query.Page), Math.Clamp(query.Size, 1, 100));

    private static RateInventoryPagedResult<T> ToPagedResult<T>(IReadOnlyList<T> items, int total, int page, int size) => new()
    {
        Items = items,
        TotalCount = total,
        Page = page,
        Size = size,
        PageSize = size
    };

    private static Guid? NormalizeGuid(Guid? value) => value is { } id && id != Guid.Empty ? id : null;
    private static string? NormalizeOptionalStatus(string? value) => string.IsNullOrWhiteSpace(value) ? null : NormalizeStatus(value);
    private static string CurrentLanguageCode() => LocalizationService.NormalizeLanguageCode(CultureInfo.CurrentUICulture.Name);

    private static IEnumerable<DateOnly> EnumerateDates(DateOnly fromDate, DateOnly toDate)
    {
        for (var date = fromDate; date <= toDate; date = date.AddDays(1))
        {
            yield return date;
        }
    }

    private async Task PublishAvailabilityAsync(Guid hotelId, Guid roomTypeId, DateOnly fromDate, DateOnly toDate, Guid? entityId, CancellationToken cancellationToken)
    {
        if (_otaAriChangePublisher is null) return;
        try
        {
            await _otaAriChangePublisher.PublishAvailabilityChangedAsync(hotelId, roomTypeId, fromDate, toDate, "RoomInventory", entityId, "High", cancellationToken);
        }
        catch
        {
            // Rate/inventory commits remain authoritative even if the OTA queue hook is unavailable.
        }
    }

    private async Task PublishRateAndRestrictionAsync(Guid hotelId, Guid roomTypeId, Guid ratePlanId, DateOnly fromDate, DateOnly toDate, Guid? entityId, CancellationToken cancellationToken)
    {
        if (_otaAriChangePublisher is null) return;
        try
        {
            await _otaAriChangePublisher.PublishRateChangedAsync(hotelId, roomTypeId, ratePlanId, fromDate, toDate, entityId, cancellationToken);
            await _otaAriChangePublisher.PublishRestrictionChangedAsync(hotelId, roomTypeId, ratePlanId, fromDate, toDate, entityId, cancellationToken);
        }
        catch
        {
            // Rate/inventory commits remain authoritative even if the OTA queue hook is unavailable.
        }
    }

    private static RateInventoryLookupDto ToLookupDto(RateInventoryLookupRow row) => new()
    {
        Id = row.GuidId?.ToString() ?? row.IntId?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
        ParentId = row.ParentId?.ToString(),
        Code = row.Code,
        Name = row.Name,
        Status = row.Status
    };

    private static MealPlanDto ToDto(MealPlan mealPlan) => new()
    {
        Id = mealPlan.Id,
        MealPlanCode = mealPlan.MealPlanCode,
        MealPlanName = mealPlan.MealPlanName,
        Description = mealPlan.Description,
        DisplayOrder = mealPlan.DisplayOrder,
        Status = mealPlan.Status
    };

    private static CancellationPolicyDto ToDto(CancellationPolicy policy) => new()
    {
        Id = policy.Id,
        PolicyCode = policy.PolicyCode,
        PolicyName = policy.PolicyName,
        PolicyType = policy.PolicyType ?? "Both",
        Description = policy.Description,
        FreeCancellationBeforeHours = policy.FreeCancellationBeforeHours,
        CancellationChargeType = policy.CancellationChargeType,
        CancellationChargeValue = policy.CancellationChargeValue,
        NoShowChargeType = policy.NoShowChargeType,
        NoShowChargeValue = policy.NoShowChargeValue,
        RefundAllowed = policy.RefundAllowed,
        DisplayOrder = policy.DisplayOrder ?? 0,
        Status = policy.Status
    };

    private static TaxProfileDto ToDto(TaxProfile taxProfile) => new()
    {
        Id = taxProfile.Id,
        TaxProfileCode = taxProfile.TaxProfileCode,
        TaxProfileName = taxProfile.TaxProfileName,
        TaxType = taxProfile.TaxType,
        TaxPercentage = taxProfile.TaxPercentage,
        EffectiveFrom = taxProfile.EffectiveFrom,
        EffectiveTo = taxProfile.EffectiveTo,
        ApplicableOn = taxProfile.ApplicableOn ?? "RoomAmount",
        DisplayOrder = taxProfile.DisplayOrder ?? 0,
        Status = taxProfile.Status
    };

    private static RatePlanDto ToDto(RatePlanRepositoryRow row) => new()
    {
        Id = row.Id,
        HotelId = row.HotelId,
        HotelName = row.HotelName,
        RatePlanCode = row.RatePlanCode,
        RatePlanName = row.RatePlanName,
        MealPlanId = row.MealPlanId,
        MealPlanName = row.MealPlanName,
        CancellationPolicyId = row.CancellationPolicyId,
        CancellationPolicyName = row.CancellationPolicyName,
        NoShowPolicyId = row.NoShowPolicyId,
        NoShowPolicyName = row.NoShowPolicyName,
        Description = row.Description,
        IsRefundable = row.IsRefundable,
        PayAtHotelAllowed = row.PayAtHotelAllowed,
        OnlinePaymentRequired = row.OnlinePaymentRequired,
        MinimumStayNights = row.MinimumStayNights,
        MaximumStayNights = row.MaximumStayNights,
        DisplayOrder = row.DisplayOrder,
        Status = row.Status
    };

    private static RoomRateCalendarDto ToDto(RoomRateCalendarRepositoryRow row) => new()
    {
        Id = row.Id,
        HotelId = row.HotelId,
        HotelName = row.HotelName,
        RoomTypeId = row.RoomTypeId,
        RoomTypeName = row.RoomTypeName,
        RatePlanId = row.RatePlanId,
        RatePlanName = row.RatePlanName,
        FromDate = row.RateDate,
        ToDate = row.RateDate,
        BaseRate = row.BaseRate,
        ExtraAdultRate = row.ExtraAdultRate,
        ExtraChildRate = row.ExtraChildRate,
        ExtraBedRate = row.ExtraBedRate,
        MinimumStayNights = row.MinimumStayNights,
        MaximumStayNights = row.MaximumStayNights,
        StopSell = row.StopSell,
        Status = row.Status
    };

    private static RoomInventoryDto ToDto(RoomInventoryRepositoryRow row) => new()
    {
        Id = row.Id,
        HotelId = row.HotelId,
        HotelName = row.HotelName,
        RoomTypeId = row.RoomTypeId,
        RoomTypeName = row.RoomTypeName,
        InventoryDate = row.InventoryDate,
        TotalRooms = row.TotalRooms,
        BookedRooms = row.BookedRooms,
        BlockedRooms = row.BlockedRooms,
        AvailableRooms = row.AvailableRooms,
        StopSell = row.StopSell,
        Status = row.Status,
        Remarks = row.Remarks
    };

    private static RatePlan ToEntity(RatePlanRepositoryRow row) => new()
    {
        Id = row.Id,
        HotelId = row.HotelId,
        RatePlanCode = row.RatePlanCode,
        RatePlanName = row.RatePlanName,
        Description = row.Description,
        MealPlanId = row.MealPlanId,
        CancellationPolicyId = row.CancellationPolicyId,
        NoShowPolicyId = row.NoShowPolicyId,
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

    private static RatePlanRepositoryRow ToRow(RatePlan row) => new()
    {
        Id = row.Id,
        HotelId = row.HotelId,
        RatePlanCode = row.RatePlanCode,
        RatePlanName = row.RatePlanName,
        Description = row.Description,
        MealPlanId = row.MealPlanId,
        CancellationPolicyId = row.CancellationPolicyId,
        NoShowPolicyId = row.NoShowPolicyId,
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

    private static RoomRateCalendar ToEntity(RoomRateCalendarRepositoryRow row) => new()
    {
        Id = row.Id,
        HotelId = row.HotelId,
        RoomTypeId = row.RoomTypeId,
        RatePlanId = row.RatePlanId,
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

    private static RoomInventory ToEntity(RoomInventoryRepositoryRow row) => new()
    {
        Id = row.Id,
        HotelId = row.HotelId,
        RoomTypeId = row.RoomTypeId,
        InventoryDate = row.InventoryDate,
        TotalRooms = row.TotalRooms,
        BookedRooms = row.BookedRooms,
        BlockedRooms = row.BlockedRooms,
        StopSell = row.StopSell,
        Status = row.Status,
        Remarks = row.Remarks,
        CreatedBy = row.CreatedBy,
        CreatedOnUtc = row.CreatedOnUtc,
        ModifiedBy = row.ModifiedBy,
        ModifiedOnUtc = row.ModifiedOnUtc,
        RowVersion = row.RowVersion
    };

    private static string NormalizeCode(string? value) => value?.Trim().ToUpperInvariant() ?? string.Empty;
    private static string? TrimToNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static string NormalizeStatus(string? value) => NormalizeChoice(value, Statuses, "status");

    private static string NormalizeChoice(string? value, IReadOnlyCollection<string> allowed, string field)
    {
        var candidate = string.IsNullOrWhiteSpace(value) ? allowed.First() : value.Trim();
        var normalized = allowed.FirstOrDefault(x => x.Equals(candidate, StringComparison.OrdinalIgnoreCase));
        if (normalized is null)
        {
            throw RateInventoryValidationException.For(field, $"{field} must be one of: {string.Join(", ", allowed)}.");
        }
        return normalized;
    }

    private static void ValidateRequired(string? value, string message)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw RateInventoryValidationException.For("required", message);
        }
    }
}

public class RateInventoryValidationException : Exception
{
    public RateInventoryValidationException(Dictionary<string, string[]> errors, string message) : base(message) => Errors = errors;
    public Dictionary<string, string[]> Errors { get; }
    public static RateInventoryValidationException For(string field, string message) => new(new Dictionary<string, string[]> { [field] = [message] }, message);
}

public sealed class RateInventoryConflictException : RateInventoryValidationException
{
    private RateInventoryConflictException(Dictionary<string, string[]> errors, string message) : base(errors, message) { }
    public static new RateInventoryConflictException For(string field, string message) => new(new Dictionary<string, string[]> { [field] = [message] }, message);
}
