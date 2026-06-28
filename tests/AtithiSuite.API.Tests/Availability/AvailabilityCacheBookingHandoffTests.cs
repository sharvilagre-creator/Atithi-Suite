using Xunit;

namespace AtithiSuite.API.Tests.Availability;

public sealed class AvailabilityCacheBookingHandoffTests
{
    [Fact]
    public void Availability_cache_is_display_only_and_booking_handoff_uses_authoritative_path()
    {
        var availability = ReadSource("src/AtithiSuite.Application/Services/AvailabilitySearchService.cs");
        var reservations = ReadSource("src/AtithiSuite.Application/Services/NewReservationService.cs");

        Assert.Contains("CacheDomain.AvailabilitySearch", availability);
        Assert.Contains("display-only-search", availability);
        Assert.Contains("CacheSafety.AuthoritativeSourceMessage(\"NewReservation.CreateAsync\")", reservations);
        Assert.Contains("CacheSafety.AuthoritativeSourceMessage(\"NewReservation.ConfirmAsync\")", reservations);
        Assert.DoesNotContain("IAppCache", reservations);
    }

    private static string ReadSource(string relativePath)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "atithi-suite.slnx")))
        {
            directory = directory.Parent;
        }

        Assert.NotNull(directory);
        return File.ReadAllText(Path.Combine(directory!.FullName, relativePath));
    }
}
