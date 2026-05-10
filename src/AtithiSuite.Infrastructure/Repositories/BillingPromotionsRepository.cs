using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Data;

namespace AtithiSuite.Infrastructure.Repositories;

public sealed class BillingPromotionsRepository : IBillingPromotionsRepository
{
    private readonly AppDbContext _context;

    public BillingPromotionsRepository(AppDbContext context) => _context = context;

    public IQueryable<Hotel> Hotels => _context.Hotels;
    public IQueryable<PaymentMethod> PaymentMethods => _context.PaymentMethods;
    public IQueryable<PromoCode> PromoCodes => _context.PromoCodes;
    public IQueryable<PromoCodeRoomType> PromoCodeRoomTypes => _context.PromoCodeRoomTypes;
    public IQueryable<PromoCodeRatePlan> PromoCodeRatePlans => _context.PromoCodeRatePlans;
    public IQueryable<RoomType> RoomTypes => _context.RoomTypes;
    public IQueryable<RatePlan> RatePlans => _context.RatePlans;

    public void AddPaymentMethod(PaymentMethod paymentMethod) => _context.PaymentMethods.Add(paymentMethod);

    public void AddPromoCode(PromoCode promoCode) => _context.PromoCodes.Add(promoCode);

    public void RemovePromoCodeRoomTypes(IEnumerable<PromoCodeRoomType> rows) => _context.PromoCodeRoomTypes.RemoveRange(rows);

    public void RemovePromoCodeRatePlans(IEnumerable<PromoCodeRatePlan> rows) => _context.PromoCodeRatePlans.RemoveRange(rows);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _context.SaveChangesAsync(cancellationToken);
}
