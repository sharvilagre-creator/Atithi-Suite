using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.Hotels;

public sealed class HotelSearchInventorySqlTests
{
    [Fact]
    public void Legacy_hotel_search_uses_room_type_inventory_for_stayed_dates()
    {
        var sql = RepositorySourceAssertions.ReadSource(
            "src",
            "AtithiSuite.Infrastructure",
            "Persistence",
            "Sql",
            "PropertySetup",
            "property-setup-stored-procedures.sql");

        Assert.Contains("sp_Hotels_Search", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("RoomInventories", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("COUNT(DISTINCT ri.InventoryDate) = DATEDIFF(DAY, @CheckIn, @CheckOut)", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("MIN(ri.TotalRooms - ri.BookedRooms - ri.BlockedRooms) >= @RoomCount", sql, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Room" + "Availability", sql, StringComparison.OrdinalIgnoreCase);
    }
}
