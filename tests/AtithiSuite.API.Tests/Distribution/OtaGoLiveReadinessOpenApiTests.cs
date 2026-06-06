using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.Distribution;

public sealed class OtaGoLiveReadinessOpenApiTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public OtaGoLiveReadinessOpenApiTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Theory]
    [InlineData("/api/v1/admin/ota/go-live/checklists")]
    [InlineData("/api/v1/admin/ota/go-live/checklists/{checklistId}")]
    [InlineData("/api/v1/admin/ota/go-live/checklists/{checklistId}/run-validation")]
    [InlineData("/api/v1/admin/ota/go-live/checklists/{checklistId}/approve")]
    [InlineData("/api/v1/admin/ota/go-live/checklists/{checklistId}/mark-live")]
    [InlineData("/api/v1/admin/ota/go-live/checklists/{checklistId}/suspend")]
    [InlineData("/api/v1/admin/ota/go-live/checklists/{checklistId}/disable")]
    [InlineData("/api/v1/admin/ota/test-scenarios")]
    [InlineData("/api/v1/admin/ota/test-scenarios/{scenarioId}/run")]
    [InlineData("/api/v1/admin/ota/test-scenario-runs")]
    [InlineData("/api/v1/admin/ota/health")]
    [InlineData("/api/v1/admin/ota/health/{connectionId}")]
    [InlineData("/api/v1/admin/ota/health/{connectionId}/capture")]
    [InlineData("/api/v1/admin/ota/monitoring/dashboard")]
    [InlineData("/api/v1/admin/ota/operational-alerts")]
    [InlineData("/api/v1/admin/ota/operational-alerts/{alertId}/acknowledge")]
    [InlineData("/api/v1/admin/ota/operational-alerts/{alertId}/resolve")]
    [InlineData("/api/v1/admin/ota/operational-alerts/{alertId}/ignore")]
    [InlineData("/api/v1/admin/ota/operational-alerts/{alertId}/escalate")]
    [InlineData("/api/v1/admin/ota/support/{connectionId}/test-connection")]
    [InlineData("/api/v1/admin/ota/support/{connectionId}/full-ari-refresh")]
    [InlineData("/api/v1/admin/ota/support/{connectionId}/retry-failed-syncs")]
    [InlineData("/api/v1/admin/ota/support/{connectionId}/run-reconciliation")]
    [InlineData("/api/v1/admin/ota/support/{connectionId}/refresh-token")]
    [InlineData("/api/v1/admin/ota/support/{connectionId}/retry-booking-import")]
    [InlineData("/api/v1/admin/ota/support/{connectionId}/retry-cancellation-import")]
    [InlineData("/api/v1/admin/ota/support/{connectionId}/retry-modification")]
    [InlineData("/api/v1/admin/ota/support/{connectionId}/link-booking")]
    [InlineData("/api/v1/admin/ota/support/{connectionId}/mark-issue-resolved")]
    [InlineData("/api/v1/admin/ota/support/{connectionId}/ignore-issue")]
    public async Task SwaggerJson_ExposesReadinessPath(string path)
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/swagger/v1/swagger.json");
        var swagger = await response.Content.ReadAsStringAsync();

        response.EnsureSuccessStatusCode();
        Assert.Contains(path, swagger, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("/admin/ota/go-live/checklists")]
    [InlineData("/admin/ota/test-scenarios")]
    [InlineData("/admin/ota/health")]
    [InlineData("/admin/ota/monitoring/dashboard")]
    [InlineData("/admin/ota/operational-alerts")]
    [InlineData("/admin/ota/support/{connectionId}/refresh-token")]
    [InlineData("ota.go-live.approve")]
    [InlineData("ota.go-live.mark-live")]
    [InlineData("ota.support.raw-payload.view")]
    [InlineData("Unauthorized")]
    [InlineData("Forbidden")]
    [InlineData("Conflict")]
    public void PlanningContract_DeclaresImplementedRoutesPermissionsAndErrors(string expected)
    {
        var contract = File.ReadAllText(Path.Combine(RepoRoot(), "specs", "043-ota-go-live-readiness-monitoring", "contracts", "ota-go-live-readiness.openapi.yaml"));

        Assert.Contains(expected, contract, StringComparison.OrdinalIgnoreCase);
    }

    private static string RepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "atithi-suite.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("Repository root could not be resolved.");
    }
}
