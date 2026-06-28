using Xunit;

namespace AtithiSuite.API.Tests.TestSupport;

public sealed class TestDataStoreTests
{
    [Fact]
    public void Test_data_store_does_not_keep_legacy_room_calendar_set()
    {
        var legacyName = "Room" + "Availability";

        Assert.DoesNotContain(
            typeof(TestDataStore).GetProperties().Select(property => property.Name),
            name => name.Equals(legacyName, StringComparison.OrdinalIgnoreCase));
    }
}
