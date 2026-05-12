using Xunit;

namespace AtithiSuite.API.Tests.NewReservation;

public class NewReservationDapperPathTests
{
    [Fact]
    public async Task Repository_UsesDapperStoredProcedureForCreatePath()
    {
        var source = await ReadRepositorySourceAsync();

        Assert.Contains("dbo.sp_CreateBooking", source);
        Assert.Contains("ExecuteAsync", source);
        Assert.DoesNotContain("SaveChanges", source);
    }

    private static Task<string> ReadRepositorySourceAsync()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "src", "AtithiSuite.Infrastructure", "Repositories", "NewReservationRepository.cs");
            if (File.Exists(candidate))
            {
                return File.ReadAllTextAsync(candidate);
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("Could not locate NewReservationRepository.cs from the test output directory.");
    }
}
