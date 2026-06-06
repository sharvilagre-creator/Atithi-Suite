using Xunit;

namespace AtithiSuite.API.Tests.Distribution;

public sealed class OtaSqlScriptTests
{
    private static readonly string Script = File.ReadAllText(Path.Combine(RepoRoot(), "src", "AtithiSuite.Infrastructure", "Persistence", "Sql", "Distribution", "ota-integration-framework.sql"));
    private static readonly string AriScript = File.ReadAllText(Path.Combine(RepoRoot(), "src", "AtithiSuite.Infrastructure", "Persistence", "Sql", "Distribution", "automatic-ari-sync.sql"));

    [Theory]
    [InlineData("dbo.OtaChannels")]
    [InlineData("dbo.OtaHotelConnections")]
    [InlineData("dbo.OtaRoomTypeMappings")]
    [InlineData("dbo.OtaRatePlanMappings")]
    [InlineData("dbo.OtaSyncQueue")]
    [InlineData("dbo.OtaSyncLogs")]
    [InlineData("dbo.OtaWebhookEvents")]
    [InlineData("dbo.OtaReservationImports")]
    [InlineData("dbo.OtaBookingReferences")]
    [InlineData("dbo.OtaErrorLogs")]
    [InlineData("dbo.OtaNeedsReviewItems")]
    [InlineData("dbo.OtaReconciliationRuns")]
    public void Script_CreatesRequiredOtaTables(string tableName)
    {
        Assert.Contains($"CREATE TABLE {tableName}", Script, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("UX_OtaHotelConnections_Hotel_Channel_Code_Environment")]
    [InlineData("UX_OtaRoomTypeMappings_Connection_External_Active")]
    [InlineData("UX_OtaRatePlanMappings_Connection_Room_Rate_Active")]
    [InlineData("UX_OtaSyncQueue_PendingEquivalent")]
    [InlineData("UX_OtaWebhookEvents_Channel_EventId")]
    [InlineData("UX_OtaReservationImports_ExternalReservation_Action")]
    [InlineData("UX_OtaBookingReferences_External")]
    [InlineData("UX_OtaBookingReferences_Booking")]
    public void Script_CreatesDuplicateProtectionIndexes(string indexName)
    {
        Assert.Contains(indexName, Script, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Script_CreatesFilteredUniqueConstraintsForActiveAndPendingWork()
    {
        Assert.Contains("WHERE IsActive = 1", Script, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("WHERE QueueStatus IN ('Pending','Processing')", Script, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("'PartialSuccess'", Script, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("WHERE EventId IS NOT NULL", Script, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("BOOKING_COM")]
    [InlineData("EXPEDIA")]
    [InlineData("AGODA")]
    [InlineData("MAKEMYTRIP")]
    public void Script_SeedsOtaChannels(string channelCode)
    {
        Assert.Contains(channelCode, Script, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Script_SeedsOtaAriSyncWorkerDefinition()
    {
        Assert.Contains("BackgroundJobDefinitions", Script, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("OtaAriSyncWorker", Script, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("ota.connection.view")]
    [InlineData("ota.connection.manage")]
    [InlineData("ota.mapping.view")]
    [InlineData("ota.mapping.manage")]
    [InlineData("ota.sync.view")]
    [InlineData("ota.sync.manage")]
    [InlineData("ota.import.view")]
    [InlineData("ota.import.manage")]
    [InlineData("ota.error.view")]
    [InlineData("ota.error.manage")]
    [InlineData("ota.raw-payload.view")]
    public void Script_SeedsBaseOtaPermissions(string permissionCode)
    {
        Assert.Contains($"N'{permissionCode}'", Script, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("SUPER_ADMIN", "ota.connection.manage")]
    [InlineData("OWNER", "ota.connection.manage")]
    [InlineData("HOTEL_ADMIN", "ota.mapping.manage")]
    [InlineData("GENERAL_MANAGER", "ota.sync.manage")]
    [InlineData("FRONT_DESK", "ota.import.view")]
    public void Script_GrantsOtaPermissionsToOperationalRoles(string roleCode, string permissionCode)
    {
        Assert.Contains($"(N'{roleCode}', N'{permissionCode}')", Script, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("ADMIN_DISTRIBUTION", "Distribution", "AdminNavigation")]
    [InlineData("ADMIN_OTA_DASHBOARD", "/admin/distribution/ota-dashboard", "AdminNavigation")]
    [InlineData("ADMIN_OTA_CONNECTIONS", "/admin/distribution/ota-connections", "AdminNavigation")]
    [InlineData("ADMIN_OTA_MAPPINGS", "/admin/distribution/ota-mappings", "AdminNavigation")]
    [InlineData("ADMIN_OTA_SYNC", "/admin/distribution/ota-sync", "AdminNavigation")]
    [InlineData("ADMIN_OTA_IMPORTS", "/admin/distribution/ota-imports", "AdminNavigation")]
    [InlineData("ADMIN_OTA_ERROR_CENTER", "/admin/distribution/ota-error-center", "AdminNavigation")]
    [InlineData("OWNER_DISTRIBUTION", "Distribution", "OwnerNavigation")]
    [InlineData("OWNER_OTA_DASHBOARD", "/owner/distribution/ota-dashboard", "OwnerNavigation")]
    [InlineData("OWNER_OTA_CONNECTIONS", "/owner/distribution/ota-connections", "OwnerNavigation")]
    [InlineData("OWNER_OTA_MAPPINGS", "/owner/distribution/ota-mappings", "OwnerNavigation")]
    [InlineData("OWNER_OTA_SYNC", "/owner/distribution/ota-sync", "OwnerNavigation")]
    [InlineData("OWNER_OTA_IMPORTS", "/owner/distribution/ota-imports", "OwnerNavigation")]
    [InlineData("OWNER_OTA_ERROR_CENTER", "/owner/distribution/ota-error-center", "OwnerNavigation")]
    public void Script_SeedsDistributionMenus(string menuCode, string routeOrName, string moduleName)
    {
        Assert.Contains($"N'{menuCode}'", Script, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(routeOrName, Script, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(moduleName, Script, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("AutoSyncAvailability")]
    [InlineData("AutoSyncRates")]
    [InlineData("AutoSyncRestrictions")]
    [InlineData("AriSyncDelaySeconds")]
    [InlineData("AriSyncHorizonDays")]
    [InlineData("AriRetryMaxAttempts")]
    [InlineData("SkipSourceOtaAfterOtaBookingImport")]
    public void AriScript_AddsConnectionSettings(string columnName)
    {
        Assert.Contains(columnName, AriScript, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("dbo.OtaAriSyncStates")]
    [InlineData("dbo.OtaAriValidationErrors")]
    public void AriScript_CreatesAriTables(string tableName)
    {
        Assert.Contains($"CREATE TABLE {tableName}", AriScript, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("UX_OtaAriSyncStates_Key")]
    [InlineData("IX_OtaAriSyncStates_Date")]
    [InlineData("IX_OtaAriValidationErrors_Open")]
    [InlineData("IX_OtaSyncQueue_AriIdempotency")]
    public void AriScript_CreatesAriIndexes(string indexName)
    {
        Assert.Contains(indexName, AriScript, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("CK_OtaHotelConnections_AriSyncDelay")]
    [InlineData("CK_OtaHotelConnections_AriSyncHorizon")]
    [InlineData("CK_OtaHotelConnections_AriRetryMax")]
    public void AriScript_AddsAriSettingConstraints(string constraintName)
    {
        Assert.Contains(constraintName, AriScript, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("ota.ari.settings.manage")]
    [InlineData("ota.ari.monitor.view")]
    [InlineData("ota.ari.monitor.manage")]
    [InlineData("ota.ari.matrix.view")]
    [InlineData("ota.ari.full-refresh.manage")]
    [InlineData("ota.ari.raw-payload.view")]
    public void AriScript_SeedsAriPermissions(string permissionCode)
    {
        Assert.Contains(permissionCode, AriScript, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("OtaAriSyncWorker")]
    [InlineData("OtaAriRetryJob")]
    [InlineData("OtaAriReconciliationJob")]
    public void AriScript_SeedsAriBackgroundJobs(string jobName)
    {
        Assert.Contains(jobName, AriScript, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void AriScript_DisablesUnusedNormalPriorityWorker()
    {
        Assert.Contains("'PartialSuccess'", AriScript, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("JobName = N'OtaAriNormalPrioritySyncWorker'", AriScript, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("IsEnabled = 0", AriScript, StringComparison.OrdinalIgnoreCase);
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
