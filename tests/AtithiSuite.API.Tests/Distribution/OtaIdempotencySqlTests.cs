using Xunit;

namespace AtithiSuite.API.Tests.Distribution;

public sealed class OtaIdempotencySqlTests
{
    private static readonly string Script = File.ReadAllText(Path.Combine(RepoRoot(), "src", "AtithiSuite.Infrastructure", "Persistence", "Sql", "Distribution", "ota-integration-framework.sql"));

    [Theory]
    [InlineData("UX_OtaWebhookEvents_Channel_EventId")]
    [InlineData("UX_OtaReservationImports_ExternalReservation_Action")]
    [InlineData("UX_OtaBookingReferences_External")]
    [InlineData("UX_OtaBookingReferences_Booking")]
    public void Script_DefinesInboundIdempotencyIndexes(string indexName)
    {
        Assert.Contains(indexName, Script, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ReservationImportIdempotency_AllowsMultipleModificationRows()
    {
        Assert.Contains("DROP INDEX UX_OtaReservationImports_ExternalReservation_Action", Script, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("WHERE ReservationAction <> 'Modify'", Script, StringComparison.OrdinalIgnoreCase);
    }

    private static string RepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "atithi-suite.slnx"))) directory = directory.Parent;
        return directory?.FullName ?? throw new InvalidOperationException("Repository root could not be resolved.");
    }
}
