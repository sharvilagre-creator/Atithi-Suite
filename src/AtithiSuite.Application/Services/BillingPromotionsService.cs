using System.Globalization;
using System.Linq.Expressions;
using AtithiSuite.Application.DTOs.BillingPromotions;
using AtithiSuite.Application.Services.Localization;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AtithiSuite.Application.Services;

public interface IBillingPromotionsService
{
    Task<BillingPromotionsLookupsDto> GetLookupsAsync(
        Guid? currentUserId = null,
        bool canViewAll = true,
        CancellationToken cancellationToken = default);
    Task<BillingPromotionsPagedResult<PaymentMethodMasterDto>> GetPaymentMethodsAsync(BillingPromotionsListQuery query, CancellationToken cancellationToken = default);
    Task<PaymentMethodMasterDto> CreatePaymentMethodAsync(UpsertPaymentMethodRequest request, CancellationToken cancellationToken = default);
    Task<bool> UpdatePaymentMethodAsync(int id, UpsertPaymentMethodRequest request, CancellationToken cancellationToken = default);
    Task<bool> DeletePaymentMethodAsync(int id, CancellationToken cancellationToken = default);
    Task<BillingPromotionsPagedResult<PromoCodeMasterDto>> GetPromoCodesAsync(BillingPromotionsListQuery query, CancellationToken cancellationToken = default);
    Task<PromoCodeMasterDto> CreatePromoCodeAsync(UpsertPromoCodeRequest request, CancellationToken cancellationToken = default);
    Task<bool> UpdatePromoCodeAsync(Guid id, UpsertPromoCodeRequest request, CancellationToken cancellationToken = default);
    Task<bool> DeletePromoCodeAsync(Guid id, CancellationToken cancellationToken = default);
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
        CancellationToken cancellationToken = default)
    {
        var scopedHotels = ScopedHotels(currentUserId, canViewAll);
        var scopedHotelIds = scopedHotels.Select(x => x.HotelId);
        var hotels = await scopedHotels
                .OrderBy(x => x.Name)
                .Select(x => new BillingPromotionsLookupDto
                {
                    Id = x.HotelId.ToString(),
                    Code = x.HotelCode,
                    Name = x.Name,
                    Status = x.Status
                })
                .ToListAsync(cancellationToken);
        var roomTypes = await _repo.RoomTypes
                .Where(x => !x.IsDeleted && scopedHotelIds.Contains(x.HotelId))
                .OrderBy(x => x.Hotel.Name)
                .ThenBy(x => x.RoomTypeName)
                .Select(x => new BillingPromotionsLookupDto
                {
                    Id = x.RoomTypeId.ToString(),
                    Code = x.RoomTypeCode,
                    Name = x.RoomTypeName,
                    Status = x.Status,
                    ParentId = x.HotelId.ToString()
                })
                .ToListAsync(cancellationToken);
        var ratePlans = await _repo.RatePlans
                .Where(x => !x.IsDeleted && scopedHotelIds.Contains(x.HotelId))
                .OrderBy(x => x.Hotel.Name)
                .ThenBy(x => x.RatePlanName)
                .Select(x => new BillingPromotionsLookupDto
                {
                    Id = x.Id.ToString(),
                    Code = x.RatePlanCode,
                    Name = x.RatePlanName,
                    Status = x.Status,
                    ParentId = x.HotelId.ToString()
                })
                .ToListAsync(cancellationToken);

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

    private IQueryable<Hotel> ScopedHotels(Guid? currentUserId, bool canViewAll)
    {
        var hotels = _repo.Hotels.Where(x => !x.IsDeleted);
        if (canViewAll)
        {
            return hotels;
        }

        return currentUserId is { } userId && userId != Guid.Empty
            ? hotels.Where(AccessibleToUser(userId))
            : hotels.Where(_ => false);
    }

    private static Expression<Func<Hotel, bool>> AccessibleToUser(Guid userId) => hotel =>
        hotel.OwnerId == userId ||
        hotel.StaffAssignments.Any(assignment =>
            assignment.UserId == userId &&
            assignment.CanAccessHotel &&
            assignment.Status == "Active");

    public async Task<BillingPromotionsPagedResult<PaymentMethodMasterDto>> GetPaymentMethodsAsync(
        BillingPromotionsListQuery query,
        CancellationToken cancellationToken = default)
    {
        var rows = _repo.PaymentMethods.Where(x => !x.IsDeleted);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLower();
            rows = rows.Where(x =>
                x.PaymentMethodCode.ToLower().Contains(search) ||
                x.PaymentMethodName.ToLower().Contains(search));
        }

        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            var status = NormalizeStatus(query.Status, allowExpired: false);
            rows = rows.Where(x => x.Status == status);
        }

        rows = query.Sort?.Trim().ToLowerInvariant() switch
        {
            "code:desc" or "paymentmethodcode:desc" => rows.OrderByDescending(x => x.PaymentMethodCode),
            "name:asc" or "paymentmethodname:asc" => rows.OrderBy(x => x.PaymentMethodName),
            "name:desc" or "paymentmethodname:desc" => rows.OrderByDescending(x => x.PaymentMethodName),
            _ => rows.OrderBy(x => x.DisplayOrder).ThenBy(x => x.PaymentMethodName)
        };

        var result = await ToPagedResultAsync(rows.Select(ToPaymentMethodDtoExpression()), query, cancellationToken);
        await LocalizePaymentMethodsAsync(result.Items, cancellationToken);
        return result;
    }

    public async Task<PaymentMethodMasterDto> CreatePaymentMethodAsync(UpsertPaymentMethodRequest request, CancellationToken cancellationToken = default)
    {
        ValidateRequired(request.PaymentMethodCode, "Payment method code is required.");
        ValidateRequired(request.PaymentMethodName, "Payment method name is required.");

        var code = NormalizeCode(request.PaymentMethodCode!);
        if (await _repo.PaymentMethods.AnyAsync(x => !x.IsDeleted && x.PaymentMethodCode == code, cancellationToken))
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

        _repo.AddPaymentMethod(row);
        await _repo.SaveChangesAsync(cancellationToken);
        return ToDto(row);
    }

    public async Task<bool> UpdatePaymentMethodAsync(int id, UpsertPaymentMethodRequest request, CancellationToken cancellationToken = default)
    {
        var row = await _repo.PaymentMethods.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
        if (row is null) return false;

        ValidateRequired(request.PaymentMethodCode, "Payment method code is required.");
        ValidateRequired(request.PaymentMethodName, "Payment method name is required.");

        var code = NormalizeCode(request.PaymentMethodCode!);
        if (await _repo.PaymentMethods.AnyAsync(x => x.Id != id && !x.IsDeleted && x.PaymentMethodCode == code, cancellationToken))
        {
            throw BillingPromotionsConflictException.For("paymentMethodCode", $"Payment method code '{code}' already exists.");
        }

        row.PaymentMethodCode = code;
        row.PaymentMethodName = request.PaymentMethodName!.Trim();
        row.RequiresReferenceNumber = request.RequiresReferenceNumber;
        row.IsOnline = request.IsOnline;
        row.DisplayOrder = Math.Max(0, request.DisplayOrder);
        row.Status = NormalizeStatus(request.Status, allowExpired: false);
        await _repo.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeletePaymentMethodAsync(int id, CancellationToken cancellationToken = default)
    {
        var row = await _repo.PaymentMethods.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
        if (row is null) return false;

        row.IsDeleted = true;
        row.Status = "Inactive";
        await _repo.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<BillingPromotionsPagedResult<PromoCodeMasterDto>> GetPromoCodesAsync(
        BillingPromotionsListQuery query,
        CancellationToken cancellationToken = default)
    {
        var rows = _repo.PromoCodes
            .Include(x => x.Hotel)
            .Include(x => x.RoomTypes)
            .Include(x => x.RatePlans)
            .Where(x => !x.IsDeleted);

        if (query.HotelId is { } hotelId && hotelId != Guid.Empty)
        {
            rows = rows.Where(x => x.HotelId == hotelId);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLower();
            rows = rows.Where(x =>
                x.Code.ToLower().Contains(search) ||
                x.PromoName.ToLower().Contains(search) ||
                (x.Description != null && x.Description.ToLower().Contains(search)) ||
                x.Hotel.Name.ToLower().Contains(search));
        }

        if (!string.IsNullOrWhiteSpace(query.DiscountType))
        {
            var discountType = NormalizeDiscountType(query.DiscountType);
            rows = rows.Where(x => x.DiscountType == discountType);
        }

        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            var status = NormalizeStatus(query.Status, allowExpired: true);
            rows = rows.Where(x => x.Status == status);
        }

        rows = query.Sort?.Trim().ToLowerInvariant() switch
        {
            "code:desc" or "promocode:desc" => rows.OrderByDescending(x => x.Code),
            "name:asc" or "promoname:asc" => rows.OrderBy(x => x.PromoName),
            "name:desc" or "promoname:desc" => rows.OrderByDescending(x => x.PromoName),
            "validto:desc" => rows.OrderByDescending(x => x.ValidTo),
            _ => rows.OrderBy(x => x.Hotel.Name).ThenBy(x => x.ValidFrom).ThenBy(x => x.Code)
        };

        var page = Math.Max(1, query.Page);
        var size = Math.Clamp(query.Size, 1, 100);
        var total = await rows.CountAsync(cancellationToken);
        var items = await rows.Skip((page - 1) * size).Take(size).ToListAsync(cancellationToken);

        var result = new BillingPromotionsPagedResult<PromoCodeMasterDto>
        {
            Items = items.Select(ToDto).ToList(),
            TotalCount = total,
            Page = page,
            Size = size,
            PageSize = size
        };
        await LocalizePromoCodesAsync(result.Items, cancellationToken);
        return result;
    }

    public async Task<PromoCodeMasterDto> CreatePromoCodeAsync(UpsertPromoCodeRequest request, CancellationToken cancellationToken = default)
    {
        await ValidatePromoCodeRequestAsync(request, null, cancellationToken);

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
        _repo.AddPromoCode(row);
        await _repo.SaveChangesAsync(cancellationToken);

        row.Hotel = await _repo.Hotels.FirstAsync(x => x.HotelId == row.HotelId, cancellationToken);
        return ToDto(row);
    }

    public async Task<bool> UpdatePromoCodeAsync(Guid id, UpsertPromoCodeRequest request, CancellationToken cancellationToken = default)
    {
        var row = await _repo.PromoCodes
            .Include(x => x.Hotel)
            .Include(x => x.RoomTypes)
            .Include(x => x.RatePlans)
            .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);

        if (row is null) return false;

        if (request.HotelId != row.HotelId)
        {
            throw BillingPromotionsValidationException.For("hotelId", "Hotel cannot be changed for an existing promo code.");
        }

        await ValidatePromoCodeRequestAsync(request, id, cancellationToken);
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

        _repo.RemovePromoCodeRoomTypes(row.RoomTypes);
        _repo.RemovePromoCodeRatePlans(row.RatePlans);
        row.RoomTypes = new List<PromoCodeRoomType>();
        row.RatePlans = new List<PromoCodeRatePlan>();
        ApplyPromoAssignments(row, request);

        await _repo.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeletePromoCodeAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var row = await _repo.PromoCodes.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
        if (row is null) return false;

        row.IsDeleted = true;
        row.Status = "Inactive";
        row.ModifiedOnUtc = DateTime.UtcNow;
        await _repo.SaveChangesAsync(cancellationToken);
        return true;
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

    private async Task ValidatePromoCodeRequestAsync(UpsertPromoCodeRequest request, Guid? id, CancellationToken cancellationToken)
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

        var hotelExists = await _repo.Hotels.AnyAsync(x => x.HotelId == request.HotelId && !x.IsDeleted, cancellationToken);
        if (!hotelExists) throw BillingPromotionsValidationException.For("hotelId", "Hotel is invalid.");

        var code = NormalizeCode(request.PromoCode!);
        var duplicate = await _repo.PromoCodes.AnyAsync(x =>
            x.Id != id &&
            x.HotelId == request.HotelId &&
            !x.IsDeleted &&
            x.Code == code,
            cancellationToken);
        if (duplicate)
        {
            throw BillingPromotionsConflictException.For("promoCode", $"Promo code '{code}' already exists for this hotel.");
        }

        await ValidateHotelScopedIdsAsync(request, cancellationToken);
    }

    private async Task ValidateHotelScopedIdsAsync(UpsertPromoCodeRequest request, CancellationToken cancellationToken)
    {
        var roomTypeIds = request.ApplicableRoomTypeIds.Distinct().ToArray();
        if (roomTypeIds.Length > 0)
        {
            var validCount = await _repo.RoomTypes.CountAsync(x => x.HotelId == request.HotelId && roomTypeIds.Contains(x.RoomTypeId) && !x.IsDeleted, cancellationToken);
            if (validCount != roomTypeIds.Length)
            {
                throw BillingPromotionsValidationException.For("applicableRoomTypeIds", "Applicable room types must belong to the selected hotel.");
            }
        }

        var ratePlanIds = request.ApplicableRatePlanIds.Distinct().ToArray();
        if (ratePlanIds.Length > 0)
        {
            var validCount = await _repo.RatePlans.CountAsync(x => x.HotelId == request.HotelId && ratePlanIds.Contains(x.Id) && !x.IsDeleted, cancellationToken);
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
        ApplicableRoomTypeIds = row.RoomTypes.Select(x => x.RoomTypeId).ToArray(),
        ApplicableRatePlanIds = row.RatePlans.Select(x => x.RatePlanId).ToArray(),
        Status = row.Status,
        Description = row.Description
    };

    private static System.Linq.Expressions.Expression<Func<PaymentMethod, PaymentMethodMasterDto>> ToPaymentMethodDtoExpression() =>
        x => new PaymentMethodMasterDto
        {
            Id = x.Id,
            PaymentMethodCode = x.PaymentMethodCode,
            PaymentMethodName = x.PaymentMethodName,
            RequiresReferenceNumber = x.RequiresReferenceNumber,
            IsOnline = x.IsOnline,
            DisplayOrder = x.DisplayOrder,
            Status = x.Status
        };

    private static async Task<BillingPromotionsPagedResult<T>> ToPagedResultAsync<T>(
        IQueryable<T> rows,
        BillingPromotionsListQuery query,
        CancellationToken cancellationToken)
    {
        var page = Math.Max(1, query.Page);
        var size = Math.Clamp(query.Size, 1, 100);
        var total = await rows.CountAsync(cancellationToken);
        var items = await rows.Skip((page - 1) * size).Take(size).ToListAsync(cancellationToken);
        return new BillingPromotionsPagedResult<T>
        {
            Items = items,
            TotalCount = total,
            Page = page,
            Size = size,
            PageSize = size
        };
    }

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
