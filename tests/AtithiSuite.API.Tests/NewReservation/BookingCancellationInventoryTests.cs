using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.NewReservation;

public sealed class BookingCancellationInventoryTests
{
    [Fact]
    public void Legacy_booking_status_release_uses_room_inventories()
    {
        var sql = RepositorySourceAssertions.ReadSource(
            "src",
            "AtithiSuite.Infrastructure",
            "Persistence",
            "Sql",
            "Booking",
            "booking-stored-procedures.sql");

        Assert.Contains("sp_Booking_Bookings_UpdateStatusReleaseInventory", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("RoomInventories ri WITH (UPDLOCK, HOLDLOCK)", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ri.BookedRooms - rl.NumberOfRooms", sql, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Room" + "Availability", sql, StringComparison.OrdinalIgnoreCase);
    }
}
