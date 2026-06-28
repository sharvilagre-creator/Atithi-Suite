using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.NewReservation;

public sealed class CheckInInventoryAssignmentTests
{
    [Fact]
    public void Check_in_uses_booking_room_assignments_without_legacy_calendar_updates()
    {
        var source = RepositorySourceAssertions.ReadSource(
            "src",
            "AtithiSuite.Infrastructure",
            "Repositories",
            "CheckInRepository.cs");

        Assert.Contains("BeginTransaction(IsolationLevel.Serializable)", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("FROM dbo.BookingRoomAssignments WITH (UPDLOCK, HOLDLOCK)", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("UPDATE dbo.BookingRoomAssignments", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("AssignmentStatus = 'CheckedIn'", source, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Room" + "Availability", source, StringComparison.OrdinalIgnoreCase);
    }
}
