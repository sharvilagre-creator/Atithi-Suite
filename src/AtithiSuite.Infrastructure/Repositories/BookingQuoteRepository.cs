using System.Data;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;

namespace AtithiSuite.Infrastructure.Repositories;

public sealed class BookingQuoteRepository : IBookingQuoteRepository
{
    private readonly IDbConnectionFactory _db;

    public BookingQuoteRepository(IDbConnectionFactory db) => _db = db;

    public async Task<BookingQuoteData> GetQuoteDataAsync(
        Guid hotelId,
        Guid roomTypeId,
        Guid ratePlanId,
        DateOnly checkInDate,
        DateOnly checkoutDate,
        string? promoCode,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        using var grid = await connection.QueryMultipleAsync(new CommandDefinition(
            "dbo.sp_BookingQuote_Quote_DataGet",
            new
            {
                HotelId = hotelId,
                RoomTypeId = roomTypeId,
                RatePlanId = ratePlanId,
                CheckInDate = checkInDate.ToDateTime(TimeOnly.MinValue),
                CheckoutDate = checkoutDate.ToDateTime(TimeOnly.MinValue),
                PromoCode = NormalizePromoCode(promoCode)
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        var hotel = await grid.ReadSingleOrDefaultAsync<Hotel>();
        var operationalSettings = await grid.ReadSingleOrDefaultAsync<HotelOperationalSettings>();
        var bookingPolicySettings = await grid.ReadSingleOrDefaultAsync<HotelBookingPolicySettings>();
        var billingSettings = await grid.ReadSingleOrDefaultAsync<HotelBillingSettings>();
        var roomType = await grid.ReadSingleOrDefaultAsync<RoomType>();
        var ratePlan = await grid.ReadSingleOrDefaultAsync<RatePlan>();
        var rateCalendars = (await grid.ReadAsync<RoomRateCalendar>()).ToList();
        var taxProfiles = (await grid.ReadAsync<TaxProfile>()).ToList();
        var promo = await grid.ReadSingleOrDefaultAsync<PromoCode>();
        var promoRoomTypes = (await grid.ReadAsync<PromoCodeRoomType>()).ToList();
        var promoRatePlans = (await grid.ReadAsync<PromoCodeRatePlan>()).ToList();
        var cancellationPolicies = (await grid.ReadAsync<CancellationPolicy>()).ToList();

        AttachRatePlanPolicies(ratePlan, cancellationPolicies);
        AttachPromoMappings(promo, promoRoomTypes, promoRatePlans);

        return new BookingQuoteData
        {
            Hotel = hotel,
            OperationalSettings = operationalSettings,
            BookingPolicySettings = bookingPolicySettings,
            BillingSettings = billingSettings,
            RoomType = roomType,
            RatePlan = ratePlan,
            RateCalendars = rateCalendars,
            TaxProfiles = taxProfiles,
            PromoCode = promo,
            CancellationPolicies = cancellationPolicies,
        };
    }

    private static void AttachRatePlanPolicies(RatePlan? ratePlan, IReadOnlyCollection<CancellationPolicy> cancellationPolicies)
    {
        if (ratePlan is null)
        {
            return;
        }

        var policiesById = cancellationPolicies.ToDictionary(policy => policy.Id);
        if (ratePlan.CancellationPolicyId.HasValue && policiesById.TryGetValue(ratePlan.CancellationPolicyId.Value, out var cancellationPolicy))
        {
            ratePlan.CancellationPolicy = cancellationPolicy;
        }

        if (ratePlan.NoShowPolicyId.HasValue && policiesById.TryGetValue(ratePlan.NoShowPolicyId.Value, out var noShowPolicy))
        {
            ratePlan.NoShowPolicy = noShowPolicy;
        }
    }

    private static void AttachPromoMappings(PromoCode? promo, List<PromoCodeRoomType> roomTypes, List<PromoCodeRatePlan> ratePlans)
    {
        if (promo is null)
        {
            return;
        }

        promo.RoomTypes = roomTypes;
        promo.RatePlans = ratePlans;
    }

    private static string? NormalizePromoCode(string? promoCode) =>
        string.IsNullOrWhiteSpace(promoCode) ? null : promoCode.Trim().ToUpperInvariant();
}
