using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.Reports;

public sealed class OwnerDashboardInventoryTests
{
    [Fact]
    public void Owner_dashboard_occupancy_uses_room_inventories()
    {
        var sql = RepositorySourceAssertions.ReadSource(
            "src",
            "AtithiSuite.Infrastructure",
            "Persistence",
            "Sql",
            "Reports",
            "reports-dashboard-stored-procedures.sql");

        Assert.Contains("sp_Dashboard_OwnerHotels", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("RoomInventories", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("BookedRooms", sql, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Room" + "Availability", sql, StringComparison.OrdinalIgnoreCase);
    }
}
