using Xunit;

namespace AtithiSuite.API.Tests.NewReservation;

public sealed class NewReservationCacheConcurrencyTests
{
    [Fact]
    public void Reservation_create_and_confirm_do_not_depend_on_app_cache()
    {
        var source = ReadSource("src/AtithiSuite.Application/Services/NewReservationService.cs");

        Assert.Contains("CacheSafety.AuthoritativeSourceMessage(\"NewReservation.CreateAsync\")", source);
        Assert.Contains("CacheSafety.AuthoritativeSourceMessage(\"NewReservation.ConfirmAsync\")", source);
        Assert.Contains("_repository.CreateAsync", source);
        Assert.Contains("_repository.ConfirmAsync", source);
        Assert.DoesNotContain("IAppCache", source);
        Assert.DoesNotContain("CacheDomain.AvailabilitySearch", source);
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
