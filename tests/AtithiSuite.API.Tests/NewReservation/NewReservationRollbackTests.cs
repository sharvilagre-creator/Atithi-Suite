using Xunit;

namespace AtithiSuite.API.Tests.NewReservation;

public class NewReservationRollbackTests
{
    [Fact]
    public async Task CreateProcedure_RollsBackTransactionOnFailure()
    {
        var script = await ReadCreateBookingScriptAsync();

        Assert.Contains("SET XACT_ABORT ON", script);
        Assert.Contains("BEGIN TRY", script);
        Assert.Contains("BEGIN TRANSACTION", script);
        Assert.Contains("COMMIT", script);
        Assert.Contains("IF XACT_STATE() <> 0 ROLLBACK", script);
        Assert.Contains("THROW;", script);
    }

    [Fact]
    public async Task CreateProcedure_ValidatesInventoryBeforeUpdatingBookedRooms()
    {
        var script = await ReadCreateBookingScriptAsync();
        var validationIndex = script.IndexOf("Inventory is no longer available", StringComparison.Ordinal);
        var updateIndex = script.IndexOf("BookedRooms = ri.BookedRooms + req.RequiredRooms", StringComparison.Ordinal);

        Assert.True(validationIndex >= 0, "Expected inventory validation before reservation writes.");
        Assert.True(updateIndex > validationIndex, "Inventory update must occur after availability validation.");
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
