using Xunit;

namespace AtithiSuite.API.Tests.NewReservation;

public class NewReservationConcurrencyTests
{
    [Fact]
    public async Task CreateProcedure_UsesSerializableIsolationAndInventoryLocks()
    {
        var script = await ReadCreateBookingScriptAsync();

        Assert.Contains("SET TRANSACTION ISOLATION LEVEL SERIALIZABLE", script);
        Assert.Contains("dbo.RoomInventories ri WITH (UPDLOCK, HOLDLOCK)", script);
        Assert.Contains("UPDATE ri WITH (UPDLOCK, HOLDLOCK)", script);
        Assert.Contains("BookedRooms = ri.BookedRooms + req.RequiredRooms", script);
    }

    [Fact]
    public async Task CreateProcedure_LocksNumberSequenceBeforeIncrementing()
    {
        var script = await ReadCreateBookingScriptAsync();

        Assert.Contains("dbo.HotelNumberSequences WITH (UPDLOCK, HOLDLOCK)", script);
        Assert.Contains("SET CurrentNumber = @SequenceCurrent", script);
        Assert.Contains("WHERE Id = @SequenceId", script);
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
