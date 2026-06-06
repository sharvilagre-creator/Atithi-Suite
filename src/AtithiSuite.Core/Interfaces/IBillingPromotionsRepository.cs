using AtithiSuite.Core.Entities;

namespace AtithiSuite.Core.Interfaces;

public interface IBillingPromotionsRepository
{
    Task<IReadOnlyList<Hotel>> ListHotelsAsync(BillingPromotionsAccessScope accessScope, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BillingPromotionsLookupRow>> ListRoomTypesAsync(BillingPromotionsAccessScope accessScope, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BillingPromotionsLookupRow>> ListRatePlansAsync(BillingPromotionsAccessScope accessScope, CancellationToken cancellationToken = default);
    Task<bool> HotelExistsAsync(Guid hotelId, BillingPromotionsAccessScope accessScope, CancellationToken cancellationToken = default);

    Task<BillingPromotionsRepositoryPagedResult<PaymentMethod>> ListPaymentMethodsAsync(BillingPromotionsPaymentMethodListQuery query, CancellationToken cancellationToken = default);
    Task<PaymentMethod?> GetPaymentMethodAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> PaymentMethodCodeExistsAsync(string paymentMethodCode, int? excludeId = null, CancellationToken cancellationToken = default);
    Task<int> CreatePaymentMethodAsync(PaymentMethod paymentMethod, CancellationToken cancellationToken = default);
    Task<bool> UpdatePaymentMethodAsync(PaymentMethod paymentMethod, CancellationToken cancellationToken = default);
    Task<bool> SoftDeletePaymentMethodAsync(int id, CancellationToken cancellationToken = default);

    Task<BillingPromotionsRepositoryPagedResult<PromoCodeRepositoryRow>> ListPromoCodesAsync(BillingPromotionsPromoCodeListQuery query, CancellationToken cancellationToken = default);
    Task<PromoCodeRepositoryRow?> GetPromoCodeAsync(Guid id, BillingPromotionsAccessScope accessScope, CancellationToken cancellationToken = default);
    Task<bool> PromoCodeExistsAsync(Guid hotelId, string code, Guid? excludeId = null, CancellationToken cancellationToken = default);
    Task<int> CountValidRoomTypesAsync(Guid hotelId, IReadOnlyCollection<Guid> roomTypeIds, BillingPromotionsAccessScope accessScope, CancellationToken cancellationToken = default);
    Task<int> CountValidRatePlansAsync(Guid hotelId, IReadOnlyCollection<Guid> ratePlanIds, BillingPromotionsAccessScope accessScope, CancellationToken cancellationToken = default);
    Task CreatePromoCodeAsync(PromoCode promoCode, CancellationToken cancellationToken = default);
    Task<bool> UpdatePromoCodeAsync(PromoCode promoCode, CancellationToken cancellationToken = default);
    Task<bool> SoftDeletePromoCodeAsync(Guid id, DateTime modifiedOnUtc, BillingPromotionsAccessScope accessScope, CancellationToken cancellationToken = default);
}

public sealed record BillingPromotionsAccessScope(
    Guid? CurrentUserId,
    bool CanViewAll,
    IReadOnlyCollection<Guid>? HotelAccessIds);

public sealed record BillingPromotionsPaymentMethodListQuery(
    string? Search,
    string? Status,
    string? Sort,
    int Page,
    int Size);

public sealed record BillingPromotionsPromoCodeListQuery(
    Guid? HotelId,
    string? Search,
    string? DiscountType,
    string? Status,
    string? Sort,
    int Page,
    int Size,
    BillingPromotionsAccessScope AccessScope);

public sealed record BillingPromotionsRepositoryPagedResult<T>(
    IReadOnlyList<T> Items,
    int TotalCount);

public sealed class BillingPromotionsLookupRow
{
    public Guid Id { get; set; }
    public Guid HotelId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Status { get; set; } = "Active";
}

public sealed class PromoCodeRepositoryRow
{
    public Guid Id { get; set; }
    public Guid HotelId { get; set; }
    public string HotelName { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string PromoName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string DiscountType { get; set; } = "Percentage";
    public decimal DiscountValue { get; set; }
    public decimal? MinimumBookingAmount { get; set; }
    public decimal? MaximumDiscountAmount { get; set; }
    public DateTime ValidFrom { get; set; }
    public DateTime ValidTo { get; set; }
    public int? UsageLimit { get; set; }
    public int? PerCustomerLimit { get; set; }
    public int UsedCount { get; set; }
    public bool IsPublic { get; set; }
    public string Status { get; set; } = "Active";
    public Guid? CreatedBy { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public Guid? ModifiedBy { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }
    public bool IsDeleted { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
    public IReadOnlyList<Guid> ApplicableRoomTypeIds { get; set; } = Array.Empty<Guid>();
    public IReadOnlyList<Guid> ApplicableRatePlanIds { get; set; } = Array.Empty<Guid>();
}
