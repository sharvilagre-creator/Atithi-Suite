using Xunit;

namespace AtithiSuite.API.Tests.Distribution;

public sealed class OtaBookingSourceCompatibilityTests
{
    private static readonly string Script = File.ReadAllText(Path.Combine(RepoRoot(), "src", "AtithiSuite.Infrastructure", "Persistence", "Sql", "Distribution", "ota-integration-framework.sql"));

    [Fact]
    public void Script_SeedsOtaProviderChannelsWithoutChangingBookingSourceContracts()
    {
        Assert.Contains("BOOKING_COM", Script, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("OtaBookingReferences", Script, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("DROP TABLE dbo.BookingSources", Script, StringComparison.OrdinalIgnoreCase);
    }

    private static string RepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "atithi-suite.slnx"))) directory = directory.Parent;
        return directory?.FullName ?? throw new InvalidOperationException("Repository root could not be resolved.");
    }
}
