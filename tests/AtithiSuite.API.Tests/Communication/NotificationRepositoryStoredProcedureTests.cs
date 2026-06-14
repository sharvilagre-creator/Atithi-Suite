using Xunit;

namespace AtithiSuite.API.Tests.Communication;

public sealed class NotificationRepositoryStoredProcedureTests
{
    private static readonly string[] RequiredProcedures =
    [
        "dbo.sp_NotificationDashboard_Get",
        "dbo.sp_NotificationTemplate_List",
        "dbo.sp_NotificationTemplate_Get",
        "dbo.sp_NotificationTemplate_SelectLocalized",
        "dbo.sp_NotificationTemplate_Save",
        "dbo.sp_NotificationTemplate_Delete",
        "dbo.sp_NotificationTemplateVariables_List",
        "dbo.sp_NotificationQueue_Enqueue",
        "dbo.sp_NotificationQueue_List",
        "dbo.sp_NotificationQueue_Get",
        "dbo.sp_NotificationQueue_ClaimDue",
        "dbo.sp_NotificationQueue_RetryFailedDue",
        "dbo.sp_NotificationQueue_MarkSent",
        "dbo.sp_NotificationQueue_MarkFailed",
        "dbo.sp_NotificationQueue_Retry",
        "dbo.sp_NotificationQueue_Cancel",
        "dbo.sp_NotificationQueue_MarkSkipped",
        "dbo.sp_NotificationLogs_List",
        "dbo.sp_NotificationLogs_Get",
        "dbo.sp_NotificationLogs_Create",
        "dbo.sp_NotificationLogs_Resend",
        "dbo.sp_NotificationProviderSettings_List",
        "dbo.sp_NotificationProviderSettings_Save",
        "dbo.sp_InAppNotifications_List",
        "dbo.sp_InAppNotifications_UnreadCount",
        "dbo.sp_InAppNotifications_Get",
        "dbo.sp_InAppNotifications_Create",
        "dbo.sp_InAppNotifications_MarkRead",
        "dbo.sp_InAppNotifications_MarkUnread",
        "dbo.sp_InAppNotifications_MarkAllRead",
        "dbo.sp_InAppNotifications_Archive",
        "dbo.sp_InAppNotifications_ArchiveAll",
        "dbo.sp_UserNotificationDevices_Upsert",
        "dbo.sp_UserNotificationDevices_List",
        "dbo.sp_UserNotificationDevices_Unregister",
        "dbo.sp_UserNotificationDevices_MarkInvalid",
        "dbo.sp_NotificationPreferences_Get",
        "dbo.sp_NotificationPreferences_Save",
        "dbo.sp_NotificationReminderSchedules_List",
        "dbo.sp_NotificationReminderSchedules_Save",
        "dbo.sp_ManagerSummarySchedules_List",
        "dbo.sp_ManagerSummarySchedules_Save",
        "dbo.sp_NotificationRules_List",
        "dbo.sp_NotificationRules_Save"
    ];

    [Fact]
    public void Repository_UsesStoredProcedureCommandType_ForEveryNotificationOperation()
    {
        var repoSource = File.ReadAllText(Path.Combine(FindRepoRoot(), "src", "AtithiSuite.Infrastructure", "Repositories", "NotificationRepository.cs"));

        foreach (var procedure in RequiredProcedures)
        {
            Assert.Contains(procedure, repoSource);
        }

        Assert.Equal(RequiredProcedures.Length, Count(repoSource, "commandType: CommandType.StoredProcedure"));
    }

    [Fact]
    public void SqlScript_DefinesRequiredNotificationTablesAndProcedures()
    {
        var sql = File.ReadAllText(Path.Combine(
            FindRepoRoot(),
            "src",
            "AtithiSuite.Infrastructure",
            "Persistence",
            "Sql",
            "Communication",
            "notification-module-stored-procedures.sql"));

        foreach (var table in new[]
        {
            "dbo.NotificationTemplates",
            "dbo.NotificationTemplateVariables",
            "dbo.NotificationRules",
            "dbo.NotificationQueue",
            "dbo.NotificationLogs",
            "dbo.NotificationAttachments",
            "dbo.NotificationProviderSettings",
            "dbo.UserNotificationDevices",
            "dbo.InAppNotifications",
            "dbo.NotificationPreferences",
            "dbo.NotificationReminderSchedules",
            "dbo.ManagerSummarySchedules"
        })
        {
            Assert.Contains(table, sql);
        }

        foreach (var procedure in RequiredProcedures)
        {
            Assert.Contains($"CREATE OR ALTER PROCEDURE {procedure}", sql);
        }
    }

    [Fact]
    public void RetryFailedDueProcedure_RequeuesOnlyRetryableFailedNotifications()
    {
        var sql = File.ReadAllText(Path.Combine(
            FindRepoRoot(),
            "src",
            "AtithiSuite.Infrastructure",
            "Persistence",
            "Sql",
            "Communication",
            "notification-module-stored-procedures.sql"));

        Assert.Contains("CREATE OR ALTER PROCEDURE dbo.sp_NotificationQueue_RetryFailedDue", sql);
        Assert.Contains("QueueStatus = 'Failed'", sql);
        Assert.Contains("AttemptCount < MaxAttempts", sql);
        Assert.Contains("ScheduledOnUtc <= @NowUtc", sql);
        Assert.Contains("SET QueueStatus = 'Pending'", sql);
        Assert.Contains("READPAST, ROWLOCK, READCOMMITTEDLOCK", sql);
        Assert.Contains("SET TRANSACTION ISOLATION LEVEL READ COMMITTED", sql);
    }

    [Fact]
    public void MarkProcedures_GuardClaimedAttemptAndLogOnlyUpdatedRows()
    {
        var sql = File.ReadAllText(Path.Combine(
            FindRepoRoot(),
            "src",
            "AtithiSuite.Infrastructure",
            "Persistence",
            "Sql",
            "Communication",
            "notification-module-stored-procedures.sql"));
        var markSent = SliceBetween(
            sql,
            "CREATE OR ALTER PROCEDURE dbo.sp_NotificationQueue_MarkSent",
            "CREATE OR ALTER PROCEDURE dbo.sp_NotificationQueue_RetryFailedDue");
        var markFailed = SliceBetween(
            sql,
            "CREATE OR ALTER PROCEDURE dbo.sp_NotificationQueue_MarkFailed",
            "CREATE OR ALTER PROCEDURE dbo.sp_NotificationQueue_Retry");
        var markSkipped = SliceBetween(
            sql,
            "CREATE OR ALTER PROCEDURE dbo.sp_NotificationQueue_MarkSkipped",
            "CREATE OR ALTER PROCEDURE dbo.sp_NotificationLogs_List");

        Assert.Contains("@ExpectedAttemptCount INT = NULL", markSent, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("AND QueueStatus = 'Processing'", markSent, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("AttemptCount = @ExpectedAttemptCount", markSent, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("FROM @SentRows", markSent, StringComparison.OrdinalIgnoreCase);

        Assert.Contains("@ExpectedAttemptCount INT = NULL", markFailed, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("AND QueueStatus = 'Processing'", markFailed, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("AttemptCount = @ExpectedAttemptCount", markFailed, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("SET QueueStatus = 'Failed'", markFailed, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("DATEADD(MINUTE, @RetryDelayMinutes, @FailedOnUtc)", markFailed, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("FROM @FailedRows", markFailed, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("WHERE AttemptCount >= MaxAttempts", markFailed, StringComparison.OrdinalIgnoreCase);

        Assert.Contains("FROM @SkippedRows", markSkipped, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void PushAndInAppSql_CoversDevicePreferencesIdempotencyAndInvalidTokens()
    {
        var sql = File.ReadAllText(Path.Combine(
            FindRepoRoot(),
            "src",
            "AtithiSuite.Infrastructure",
            "Persistence",
            "Sql",
            "Communication",
            "notification-module-stored-procedures.sql"));

        Assert.Contains("DeviceTokenHash", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("CREATE OR ALTER PROCEDURE dbo.sp_UserNotificationDevices_MarkInvalid", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("CREATE OR ALTER PROCEDURE dbo.sp_NotificationPreferences_Save", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("IdempotencyKey", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("UX_InAppNotifications_IdempotencyKey", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("InvalidToken", sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Repository_SaveMethods_DoNotPassReadModelDateFieldsToStoredProcedures()
    {
        var repoSource = File.ReadAllText(Path.Combine(FindRepoRoot(), "src", "AtithiSuite.Infrastructure", "Repositories", "NotificationRepository.cs"));
        var preferencesSave = SliceBetween(repoSource, "dbo.sp_NotificationPreferences_Save", "public async Task<NotificationReminderScheduleListResult>");
        var reminderSave = SliceBetween(repoSource, "dbo.sp_NotificationReminderSchedules_Save", "public async Task<ManagerSummaryScheduleListResult>");
        var managerSummarySave = SliceBetween(repoSource, "dbo.sp_ManagerSummarySchedules_Save", "public async Task<NotificationRuleListResult>");
        var ruleSave = SliceBetween(repoSource, "dbo.sp_NotificationRules_Save", "private static int ReadTotalCount");

        Assert.Contains("new\n            {\n                command.Id,\n                command.UserId,", preferencesSave, StringComparison.Ordinal);
        Assert.Contains("new\n            {\n                command.Id,\n                command.HotelId,\n                command.ReminderCode,", reminderSave, StringComparison.Ordinal);
        Assert.Contains("new\n            {\n                command.Id,\n                command.HotelId,\n                command.ScheduleName,", managerSummarySave, StringComparison.Ordinal);
        Assert.Contains("new\n            {\n                command.Id,\n                command.HotelId,\n                command.EventCode,", ruleSave, StringComparison.Ordinal);

        foreach (var source in new[] { preferencesSave, reminderSave, managerSummarySave, ruleSave })
        {
            Assert.DoesNotContain("CreatedOnUtc", source, StringComparison.Ordinal);
            Assert.DoesNotContain("ModifiedOnUtc", source, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void SqlScript_UsesLocalizationDefaultLanguageForNotificationTemplates()
    {
        var sql = File.ReadAllText(Path.Combine(
            FindRepoRoot(),
            "src",
            "AtithiSuite.Infrastructure",
            "Persistence",
            "Sql",
            "Communication",
            "notification-module-stored-procedures.sql"));

        Assert.Contains("DEFAULT 'en-IN'", sql);
        Assert.Contains("'BOOKING_CONFIRMED','Booking Confirmation Email','BookingConfirmation','Email','en-IN'", sql);
        Assert.Contains("@LanguageCode NVARCHAR(10) = 'en-IN'", sql);
    }

    private static int Count(string source, string value)
    {
        var count = 0;
        var index = 0;
        while ((index = source.IndexOf(value, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += value.Length;
        }

        return count;
    }

    private static string SliceBetween(string source, string startMarker, string endMarker)
    {
        var start = source.IndexOf(startMarker, StringComparison.Ordinal);
        var end = source.IndexOf(endMarker, start + startMarker.Length, StringComparison.Ordinal);
        Assert.True(start >= 0, $"Could not find {startMarker}.");
        Assert.True(end > start, $"Could not find {endMarker}.");
        return source[start..end];
    }

    private static string FindRepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !Directory.Exists(Path.Combine(directory.FullName, ".git")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new DirectoryNotFoundException("Could not find repository root.");
    }
}
