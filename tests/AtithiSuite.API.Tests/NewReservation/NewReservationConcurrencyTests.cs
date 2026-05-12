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
            var candidate = Path.Combine(directory.FullName, "database", "[sp_CreateBooking].sql");
            if (File.Exists(candidate))
            {
                return File.ReadAllTextAsync(candidate);
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("Could not locate database/[sp_CreateBooking].sql from the test output directory.");
    }
}
