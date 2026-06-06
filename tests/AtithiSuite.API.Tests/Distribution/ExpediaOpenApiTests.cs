using Xunit;

namespace AtithiSuite.API.Tests.Distribution;

public sealed class ExpediaOpenApiTests
{
    private static readonly string Contract = File.ReadAllText(Path.Combine(RepoRoot(), "specs", "040-direct-ota-integration", "contracts", "expedia-adapter-integration.openapi.yaml"));

    [Theory]
    [InlineData("/api/v1/admin/ota/connections/{connectionId}/expedia-settings")]
    [InlineData("/api/v1/admin/ota/connections/{connectionId}/expedia-products/fetch")]
    [InlineData("/api/v1/admin/ota/connections/{connectionId}/expedia-reservations/pull")]
    [InlineData("/api/v1/admin/ota/reservation-imports/{importId}/expedia-confirmation")]
    [InlineData("/api/v1/admin/ota/expedia/health")]
    [InlineData("/api/v1/public/ota/webhooks/expedia")]
    public void Contract_ContainsExpediaPaths(string path)
    {
        Assert.Contains(path, Contract, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("ExpediaConnectionSettingsRequest")]
    [InlineData("ExpediaProductCandidate")]
    [InlineData("ExpediaReservationPullResponse")]
    [InlineData("ExpediaConfirmationResponse")]
    [InlineData("ExpediaHealthSummary")]
    public void Contract_ContainsExpediaSchemas(string schema)
    {
        Assert.Contains(schema, Contract, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("EXPEDIA_ARI_VALIDATION_FAILED")]
    [InlineData("EXPEDIA_PARTIAL_SUCCESS")]
    [InlineData("EXPEDIA_RATE_TRANSMISSION_INVALID")]
    [InlineData("EXPEDIA_CONFIRMATION_NOT_REQUIRED")]
    [InlineData("RetryAriSync")]
    [InlineData("RetryReservationImport")]
    [InlineData("RetryConfirmation")]
    public void Contract_ContainsExpediaOperationalErrorCodes(string code)
    {
        Assert.Contains(code, Contract, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("masked")]
    [InlineData("mobile-safe")]
    [InlineData("webhook secrets")]
    [InlineData("full card numbers")]
    [InlineData("CVV")]
    [InlineData("safe summaries")]
    public void Contract_ContainsExpediaSecurityNotes(string phrase)
    {
        Assert.Contains(phrase, Contract, StringComparison.OrdinalIgnoreCase);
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
