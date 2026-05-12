using AtithiSuite.Application.DTOs.Availability;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.API.Tests.Availability;

internal sealed class FakeAvailabilityRepository : IAvailabilitySearchRepository
{
    private readonly AvailabilitySearchData _data;

    public FakeAvailabilityRepository(AvailabilitySearchData data) => _data = data;

    public Task<AvailabilitySearchData> GetSearchDataAsync(
        Guid hotelId,
        DateOnly checkInDate,
        DateOnly checkoutDate,
        Guid? roomTypeId,
        Guid? ratePlanId,
        string? promoCode,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_data);
    }
}

internal static class UnitAvailabilityData
{
    public static readonly Guid HotelId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid RoomTypeId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    public static readonly Guid RatePlanId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    public const int TaxProfileId = 12;
    public const int CancellationPolicyId = 24;

    public static AvailabilitySearchRequest Request(Guid? roomTypeId = null, string? promoCode = null) => new()
    {
        HotelId = HotelId,
        CheckInDate = new DateOnly(2026, 6, 1),
        CheckoutDate = new DateOnly(2026, 6, 4),
        Adults = 2,
        Children = 0,
        Rooms = 1,
        RoomTypeId = roomTypeId,
        PromoCode = promoCode
    };

    public static AvailabilitySearchData Create()
    {
        var nights = AvailabilitySearchService.ExpandStayedNights(new DateOnly(2026, 6, 1), new DateOnly(2026, 6, 4));
        return new AvailabilitySearchData
        {
            Hotel = new Hotel
            {
                HotelId = HotelId,
                Name = "Atithi Grand",
                Status = "Active",
                IsActive = true,
                DefaultCurrencyCode = "INR"
            },
            OperationalSettings = new HotelOperationalSettings
            {
                HotelId = HotelId,
                MinimumBookingNights = 1,
                MaximumBookingNights = 30,
                SameDayBookingAllowed = true,
                Status = "Active"
            },
            BookingPolicySettings = new HotelBookingPolicySettings
            {
                HotelId = HotelId,
                ChildrenAllowed = true,
                DefaultCancellationPolicyId = CancellationPolicyId,
                Status = "Active"
            },
            RoomTypes =
            [
                new RoomType
                {
                    RoomTypeId = RoomTypeId,
                    HotelId = HotelId,
                    Name = "Deluxe",
                    RoomTypeName = "Deluxe",
                    MaxAdults = 2,
                    MaxChildren = 1,
                    MaxOccupancy = 3,
                    Status = "Active",
                    IsActive = true
                }
            ],
            RatePlans =
            [
                new RatePlan
                {
                    Id = RatePlanId,
                    HotelId = HotelId,
                    RatePlanName = "Best Available Rate",
                    Status = "Active",
                    CancellationPolicyId = CancellationPolicyId
                }
            ],
            Inventories = nights.Select(date => new RoomInventory
            {
                HotelId = HotelId,
                RoomTypeId = RoomTypeId,
                InventoryDate = date,
                TotalRooms = 5,
                BookedRooms = 1,
                Status = "Active"
            }).ToList(),
            RateCalendars = nights.Select(date => new RoomRateCalendar
            {
                HotelId = HotelId,
                RoomTypeId = RoomTypeId,
                RatePlanId = RatePlanId,
                RateDate = date,
                BaseRate = 3000,
                TaxProfileId = TaxProfileId,
                Status = "Active"
            }).ToList(),
            TaxProfiles =
            [
                new TaxProfile
                {
                    Id = TaxProfileId,
                    TaxPercentage = 12,
                    EffectiveFrom = new DateOnly(2026, 1, 1),
                    Status = "Active"
                }
            ],
            CancellationPolicies =
            [
                new CancellationPolicy
                {
                    Id = CancellationPolicyId,
                    PolicyName = "Flexible",
                    FreeCancellationBeforeHours = 24,
                    CancellationChargeType = "None",
                    RefundAllowed = true,
                    Status = "Active"
                }
            ]
        };
    }
}
