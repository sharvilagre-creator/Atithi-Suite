using Xunit;

namespace AtithiSuite.API.Tests.NewReservation;

public class NewReservationDailyRateInventoryTests
{
    [Fact]
    public async Task CreateProcedure_RejectsDailyRatesOutsideStayedDates()
    {
        var script = await ReadCreateBookingScriptAsync();

        Assert.Contains("dr.StayDate < @CheckOut", script);
        Assert.Contains("dr.StayDate >= @CheckIn", script);
        Assert.Contains("51012", script);
    }

    [Fact]
    public async Task CreateProcedure_UpdatesInventoryForStayedDatesOnly()
    {
        var script = await ReadCreateBookingScriptAsync();

        Assert.Contains("ri.InventoryDate >= @CheckIn", script);
        Assert.Contains("ri.InventoryDate < @CheckOut", script);
        Assert.Contains("BookedRooms = ri.BookedRooms + req.RequiredRooms", script);
        Assert.DoesNotContain("ri.InventoryDate <= @CheckOut", script);
    }

    private static Task<string> ReadCreateBookingScriptAsync()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidates = new[]
            {
                Path.Combine(directory.FullName, "database", "[sp_CreateBooking].sql"),
                Path.Combine(directory.FullName, "src", "AtithiSuite.Infrastructure", "Persistence", "Sql", "Booking", "sp_CreateBooking.sql")
            };

            foreach (var candidate in candidates)
            {
                if (File.Exists(candidate))
                {
                    return File.ReadAllTextAsync(candidate);
                }
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("Could not locate database/[sp_CreateBooking].sql from the test output directory.");
    }
}
