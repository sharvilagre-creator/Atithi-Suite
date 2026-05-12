using AtithiSuite.Application.Services;
using Xunit;

namespace AtithiSuite.API.Tests.Availability;

public class AvailabilitySearchInventoryTests
{
    [Fact]
    public void ExpandStayedNights_ExcludesCheckoutDate()
    {
        var nights = AvailabilitySearchService.ExpandStayedNights(new DateOnly(2026, 6, 1), new DateOnly(2026, 6, 4));

        Assert.Equal(
            [new DateOnly(2026, 6, 1), new DateOnly(2026, 6, 2), new DateOnly(2026, 6, 3)],
            nights);
    }
}
