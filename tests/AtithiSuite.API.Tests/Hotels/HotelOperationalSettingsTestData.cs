using AtithiSuite.API.Tests.TestSupport;
using AtithiSuite.Core.Entities;
using AtithiSuite.Infrastructure.Data;

namespace AtithiSuite.API.Tests.Hotels;

public static class HotelOperationalSettingsTestData
{
    public static readonly Guid SettingId = Guid.Parse("44444444-4444-4444-4444-444444444444");

    public static void SeedSetting(AppDbContext context)
    {
        context.HotelOperationalSettings.Add(new HotelOperationalSettings
        {
            Id = SettingId,
            HotelId = AmenityTestData.HotelId,
            DefaultCheckInTime = new TimeOnly(14, 0),
            DefaultCheckoutTime = new TimeOnly(11, 0),
            MinimumBookingNights = 1,
            MaximumBookingNights = 30,
            AdvanceBookingDays = 365,
            SameDayBookingAllowed = true,
            AutoRoomAssignment = true,
            OverbookingAllowed = false,
            HousekeepingRequiredBeforeCheckIn = true,
            DefaultRoomStatusOnCheckout = "Dirty",
            Status = "Active",
            CreatedBy = AmenityTestData.OwnerId,
            CreatedOnUtc = DateTime.UtcNow
        });
    }
}
