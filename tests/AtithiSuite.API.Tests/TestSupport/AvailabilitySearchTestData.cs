using AtithiSuite.Core.Entities;
using AtithiSuite.Infrastructure.Data;

namespace AtithiSuite.API.Tests.TestSupport;

public static class AvailabilitySearchTestData
{
    public static readonly Guid HotelId = AmenityTestData.HotelId;
    public static readonly Guid RoomTypeId = AmenityTestData.RoomTypeId;
    public static readonly Guid AlternateRoomTypeId = Guid.Parse("22222222-2222-2222-2222-222222222229");
    public static readonly Guid RatePlanId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    public static readonly Guid AlternateRatePlanId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbc");
    public static readonly Guid PromoCodeId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
    public const int TaxProfileId = 77;
    public const int CancellationPolicyId = 88;

    public static readonly DateOnly CheckIn = new(2026, 6, 1);
    public static readonly DateOnly Checkout = new(2026, 6, 4);

    public static void SeedAvailableStay(AppDbContext context)
    {
        var now = DateTime.UtcNow;
        var hotel = context.Hotels.Local.FirstOrDefault(x => x.HotelId == HotelId)
            ?? context.Hotels.First(x => x.HotelId == HotelId);
        hotel.DefaultCurrencyCode = "INR";
        hotel.Status = "Active";
        hotel.IsActive = true;
        hotel.IsDeleted = false;

        var roomType = context.RoomTypes.Local.FirstOrDefault(x => x.RoomTypeId == RoomTypeId)
            ?? context.RoomTypes.First(x => x.RoomTypeId == RoomTypeId);
        roomType.HotelId = HotelId;
        roomType.Name = "Deluxe Room";
        roomType.RoomTypeName = "Deluxe Room";
        roomType.RoomTypeCode = "DLX";
        roomType.MaxAdults = 2;
        roomType.MaxChildren = 1;
        roomType.MaxOccupancy = 3;
        roomType.Status = "Active";
        roomType.IsActive = true;
        roomType.IsDeleted = false;

        context.HotelOperationalSettings.Add(new HotelOperationalSettings
        {
            Id = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd"),
            HotelId = HotelId,
            DefaultCheckInTime = new TimeOnly(14, 0),
            DefaultCheckoutTime = new TimeOnly(11, 0),
            MinimumBookingNights = 1,
            MaximumBookingNights = 30,
            SameDayBookingAllowed = true,
            Status = "Active",
            CreatedOnUtc = now
        });

        context.CancellationPolicies.Add(new CancellationPolicy
        {
            Id = CancellationPolicyId,
            PolicyCode = "FLEX",
            PolicyName = "Flexible",
            Description = "Free cancellation before configured cutoff.",
            FreeCancellationBeforeHours = 24,
            CancellationChargeType = "None",
            CancellationChargeValue = 0,
            NoShowChargeType = "Flat",
            NoShowChargeValue = 1000,
            RefundAllowed = true,
            Status = "Active"
        });

        context.HotelBookingPolicySettings.Add(new HotelBookingPolicySettings
        {
            Id = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee"),
            HotelId = HotelId,
            ChildrenAllowed = true,
            DefaultCancellationPolicyId = CancellationPolicyId,
            Status = "Active",
            CreatedOnUtc = now
        });

        context.TaxProfiles.Add(new TaxProfile
        {
            Id = TaxProfileId,
            TaxProfileCode = "GST12",
            TaxProfileName = "GST 12",
            TaxPercentage = 12,
            TaxType = "GST",
            EffectiveFrom = new DateOnly(2026, 1, 1),
            Status = "Active"
        });

        context.RatePlans.Add(new RatePlan
        {
            Id = RatePlanId,
            HotelId = HotelId,
            RatePlanCode = "BAR",
            RatePlanName = "Best Available Rate",
            CancellationPolicyId = CancellationPolicyId,
            IsRefundable = true,
            PayAtHotelAllowed = true,
            Status = "Active",
            CreatedOnUtc = now
        });

        AddStayInventory(context, RoomTypeId, totalRooms: 5, bookedRooms: 1, blockedRooms: 0);
        AddStayRates(context, RoomTypeId, RatePlanId, baseRate: 3000);
    }

    public static void SeedWithPromo(AppDbContext context)
    {
        SeedAvailableStay(context);
        context.PromoCodes.Add(new PromoCode
        {
            Id = PromoCodeId,
            HotelId = HotelId,
            Code = "SUMMER10",
            PromoName = "Summer 10",
            DiscountType = "Percentage",
            DiscountValue = 10,
            MaximumDiscountAmount = 900,
            ValidFrom = DateTime.UtcNow.AddDays(-1),
            ValidTo = DateTime.UtcNow.AddDays(30),
            IsPublic = true,
            Status = "Active",
            CreatedOnUtc = DateTime.UtcNow
        });
    }

    public static void AddStayInventory(AppDbContext context, Guid roomTypeId, int totalRooms, int bookedRooms, int blockedRooms, bool stopSell = false)
    {
        foreach (var date in StayedDates())
        {
            context.RoomInventories.Add(new RoomInventory
            {
                Id = Guid.NewGuid(),
                HotelId = HotelId,
                RoomTypeId = roomTypeId,
                InventoryDate = date,
                TotalRooms = totalRooms,
                BookedRooms = bookedRooms,
                BlockedRooms = blockedRooms,
                StopSell = stopSell,
                Status = "Active",
                CreatedOnUtc = DateTime.UtcNow
            });
        }
    }

    public static void AddStayRates(AppDbContext context, Guid roomTypeId, Guid ratePlanId, decimal baseRate, bool stopSell = false)
    {
        foreach (var date in StayedDates())
        {
            context.RoomRateCalendars.Add(new RoomRateCalendar
            {
                Id = Guid.NewGuid(),
                HotelId = HotelId,
                RoomTypeId = roomTypeId,
                RatePlanId = ratePlanId,
                RateDate = date,
                BaseRate = baseRate,
                TaxProfileId = TaxProfileId,
                StopSell = stopSell,
                Status = "Active",
                CreatedOnUtc = DateTime.UtcNow
            });
        }
    }

    public static IEnumerable<DateOnly> StayedDates()
    {
        for (var date = CheckIn; date < Checkout; date = date.AddDays(1))
        {
            yield return date;
        }
    }
}
