using Xunit;

namespace AtithiSuite.API.Tests.Distribution;

public sealed class AgodaSqlScriptTests
{
    private static readonly string Script = File.ReadAllText(Path.Combine(RepoRoot(), "src", "AtithiSuite.Infrastructure", "Persistence", "Sql", "Distribution", "agoda-adapter-integration.sql"));

    [Theory]
    [InlineData("ProviderMode")]
    [InlineData("OAuthClientIdReference")]
    [InlineData("OAuthClientSecretReference")]
    [InlineData("AccessTokenExpiresOnUtc")]
    [InlineData("AgodaApiVersion")]
    [InlineData("WhitelistedIpNotes")]
    [InlineData("BookingPollingIntervalMinutes")]
    [InlineData("AriBatchSizeLimitBytes")]
    [InlineData("ReferenceSellAmount")]
    [InlineData("NetInclusiveAmount")]
    [InlineData("AgodaPriceJson")]
    [InlineData("ExternalProductCode")]
    public void Script_AddsAgodaColumns(string token)
    {
        Assert.Contains(token, Script, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("dbo.OtaProviderTokenCaches")]
    [InlineData("UX_OtaProviderTokenCaches_Connection")]
    [InlineData("MERGE dbo.Permissions")]
    [InlineData("ota.agoda.connection.manage")]
    [InlineData("AgodaBookingPollJob")]
    [InlineData("AgodaTokenRefreshJob")]
    [InlineData("ScheduleExpression")]
    public void Script_SeedsAgodaInfrastructure(string token)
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
