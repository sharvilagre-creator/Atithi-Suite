using System.Data;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;

namespace AtithiSuite.Infrastructure.Repositories;

public sealed class AvailabilitySearchRepository : IAvailabilitySearchRepository
{
    private readonly IDbConnectionFactory _db;

    public AvailabilitySearchRepository(IDbConnectionFactory db) => _db = db;

    public async Task<AvailabilitySearchData> GetSearchDataAsync(
        Guid hotelId,
        DateOnly checkInDate,
        DateOnly checkoutDate,
        Guid? roomTypeId,
        Guid? ratePlanId,
        string? promoCode,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        using var grid = await connection.QueryMultipleAsync(new CommandDefinition(
            "dbo.sp_Availability_Search_DataGet",
            new
            {
                HotelId = hotelId,
                CheckInDate = checkInDate.ToDateTime(TimeOnly.MinValue),
                CheckoutDate = checkoutDate.ToDateTime(TimeOnly.MinValue),
                RoomTypeId = roomTypeId,
                RatePlanId = ratePlanId,
                PromoCode = NormalizePromoCode(promoCode)
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        var hotel = await grid.ReadSingleOrDefaultAsync<Hotel>();
        var operationalSettings = await grid.ReadSingleOrDefaultAsync<HotelOperationalSettings>();
        var bookingPolicySettings = await grid.ReadSingleOrDefaultAsync<HotelBookingPolicySettings>();
        var roomTypes = (await grid.ReadAsync<RoomType>()).ToList();
        var ratePlans = (await grid.ReadAsync<RatePlan>()).ToList();
        var inventories = (await grid.ReadAsync<RoomInventory>()).ToList();
        var rateCalendars = (await grid.ReadAsync<RoomRateCalendar>()).ToList();
        var taxProfiles = (await grid.ReadAsync<TaxProfile>()).ToList();
        var promo = await grid.ReadSingleOrDefaultAsync<PromoCode>();
        var promoRoomTypes = (await grid.ReadAsync<PromoCodeRoomType>()).ToList();
        var promoRatePlans = (await grid.ReadAsync<PromoCodeRatePlan>()).ToList();
        var cancellationPolicies = (await grid.ReadAsync<CancellationPolicy>()).ToList();

        AttachRatePlanPolicies(ratePlans, cancellationPolicies);
        AttachPromoMappings(promo, promoRoomTypes, promoRatePlans);

        return new AvailabilitySearchData
        {
            Hotel = hotel,
            OperationalSettings = operationalSettings,
            BookingPolicySettings = bookingPolicySettings,
            RoomTypes = roomTypes,
            RatePlans = ratePlans,
            Inventories = inventories,
            RateCalendars = rateCalendars,
            TaxProfiles = taxProfiles,
            PromoCode = promo,
            CancellationPolicies = cancellationPolicies,
        };
    }

    private static void AttachRatePlanPolicies(IReadOnlyCollection<RatePlan> ratePlans, IReadOnlyCollection<CancellationPolicy> cancellationPolicies)
    {
        var policiesById = cancellationPolicies.ToDictionary(policy => policy.Id);
        foreach (var ratePlan in ratePlans)
        {
            if (ratePlan.CancellationPolicyId.HasValue && policiesById.TryGetValue(ratePlan.CancellationPolicyId.Value, out var cancellationPolicy))
            {
                ratePlan.CancellationPolicy = cancellationPolicy;
            }

            if (ratePlan.NoShowPolicyId.HasValue && policiesById.TryGetValue(ratePlan.NoShowPolicyId.Value, out var noShowPolicy))
            {
                ratePlan.NoShowPolicy = noShowPolicy;
            }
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
