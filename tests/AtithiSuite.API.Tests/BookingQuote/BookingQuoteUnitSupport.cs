using AtithiSuite.Application.DTOs.Booking;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.API.Tests.BookingQuote;

internal sealed class FakeBookingQuoteRepository : IBookingQuoteRepository
{
    private readonly BookingQuoteData _data;

    public FakeBookingQuoteRepository(BookingQuoteData data) => _data = data;

    public Task<BookingQuoteData> GetQuoteDataAsync(
        Guid hotelId,
        Guid roomTypeId,
        Guid ratePlanId,
        DateOnly checkInDate,
        DateOnly checkoutDate,
        string? promoCode,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_data);
    }
}

internal static class UnitBookingQuoteData
{
    public static readonly Guid HotelId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid RoomTypeId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    public static readonly Guid RatePlanId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    public const int TaxProfileId = 12;
    public const int CancellationPolicyId = 24;
    public const int NoShowPolicyId = 25;

    public static BookingQuoteRequest Request(string? promoCode = null) => new()
    {
        HotelId = HotelId,
        RoomTypeId = RoomTypeId,
        RatePlanId = RatePlanId,
        CheckInDate = new DateOnly(2026, 6, 1),
        CheckoutDate = new DateOnly(2026, 6, 4),
        Adults = 2,
        Children = 1,
        Rooms = 1,
        ExtraBeds = 1,
        PromoCode = promoCode
    };

    public static BookingQuoteData Create()
    {
        var nights = BookingQuoteService.ExpandStayedNights(new DateOnly(2026, 6, 1), new DateOnly(2026, 6, 4));
        return new BookingQuoteData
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
                DefaultNoShowPolicyId = NoShowPolicyId,
                Status = "Active"
            },
            BillingSettings = new HotelBillingSettings
            {
                HotelId = HotelId,
                AdvancePaymentRequired = true,
                DefaultAdvancePercentage = 20,
                Status = "Active"
            },
            RoomType = new RoomType
            {
                RoomTypeId = RoomTypeId,
                HotelId = HotelId,
                Name = "Deluxe",
                RoomTypeName = "Deluxe",
                BaseOccupancy = 1,
                MaxAdults = 2,
                MaxChildren = 1,
                MaxOccupancy = 3,
                Status = "Active",
                IsActive = true
            },
            RatePlan = new RatePlan
            {
                Id = RatePlanId,
                HotelId = HotelId,
                RatePlanName = "Best Available Rate",
                Status = "Active",
                CancellationPolicyId = CancellationPolicyId,
                NoShowPolicyId = NoShowPolicyId
            },
            RateCalendars = nights.Select(date => new RoomRateCalendar
            {
                HotelId = HotelId,
                RoomTypeId = RoomTypeId,
                RatePlanId = RatePlanId,
                RateDate = date,
                BaseRate = 3000,
                ExtraAdultRate = 500,
                ExtraChildRate = 200,
                ExtraBedRate = 1000,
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
                },
                new CancellationPolicy
                {
                    Id = NoShowPolicyId,
                    PolicyName = "Standard No Show",
                    FreeCancellationBeforeHours = 0,
                    NoShowChargeType = "Flat",
                    NoShowChargeValue = 1000,
                    RefundAllowed = false,
                    Status = "Active"
                }
            ]
        };
    }
}
