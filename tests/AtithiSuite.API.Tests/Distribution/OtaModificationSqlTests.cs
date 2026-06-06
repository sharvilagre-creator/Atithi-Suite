using Xunit;

namespace AtithiSuite.API.Tests.Distribution;

public sealed class OtaModificationSqlTests
{
    private static readonly string Script = File.ReadAllText(Path.Combine(RepoRoot(), "src", "AtithiSuite.Infrastructure", "Persistence", "Sql", "Distribution", "ota-modification-import.sql"));

    [Theory]
    [InlineData("AutoApplyLowRiskModifications")]
    [InlineData("AutoApplyMediumRiskModifications")]
    [InlineData("AutoApplyHighRiskModifications")]
    [InlineData("ModificationPriceToleranceAmount")]
    [InlineData("RequireApprovalForDateChange")]
    [InlineData("LastExternalModifiedOnUtc")]
    [InlineData("LastExternalMessageId")]
    public void Script_AddsModificationSettingsAndTrackingFields(string columnName)
    {
        Assert.Contains(columnName, Script, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("dbo.OtaModificationReviews")]
    [InlineData("dbo.OtaModificationChanges")]
    [InlineData("dbo.OtaModificationStatusHistory")]
    public void Script_CreatesModificationTables(string tableName)
    {
        Assert.Contains($"CREATE TABLE {tableName}", Script, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("UX_OtaModificationReviews_Message")]
    [InlineData("IX_OtaModificationReviews_StatusRisk")]
    [InlineData("IX_OtaModificationChanges_Review")]
    [InlineData("IX_OtaModificationStatusHistory_Review")]
    public void Script_CreatesModificationIndexes(string indexName)
    {
        Assert.Contains(indexName, Script, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("CK_OtaHotelConnections_ModificationTolerance")]
    [InlineData("CK_OtaModificationReviews_Risk")]
    [InlineData("CK_OtaModificationReviews_Status")]
    [InlineData("CK_OtaModificationChanges_Severity")]
    public void Script_CreatesModificationConstraints(string constraintName)
    {
        Assert.Contains(constraintName, Script, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("ota.modification.view")]
    [InlineData("ota.modification.validate")]
    [InlineData("ota.modification.approve")]
    [InlineData("ota.modification.apply")]
    [InlineData("ota.modification.reject")]
    [InlineData("ota.modification.retry")]
    [InlineData("ota.modification.raw-payload.view")]
    public void Script_SeedsModificationPermissions(string permissionCode)
    {
        Assert.Contains(permissionCode, Script, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("ADMIN_OTA_MODIFICATIONS")]
    [InlineData("OWNER_OTA_MODIFICATIONS")]
    [InlineData("OTA_MODIFICATION_NEEDS_REVIEW")]
    [InlineData("OTA_MODIFICATION_IMPACT")]
    public void Script_SeedsMenusNotificationsAndReports(string seedCode)
    {
        Assert.Contains(seedCode, Script, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Script_SeedsInAppTemplatesWithLegacySubjectAndBodyColumns()
    {
        Assert.Contains("CK_NotificationTemplates_Channel", Script, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("N'InApp'", Script, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Subject = source.SubjectTemplate", Script, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Body = source.BodyTemplate", Script, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Subject, Body", Script, StringComparison.OrdinalIgnoreCase);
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
