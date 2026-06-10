using Xunit;

namespace AtithiSuite.API.Tests.NewReservation;

public class NewReservationSqlHardeningTests
{
    [Fact]
    public async Task CreateProcedureScripts_AllowAssignedRoomFallbackOnlyForSingleLineBookings()
    {
        var scripts = await ReadCreateBookingScriptsAsync();

        Assert.NotEmpty(scripts);
        foreach (var (path, script) in scripts)
        {
            Assert.Contains("DECLARE @UseAssignedRoomFallback BIT = 0", script);
            Assert.Contains("SET @UseAssignedRoomFallback = CASE WHEN (SELECT COUNT(*) FROM @RoomLines) = 1 THEN 1 ELSE 0 END", script);
            Assert.Contains("AssignedRoomId fallback is only supported for single-line bookings", script);
            Assert.Contains("CASE WHEN @UseAssignedRoomFallback = 1 THEN COALESCE(rl.RoomId, @AssignedRoomId) ELSE rl.RoomId END", script);
            Assert.DoesNotContain("ON r.RoomId = COALESCE(rl.RoomId, @AssignedRoomId)", script);
            Assert.DoesNotContain("WHERE COALESCE(rl.RoomId, @AssignedRoomId) IS NOT NULL", script);
            Assert.DoesNotContain("WHERE COALESCE(RoomId, @AssignedRoomId) IS NULL", script);
            Assert.DoesNotContain("RatePlanNameSnapshot, COALESCE(rl.RoomId, @AssignedRoomId)", script);
            Assert.False(string.IsNullOrWhiteSpace(path));
        }
    }

    private static async Task<IReadOnlyList<(string Path, string Script)>> ReadCreateBookingScriptsAsync()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidates = new[]
            {
                Path.Combine(directory.FullName, "src", "AtithiSuite.Infrastructure", "Persistence", "Sql", "Booking", "sp_CreateBooking.sql"),
                Path.Combine(directory.FullName, "database", "AtithiSuite_V1 database entire schema_and_data.sql")
            };

            var scripts = new List<(string Path, string Script)>();
            foreach (var candidate in candidates)
            {
                if (File.Exists(candidate))
                {
                    scripts.Add((candidate, await File.ReadAllTextAsync(candidate)));
                }
            }

            if (scripts.Count > 0)
            {
                return scripts;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("Could not locate sp_CreateBooking SQL scripts from the test output directory.");
    }
}
