using Xunit;

namespace AtithiSuite.API.Tests.Distribution;

public sealed class ExpediaSqlScriptTests
{
    private static readonly string Script = File.ReadAllText(Path.Combine(RepoRoot(), "src", "AtithiSuite.Infrastructure", "Persistence", "Sql", "Distribution", "expedia-adapter-integration.sql"));

    [Theory]
    [InlineData("EXPEDIA")]
    [InlineData("ExpediaReservationManagementMode")]
    [InlineData("ExpediaProductApiEnabled")]
    [InlineData("GrossAmount")]
    [InlineData("NetAmount")]
    [InlineData("TaxOnCommissionAmount")]
    [InlineData("ExpediaBusinessModel")]
    [InlineData("VirtualCardTokenReference")]
    [InlineData("MaskedCardNumber")]
    [InlineData("ProviderConfirmationStatus")]
    [InlineData("PricingMode")]
    public void Script_AddsExpediaColumnsAndChannel(string token)
    {
        Assert.Contains(token, Script, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("MERGE dbo.Permissions")]
    [InlineData("ota.expedia.connection.manage")]
    [InlineData("ota.expedia.reservation.pull")]
    [InlineData("ota.expedia.confirmation.manage")]
    [InlineData("ExpediaReservationPullJob")]
    [InlineData("OTA_EXPEDIA_HEALTH")]
    public void Script_SeedsExpediaInfrastructure(string token)
    {
        Assert.Contains(token, Script, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Script_DoesNotUseLegacyProductionPermissionsTable()
    {
        Assert.DoesNotContain("dbo.ProductionPermissions", Script, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("PermissionDescription", Script, StringComparison.OrdinalIgnoreCase);
    }

    private static string RepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "atithi-suite.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? AppContext.BaseDirectory;
    }
}
