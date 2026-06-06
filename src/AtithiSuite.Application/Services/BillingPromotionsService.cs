using System.Globalization;
using AtithiSuite.Application.DTOs.BillingPromotions;
using AtithiSuite.Application.Services.Localization;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Services;

public interface IBillingPromotionsService
{
    Task<BillingPromotionsLookupsDto> GetLookupsAsync(
        Guid? currentUserId = null,
        bool canViewAll = true,
        IReadOnlyCollection<Guid>? hotelAccessIds = null,
        CancellationToken cancellationToken = default);
    Task<BillingPromotionsPagedResult<PaymentMethodMasterDto>> GetPaymentMethodsAsync(BillingPromotionsListQuery query, CancellationToken cancellationToken = default);
    Task<PaymentMethodMasterDto> CreatePaymentMethodAsync(UpsertPaymentMethodRequest request, CancellationToken cancellationToken = default);
    Task<bool> UpdatePaymentMethodAsync(int id, UpsertPaymentMethodRequest request, CancellationToken cancellationToken = default);
    Task<bool> DeletePaymentMethodAsync(int id, CancellationToken cancellationToken = default);
    Task<BillingPromotionsPagedResult<PromoCodeMasterDto>> GetPromoCodesAsync(
        BillingPromotionsListQuery query,
        Guid? currentUserId = null,
        bool canViewAll = true,
        IReadOnlyCollection<Guid>? hotelAccessIds = null,
        CancellationToken cancellationToken = default);
    Task<PromoCodeMasterDto> CreatePromoCodeAsync(
        UpsertPromoCodeRequest request,
        Guid? currentUserId = null,
        bool canViewAll = true,
        IReadOnlyCollection<Guid>? hotelAccessIds = null,
        CancellationToken cancellationToken = default);
    Task<bool> UpdatePromoCodeAsync(
        Guid id,
        UpsertPromoCodeRequest request,
        Guid? currentUserId = null,
        bool canViewAll = true,
        IReadOnlyCollection<Guid>? hotelAccessIds = null,
        CancellationToken cancellationToken = default);
    Task<bool> DeletePromoCodeAsync(
        Guid id,
        Guid? currentUserId = null,
        bool canViewAll = true,
        IReadOnlyCollection<Guid>? hotelAccessIds = null,
        CancellationToken cancellationToken = default);
}

public sealed class BillingPromotionsService : IBillingPromotionsService
{
    private static readonly string[] DiscountTypes = ["Percentage", "FixedAmount", "FreeNight", "PackageDiscount"];
    private static readonly string[] Statuses = ["Active", "Inactive", "Expired"];

    private readonly IBillingPromotionsRepository _repo;
    private readonly IMasterDataTranslationService _translations;

    public BillingPromotionsService(IBillingPromotionsRepository repo, IMasterDataTranslationService translations)
    {
        _repo = repo;
        _translations = translations;
    }

    public async Task<BillingPromotionsLookupsDto> GetLookupsAsync(
        Guid? currentUserId = null,
        bool canViewAll = true,
        IReadOnlyCollection<Guid>? hotelAccessIds = null,
        CancellationToken cancellationToken = default)
    {
        var accessScope = AccessScope(currentUserId, canViewAll, hotelAccessIds);
        var hotels = (await _repo.ListHotelsAsync(accessScope, cancellationToken))
                .Select(x => new BillingPromotionsLookupDto
                {
                    Id = x.HotelId.ToString(),
                    Code = x.HotelCode,
                    Name = x.Name,
                    Status = x.Status
                })
                .ToList();
        var roomTypes = (await _repo.ListRoomTypesAsync(accessScope, cancellationToken))
                .Select(x => new BillingPromotionsLookupDto
                {
                    Id = x.Id.ToString(),
                    Code = x.Code,
                    Name = x.Name,
                    Status = x.Status,
                    ParentId = x.HotelId.ToString()
                })
                .ToList();
        var ratePlans = (await _repo.ListRatePlansAsync(accessScope, cancellationToken))
                .Select(x => new BillingPromotionsLookupDto
                {
                    Id = x.Id.ToString(),
                    Code = x.Code,
                    Name = x.Name,
                    Status = x.Status,
                    ParentId = x.HotelId.ToString()
                })
                .ToList();

        await LocalizeLookupNamesAsync(hotels, "Hotels", "DisplayName", cancellationToken);
        await LocalizeLookupNamesAsync(roomTypes, "RoomTypes", "RoomTypeName", cancellationToken);
        await LocalizeLookupNamesAsync(ratePlans, "RatePlans", "RatePlanName", cancellationToken);

        return new()
        {
            Hotels = hotels,
            RoomTypes = roomTypes,
            RatePlans = ratePlans,
            DiscountTypes = DiscountTypes,
            Statuses = Statuses
        };
    }

    private static BillingPromotionsAccessScope AccessScope(
        Guid? currentUserId,
        bool canViewAll,
        IReadOnlyCollection<Guid>? hotelAccessIds) =>
        new(currentUserId, canViewAll, hotelAccessIds);

    public async Task<BillingPromotionsPagedResult<PaymentMethodMasterDto>> GetPaymentMethodsAsync(
        BillingPromotionsListQuery query,
        CancellationToken cancellationToken = default)
    {
        string? status = null;
        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            status = NormalizeStatus(query.Status, allowExpired: false);
        }

        var (page, size) = PageAndSize(query);
        var result = await _repo.ListPaymentMethodsAsync(
            new BillingPromotionsPaymentMethodListQuery(
                TrimToNull(query.Search),
                status,
                TrimToNull(query.Sort),
                page,
                size),
            cancellationToken);
        var items = result.Items.Select(ToDto).ToList();
        await LocalizePaymentMethodsAsync(items, cancellationToken);
        return ToPagedResult(items, result.TotalCount, page, size);
    }

    public async Task<PaymentMethodMasterDto> CreatePaymentMethodAsync(UpsertPaymentMethodRequest request, CancellationToken cancellationToken = default)
    {
        ValidateRequired(request.PaymentMethodCode, "Payment method code is required.");
        ValidateRequired(request.PaymentMethodName, "Payment method name is required.");

        var code = NormalizeCode(request.PaymentMethodCode!);
        if (await _repo.PaymentMethodCodeExistsAsync(code, cancellationToken: cancellationToken))
        {
            throw BillingPromotionsConflictException.For("paymentMethodCode", $"Payment method code '{code}' already exists.");
        }

        var row = new PaymentMethod
        {
            PaymentMethodCode = code,
            PaymentMethodName = request.PaymentMethodName!.Trim(),
            RequiresReferenceNumber = request.RequiresReferenceNumber,
            IsOnline = request.IsOnline,
            DisplayOrder = Math.Max(0, request.DisplayOrder),
            Status = NormalizeStatus(request.Status, allowExpired: false),
            CreatedOnUtc = DateTime.UtcNow
        };

        row.Id = await _repo.CreatePaymentMethodAsync(row, cancellationToken);
        return ToDto(row);
    }

    public async Task<bool> UpdatePaymentMethodAsync(int id, UpsertPaymentMethodRequest request, CancellationToken cancellationToken = default)
    {
        var row = await _repo.GetPaymentMethodAsync(id, cancellationToken);
        if (row is null) return false;

        ValidateRequired(request.PaymentMethodCode, "Payment method code is required.");
        ValidateRequired(request.PaymentMethodName, "Payment method name is required.");

        var code = NormalizeCode(request.PaymentMethodCode!);
        if (await _repo.PaymentMethodCodeExistsAsync(code, id, cancellationToken))
        {
            throw BillingPromotionsConflictException.For("paymentMethodCode", $"Payment method code '{code}' already exists.");
        }

        row.PaymentMethodCode = code;
        row.PaymentMethodName = request.PaymentMethodName!.Trim();
        row.RequiresReferenceNumber = request.RequiresReferenceNumber;
        row.IsOnline = request.IsOnline;
        row.DisplayOrder = Math.Max(0, request.DisplayOrder);
        row.Status = NormalizeStatus(request.Status, allowExpired: false);
        return await _repo.UpdatePaymentMethodAsync(row, cancellationToken);
    }

    public async Task<bool> DeletePaymentMethodAsync(int id, CancellationToken cancellationToken = default)
    {
        var row = await _repo.GetPaymentMethodAsync(id, cancellationToken);
        if (row is null) return false;

        return await _repo.SoftDeletePaymentMethodAsync(id, cancellationToken);
    }

    public async Task<BillingPromotionsPagedResult<PromoCodeMasterDto>> GetPromoCodesAsync(
        BillingPromotionsListQuery query,
        Guid? currentUserId = null,
        bool canViewAll = true,
        IReadOnlyCollection<Guid>? hotelAccessIds = null,
        CancellationToken cancellationToken = default)
    {
        Guid? hotelId = null;
        if (query.HotelId is { } requestedHotelId && requestedHotelId != Guid.Empty)
        {
            hotelId = requestedHotelId;
        }

        string? discountType = null;
        if (!string.IsNullOrWhiteSpace(query.DiscountType))
        {
            discountType = NormalizeDiscountType(query.DiscountType);
        }

        string? status = null;
        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            status = NormalizeStatus(query.Status, allowExpired: true);
        }

        var (page, size) = PageAndSize(query);
        var result = await _repo.ListPromoCodesAsync(
            new BillingPromotionsPromoCodeListQuery(
                hotelId,
                TrimToNull(query.Search),
                discountType,
                status,
                TrimToNull(query.Sort),
                page,
                size,
                AccessScope(currentUserId, canViewAll, hotelAccessIds)),
            cancellationToken);
        var items = result.Items.Select(ToDto).ToList();
        await LocalizePromoCodesAsync(items, cancellationToken);
        return ToPagedResult(items, result.TotalCount, page, size);
    }

    public async Task<PromoCodeMasterDto> CreatePromoCodeAsync(
        UpsertPromoCodeRequest request,
        Guid? currentUserId = null,
        bool canViewAll = true,
        IReadOnlyCollection<Guid>? hotelAccessIds = null,
        CancellationToken cancellationToken = default)
    {
        await ValidatePromoCodeRequestAsync(request, null, currentUserId, canViewAll, hotelAccessIds, cancellationToken);

        var row = new PromoCode
        {
            Id = Guid.NewGuid(),
            HotelId = request.HotelId,
            Code = NormalizeCode(request.PromoCode!),
            PromoName = request.PromoName!.Trim(),
            Description = TrimToNull(request.Description),
            DiscountType = NormalizeDiscountType(request.DiscountType),
            DiscountValue = request.DiscountValue,
            MinimumBookingAmount = request.MinimumBookingAmount,
            MaximumDiscountAmount = request.MaximumDiscountAmount,
            ValidFrom = request.ValidFrom,
            ValidTo = request.ValidTo,
            UsageLimit = request.UsageLimit,
            PerCustomerLimit = request.PerCustomerLimit,
            Status = NormalizeStatus(request.Status, allowExpired: true),
            CreatedOnUtc = DateTime.UtcNow
        };

        ApplyPromoAssignments(row, request);
        await _repo.CreatePromoCodeAsync(row, cancellationToken);

        var saved = await _repo.GetPromoCodeAsync(row.Id, AccessScope(currentUserId, canViewAll, hotelAccessIds), cancellationToken)
            ?? throw BillingPromotionsValidationException.For("promoCode", "Promo code could not be loaded after save.");
        return ToDto(saved);
    }

    public async Task<bool> UpdatePromoCodeAsync(
        Guid id,
        UpsertPromoCodeRequest request,
        Guid? currentUserId = null,
        bool canViewAll = true,
        IReadOnlyCollection<Guid>? hotelAccessIds = null,
        CancellationToken cancellationToken = default)
    {
        var accessScope = AccessScope(currentUserId, canViewAll, hotelAccessIds);
        var existing = await _repo.GetPromoCodeAsync(id, accessScope, cancellationToken);
        var row = existing is null ? null : ToEntity(existing);

        if (row is null) return false;

        if (request.HotelId != row.HotelId)
        {
            throw BillingPromotionsValidationException.For("hotelId", "Hotel cannot be changed for an existing promo code.");
        }

        await ValidatePromoCodeRequestAsync(request, id, currentUserId, canViewAll, hotelAccessIds, cancellationToken);
        row.HotelId = request.HotelId;
        row.Code = NormalizeCode(request.PromoCode!);
        row.PromoName = request.PromoName!.Trim();
        row.Description = TrimToNull(request.Description);
        row.DiscountType = NormalizeDiscountType(request.DiscountType);
        row.DiscountValue = request.DiscountValue;
        row.MinimumBookingAmount = request.MinimumBookingAmount;
        row.MaximumDiscountAmount = request.MaximumDiscountAmount;
        row.ValidFrom = request.ValidFrom;
        row.ValidTo = request.ValidTo;
        row.UsageLimit = request.UsageLimit;
        row.PerCustomerLimit = request.PerCustomerLimit;
        row.Status = NormalizeStatus(request.Status, allowExpired: true);
        row.ModifiedOnUtc = DateTime.UtcNow;

        row.RoomTypes = new List<PromoCodeRoomType>();
        row.RatePlans = new List<PromoCodeRatePlan>();
        ApplyPromoAssignments(row, request);

        return await _repo.UpdatePromoCodeAsync(row, cancellationToken);
    }

    public async Task<bool> DeletePromoCodeAsync(
        Guid id,
        Guid? currentUserId = null,
        bool canViewAll = true,
        IReadOnlyCollection<Guid>? hotelAccessIds = null,
        CancellationToken cancellationToken = default)
    {
        var accessScope = AccessScope(currentUserId, canViewAll, hotelAccessIds);
        var row = await _repo.GetPromoCodeAsync(id, accessScope, cancellationToken);
        if (row is null) return false;

        return await _repo.SoftDeletePromoCodeAsync(id, DateTime.UtcNow, accessScope, cancellationToken);
    }

    private async Task LocalizePaymentMethodsAsync(IEnumerable<PaymentMethodMasterDto> items, CancellationToken cancellationToken)
    {
        var languageCode = CurrentLanguageCode();
        foreach (var item in items)
        {
            item.PaymentMethodName = await _translations.TranslateOrDefaultAsync(
                "PaymentMethods",
                item.Id.ToString(CultureInfo.InvariantCulture),
                "PaymentMethodName",
                item.PaymentMethodName,
                languageCode,
                cancellationToken);
        }
    }

    private async Task LocalizePromoCodesAsync(IEnumerable<PromoCodeMasterDto> items, CancellationToken cancellationToken)
    {
        var languageCode = CurrentLanguageCode();
        foreach (var item in items)
        {
            item.HotelName = await _translations.TranslateOrDefaultAsync("Hotels", item.HotelId.ToString(), "DisplayName", item.HotelName, languageCode, cancellationToken);
            item.PromoName = await _translations.TranslateOrDefaultAsync("PromoCodes", item.Id.ToString(), "PromoName", item.PromoName, languageCode, cancellationToken);
            item.Description = await _translations.TranslateOrDefaultAsync("PromoCodes", item.Id.ToString(), "Description", item.Description, languageCode, cancellationToken);
        }
    }

    private async Task LocalizeLookupNamesAsync(IEnumerable<BillingPromotionsLookupDto> items, string entityType, string fieldName, CancellationToken cancellationToken)
    {
        var languageCode = CurrentLanguageCode();
        foreach (var item in items)
        {
            item.Name = await _translations.TranslateOrDefaultAsync(entityType, item.Id, fieldName, item.Name, languageCode, cancellationToken);
        }
    }

    private static string CurrentLanguageCode() =>
        LocalizationService.NormalizeLanguageCode(CultureInfo.CurrentUICulture.Name);

    private async Task ValidatePromoCodeRequestAsync(
        UpsertPromoCodeRequest request,
        Guid? id,
        Guid? currentUserId,
        bool canViewAll,
        IReadOnlyCollection<Guid>? hotelAccessIds,
        CancellationToken cancellationToken)
    {
        if (request.HotelId == Guid.Empty) throw BillingPromotionsValidationException.For("hotelId", "Hotel is required.");
        ValidateRequired(request.PromoCode, "Promo code is required.");
        ValidateRequired(request.PromoName, "Promo name is required.");

        var discountType = NormalizeDiscountType(request.DiscountType);
        if (request.DiscountValue < 0) throw BillingPromotionsValidationException.For("discountValue", "Discount value cannot be negative.");
        if (discountType == "Percentage" && (request.DiscountValue < 0 || request.DiscountValue > 100))
        {
            throw BillingPromotionsValidationException.For("discountValue", "Percentage discount value must be between 0 and 100.");
        }

        if (request.MaximumDiscountAmount is <= 0)
        {
            throw BillingPromotionsValidationException.For("maximumDiscountAmount", "Maximum discount amount must be greater than 0.");
        }

        if (request.MinimumBookingAmount is < 0) throw BillingPromotionsValidationException.For("minimumBookingAmount", "Minimum booking amount cannot be negative.");
        if (request.UsageLimit is < 0) throw BillingPromotionsValidationException.For("usageLimit", "Usage limit cannot be negative.");
        if (request.PerCustomerLimit is < 0) throw BillingPromotionsValidationException.For("perCustomerLimit", "Per customer limit cannot be negative.");
        if (request.ValidFrom == default) throw BillingPromotionsValidationException.For("validFrom", "Valid from is required.");
        if (request.ValidTo == default) throw BillingPromotionsValidationException.For("validTo", "Valid to is required.");
        if (request.ValidTo < request.ValidFrom) throw BillingPromotionsValidationException.For("validTo", "Valid to must be greater than or equal to valid from.");

        var accessScope = AccessScope(currentUserId, canViewAll, hotelAccessIds);
        var hotelExists = await _repo.HotelExistsAsync(request.HotelId, accessScope, cancellationToken);
        if (!hotelExists) throw BillingPromotionsValidationException.For("hotelId", "Hotel is invalid.");

        var code = NormalizeCode(request.PromoCode!);
        var duplicate = await _repo.PromoCodeExistsAsync(request.HotelId, code, id, cancellationToken);
        if (duplicate)
        {
            throw BillingPromotionsConflictException.For("promoCode", $"Promo code '{code}' already exists for this hotel.");
        }

        await ValidateHotelScopedIdsAsync(request, currentUserId, canViewAll, hotelAccessIds, cancellationToken);
    }

    private async Task ValidateHotelScopedIdsAsync(
        UpsertPromoCodeRequest request,
        Guid? currentUserId,
        bool canViewAll,
        IReadOnlyCollection<Guid>? hotelAccessIds,
        CancellationToken cancellationToken)
    {
        var roomTypeIds = request.ApplicableRoomTypeIds.Distinct().ToArray();
        if (roomTypeIds.Length > 0)
        {
            var validCount = await _repo.CountValidRoomTypesAsync(
                request.HotelId,
                roomTypeIds,
                AccessScope(currentUserId, canViewAll, hotelAccessIds),
                cancellationToken);
            if (validCount != roomTypeIds.Length)
            {
                throw BillingPromotionsValidationException.For("applicableRoomTypeIds", "Applicable room types must belong to the selected hotel.");
            }
        }

        var ratePlanIds = request.ApplicableRatePlanIds.Distinct().ToArray();
        if (ratePlanIds.Length > 0)
        {
            var validCount = await _repo.CountValidRatePlansAsync(
                request.HotelId,
                ratePlanIds,
                AccessScope(currentUserId, canViewAll, hotelAccessIds),
                cancellationToken);
            if (validCount != ratePlanIds.Length)
            {
                throw BillingPromotionsValidationException.For("applicableRatePlanIds", "Applicable rate plans must belong to the selected hotel.");
            }
        }

    }

    private static void ApplyPromoAssignments(PromoCode row, UpsertPromoCodeRequest request)
    {
        foreach (var roomTypeId in request.ApplicableRoomTypeIds.Distinct())
        {
            row.RoomTypes.Add(new PromoCodeRoomType { PromoCodeId = row.Id, HotelId = request.HotelId, RoomTypeId = roomTypeId });
        }

        foreach (var ratePlanId in request.ApplicableRatePlanIds.Distinct())
        {
            row.RatePlans.Add(new PromoCodeRatePlan { PromoCodeId = row.Id, HotelId = request.HotelId, RatePlanId = ratePlanId });
        }

    }

    private static PaymentMethodMasterDto ToDto(PaymentMethod row) => new()
    {
        Id = row.Id,
        PaymentMethodCode = row.PaymentMethodCode,
        PaymentMethodName = row.PaymentMethodName,
        RequiresReferenceNumber = row.RequiresReferenceNumber,
        IsOnline = row.IsOnline,
        DisplayOrder = row.DisplayOrder,
        Status = row.Status
    };

    private static PromoCodeMasterDto ToDto(PromoCode row) => new()
    {
        Id = row.Id,
        HotelId = row.HotelId,
        HotelName = row.Hotel?.Name ?? string.Empty,
        PromoCode = row.Code ?? string.Empty,
        PromoName = row.PromoName ?? string.Empty,
        DiscountType = row.DiscountType ?? "Percentage",
        DiscountValue = row.DiscountValue,
        MinimumBookingAmount = row.MinimumBookingAmount,
        MaximumDiscountAmount = row.MaximumDiscountAmount,
        ValidFrom = row.ValidFrom,
        ValidTo = row.ValidTo,
        UsageLimit = row.UsageLimit,
        PerCustomerLimit = row.PerCustomerLimit,
        UsedCount = row.UsedCount,
        ApplicableRoomTypeIds = row.RoomTypes.Select(x => x.RoomTypeId).ToArray(),
        ApplicableRatePlanIds = row.RatePlans.Select(x => x.RatePlanId).ToArray(),
        Status = row.Status ?? "Active",
        Description = row.Description
    };

    private static PromoCodeMasterDto ToDto(PromoCodeRepositoryRow row) => new()
    {
        Id = row.Id,
        HotelId = row.HotelId,
        HotelName = row.HotelName,
        PromoCode = row.Code,
        PromoName = row.PromoName,
        DiscountType = row.DiscountType,
        DiscountValue = row.DiscountValue,
        MinimumBookingAmount = row.MinimumBookingAmount,
        MaximumDiscountAmount = row.MaximumDiscountAmount,
        ValidFrom = row.ValidFrom,
        ValidTo = row.ValidTo,
        UsageLimit = row.UsageLimit,
        PerCustomerLimit = row.PerCustomerLimit,
        UsedCount = row.UsedCount,
        ApplicableRoomTypeIds = row.ApplicableRoomTypeIds,
        ApplicableRatePlanIds = row.ApplicableRatePlanIds,
        Status = row.Status,
        Description = row.Description
    };

    private static PromoCode ToEntity(PromoCodeRepositoryRow row) => new()
    {
        Id = row.Id,
        HotelId = row.HotelId,
        Code = row.Code,
        PromoName = row.PromoName,
        Description = row.Description,
        DiscountType = row.DiscountType,
        DiscountValue = row.DiscountValue,
        MinimumBookingAmount = row.MinimumBookingAmount,
        MaximumDiscountAmount = row.MaximumDiscountAmount,
        ValidFrom = row.ValidFrom,
        ValidTo = row.ValidTo,
        UsageLimit = row.UsageLimit,
        PerCustomerLimit = row.PerCustomerLimit,
        UsedCount = row.UsedCount,
        IsPublic = row.IsPublic,
        Status = row.Status,
        CreatedBy = row.CreatedBy,
        CreatedOnUtc = row.CreatedOnUtc,
        ModifiedBy = row.ModifiedBy,
        ModifiedOnUtc = row.ModifiedOnUtc,
        IsDeleted = row.IsDeleted,
        RowVersion = row.RowVersion,
        RoomTypes = row.ApplicableRoomTypeIds
            .Select(roomTypeId => new PromoCodeRoomType { PromoCodeId = row.Id, HotelId = row.HotelId, RoomTypeId = roomTypeId })
            .ToList(),
        RatePlans = row.ApplicableRatePlanIds
            .Select(ratePlanId => new PromoCodeRatePlan { PromoCodeId = row.Id, HotelId = row.HotelId, RatePlanId = ratePlanId })
            .ToList(),
        Hotel = new Hotel { HotelId = row.HotelId, Name = row.HotelName }
    };

    private static (int Page, int Size) PageAndSize(BillingPromotionsListQuery query)
    {
        var page = Math.Max(1, query.Page);
        var size = Math.Clamp(query.Size, 1, 100);
        return (page, size);
    }

    private static BillingPromotionsPagedResult<T> ToPagedResult<T>(IReadOnlyList<T> items, int total, int page, int size) =>
        new()
        {
            Items = items,
            TotalCount = total,
            Page = page,
            Size = size,
            PageSize = size
        };

    private static string NormalizeCode(string value) => value.Trim().ToUpperInvariant();

    private static string NormalizeStatus(string? value, bool allowExpired)
    {
        var status = string.IsNullOrWhiteSpace(value) ? "Active" : value.Trim();
        var match = Statuses.FirstOrDefault(x => x.Equals(status, StringComparison.OrdinalIgnoreCase));
        if (match is null || (!allowExpired && match == "Expired"))
        {
            throw BillingPromotionsValidationException.For("status", $"Status must be one of: {string.Join(", ", allowExpired ? Statuses : Statuses.Take(2))}.");
        }

        return match;
    }

    private static string NormalizeDiscountType(string? value)
    {
        var discountType = string.IsNullOrWhiteSpace(value) ? "Percentage" : value.Trim();
        var match = DiscountTypes.FirstOrDefault(x => x.Equals(discountType, StringComparison.OrdinalIgnoreCase));
        if (match is null)
        {
            throw BillingPromotionsValidationException.For("discountType", $"Discount type must be one of: {string.Join(", ", DiscountTypes)}.");
        }

        return match;
    }

    private static string? TrimToNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static void ValidateRequired(string? value, string message)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw BillingPromotionsValidationException.For("required", message);
        }
    }
}

public class BillingPromotionsValidationException : Exception
{
    public BillingPromotionsValidationException(Dictionary<string, string[]> errors, string message) : base(message) =>
        Errors = errors;

    public Dictionary<string, string[]> Errors { get; }

    public static BillingPromotionsValidationException For(string field, string message) =>
        new(new Dictionary<string, string[]> { [field] = [message] }, message);
}

public sealed class BillingPromotionsConflictException : BillingPromotionsValidationException
{
    private BillingPromotionsConflictException(Dictionary<string, string[]> errors, string message) : base(errors, message) { }

    public static new BillingPromotionsConflictException For(string field, string message) =>
        new(new Dictionary<string, string[]> { [field] = [message] }, message);
}
