using AtithiSuite.Core.Entities;

namespace AtithiSuite.Core.Interfaces;

public interface IBillingPromotionsRepository
{
    IQueryable<Hotel> Hotels { get; }
    IQueryable<PaymentMethod> PaymentMethods { get; }
    IQueryable<PromoCode> PromoCodes { get; }
    IQueryable<PromoCodeRoomType> PromoCodeRoomTypes { get; }
    IQueryable<PromoCodeRatePlan> PromoCodeRatePlans { get; }
    IQueryable<RoomType> RoomTypes { get; }
    IQueryable<RatePlan> RatePlans { get; }
    void AddPaymentMethod(PaymentMethod paymentMethod);
    void AddPromoCode(PromoCode promoCode);
    void RemovePromoCodeRoomTypes(IEnumerable<PromoCodeRoomType> rows);
    void RemovePromoCodeRatePlans(IEnumerable<PromoCodeRatePlan> rows);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
