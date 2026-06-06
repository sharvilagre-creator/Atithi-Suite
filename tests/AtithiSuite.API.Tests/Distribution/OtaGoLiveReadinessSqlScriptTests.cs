using Xunit;

namespace AtithiSuite.API.Tests.Distribution;

public sealed class OtaGoLiveReadinessSqlScriptTests
{
    private static readonly string Script = File.ReadAllText(Path.Combine(RepoRoot(), "src", "AtithiSuite.Infrastructure", "Persistence", "Sql", "Distribution", "ota-go-live-readiness.sql"));

    [Theory]
    [InlineData("dbo.OtaGoLiveChecklists")]
    [InlineData("dbo.OtaGoLiveChecklistItems")]
    [InlineData("dbo.OtaGoLiveHistory")]
    [InlineData("dbo.OtaTestScenarios")]
    [InlineData("dbo.OtaTestScenarioRuns")]
    [InlineData("dbo.OtaConnectionHealthSnapshots")]
    [InlineData("dbo.OtaOperationalAlerts")]
    [InlineData("dbo.OtaOperationalAlertRecipients")]
    [InlineData("dbo.OtaSupportActionAudit")]
    public void Script_CreatesReadinessTables(string tableName)
    {
        Assert.Contains($"CREATE TABLE {tableName}", Script, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("UX_OtaGoLiveChecklists_Connection")]
    [InlineData("UX_OtaGoLiveChecklistItems_Code")]
    [InlineData("IX_OtaGoLiveHistory_Checklist")]
    [InlineData("IX_OtaTestScenarioRuns_Connection")]
    [InlineData("IX_OtaConnectionHealthSnapshots_Latest")]
    [InlineData("IX_OtaOperationalAlerts_Open")]
    [InlineData("IX_OtaOperationalAlertRecipients_Active")]
    [InlineData("IX_OtaSupportActionAudit_Connection")]
    public void Script_CreatesReadinessIndexes(string indexName)
    {
        Assert.Contains(indexName, Script, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("CK_OtaGoLiveChecklists_Status", "ReadyForApproval")]
    [InlineData("CK_OtaGoLiveChecklistItems_Status", "Blocked")]
    [InlineData("CK_OtaTestScenarioRuns_Status", "Skipped")]
    [InlineData("CK_OtaConnectionHealthSnapshots_Status", "NotConfigured")]
    [InlineData("CK_OtaOperationalAlerts_Status", "Escalated")]
    [InlineData("CK_OtaOperationalAlertRecipients_Type", "Email")]
    [InlineData("CK_OtaSupportActionAudit_Status", "Failed")]
    public void Script_DefinesReadinessConstraints(string constraintName, string allowedValue)
    {
        Assert.Contains(constraintName, Script, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(allowedValue, Script, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("CONFIG_CONNECTION_TEST")]
    [InlineData("CREDENTIAL_REFERENCE")]
    [InlineData("ROOM_MAPPING")]
    [InlineData("RATE_MAPPING")]
    [InlineData("ARI_AVAILABILITY_PUSH")]
    [InlineData("ARI_RATE_PUSH")]
    [InlineData("ARI_RESTRICTION_PUSH")]
    [InlineData("BOOKING_IMPORT")]
    [InlineData("DUPLICATE_BOOKING_IMPORT")]
    [InlineData("CANCELLATION_IMPORT")]
    [InlineData("MODIFICATION_REVIEW")]
    [InlineData("RECONCILIATION_RUN")]
    [InlineData("MONITORING_HEALTH_CAPTURE")]
    [InlineData("SUPPORT_TEST_CONNECTION")]
    [InlineData("PAYMENT_STATUS_IMPORT")]
    [InlineData("GST_INVOICE_UPLOAD")]
    public void Script_SeedsCertificationScenarios(string scenarioCode)
    {
        Assert.Contains($"N'{scenarioCode}'", Script, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("ota.go-live.view")]
    [InlineData("ota.go-live.validate")]
    [InlineData("ota.go-live.approve")]
    [InlineData("ota.go-live.mark-live")]
    [InlineData("ota.test-scenario.run")]
    [InlineData("ota.health.view")]
    [InlineData("ota.alert.resolve")]
    [InlineData("ota.support.refresh-token")]
    [InlineData("ota.support.raw-payload.view")]
    public void Script_SeedsReadinessPermissions(string permissionCode)
    {
        Assert.Contains($"N'{permissionCode}'", Script, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("ADMIN_OTA_GO_LIVE_MONITORING", "ADMIN_DISTRIBUTION")]
    [InlineData("OWNER_OTA_GO_LIVE_MONITORING", "OWNER_DISTRIBUTION")]
    public void Script_SeedsReadinessMenuGroups(string menuCode, string parentMenuCode)
    {
        Assert.Contains($"N'{menuCode}'", Script, StringComparison.OrdinalIgnoreCase);
        Assert.Contains($"N'{parentMenuCode}'", Script, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("N'OTA Go-Live Monitoring'", Script, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("ADMIN_OTA_GO_LIVE_READINESS", "ADMIN_OTA_GO_LIVE_MONITORING", "OTA Go-Live Readiness", "/admin/distribution/ota-go-live-readiness")]
    [InlineData("ADMIN_OTA_CERTIFICATION_CHECKLIST", "ADMIN_OTA_GO_LIVE_MONITORING", "OTA Certification Checklist", "/admin/distribution/ota-certification-checklist")]
    [InlineData("ADMIN_OTA_TEST_SCENARIOS", "ADMIN_OTA_GO_LIVE_MONITORING", "OTA Test Scenarios", "/admin/distribution/ota-test-scenarios")]
    [InlineData("ADMIN_OTA_CONNECTION_HEALTH", "ADMIN_OTA_GO_LIVE_MONITORING", "OTA Connection Health", "/admin/distribution/ota-connection-health")]
    [InlineData("ADMIN_OTA_MONITORING_DASHBOARD", "ADMIN_OTA_GO_LIVE_MONITORING", "OTA Monitoring Dashboard", "/admin/distribution/ota-monitoring-dashboard")]
    [InlineData("OWNER_OTA_GO_LIVE_READINESS", "OWNER_OTA_GO_LIVE_MONITORING", "OTA Go-Live Readiness", "/owner/distribution/ota-go-live-readiness")]
    [InlineData("OWNER_OTA_CERTIFICATION_CHECKLIST", "OWNER_OTA_GO_LIVE_MONITORING", "OTA Certification Checklist", "/owner/distribution/ota-certification-checklist")]
    [InlineData("OWNER_OTA_TEST_SCENARIOS", "OWNER_OTA_GO_LIVE_MONITORING", "OTA Test Scenarios", "/owner/distribution/ota-test-scenarios")]
    [InlineData("OWNER_OTA_CONNECTION_HEALTH", "OWNER_OTA_GO_LIVE_MONITORING", "OTA Connection Health", "/owner/distribution/ota-connection-health")]
    [InlineData("OWNER_OTA_MONITORING_DASHBOARD", "OWNER_OTA_GO_LIVE_MONITORING", "OTA Monitoring Dashboard", "/owner/distribution/ota-monitoring-dashboard")]
    public void Script_SeedsReadinessMenus(string menuCode, string parentMenuCode, string menuName, string routePath)
    {
        Assert.Contains($"N'{menuCode}'", Script, StringComparison.OrdinalIgnoreCase);
        Assert.Contains($"N'{parentMenuCode}'", Script, StringComparison.OrdinalIgnoreCase);
        Assert.Contains($"N'{menuName}'", Script, StringComparison.OrdinalIgnoreCase);
        Assert.Contains($"N'{routePath}'", Script, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("SUPER_ADMIN", "ota.go-live.mark-live")]
    [InlineData("OWNER", "ota.go-live.approve")]
    [InlineData("HOTEL_ADMIN", "ota.test-scenario.run")]
    [InlineData("GENERAL_MANAGER", "ota.monitoring.view")]
    public void Script_SeedsRolePermissionRecommendations(string roleCode, string permissionCode)
    {
        Assert.Contains($"(N'{roleCode}', N'{permissionCode}')", Script, StringComparison.OrdinalIgnoreCase);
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
