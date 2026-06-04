using System.Globalization;
using System.Linq.Expressions;
using AtithiSuite.Application.DTOs.RateInventory;
using AtithiSuite.Application.Services.Localization;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using Microsoft.EntityFrameworkCore;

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
    Task<RateInventoryPagedResult<RatePlanDto>> GetRatePlansAsync(RateInventoryListQuery query, CancellationToken cancellationToken = default);
    Task<RatePlanDto> CreateRatePlanAsync(UpsertRatePlanRequest request, CancellationToken cancellationToken = default);
    Task<bool> UpdateRatePlanAsync(Guid id, UpsertRatePlanRequest request, CancellationToken cancellationToken = default);
    Task<bool> DeleteRatePlanAsync(Guid id, CancellationToken cancellationToken = default);
    Task<RateInventoryPagedResult<TaxProfileDto>> GetTaxProfilesAsync(RateInventoryListQuery query, CancellationToken cancellationToken = default);
    Task<TaxProfileDto> CreateTaxProfileAsync(UpsertTaxProfileRequest request, CancellationToken cancellationToken = default);
    Task<bool> UpdateTaxProfileAsync(int id, UpsertTaxProfileRequest request, CancellationToken cancellationToken = default);
    Task<bool> DeleteTaxProfileAsync(int id, CancellationToken cancellationToken = default);
    Task<RateInventoryPagedResult<RoomRateCalendarDto>> GetRoomRateCalendarsAsync(RateInventoryListQuery query, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RoomRateCalendarDto>> UpsertRoomRateCalendarRangeAsync(UpsertRoomRateCalendarRequest request, CancellationToken cancellationToken = default);
    Task<bool> UpdateRoomRateCalendarAsync(Guid id, UpsertRoomRateCalendarRequest request, CancellationToken cancellationToken = default);
    Task<bool> DeleteRoomRateCalendarAsync(Guid id, CancellationToken cancellationToken = default);
    Task<RateInventoryPagedResult<RoomInventoryDto>> GetRoomInventoriesAsync(RateInventoryListQuery query, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RoomInventoryDto>> UpsertRoomInventoryRangeAsync(UpsertRoomInventoryRequest request, CancellationToken cancellationToken = default);
    Task<bool> UpdateRoomInventoryAsync(Guid id, UpsertRoomInventoryRequest request, CancellationToken cancellationToken = default);
    Task<bool> DeleteRoomInventoryAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RateInventoryLookupDto>> GetHotelsAsync(
        Guid? currentUserId = null,
        bool canViewAll = true,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RateInventoryLookupDto>> GetRoomTypesAsync(Guid? hotelId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RateInventoryLookupDto>> GetRatePlanLookupsAsync(Guid? hotelId, CancellationToken cancellationToken = default);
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

    public RateInventoryService(
        IRateInventoryRepository repo,
        IMasterDataTranslationService translations,
        IAuditLogService? auditLogService = null,
        IOtaAriChangePublisher? otaAriChangePublisher = null)
    {
        _repo = repo;
        _translations = translations;
        _auditLogService = auditLogService;
        _otaAriChangePublisher = otaAriChangePublisher;
    }

    public async Task<RateInventoryPagedResult<MealPlanDto>> GetMealPlansAsync(RateInventoryListQuery query, CancellationToken cancellationToken = default)
    {
        var mealPlans = _repo.MealPlans.Where(x => !x.IsDeleted);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLower();
            mealPlans = mealPlans.Where(x =>
                x.MealPlanCode.ToLower().Contains(search) ||
                x.MealPlanName.ToLower().Contains(search) ||
                (x.Description != null && x.Description.ToLower().Contains(search)));
        }

        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            var status = NormalizeChoice(query.Status, Statuses, "status");
            mealPlans = mealPlans.Where(x => x.Status == status);
        }

        mealPlans = mealPlans.OrderBy(x => x.DisplayOrder).ThenBy(x => x.MealPlanCode);
        var result = await ToPagedResultAsync(mealPlans.Select(x => new MealPlanDto
        {
            Id = x.Id,
            MealPlanCode = x.MealPlanCode,
            MealPlanName = x.MealPlanName,
            Description = x.Description,
            DisplayOrder = x.DisplayOrder,
            Status = x.Status
        }), query, cancellationToken);
        await LocalizeMealPlansAsync(result.Items, cancellationToken);
        return result;
    }

    public async Task<MealPlanDto> CreateMealPlanAsync(UpsertMealPlanRequest request, CancellationToken cancellationToken = default)
    {
        ValidateRequired(request.MealPlanCode, "Meal plan code is required.");
        ValidateRequired(request.MealPlanName, "Meal plan name is required.");
        var code = NormalizeCode(request.MealPlanCode);
        if (await _repo.MealPlans.AnyAsync(x => !x.IsDeleted && x.MealPlanCode == code, cancellationToken))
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
        _repo.AddMealPlan(mealPlan);
        await _repo.SaveChangesAsync(cancellationToken);
        return ToDto(mealPlan);
    }

    public async Task<bool> UpdateMealPlanAsync(int id, UpsertMealPlanRequest request, CancellationToken cancellationToken = default)
    {
        var mealPlan = await _repo.MealPlans.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
        if (mealPlan is null) return false;

        ValidateRequired(request.MealPlanCode, "Meal plan code is required.");
        ValidateRequired(request.MealPlanName, "Meal plan name is required.");
        var code = NormalizeCode(request.MealPlanCode);
        if (await _repo.MealPlans.AnyAsync(x => x.Id != id && !x.IsDeleted && x.MealPlanCode == code, cancellationToken))
        {
            throw RateInventoryConflictException.For("mealPlanCode", $"Meal plan code '{code}' already exists.");
        }

        mealPlan.MealPlanCode = code;
        mealPlan.MealPlanName = request.MealPlanName!.Trim();
        mealPlan.Description = TrimToNull(request.Description);
        mealPlan.DisplayOrder = Math.Max(0, request.DisplayOrder);
        mealPlan.Status = NormalizeStatus(request.Status);
        await _repo.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteMealPlanAsync(int id, CancellationToken cancellationToken = default)
    {
        var mealPlan = await _repo.MealPlans.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
        if (mealPlan is null) return false;
        mealPlan.IsDeleted = true;
        mealPlan.Status = "Inactive";
        await _repo.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<RateInventoryPagedResult<CancellationPolicyDto>> GetCancellationPoliciesAsync(RateInventoryListQuery query, CancellationToken cancellationToken = default)
    {
        var policies = _repo.CancellationPolicies.AsQueryable();
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLower();
            policies = policies.Where(x =>
                x.PolicyCode.ToLower().Contains(search) ||
                x.PolicyName.ToLower().Contains(search) ||
                (x.PolicyType ?? "Both").ToLower().Contains(search) ||
                (x.Description != null && x.Description.ToLower().Contains(search)));
        }

        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            var status = NormalizeChoice(query.Status, Statuses, "status");
            policies = policies.Where(x => x.Status == status);
        }

        policies = policies.OrderBy(x => x.DisplayOrder ?? 0).ThenBy(x => x.PolicyCode);
        var result = await ToPagedResultAsync(policies.Select(x => new CancellationPolicyDto
        {
            Id = x.Id,
            PolicyCode = x.PolicyCode,
            PolicyName = x.PolicyName,
            PolicyType = x.PolicyType ?? "Both",
            Description = x.Description,
            FreeCancellationBeforeHours = x.FreeCancellationBeforeHours,
            CancellationChargeType = x.CancellationChargeType,
            CancellationChargeValue = x.CancellationChargeValue,
            NoShowChargeType = x.NoShowChargeType,
            NoShowChargeValue = x.NoShowChargeValue,
            RefundAllowed = x.RefundAllowed,
            DisplayOrder = x.DisplayOrder ?? 0,
            Status = x.Status
        }), query, cancellationToken);
        await LocalizeCancellationPoliciesAsync(result.Items, cancellationToken);
        return result;
    }

    public async Task<CancellationPolicyDto> CreateCancellationPolicyAsync(UpsertCancellationPolicyRequest request, CancellationToken cancellationToken = default)
    {
        ValidateCancellationPolicy(request);
        var code = NormalizeCode(request.PolicyCode);
        if (await _repo.CancellationPolicies.AnyAsync(x => x.PolicyCode == code, cancellationToken))
        {
            throw RateInventoryConflictException.For("policyCode", $"Policy code '{code}' already exists.");
        }

        var policy = new CancellationPolicy();
        Apply(policy, request);
        _repo.AddCancellationPolicy(policy);
        await _repo.SaveChangesAsync(cancellationToken);
        return ToDto(policy);
    }

    public async Task<bool> UpdateCancellationPolicyAsync(int id, UpsertCancellationPolicyRequest request, CancellationToken cancellationToken = default)
    {
        var policy = await _repo.CancellationPolicies.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (policy is null) return false;

        ValidateCancellationPolicy(request);
        var code = NormalizeCode(request.PolicyCode);
        if (await _repo.CancellationPolicies.AnyAsync(x => x.Id != id && x.PolicyCode == code, cancellationToken))
        {
            throw RateInventoryConflictException.For("policyCode", $"Policy code '{code}' already exists.");
        }

        Apply(policy, request);
        await _repo.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteCancellationPolicyAsync(int id, CancellationToken cancellationToken = default)
    {
        var policy = await _repo.CancellationPolicies.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (policy is null) return false;
        policy.Status = "Inactive";
        await _repo.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<RateInventoryPagedResult<RatePlanDto>> GetRatePlansAsync(RateInventoryListQuery query, CancellationToken cancellationToken = default)
    {
        var ratePlans = _repo.RatePlans
            .Include(x => x.Hotel)
            .Include(x => x.MealPlan)
            .Include(x => x.CancellationPolicy)
            .Include(x => x.NoShowPolicy)
            .Where(x => !x.IsDeleted);

        if (query.HotelId is { } hotelId && hotelId != Guid.Empty)
        {
            ratePlans = ratePlans.Where(x => x.HotelId == hotelId);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLower();
            ratePlans = ratePlans.Where(x =>
                x.RatePlanCode.ToLower().Contains(search) ||
                x.RatePlanName.ToLower().Contains(search) ||
                x.Hotel.Name.ToLower().Contains(search) ||
                (x.MealPlan != null && x.MealPlan.MealPlanName.ToLower().Contains(search)));
        }

        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            var status = NormalizeChoice(query.Status, Statuses, "status");
            ratePlans = ratePlans.Where(x => x.Status == status);
        }

        ratePlans = ratePlans.OrderBy(x => x.Hotel.Name).ThenBy(x => x.DisplayOrder).ThenBy(x => x.RatePlanCode);
        var result = await ToPagedResultAsync(ratePlans.Select(ToRatePlanDtoExpression()), query, cancellationToken);
        await LocalizeRatePlansAsync(result.Items, cancellationToken);
        return result;
    }

    public async Task<RatePlanDto> CreateRatePlanAsync(UpsertRatePlanRequest request, CancellationToken cancellationToken = default)
    {
        await ValidateRatePlanRequestAsync(request, null, cancellationToken);
        var ratePlan = new RatePlan
        {
            Id = Guid.NewGuid(),
            CreatedOnUtc = DateTime.UtcNow
        };
        Apply(ratePlan, request);
        _repo.AddRatePlan(ratePlan);
        await _repo.SaveChangesAsync(cancellationToken);
        await AuditLogWriter.WriteAsync(_auditLogService, "RatePlan", AuditLogWriter.Create, hotelId: ratePlan.HotelId, entityId: ratePlan.Id, newValue: new { ratePlan.Id, ratePlan.HotelId, ratePlan.RatePlanCode, ratePlan.RatePlanName, ratePlan.IsRefundable, ratePlan.Status }, cancellationToken: cancellationToken);
        return await _repo.RatePlans
            .Where(x => x.Id == ratePlan.Id)
            .Select(ToRatePlanDtoExpression())
            .FirstAsync(cancellationToken);
    }

    public async Task<bool> UpdateRatePlanAsync(Guid id, UpsertRatePlanRequest request, CancellationToken cancellationToken = default)
    {
        var ratePlan = await _repo.RatePlans.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
        if (ratePlan is null) return false;
        var before = new { ratePlan.Id, ratePlan.HotelId, ratePlan.RatePlanCode, ratePlan.RatePlanName, ratePlan.IsRefundable, ratePlan.Status };
        await ValidateRatePlanRequestAsync(request, id, cancellationToken);
        Apply(ratePlan, request);
        ratePlan.ModifiedOnUtc = DateTime.UtcNow;
        await _repo.SaveChangesAsync(cancellationToken);
        await AuditLogWriter.WriteAsync(_auditLogService, "RatePlan", AuditLogWriter.Update, hotelId: ratePlan.HotelId, entityId: id, oldValue: before, newValue: new { ratePlan.Id, ratePlan.HotelId, ratePlan.RatePlanCode, ratePlan.RatePlanName, ratePlan.IsRefundable, ratePlan.Status }, cancellationToken: cancellationToken);
        return true;
    }

    public async Task<bool> DeleteRatePlanAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var ratePlan = await _repo.RatePlans.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
        if (ratePlan is null) return false;
        var before = new { ratePlan.Id, ratePlan.HotelId, ratePlan.RatePlanCode, ratePlan.RatePlanName, ratePlan.IsRefundable, ratePlan.Status };
        ratePlan.IsDeleted = true;
        ratePlan.Status = "Inactive";
        ratePlan.ModifiedOnUtc = DateTime.UtcNow;
        await _repo.SaveChangesAsync(cancellationToken);
        await AuditLogWriter.WriteAsync(_auditLogService, "RatePlan", AuditLogWriter.Delete, hotelId: ratePlan.HotelId, entityId: id, oldValue: before, newValue: new { ratePlan.Id, ratePlan.HotelId, ratePlan.Status, ratePlan.IsDeleted }, cancellationToken: cancellationToken);
        return true;
    }

    public async Task<RateInventoryPagedResult<TaxProfileDto>> GetTaxProfilesAsync(RateInventoryListQuery query, CancellationToken cancellationToken = default)
    {
        var taxProfiles = _repo.TaxProfiles.AsQueryable();
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLower();
            taxProfiles = taxProfiles.Where(x =>
                x.TaxProfileCode.ToLower().Contains(search) ||
                x.TaxProfileName.ToLower().Contains(search) ||
                x.TaxType.ToLower().Contains(search) ||
                (x.ApplicableOn ?? "RoomAmount").ToLower().Contains(search));
        }

        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            var status = NormalizeChoice(query.Status, Statuses, "status");
            taxProfiles = taxProfiles.Where(x => x.Status == status);
        }

        taxProfiles = taxProfiles.OrderBy(x => x.DisplayOrder ?? 0).ThenBy(x => x.TaxProfileCode);
        var result = await ToPagedResultAsync(taxProfiles.Select(x => new TaxProfileDto
        {
            Id = x.Id,
            TaxProfileCode = x.TaxProfileCode,
            TaxProfileName = x.TaxProfileName,
            TaxType = x.TaxType,
            TaxPercentage = x.TaxPercentage,
            EffectiveFrom = x.EffectiveFrom,
            EffectiveTo = x.EffectiveTo,
            ApplicableOn = x.ApplicableOn ?? "RoomAmount",
            DisplayOrder = x.DisplayOrder ?? 0,
            Status = x.Status
        }), query, cancellationToken);
        await LocalizeTaxProfilesAsync(result.Items, cancellationToken);
        return result;
    }

    public async Task<TaxProfileDto> CreateTaxProfileAsync(UpsertTaxProfileRequest request, CancellationToken cancellationToken = default)
    {
        ValidateTaxProfile(request);
        var code = NormalizeCode(request.TaxProfileCode);
        if (await _repo.TaxProfiles.AnyAsync(x => x.TaxProfileCode == code, cancellationToken))
        {
            throw RateInventoryConflictException.For("taxProfileCode", $"Tax profile code '{code}' already exists.");
        }

        var taxProfile = new TaxProfile();
        Apply(taxProfile, request);
        _repo.AddTaxProfile(taxProfile);
        await _repo.SaveChangesAsync(cancellationToken);
        return ToDto(taxProfile);
    }

    public async Task<bool> UpdateTaxProfileAsync(int id, UpsertTaxProfileRequest request, CancellationToken cancellationToken = default)
    {
        var taxProfile = await _repo.TaxProfiles.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (taxProfile is null) return false;

        ValidateTaxProfile(request);
        var code = NormalizeCode(request.TaxProfileCode);
        if (await _repo.TaxProfiles.AnyAsync(x => x.Id != id && x.TaxProfileCode == code, cancellationToken))
        {
            throw RateInventoryConflictException.For("taxProfileCode", $"Tax profile code '{code}' already exists.");
        }

        Apply(taxProfile, request);
        await _repo.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteTaxProfileAsync(int id, CancellationToken cancellationToken = default)
    {
        var taxProfile = await _repo.TaxProfiles.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (taxProfile is null) return false;
        taxProfile.Status = "Inactive";
        await _repo.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<RateInventoryPagedResult<RoomRateCalendarDto>> GetRoomRateCalendarsAsync(RateInventoryListQuery query, CancellationToken cancellationToken = default)
    {
        var calendars = _repo.RoomRateCalendars
            .Include(x => x.Hotel)
            .Include(x => x.RoomType)
            .Include(x => x.RatePlan)
            .AsQueryable();
        calendars = ApplyCalendarFilters(calendars, query);
        calendars = calendars.OrderByDescending(x => x.RateDate).ThenBy(x => x.Hotel.Name).ThenBy(x => x.RoomType.RoomTypeName);
        var result = await ToPagedResultAsync(calendars.Select(ToRoomRateDtoExpression()), query, cancellationToken);
        await LocalizeRoomRateCalendarsAsync(result.Items, cancellationToken);
        return result;
    }

    public async Task<IReadOnlyList<RoomRateCalendarDto>> UpsertRoomRateCalendarRangeAsync(UpsertRoomRateCalendarRequest request, CancellationToken cancellationToken = default)
    {
        await ValidateRateCalendarRequestAsync(request, cancellationToken);
        var rows = new List<RoomRateCalendar>();
        foreach (var date in EnumerateDates(request.FromDate, request.ToDate))
        {
            var row = await _repo.RoomRateCalendars.FirstOrDefaultAsync(x =>
                x.HotelId == request.HotelId &&
                x.RoomTypeId == request.RoomTypeId &&
                x.RatePlanId == request.RatePlanId &&
                x.RateDate == date,
                cancellationToken);
            if (row is null)
            {
                row = new RoomRateCalendar
                {
                    Id = Guid.NewGuid(),
                    HotelId = request.HotelId,
                    RoomTypeId = request.RoomTypeId,
                    RatePlanId = request.RatePlanId,
                    RateDate = date,
                    CreatedOnUtc = DateTime.UtcNow
                };
                _repo.AddRoomRateCalendar(row);
            }

            Apply(row, request);
            row.RateDate = date;
            rows.Add(row);
        }

        await _repo.SaveChangesAsync(cancellationToken);
        var ids = rows.Select(x => x.Id).ToArray();
        await AuditLogWriter.WriteAsync(_auditLogService, "RoomRate", AuditLogWriter.Update, hotelId: request.HotelId, entityId: "range", newValue: new
        {
            request.HotelId,
            request.RoomTypeId,
            request.RatePlanId,
            request.FromDate,
            request.ToDate,
            request.BaseRate,
            request.ExtraAdultRate,
            request.ExtraChildRate,
            Count = rows.Count
        }, cancellationToken: cancellationToken);
        await PublishRateAndRestrictionAsync(request.HotelId, request.RoomTypeId, request.RatePlanId, request.FromDate, request.ToDate, rows.FirstOrDefault()?.Id, cancellationToken);
        return await _repo.RoomRateCalendars
            .Where(x => ids.Contains(x.Id))
            .OrderBy(x => x.RateDate)
            .Select(ToRoomRateDtoExpression())
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> UpdateRoomRateCalendarAsync(Guid id, UpsertRoomRateCalendarRequest request, CancellationToken cancellationToken = default)
    {
        var row = await _repo.RoomRateCalendars.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (row is null) return false;
        var before = new { row.Id, row.HotelId, row.RoomTypeId, row.RatePlanId, row.RateDate, row.BaseRate, row.Status };

        request.ToDate = request.FromDate;
        await ValidateRateCalendarRequestAsync(request, cancellationToken);
        Apply(row, request);
        row.RateDate = request.FromDate;
        row.ModifiedOnUtc = DateTime.UtcNow;
        await _repo.SaveChangesAsync(cancellationToken);
        await AuditLogWriter.WriteAsync(_auditLogService, "RoomRate", AuditLogWriter.Update, hotelId: row.HotelId, entityId: id, oldValue: before, newValue: new { row.Id, row.HotelId, row.RoomTypeId, row.RatePlanId, row.RateDate, row.BaseRate, row.Status }, cancellationToken: cancellationToken);
        await PublishRateAndRestrictionAsync(row.HotelId, row.RoomTypeId, row.RatePlanId, row.RateDate, row.RateDate, id, cancellationToken);
        return true;
    }

    public async Task<bool> DeleteRoomRateCalendarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var row = await _repo.RoomRateCalendars.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (row is null) return false;
        var before = new { row.Id, row.HotelId, row.RoomTypeId, row.RatePlanId, row.RateDate, row.BaseRate, row.Status };
        _repo.RemoveRoomRateCalendar(row);
        await _repo.SaveChangesAsync(cancellationToken);
        await AuditLogWriter.WriteAsync(_auditLogService, "RoomRate", AuditLogWriter.Delete, hotelId: row.HotelId, entityId: id, oldValue: before, cancellationToken: cancellationToken);
        await PublishRateAndRestrictionAsync(before.HotelId, before.RoomTypeId, before.RatePlanId, before.RateDate, before.RateDate, id, cancellationToken);
        return true;
    }

    public async Task<RateInventoryPagedResult<RoomInventoryDto>> GetRoomInventoriesAsync(RateInventoryListQuery query, CancellationToken cancellationToken = default)
    {
        var inventories = _repo.RoomInventories
            .Include(x => x.Hotel)
            .Include(x => x.RoomType)
            .AsQueryable();
        inventories = ApplyInventoryFilters(inventories, query);
        inventories = inventories.OrderByDescending(x => x.InventoryDate).ThenBy(x => x.Hotel.Name).ThenBy(x => x.RoomType.RoomTypeName);
        var result = await ToPagedResultAsync(inventories.Select(ToRoomInventoryDtoExpression()), query, cancellationToken);
        await LocalizeRoomInventoriesAsync(result.Items, cancellationToken);
        return result;
    }

    public async Task<IReadOnlyList<RoomInventoryDto>> UpsertRoomInventoryRangeAsync(UpsertRoomInventoryRequest request, CancellationToken cancellationToken = default)
    {
        await ValidateInventoryRequestAsync(request, cancellationToken);
        var rows = new List<RoomInventory>();
        foreach (var date in EnumerateDates(request.FromDate, request.ToDate))
        {
            var row = await _repo.RoomInventories.FirstOrDefaultAsync(x =>
                x.HotelId == request.HotelId &&
                x.RoomTypeId == request.RoomTypeId &&
                x.InventoryDate == date,
                cancellationToken);
            if (row is null)
            {
                row = new RoomInventory
                {
                    Id = Guid.NewGuid(),
                    HotelId = request.HotelId,
                    RoomTypeId = request.RoomTypeId,
                    InventoryDate = date,
                    BookedRooms = Math.Max(0, request.BookedRooms),
                    CreatedOnUtc = DateTime.UtcNow
                };
                _repo.AddRoomInventory(row);
            }

            Apply(row, request);
            row.InventoryDate = date;
            rows.Add(row);
        }

        await _repo.SaveChangesAsync(cancellationToken);
        var ids = rows.Select(x => x.Id).ToArray();
        await AuditLogWriter.WriteAsync(_auditLogService, "RoomInventory", AuditLogWriter.Update, hotelId: request.HotelId, entityId: "range", newValue: new
        {
            request.HotelId,
            request.RoomTypeId,
            request.FromDate,
            request.ToDate,
            request.TotalRooms,
            request.BlockedRooms,
            request.StopSell,
            Count = rows.Count
        }, cancellationToken: cancellationToken);
        await PublishAvailabilityAsync(request.HotelId, request.RoomTypeId, request.FromDate, request.ToDate, rows.FirstOrDefault()?.Id, cancellationToken);
        return await _repo.RoomInventories
            .Where(x => ids.Contains(x.Id))
            .OrderBy(x => x.InventoryDate)
            .Select(ToRoomInventoryDtoExpression())
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> UpdateRoomInventoryAsync(Guid id, UpsertRoomInventoryRequest request, CancellationToken cancellationToken = default)
    {
        var row = await _repo.RoomInventories.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (row is null) return false;
        var before = new { row.Id, row.HotelId, row.RoomTypeId, row.InventoryDate, row.TotalRooms, row.BookedRooms, row.BlockedRooms, row.StopSell, row.Status };

        request.ToDate = request.FromDate;
        await ValidateInventoryRequestAsync(request, cancellationToken);
        if (request.TotalRooms < row.BookedRooms + request.BlockedRooms)
        {
            throw RateInventoryValidationException.For("totalRooms", "Total rooms cannot be less than booked plus blocked rooms.");
        }

        Apply(row, request);
        row.InventoryDate = request.FromDate;
        row.ModifiedOnUtc = DateTime.UtcNow;
        await _repo.SaveChangesAsync(cancellationToken);
        await AuditLogWriter.WriteAsync(_auditLogService, "RoomInventory", AuditLogWriter.Update, hotelId: row.HotelId, entityId: id, oldValue: before, newValue: new { row.Id, row.HotelId, row.RoomTypeId, row.InventoryDate, row.TotalRooms, row.BookedRooms, row.BlockedRooms, row.StopSell, row.Status }, cancellationToken: cancellationToken);
        await PublishAvailabilityAsync(row.HotelId, row.RoomTypeId, row.InventoryDate, row.InventoryDate, id, cancellationToken);
        return true;
    }

    public async Task<bool> DeleteRoomInventoryAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var row = await _repo.RoomInventories.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (row is null) return false;
        var before = new { row.Id, row.HotelId, row.RoomTypeId, row.InventoryDate, row.TotalRooms, row.BookedRooms, row.BlockedRooms, row.StopSell, row.Status };
        _repo.RemoveRoomInventory(row);
        await _repo.SaveChangesAsync(cancellationToken);
        await AuditLogWriter.WriteAsync(_auditLogService, "RoomInventory", AuditLogWriter.Delete, hotelId: row.HotelId, entityId: id, oldValue: before, cancellationToken: cancellationToken);
        await PublishAvailabilityAsync(before.HotelId, before.RoomTypeId, before.InventoryDate, before.InventoryDate, id, cancellationToken);
        return true;
    }

    public async Task<IReadOnlyList<RateInventoryLookupDto>> GetHotelsAsync(
        Guid? currentUserId = null,
        bool canViewAll = true,
        CancellationToken cancellationToken = default)
    {
        var hotels = _repo.Hotels.Where(x => !x.IsDeleted);
        if (!canViewAll)
        {
            if (currentUserId is not { } userId || userId == Guid.Empty)
            {
                return [];
            }

            hotels = hotels.Where(AccessibleToUser(userId));
        }

        var items = await hotels
            .OrderBy(x => x.DisplayOrder)
            .ThenBy(x => x.Name)
            .Select(x => new RateInventoryLookupDto
            {
                Id = x.HotelId.ToString(),
                Code = x.HotelCode,
                Name = x.Name,
                Status = x.Status
            })
            .ToListAsync(cancellationToken);
        await LocalizeLookupNamesAsync(items, "Hotels", "DisplayName", cancellationToken);
        return items;
    }

    private static Expression<Func<Hotel, bool>> AccessibleToUser(Guid userId) => hotel =>
        hotel.OwnerId == userId ||
        hotel.StaffAssignments.Any(assignment =>
            assignment.UserId == userId &&
            assignment.CanAccessHotel &&
            assignment.Status == "Active");

    public async Task<IReadOnlyList<RateInventoryLookupDto>> GetRoomTypesAsync(Guid? hotelId, CancellationToken cancellationToken = default)
    {
        var roomTypes = _repo.RoomTypes.Where(x => !x.IsDeleted);
        if (hotelId is { } id && id != Guid.Empty) roomTypes = roomTypes.Where(x => x.HotelId == id);

        var items = await roomTypes
            .OrderBy(x => x.DisplayOrder)
            .ThenBy(x => x.RoomTypeName)
            .Select(x => new RateInventoryLookupDto
            {
                Id = x.RoomTypeId.ToString(),
                ParentId = x.HotelId.ToString(),
                Code = x.RoomTypeCode,
                Name = x.RoomTypeName,
                Status = x.Status
            })
            .ToListAsync(cancellationToken);

        if (items.Count == 0)
        {
            return items;
        }

        var roomTypeIds = items
            .Select(x => Guid.TryParse(x.Id, out var roomTypeId) ? roomTypeId : Guid.Empty)
            .Where(x => x != Guid.Empty)
            .ToArray();

        var bedTypeRows = await _repo.Rooms
            .Where(room => !room.IsDeleted && room.BedTypeId.HasValue && roomTypeIds.Contains(room.RoomTypeId))
            .Join(
                _repo.BedTypes.Where(bedType => !bedType.IsDeleted && bedType.Status == "Active"),
                room => room.BedTypeId,
                bedType => (long?)bedType.Id,
                (room, bedType) => new { room.RoomTypeId, bedType.Id, bedType.BedTypeName, bedType.DisplayOrder })
            .Distinct()
            .ToListAsync(cancellationToken);

        var languageCode = CurrentLanguageCode();
        var localizedBedTypeRows = new List<(Guid RoomTypeId, string BedTypeName, int DisplayOrder)>();
        foreach (var row in bedTypeRows)
        {
            localizedBedTypeRows.Add((row.RoomTypeId, await _translations.TranslateOrDefaultAsync(
                "BedTypes",
                row.Id.ToString(CultureInfo.InvariantCulture),
                "BedTypeName",
                row.BedTypeName,
                languageCode,
                cancellationToken), row.DisplayOrder));
        }

        var bedTypesByRoomType = bedTypeRows
            .Select((row, index) => localizedBedTypeRows[index])
            .GroupBy(x => x.RoomTypeId)
            .ToDictionary(
                group => group.Key,
                group => string.Join(" / ", group
                    .OrderBy(x => x.DisplayOrder)
                    .ThenBy(x => x.BedTypeName)
                    .Select(x => x.BedTypeName)
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .Distinct(StringComparer.OrdinalIgnoreCase)));

        foreach (var item in items)
        {
            item.Name = await _translations.TranslateOrDefaultAsync(
                "RoomTypes",
                item.Id,
                "RoomTypeName",
                item.Name,
                languageCode,
                cancellationToken);

            if (Guid.TryParse(item.Id, out var roomTypeId) && bedTypesByRoomType.TryGetValue(roomTypeId, out var bedTypeName))
            {
                item.BedTypeName = bedTypeName;
            }
        }

        return items;
    }

    public async Task<IReadOnlyList<RateInventoryLookupDto>> GetRatePlanLookupsAsync(Guid? hotelId, CancellationToken cancellationToken = default)
    {
        var ratePlans = _repo.RatePlans.Where(x => !x.IsDeleted);
        if (hotelId is { } id && id != Guid.Empty) ratePlans = ratePlans.Where(x => x.HotelId == id);

        var items = await ratePlans
            .OrderBy(x => x.DisplayOrder)
            .ThenBy(x => x.RatePlanName)
            .Select(x => new RateInventoryLookupDto
            {
                Id = x.Id.ToString(),
                ParentId = x.HotelId.ToString(),
                Code = x.RatePlanCode,
                Name = x.RatePlanName,
                Status = x.Status
            })
            .ToListAsync(cancellationToken);
        await LocalizeLookupNamesAsync(items, "RatePlans", "RatePlanName", cancellationToken);
        return items;
    }

    public async Task<IReadOnlyList<RateInventoryLookupDto>> GetMealPlanLookupsAsync(CancellationToken cancellationToken = default)
    {
        var items = await _repo.MealPlans
            .Where(x => !x.IsDeleted)
            .OrderBy(x => x.DisplayOrder)
            .ThenBy(x => x.MealPlanName)
            .Select(x => new RateInventoryLookupDto
            {
                Id = x.Id.ToString(),
                Code = x.MealPlanCode,
                Name = x.MealPlanName,
                Status = x.Status
            })
            .ToListAsync(cancellationToken);
        await LocalizeLookupNamesAsync(items, "MealPlans", "MealPlanName", cancellationToken);
        return items;
    }

    public async Task<IReadOnlyList<RateInventoryLookupDto>> GetCancellationPolicyLookupsAsync(string? policyType, CancellationToken cancellationToken = default)
    {
        var policies = _repo.CancellationPolicies.Where(x => x.Status == "Active");
        if (!string.IsNullOrWhiteSpace(policyType))
        {
            var normalized = NormalizeChoice(policyType, PolicyTypes, "policyType");
            policies = policies.Where(x => (x.PolicyType ?? "Both") == normalized || (x.PolicyType ?? "Both") == "Both");
        }

        var items = await policies
            .OrderBy(x => x.DisplayOrder ?? 0)
            .ThenBy(x => x.PolicyName)
            .Select(x => new RateInventoryLookupDto
            {
                Id = x.Id.ToString(),
                Code = x.PolicyCode,
                Name = x.PolicyName,
                Status = x.Status
            })
            .ToListAsync(cancellationToken);
        await LocalizeLookupNamesAsync(items, "CancellationPolicies", "PolicyName", cancellationToken);
        return items;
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
            if (item.MealPlanId is { } mealPlanId)
            {
                item.MealPlanName = await _translations.TranslateOrDefaultAsync("MealPlans", mealPlanId.ToString(CultureInfo.InvariantCulture), "MealPlanName", item.MealPlanName, languageCode, cancellationToken);
            }
            if (item.CancellationPolicyId is { } cancellationPolicyId)
            {
                item.CancellationPolicyName = await _translations.TranslateOrDefaultAsync("CancellationPolicies", cancellationPolicyId.ToString(CultureInfo.InvariantCulture), "PolicyName", item.CancellationPolicyName, languageCode, cancellationToken);
            }
            if (item.NoShowPolicyId is { } noShowPolicyId)
            {
                item.NoShowPolicyName = await _translations.TranslateOrDefaultAsync("CancellationPolicies", noShowPolicyId.ToString(CultureInfo.InvariantCulture), "PolicyName", item.NoShowPolicyName, languageCode, cancellationToken);
            }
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

    private static string CurrentLanguageCode() =>
        LocalizationService.NormalizeLanguageCode(CultureInfo.CurrentUICulture.Name);

    private static IQueryable<RoomRateCalendar> ApplyCalendarFilters(IQueryable<RoomRateCalendar> query, RateInventoryListQuery filters)
    {
        if (filters.HotelId is { } hotelId && hotelId != Guid.Empty) query = query.Where(x => x.HotelId == hotelId);
        if (filters.RoomTypeId is { } roomTypeId && roomTypeId != Guid.Empty) query = query.Where(x => x.RoomTypeId == roomTypeId);
        if (filters.RatePlanId is { } ratePlanId && ratePlanId != Guid.Empty) query = query.Where(x => x.RatePlanId == ratePlanId);
        if (filters.FromDate is { } fromDate) query = query.Where(x => x.RateDate >= fromDate);
        if (filters.ToDate is { } toDate) query = query.Where(x => x.RateDate <= toDate);
        if (filters.StopSell is { } stopSell) query = query.Where(x => x.StopSell == stopSell);
        if (!string.IsNullOrWhiteSpace(filters.Status)) query = query.Where(x => x.Status == NormalizeChoice(filters.Status, Statuses, "status"));
        return query;
    }

    private static IQueryable<RoomInventory> ApplyInventoryFilters(IQueryable<RoomInventory> query, RateInventoryListQuery filters)
    {
        if (filters.HotelId is { } hotelId && hotelId != Guid.Empty) query = query.Where(x => x.HotelId == hotelId);
        if (filters.RoomTypeId is { } roomTypeId && roomTypeId != Guid.Empty) query = query.Where(x => x.RoomTypeId == roomTypeId);
        if (filters.FromDate is { } fromDate) query = query.Where(x => x.InventoryDate >= fromDate);
        if (filters.ToDate is { } toDate) query = query.Where(x => x.InventoryDate <= toDate);
        if (filters.StopSell is { } stopSell) query = query.Where(x => x.StopSell == stopSell);
        if (!string.IsNullOrWhiteSpace(filters.Status)) query = query.Where(x => x.Status == NormalizeChoice(filters.Status, Statuses, "status"));
        return query;
    }

    private async Task ValidateRatePlanRequestAsync(UpsertRatePlanRequest request, Guid? id, CancellationToken cancellationToken)
    {
        if (request.HotelId == Guid.Empty) throw RateInventoryValidationException.For("hotelId", "Hotel is required.");
        ValidateRequired(request.RatePlanCode, "Rate plan code is required.");
        ValidateRequired(request.RatePlanName, "Rate plan name is required.");
        ValidateStayNights(request.MinimumStayNights, request.MaximumStayNights);

        var hotelExists = await _repo.Hotels.AnyAsync(x => x.HotelId == request.HotelId && !x.IsDeleted, cancellationToken);
        if (!hotelExists) throw RateInventoryValidationException.For("hotelId", "Hotel is invalid.");

        if (request.MealPlanId is > 0 && !await _repo.MealPlans.AnyAsync(x => x.Id == request.MealPlanId && !x.IsDeleted, cancellationToken))
        {
            throw RateInventoryValidationException.For("mealPlanId", "Meal plan is invalid.");
        }

        if (request.CancellationPolicyId is > 0 && !await _repo.CancellationPolicies.AnyAsync(x => x.Id == request.CancellationPolicyId, cancellationToken))
        {
            throw RateInventoryValidationException.For("cancellationPolicyId", "Cancellation policy is invalid.");
        }

        if (request.NoShowPolicyId is > 0 && !await _repo.CancellationPolicies.AnyAsync(x => x.Id == request.NoShowPolicyId, cancellationToken))
        {
            throw RateInventoryValidationException.For("noShowPolicyId", "No-show policy is invalid.");
        }

        var code = NormalizeCode(request.RatePlanCode);
        var duplicate = await _repo.RatePlans.AnyAsync(x =>
            x.Id != id &&
            x.HotelId == request.HotelId &&
            !x.IsDeleted &&
            x.RatePlanCode == code,
            cancellationToken);
        if (duplicate)
        {
            throw RateInventoryConflictException.For("ratePlanCode", $"Rate plan code '{code}' already exists for this hotel.");
        }
    }

    private async Task ValidateRateCalendarRequestAsync(UpsertRoomRateCalendarRequest request, CancellationToken cancellationToken)
    {
        ValidateDateRange(request.FromDate, request.ToDate);
        ValidateStayNights(request.MinimumStayNights, request.MaximumStayNights);
        if (request.HotelId == Guid.Empty) throw RateInventoryValidationException.For("hotelId", "Hotel is required.");
        if (request.RoomTypeId == Guid.Empty) throw RateInventoryValidationException.For("roomTypeId", "Room type is required.");
        if (request.RatePlanId == Guid.Empty) throw RateInventoryValidationException.For("ratePlanId", "Rate plan is required.");
        if (request.BaseRate < 0 || request.ExtraAdultRate < 0 || request.ExtraChildRate < 0 || request.ExtraBedRate < 0)
        {
            throw RateInventoryValidationException.For("baseRate", "Rates cannot be negative.");
        }

        var roomTypeExists = await _repo.RoomTypes.AnyAsync(x => x.HotelId == request.HotelId && x.RoomTypeId == request.RoomTypeId && !x.IsDeleted, cancellationToken);
        if (!roomTypeExists) throw RateInventoryValidationException.For("roomTypeId", "Room type must belong to the selected hotel.");
        var ratePlanExists = await _repo.RatePlans.AnyAsync(x => x.HotelId == request.HotelId && x.Id == request.RatePlanId && !x.IsDeleted, cancellationToken);
        if (!ratePlanExists) throw RateInventoryValidationException.For("ratePlanId", "Rate plan must belong to the selected hotel.");
    }

    private async Task ValidateInventoryRequestAsync(UpsertRoomInventoryRequest request, CancellationToken cancellationToken)
    {
        ValidateDateRange(request.FromDate, request.ToDate);
        if (request.HotelId == Guid.Empty) throw RateInventoryValidationException.For("hotelId", "Hotel is required.");
        if (request.RoomTypeId == Guid.Empty) throw RateInventoryValidationException.For("roomTypeId", "Room type is required.");
        if (request.TotalRooms < 0 || request.BookedRooms < 0 || request.BlockedRooms < 0)
        {
            throw RateInventoryValidationException.For("totalRooms", "Room counts cannot be negative.");
        }

        if (request.BookedRooms + request.BlockedRooms > request.TotalRooms)
        {
            throw RateInventoryValidationException.For("totalRooms", "Booked plus blocked rooms cannot exceed total rooms.");
        }

        var roomTypeExists = await _repo.RoomTypes.AnyAsync(x => x.HotelId == request.HotelId && x.RoomTypeId == request.RoomTypeId && !x.IsDeleted, cancellationToken);
        if (!roomTypeExists) throw RateInventoryValidationException.For("roomTypeId", "Room type must belong to the selected hotel.");
    }

    private static void ValidateCancellationPolicy(UpsertCancellationPolicyRequest request)
    {
        ValidateRequired(request.PolicyCode, "Policy code is required.");
        ValidateRequired(request.PolicyName, "Policy name is required.");
        _ = NormalizeChoice(request.PolicyType, PolicyTypes, "policyType");
        _ = NormalizeChoice(request.CancellationChargeType, ChargeTypes, "cancellationChargeType");
        _ = NormalizeChoice(request.NoShowChargeType, ChargeTypes, "noShowChargeType");
        if (request.FreeCancellationBeforeHours < 0 || request.CancellationChargeValue < 0 || request.NoShowChargeValue < 0)
        {
            throw RateInventoryValidationException.For("chargeValue", "Cancellation policy numeric values cannot be negative.");
        }
    }

    private static void ValidateTaxProfile(UpsertTaxProfileRequest request)
    {
        ValidateRequired(request.TaxProfileCode, "Tax profile code is required.");
        ValidateRequired(request.TaxProfileName, "Tax profile name is required.");
        _ = NormalizeChoice(request.TaxType, TaxTypes, "taxType");
        _ = NormalizeChoice(request.ApplicableOn, ApplicableOnValues, "applicableOn");
        if (request.TaxPercentage < 0) throw RateInventoryValidationException.For("taxPercentage", "Tax percentage cannot be negative.");
        if (request.EffectiveTo.HasValue && request.EffectiveTo.Value < request.EffectiveFrom)
        {
            throw RateInventoryValidationException.For("effectiveTo", "Effective to must be on or after effective from.");
        }
    }

    private static void ValidateDateRange(DateOnly fromDate, DateOnly toDate)
    {
        if (fromDate == default) throw RateInventoryValidationException.For("fromDate", "From date is required.");
        if (toDate == default) throw RateInventoryValidationException.For("toDate", "To date is required.");
        if (toDate < fromDate) throw RateInventoryValidationException.For("toDate", "To date must be on or after from date.");
        if (toDate.DayNumber - fromDate.DayNumber > 366)
        {
            throw RateInventoryValidationException.For("toDate", "Date range cannot exceed 366 days.");
        }
    }

    private static void ValidateStayNights(int? minimum, int? maximum)
    {
        if (minimum is < 1) throw RateInventoryValidationException.For("minimumStayNights", "Minimum stay must be at least 1.");
        if (maximum.HasValue && minimum.HasValue && maximum.Value < minimum.Value)
        {
            throw RateInventoryValidationException.For("maximumStayNights", "Maximum stay must be greater than or equal to minimum stay.");
        }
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
        row.BlockedRooms = Math.Max(0, request.BlockedRooms);
        row.StopSell = request.StopSell;
        row.Status = NormalizeStatus(request.Status);
        row.Remarks = TrimToNull(request.Remarks);
    }

    private static IEnumerable<DateOnly> EnumerateDates(DateOnly fromDate, DateOnly toDate)
    {
        for (var date = fromDate; date <= toDate; date = date.AddDays(1))
        {
            yield return date;
        }
    }

    private async Task PublishAvailabilityAsync(Guid hotelId, Guid roomTypeId, DateOnly fromDate, DateOnly toDate, Guid? entityId, CancellationToken cancellationToken)
    {
        if (_otaAriChangePublisher is null)
        {
            return;
        }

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
        if (_otaAriChangePublisher is null)
        {
            return;
        }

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

    private static async Task<RateInventoryPagedResult<T>> ToPagedResultAsync<T>(
        IQueryable<T> query,
        RateInventoryListQuery listQuery,
        CancellationToken cancellationToken)
    {
        var page = Math.Max(1, listQuery.Page);
        var size = Math.Clamp(listQuery.Size, 1, 100);
        var total = await query.CountAsync(cancellationToken);
        var items = await query.Skip((page - 1) * size).Take(size).ToListAsync(cancellationToken);
        return new RateInventoryPagedResult<T>
        {
            Items = items,
            TotalCount = total,
            Page = page,
            Size = size,
            PageSize = size
        };
    }

    private static System.Linq.Expressions.Expression<Func<RatePlan, RatePlanDto>> ToRatePlanDtoExpression() =>
        x => new RatePlanDto
        {
            Id = x.Id,
            HotelId = x.HotelId,
            HotelName = x.Hotel.Name,
            RatePlanCode = x.RatePlanCode,
            RatePlanName = x.RatePlanName,
            MealPlanId = x.MealPlanId,
            MealPlanName = x.MealPlan != null ? x.MealPlan.MealPlanName : null,
            CancellationPolicyId = x.CancellationPolicyId,
            CancellationPolicyName = x.CancellationPolicy != null ? x.CancellationPolicy.PolicyName : null,
            NoShowPolicyId = x.NoShowPolicyId,
            NoShowPolicyName = x.NoShowPolicy != null ? x.NoShowPolicy.PolicyName : null,
            Description = x.Description,
            IsRefundable = x.IsRefundable,
            PayAtHotelAllowed = x.PayAtHotelAllowed,
            OnlinePaymentRequired = x.OnlinePaymentRequired,
            MinimumStayNights = x.MinimumStayNights,
            MaximumStayNights = x.MaximumStayNights,
            DisplayOrder = x.DisplayOrder,
            Status = x.Status
        };

    private static System.Linq.Expressions.Expression<Func<RoomRateCalendar, RoomRateCalendarDto>> ToRoomRateDtoExpression() =>
        x => new RoomRateCalendarDto
        {
            Id = x.Id,
            HotelId = x.HotelId,
            HotelName = x.Hotel.Name,
            RoomTypeId = x.RoomTypeId,
            RoomTypeName = x.RoomType.RoomTypeName,
            RatePlanId = x.RatePlanId,
            RatePlanName = x.RatePlan.RatePlanName,
            FromDate = x.RateDate,
            ToDate = x.RateDate,
            BaseRate = x.BaseRate,
            ExtraAdultRate = x.ExtraAdultRate,
            ExtraChildRate = x.ExtraChildRate,
            ExtraBedRate = x.ExtraBedRate,
            MinimumStayNights = x.MinimumStayNights,
            MaximumStayNights = x.MaximumStayNights,
            StopSell = x.StopSell,
            Status = x.Status
        };

    private static System.Linq.Expressions.Expression<Func<RoomInventory, RoomInventoryDto>> ToRoomInventoryDtoExpression() =>
        x => new RoomInventoryDto
        {
            Id = x.Id,
            HotelId = x.HotelId,
            HotelName = x.Hotel.Name,
            RoomTypeId = x.RoomTypeId,
            RoomTypeName = x.RoomType.RoomTypeName,
            InventoryDate = x.InventoryDate,
            TotalRooms = x.TotalRooms,
            BookedRooms = x.BookedRooms,
            BlockedRooms = x.BlockedRooms,
            AvailableRooms = x.AvailableRooms,
            StopSell = x.StopSell,
            Status = x.Status,
            Remarks = x.Remarks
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
    public RateInventoryValidationException(Dictionary<string, string[]> errors, string message) : base(message) =>
        Errors = errors;

    public Dictionary<string, string[]> Errors { get; }

    public static RateInventoryValidationException For(string field, string message) =>
        new(new Dictionary<string, string[]> { [field] = [message] }, message);
}

public sealed class RateInventoryConflictException : RateInventoryValidationException
{
    private RateInventoryConflictException(Dictionary<string, string[]> errors, string message) : base(errors, message) { }

    public static new RateInventoryConflictException For(string field, string message) =>
        new(new Dictionary<string, string[]> { [field] = [message] }, message);
}
