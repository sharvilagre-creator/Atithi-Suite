using Xunit;

namespace AtithiSuite.API.Tests.NewReservation;

public class NewReservationStatusStorageTests
{
    [Fact]
    public async Task CreateProcedure_StoresLifecycleStatusInBookingStatusOnly()
    {
        var script = await ReadCreateBookingScriptAsync();

        Assert.DoesNotContain("@LegacyStatus", script);
        Assert.DoesNotContain("@Status NVARCHAR", script);
        Assert.DoesNotContain("Status, BookingStatus", script);
        Assert.Contains("CheckInDate, CheckOutDate, BookingStatus", script);
        Assert.DoesNotContain("SET @Status", script);
        Assert.Contains("SET @BookingStatusOut = @BookingStatus", script);
        Assert.DoesNotContain("OldStatus, NewStatus", script, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("FromStatus, ToStatus", script, StringComparison.OrdinalIgnoreCase);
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
