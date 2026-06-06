using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.API.Tests.TestSupport;

public sealed class InMemoryBillingPromotionsRepository : IBillingPromotionsRepository
{
    private readonly TestDataStore _store;

    public InMemoryBillingPromotionsRepository(TestDataStore store) => _store = store;

    public Task<IReadOnlyList<Hotel>> ListHotelsAsync(BillingPromotionsAccessScope accessScope, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Hotel>>(AccessibleHotels(accessScope).OrderBy(row => row.Name).ToList());

    public Task<IReadOnlyList<BillingPromotionsLookupRow>> ListRoomTypesAsync(BillingPromotionsAccessScope accessScope, CancellationToken cancellationToken = default)
    {
        var hotelIds = AccessibleHotels(accessScope).Select(row => row.HotelId).ToHashSet();
        IReadOnlyList<BillingPromotionsLookupRow> rows = _store.RoomTypes
            .Where(row => !row.IsDeleted && hotelIds.Contains(row.HotelId))
            .OrderBy(row => row.RoomTypeName)
            .Select(row => new BillingPromotionsLookupRow
            {
                Id = row.RoomTypeId,
                HotelId = row.HotelId,
                Code = row.RoomTypeCode,
                Name = row.RoomTypeName,
                Status = row.Status
            })
            .ToList();
        return Task.FromResult(rows);
    }

    public Task<IReadOnlyList<BillingPromotionsLookupRow>> ListRatePlansAsync(BillingPromotionsAccessScope accessScope, CancellationToken cancellationToken = default)
    {
        var hotelIds = AccessibleHotels(accessScope).Select(row => row.HotelId).ToHashSet();
        IReadOnlyList<BillingPromotionsLookupRow> rows = _store.RatePlans
            .Where(row => !row.IsDeleted && hotelIds.Contains(row.HotelId))
            .OrderBy(row => row.RatePlanName)
            .Select(row => new BillingPromotionsLookupRow
            {
                Id = row.Id,
                HotelId = row.HotelId,
                Code = row.RatePlanCode,
                Name = row.RatePlanName,
                Status = row.Status
            })
            .ToList();
        return Task.FromResult(rows);
    }

    public Task<bool> HotelExistsAsync(Guid hotelId, BillingPromotionsAccessScope accessScope, CancellationToken cancellationToken = default) =>
        Task.FromResult(AccessibleHotels(accessScope).Any(row => row.HotelId == hotelId));

    public Task<BillingPromotionsRepositoryPagedResult<PaymentMethod>> ListPaymentMethodsAsync(BillingPromotionsPaymentMethodListQuery query, CancellationToken cancellationToken = default)
    {
        var rows = _store.PaymentMethods
            .Where(row => !row.IsDeleted)
            .Where(row => string.IsNullOrWhiteSpace(query.Status) || Same(row.Status, query.Status))
            .Where(row => MatchesSearch(query.Search, row.PaymentMethodCode, row.PaymentMethodName))
            .ToList();

        rows = SortPaymentMethods(rows, query.Sort);
        return Task.FromResult(Paged(rows, query.Page, query.Size));
    }

    public Task<PaymentMethod?> GetPaymentMethodAsync(int id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.PaymentMethods.FirstOrDefault(row => row.Id == id && !row.IsDeleted));

    public Task<bool> PaymentMethodCodeExistsAsync(string paymentMethodCode, int? excludeId = null, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.PaymentMethods.Any(row => !row.IsDeleted && Same(row.PaymentMethodCode, paymentMethodCode) && row.Id != excludeId));

    public Task<int> CreatePaymentMethodAsync(PaymentMethod paymentMethod, CancellationToken cancellationToken = default)
    {
        paymentMethod.Id = NextInt(_store.PaymentMethods.Select(row => row.Id));
        paymentMethod.CreatedOnUtc = paymentMethod.CreatedOnUtc == default ? DateTime.UtcNow : paymentMethod.CreatedOnUtc;
        _store.PaymentMethods.Add(paymentMethod);
        return Task.FromResult(paymentMethod.Id);
    }

    public Task<bool> UpdatePaymentMethodAsync(PaymentMethod paymentMethod, CancellationToken cancellationToken = default)
    {
        var row = _store.PaymentMethods.FirstOrDefault(item => item.Id == paymentMethod.Id && !item.IsDeleted);
        if (row is null) return Task.FromResult(false);
        row.PaymentMethodCode = paymentMethod.PaymentMethodCode;
        row.PaymentMethodName = paymentMethod.PaymentMethodName;
        row.RequiresReferenceNumber = paymentMethod.RequiresReferenceNumber;
        row.IsOnline = paymentMethod.IsOnline;
        row.DisplayOrder = paymentMethod.DisplayOrder;
        row.Status = paymentMethod.Status;
        return Task.FromResult(true);
    }

    public Task<bool> SoftDeletePaymentMethodAsync(int id, CancellationToken cancellationToken = default)
    {
        var row = _store.PaymentMethods.FirstOrDefault(item => item.Id == id && !item.IsDeleted);
        if (row is null) return Task.FromResult(false);
        row.IsDeleted = true;
        row.Status = "Inactive";
        return Task.FromResult(true);
    }

    public Task<BillingPromotionsRepositoryPagedResult<PromoCodeRepositoryRow>> ListPromoCodesAsync(BillingPromotionsPromoCodeListQuery query, CancellationToken cancellationToken = default)
    {
        var hotelIds = AccessibleHotels(query.AccessScope).Select(row => row.HotelId).ToHashSet();
        var rows = _store.PromoCodes
            .Where(row => hotelIds.Contains(row.HotelId) && !row.IsDeleted)
            .Where(row => !query.HotelId.HasValue || row.HotelId == query.HotelId.Value)
            .Where(row => string.IsNullOrWhiteSpace(query.DiscountType) || Same(row.DiscountType, query.DiscountType))
            .Where(row => string.IsNullOrWhiteSpace(query.Status) || Same(row.Status, query.Status))
            .Where(row => MatchesSearch(query.Search, row.Code, row.PromoName, row.Description))
            .Select(ToPromoRow)
            .ToList();

        rows = SortPromoCodes(rows, query.Sort);
        return Task.FromResult(Paged(rows, query.Page, query.Size));
    }

    public Task<PromoCodeRepositoryRow?> GetPromoCodeAsync(Guid id, BillingPromotionsAccessScope accessScope, CancellationToken cancellationToken = default)
    {
        var hotelIds = AccessibleHotels(accessScope).Select(row => row.HotelId).ToHashSet();
        var row = _store.PromoCodes.FirstOrDefault(item => item.Id == id && hotelIds.Contains(item.HotelId) && !item.IsDeleted);
        return Task.FromResult(row is null ? null : ToPromoRow(row));
    }

    public Task<bool> PromoCodeExistsAsync(Guid hotelId, string code, Guid? excludeId = null, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.PromoCodes.Any(row =>
            row.HotelId == hotelId &&
            !row.IsDeleted &&
            Same(row.Code, code) &&
            row.Id != excludeId));

    public Task<int> CountValidRoomTypesAsync(Guid hotelId, IReadOnlyCollection<Guid> roomTypeIds, BillingPromotionsAccessScope accessScope, CancellationToken cancellationToken = default)
    {
        if (!AccessibleHotels(accessScope).Any(row => row.HotelId == hotelId))
        {
            return Task.FromResult(0);
        }

        var ids = roomTypeIds.ToHashSet();
        var count = _store.RoomTypes.Count(row => row.HotelId == hotelId && ids.Contains(row.RoomTypeId) && !row.IsDeleted);
        return Task.FromResult(count);
    }

    public Task<int> CountValidRatePlansAsync(Guid hotelId, IReadOnlyCollection<Guid> ratePlanIds, BillingPromotionsAccessScope accessScope, CancellationToken cancellationToken = default)
    {
        if (!AccessibleHotels(accessScope).Any(row => row.HotelId == hotelId))
        {
            return Task.FromResult(0);
        }

        var ids = ratePlanIds.ToHashSet();
        var count = _store.RatePlans.Count(row => row.HotelId == hotelId && ids.Contains(row.Id) && !row.IsDeleted);
        return Task.FromResult(count);
    }

    public Task CreatePromoCodeAsync(PromoCode promoCode, CancellationToken cancellationToken = default)
    {
        promoCode.CreatedOnUtc = promoCode.CreatedOnUtc == default ? DateTime.UtcNow : promoCode.CreatedOnUtc;
        _store.PromoCodes.Add(promoCode);
        ReplacePromoAssignments(promoCode);
        return Task.CompletedTask;
    }

    public Task<bool> UpdatePromoCodeAsync(PromoCode promoCode, CancellationToken cancellationToken = default)
    {
        var row = _store.PromoCodes.FirstOrDefault(item => item.Id == promoCode.Id && !item.IsDeleted);
        if (row is null) return Task.FromResult(false);
        row.HotelId = promoCode.HotelId;
        row.Code = promoCode.Code;
        row.PromoName = promoCode.PromoName;
        row.Description = promoCode.Description;
        row.DiscountType = promoCode.DiscountType;
        row.DiscountValue = promoCode.DiscountValue;
        row.MinimumBookingAmount = promoCode.MinimumBookingAmount;
        row.MaximumDiscountAmount = promoCode.MaximumDiscountAmount;
        row.ValidFrom = promoCode.ValidFrom;
        row.ValidTo = promoCode.ValidTo;
        row.UsageLimit = promoCode.UsageLimit;
        row.PerCustomerLimit = promoCode.PerCustomerLimit;
        row.UsedCount = promoCode.UsedCount;
        row.IsPublic = promoCode.IsPublic;
        row.Status = promoCode.Status;
        row.ModifiedBy = promoCode.ModifiedBy;
        row.ModifiedOnUtc = promoCode.ModifiedOnUtc ?? DateTime.UtcNow;
        row.RowVersion = promoCode.RowVersion;
        ReplacePromoAssignments(promoCode);
        return Task.FromResult(true);
    }

    public Task<bool> SoftDeletePromoCodeAsync(Guid id, DateTime modifiedOnUtc, BillingPromotionsAccessScope accessScope, CancellationToken cancellationToken = default)
    {
        var hotelIds = AccessibleHotels(accessScope).Select(row => row.HotelId).ToHashSet();
        var row = _store.PromoCodes.FirstOrDefault(item => item.Id == id && hotelIds.Contains(item.HotelId) && !item.IsDeleted);
        if (row is null) return Task.FromResult(false);
        row.IsDeleted = true;
        row.Status = "Inactive";
        row.ModifiedOnUtc = modifiedOnUtc;
        return Task.FromResult(true);
    }

    private IEnumerable<Hotel> AccessibleHotels(BillingPromotionsAccessScope accessScope)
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

    private PromoCodeRepositoryRow ToPromoRow(PromoCode row)
    {
        var hotel = _store.Hotels.FirstOrDefault(item => item.HotelId == row.HotelId);
        return new PromoCodeRepositoryRow
        {
            Id = row.Id,
            HotelId = row.HotelId,
            HotelName = hotel?.Name ?? string.Empty,
            Code = row.Code ?? string.Empty,
            PromoName = row.PromoName ?? string.Empty,
            Description = row.Description,
            DiscountType = row.DiscountType ?? "Percentage",
            DiscountValue = row.DiscountValue,
            MinimumBookingAmount = row.MinimumBookingAmount,
            MaximumDiscountAmount = row.MaximumDiscountAmount,
            ValidFrom = row.ValidFrom,
            ValidTo = row.ValidTo,
            UsageLimit = row.UsageLimit,
            PerCustomerLimit = row.PerCustomerLimit,
            UsedCount = row.UsedCount,
            IsPublic = row.IsPublic,
            Status = row.Status ?? "Active",
            CreatedBy = row.CreatedBy,
            CreatedOnUtc = row.CreatedOnUtc,
            ModifiedBy = row.ModifiedBy,
            ModifiedOnUtc = row.ModifiedOnUtc,
            IsDeleted = row.IsDeleted,
            RowVersion = row.RowVersion,
            ApplicableRoomTypeIds = PromoRoomTypeIds(row).ToList(),
            ApplicableRatePlanIds = PromoRatePlanIds(row).ToList()
        };
    }

    private IEnumerable<Guid> PromoRoomTypeIds(PromoCode row)
    {
        var fromStore = _store.PromoCodeRoomTypes
            .Where(item => item.PromoCodeId == row.Id)
            .Select(item => item.RoomTypeId);
        var fromEntity = row.RoomTypes.Select(item => item.RoomTypeId);
        return fromStore.Concat(fromEntity).Distinct();
    }

    private IEnumerable<Guid> PromoRatePlanIds(PromoCode row)
    {
        var fromStore = _store.PromoCodeRatePlans
            .Where(item => item.PromoCodeId == row.Id)
            .Select(item => item.RatePlanId);
        var fromEntity = row.RatePlans.Select(item => item.RatePlanId);
        return fromStore.Concat(fromEntity).Distinct();
    }

    private void ReplacePromoAssignments(PromoCode promoCode)
    {
        _store.PromoCodeRoomTypes.RemoveAll(row => row.PromoCodeId == promoCode.Id);
        _store.PromoCodeRatePlans.RemoveAll(row => row.PromoCodeId == promoCode.Id);
        _store.PromoCodeRoomTypes.AddRange(promoCode.RoomTypes.Select(row => new PromoCodeRoomType
        {
            PromoCodeId = promoCode.Id,
            HotelId = promoCode.HotelId,
            RoomTypeId = row.RoomTypeId
        }));
        _store.PromoCodeRatePlans.AddRange(promoCode.RatePlans.Select(row => new PromoCodeRatePlan
        {
            PromoCodeId = promoCode.Id,
            HotelId = promoCode.HotelId,
            RatePlanId = row.RatePlanId
        }));
    }

    private static List<PaymentMethod> SortPaymentMethods(List<PaymentMethod> rows, string? sort) =>
        (sort?.Trim().ToLowerInvariant()) switch
        {
            "name_desc" => rows.OrderByDescending(row => row.PaymentMethodName).ToList(),
            "code" => rows.OrderBy(row => row.PaymentMethodCode).ToList(),
            "code_desc" => rows.OrderByDescending(row => row.PaymentMethodCode).ToList(),
            _ => rows.OrderBy(row => row.DisplayOrder).ThenBy(row => row.PaymentMethodName).ToList()
        };

    private static List<PromoCodeRepositoryRow> SortPromoCodes(List<PromoCodeRepositoryRow> rows, string? sort) =>
        (sort?.Trim().ToLowerInvariant()) switch
        {
            "name_desc" => rows.OrderByDescending(row => row.PromoName).ToList(),
            "code" => rows.OrderBy(row => row.Code).ToList(),
            "code_desc" => rows.OrderByDescending(row => row.Code).ToList(),
            _ => rows.OrderBy(row => row.PromoName).ThenBy(row => row.Code).ToList()
        };

    private static BillingPromotionsRepositoryPagedResult<T> Paged<T>(IReadOnlyList<T> rows, int page, int size)
    {
        var pageSize = Math.Clamp(size <= 0 ? 20 : size, 1, 100);
        var pageNumber = Math.Max(1, page);
        return new(rows.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToList(), rows.Count);
    }

    private static int NextInt(IEnumerable<int> values) =>
        values.DefaultIfEmpty(0).Max() + 1;

    private static bool MatchesSearch(string? search, params string?[] values)
    {
        if (string.IsNullOrWhiteSpace(search)) return true;
        var term = search.Trim();
        return values.Any(value => value?.Contains(term, StringComparison.OrdinalIgnoreCase) == true);
    }

    private static bool Same(string? left, string? right) =>
        string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
}
