using Xunit;

namespace AtithiSuite.API.Tests.Distribution;

public sealed class AgodaOpenApiTests
{
    private static readonly string Contract = File.ReadAllText(Path.Combine(RepoRoot(), "specs", "040-direct-ota-integration", "contracts", "agoda-adapter-integration.openapi.yaml"));

    [Theory]
    [InlineData("/api/v1/admin/ota/connections/{connectionId}/agoda-settings")]
    [InlineData("/api/v1/admin/ota/connections/{connectionId}/agoda-token/refresh")]
    [InlineData("/api/v1/admin/ota/connections/{connectionId}/agoda-products/fetch")]
    [InlineData("/api/v1/admin/ota/connections/{connectionId}/agoda-bookings/pull")]
    [InlineData("/api/v1/admin/ota/agoda/health")]
    [InlineData("/api/v1/public/ota/webhooks/agoda")]
    public void Contract_ContainsAgodaPaths(string path)
    {
        Assert.Contains(path, Contract, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("AgodaConnectionSettingsRequest")]
    [InlineData("AgodaTokenStatusResponse")]
    [InlineData("AgodaProductCandidate")]
    [InlineData("AgodaBookingPullResponse")]
    [InlineData("AgodaHealthSummary")]
    public void Contract_ContainsAgodaSchemas(string schema)
    {
        Assert.Contains(schema, Contract, StringComparison.OrdinalIgnoreCase);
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
