using Xunit;

namespace AtithiSuite.API.Tests.ProductionReadiness;

public sealed class ProductionReadinessDeploymentTests
{
    [Fact]
    public void Backup_restore_validation_script_is_available_for_go_live_evidence()
    {
        var script = File.ReadAllText(ProductionReadinessTestPaths.Source("database", "production-backup-restore-validation.sql"));

        Assert.Contains("BACKUP DATABASE", script, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("RESTORE VERIFYONLY", script, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("CHECKSUM", script, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("RestoreCheck", script, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Production_readiness_workflow_runs_required_release_gates()
    {
        var workflow = File.ReadAllText(ProductionReadinessTestPaths.Source(".github", "workflows", "production-readiness.yml"));

        string[] gates =
        [
            "dotnet build",
            "dotnet test",
            "npm run build",
            "npm test",
            "Validate production-readiness SQL script",
            "Docker build",
            "Security scan",
            "Smoke endpoints"
        ];

        foreach (var gate in gates)
        {
            Assert.Contains(gate, workflow, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void Quickstart_documents_deployment_monitoring_uat_and_rollback_gates()
    {
        var quickstart = File.ReadAllText(ProductionReadinessTestPaths.Source("specs", "036-production-readiness-hardening", "quickstart.md"));

        Assert.Contains("Provider and secret configuration keys", quickstart, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Monitoring and Alerts", quickstart, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Readiness Checklists", quickstart, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Backup evidence", quickstart, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Rollback", quickstart, StringComparison.OrdinalIgnoreCase);
    }
}
