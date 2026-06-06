using AtithiSuite.Core.Entities;

namespace AtithiSuite.Core.Interfaces;

public interface IRateInventoryRepository
{
    Task<RateInventoryRepositoryPagedResult<MealPlan>> ListMealPlansAsync(RateInventorySimpleListQuery query, CancellationToken cancellationToken = default);
    Task<MealPlan?> GetMealPlanAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> MealPlanCodeExistsAsync(string code, int? excludeId = null, CancellationToken cancellationToken = default);
    Task<int> CreateMealPlanAsync(MealPlan mealPlan, CancellationToken cancellationToken = default);
    Task<bool> UpdateMealPlanAsync(MealPlan mealPlan, CancellationToken cancellationToken = default);
    Task<bool> SoftDeleteMealPlanAsync(int id, CancellationToken cancellationToken = default);

    Task<RateInventoryRepositoryPagedResult<CancellationPolicy>> ListCancellationPoliciesAsync(RateInventoryCancellationPolicyListQuery query, CancellationToken cancellationToken = default);
    Task<CancellationPolicy?> GetCancellationPolicyAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> CancellationPolicyCodeExistsAsync(string code, int? excludeId = null, CancellationToken cancellationToken = default);
    Task<int> CreateCancellationPolicyAsync(CancellationPolicy policy, CancellationToken cancellationToken = default);
    Task<bool> UpdateCancellationPolicyAsync(CancellationPolicy policy, CancellationToken cancellationToken = default);
    Task<bool> DeactivateCancellationPolicyAsync(int id, CancellationToken cancellationToken = default);

    Task<RateInventoryRepositoryPagedResult<TaxProfile>> ListTaxProfilesAsync(RateInventorySimpleListQuery query, CancellationToken cancellationToken = default);
    Task<TaxProfile?> GetTaxProfileAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> TaxProfileCodeExistsAsync(string code, int? excludeId = null, CancellationToken cancellationToken = default);
    Task<int> CreateTaxProfileAsync(TaxProfile taxProfile, CancellationToken cancellationToken = default);
    Task<bool> UpdateTaxProfileAsync(TaxProfile taxProfile, CancellationToken cancellationToken = default);
    Task<bool> DeactivateTaxProfileAsync(int id, CancellationToken cancellationToken = default);

    Task<RateInventoryRepositoryPagedResult<RatePlanRepositoryRow>> ListRatePlansAsync(RateInventoryRatePlanListQuery query, CancellationToken cancellationToken = default);
    Task<RatePlanRepositoryRow?> GetRatePlanAsync(Guid id, RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default);
    Task<bool> RatePlanCodeExistsAsync(Guid hotelId, string code, Guid? excludeId = null, CancellationToken cancellationToken = default);
    Task CreateRatePlanAsync(RatePlan ratePlan, CancellationToken cancellationToken = default);
    Task<bool> UpdateRatePlanAsync(RatePlan ratePlan, CancellationToken cancellationToken = default);
    Task<bool> SoftDeleteRatePlanAsync(Guid id, DateTime modifiedOnUtc, RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default);

    Task<RateInventoryRepositoryPagedResult<RoomRateCalendarRepositoryRow>> ListRoomRateCalendarsAsync(RateInventoryCalendarListQuery query, CancellationToken cancellationToken = default);
    Task<RoomRateCalendarRepositoryRow?> GetRoomRateCalendarAsync(Guid id, RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default);
    Task<RoomRateCalendar?> GetRoomRateCalendarByKeyAsync(Guid hotelId, Guid roomTypeId, Guid ratePlanId, DateOnly rateDate, CancellationToken cancellationToken = default);
    Task CreateRoomRateCalendarAsync(RoomRateCalendar row, CancellationToken cancellationToken = default);
    Task<bool> UpdateRoomRateCalendarAsync(RoomRateCalendar row, CancellationToken cancellationToken = default);
    Task<bool> DeleteRoomRateCalendarAsync(Guid id, RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RoomRateCalendarRepositoryRow>> ListRoomRateCalendarsByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default);

    Task<RateInventoryRepositoryPagedResult<RoomInventoryRepositoryRow>> ListRoomInventoriesAsync(RateInventoryInventoryListQuery query, CancellationToken cancellationToken = default);
    Task<RoomInventoryRepositoryRow?> GetRoomInventoryAsync(Guid id, RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default);
    Task<RoomInventory?> GetRoomInventoryByKeyAsync(Guid hotelId, Guid roomTypeId, DateOnly inventoryDate, CancellationToken cancellationToken = default);
    Task CreateRoomInventoryAsync(RoomInventory row, CancellationToken cancellationToken = default);
    Task<bool> UpdateRoomInventoryAsync(RoomInventory row, CancellationToken cancellationToken = default);
    Task<bool> DeleteRoomInventoryAsync(Guid id, RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RoomInventoryRepositoryRow>> ListRoomInventoriesByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RateInventoryLookupRow>> ListHotelsAsync(RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RateInventoryLookupRow>> ListRoomTypesAsync(Guid? hotelId, RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RateInventoryRoomTypeBedTypeRow>> ListRoomTypeBedTypesAsync(IReadOnlyCollection<Guid> roomTypeIds, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RateInventoryLookupRow>> ListRatePlanLookupsAsync(Guid? hotelId, RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RateInventoryLookupRow>> ListMealPlanLookupsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RateInventoryLookupRow>> ListCancellationPolicyLookupsAsync(string? policyType, CancellationToken cancellationToken = default);

    Task<bool> HotelExistsAsync(Guid hotelId, RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default);
    Task<bool> RoomTypeExistsAsync(Guid hotelId, Guid roomTypeId, RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default);
    Task<bool> RatePlanExistsAsync(Guid hotelId, Guid ratePlanId, RateInventoryAccessScope accessScope, CancellationToken cancellationToken = default);
    Task<bool> MealPlanExistsAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> CancellationPolicyExistsAsync(int id, CancellationToken cancellationToken = default);
}

public sealed record RateInventoryAccessScope(Guid? CurrentUserId, bool CanViewAll, IReadOnlyCollection<Guid>? HotelAccessIds);
public sealed record RateInventoryRepositoryPagedResult<T>(IReadOnlyList<T> Items, int TotalCount);
public sealed record RateInventorySimpleListQuery(string? Search, string? Status, int Page, int Size);
public sealed record RateInventoryCancellationPolicyListQuery(string? Search, string? Status, string? PolicyType, int Page, int Size);

public sealed record RateInventoryRatePlanListQuery(
    Guid? HotelId,
    string? Search,
    string? Status,
    int Page,
    int Size,
    RateInventoryAccessScope AccessScope);

public sealed record RateInventoryCalendarListQuery(
    Guid? HotelId,
    Guid? RoomTypeId,
    Guid? RatePlanId,
    DateOnly? FromDate,
    DateOnly? ToDate,
    bool? StopSell,
    string? Status,
    int Page,
    int Size,
    RateInventoryAccessScope AccessScope);

public sealed record RateInventoryInventoryListQuery(
    Guid? HotelId,
    Guid? RoomTypeId,
    DateOnly? FromDate,
    DateOnly? ToDate,
    bool? StopSell,
    string? Status,
    int Page,
    int Size,
    RateInventoryAccessScope AccessScope);

public sealed class RateInventoryLookupRow
{
    public Guid? GuidId { get; set; }
    public int? IntId { get; set; }
    public Guid? ParentId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Status { get; set; } = "Active";
}

public sealed class RateInventoryRoomTypeBedTypeRow
{
    public Guid RoomTypeId { get; set; }
    public long BedTypeId { get; set; }
    public string BedTypeName { get; set; } = string.Empty;
    public int DisplayOrder { get; set; }
}

public sealed class RatePlanRepositoryRow
{
    public Guid Id { get; set; }
    public Guid HotelId { get; set; }
    public string HotelName { get; set; } = string.Empty;
    public string RatePlanCode { get; set; } = string.Empty;
    public string RatePlanName { get; set; } = string.Empty;
    public int? MealPlanId { get; set; }
    public string? MealPlanName { get; set; }
    public int? CancellationPolicyId { get; set; }
    public string? CancellationPolicyName { get; set; }
    public int? NoShowPolicyId { get; set; }
    public string? NoShowPolicyName { get; set; }
    public string? Description { get; set; }
    public bool IsRefundable { get; set; }
    public bool PayAtHotelAllowed { get; set; }
    public bool OnlinePaymentRequired { get; set; }
    public int? MinimumStayNights { get; set; }
    public int? MaximumStayNights { get; set; }
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
    public Guid? CreatedBy { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public Guid? ModifiedBy { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }
    public bool IsDeleted { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}

public sealed class RoomRateCalendarRepositoryRow
{
    public Guid Id { get; set; }
    public Guid HotelId { get; set; }
    public string HotelName { get; set; } = string.Empty;
    public Guid RoomTypeId { get; set; }
    public string RoomTypeName { get; set; } = string.Empty;
    public Guid RatePlanId { get; set; }
    public string RatePlanName { get; set; } = string.Empty;
    public DateOnly RateDate { get; set; }
    public decimal BaseRate { get; set; }
    public decimal ExtraAdultRate { get; set; }
    public decimal ExtraChildRate { get; set; }
    public decimal ExtraBedRate { get; set; }
    public int? MinimumStayNights { get; set; }
    public int? MaximumStayNights { get; set; }
    public bool StopSell { get; set; }
    public int? TaxProfileId { get; set; }
    public string Status { get; set; } = "Active";
    public Guid? CreatedBy { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public Guid? ModifiedBy { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}

public sealed class RoomInventoryRepositoryRow
{
    public Guid Id { get; set; }
    public Guid HotelId { get; set; }
    public string HotelName { get; set; } = string.Empty;
    public Guid RoomTypeId { get; set; }
    public string RoomTypeName { get; set; } = string.Empty;
    public DateOnly InventoryDate { get; set; }
    public int TotalRooms { get; set; }
    public int BookedRooms { get; set; }
    public int BlockedRooms { get; set; }
    public int AvailableRooms { get; set; }
    public bool StopSell { get; set; }
    public string Status { get; set; } = "Active";
    public string? Remarks { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public Guid? ModifiedBy { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}
