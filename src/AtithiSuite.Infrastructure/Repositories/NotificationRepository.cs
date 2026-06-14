using System.Data;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;

namespace AtithiSuite.Infrastructure.Repositories;

public sealed class NotificationRepository : INotificationRepository
{
    private readonly IDbConnectionFactory _db;

    public NotificationRepository(IDbConnectionFactory db) => _db = db;

    public async Task<NotificationDashboardRecord> GetDashboardAsync(Guid? hotelId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QueryFirstAsync<NotificationDashboardRecord>(new CommandDefinition(
            "dbo.sp_NotificationDashboard_Get",
            new { HotelId = hotelId },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<NotificationTemplateListResult> GetTemplatesAsync(NotificationTemplateListCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = (await connection.QueryAsync<NotificationTemplateRecord>(new CommandDefinition(
            "dbo.sp_NotificationTemplate_List",
            new
            {
                command.Page,
                command.PageSize,
                command.HotelId,
                command.TemplateCode,
                command.TemplateType,
                command.Channel,
                command.LanguageCode,
                command.Status,
                command.Search,
                command.Sort
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken))).ToList();

        return new NotificationTemplateListResult
        {
            Items = rows,
            TotalCount = ReadTotalCount(rows)
        };
    }

    public async Task<NotificationTemplateRecord?> GetTemplateAsync(Guid id, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<NotificationTemplateRecord>(new CommandDefinition(
            "dbo.sp_NotificationTemplate_Get",
            new { Id = id },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<NotificationTemplateRecord?> FindTemplateAsync(NotificationTemplateLookupCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<NotificationTemplateRecord>(new CommandDefinition(
            "dbo.sp_NotificationTemplate_SelectLocalized",
            new
            {
                command.HotelId,
                command.TemplateCode,
                command.Channel,
                command.LanguageCode,
                command.HotelDefaultLanguageCode
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<NotificationTemplateRecord?> SaveTemplateAsync(NotificationTemplateSaveCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<NotificationTemplateRecord>(new CommandDefinition(
            "dbo.sp_NotificationTemplate_Save",
            new
            {
                command.Id,
                command.HotelId,
                command.TemplateCode,
                command.TemplateName,
                command.TemplateType,
                command.Channel,
                command.LanguageCode,
                command.SubjectTemplate,
                command.BodyTemplate,
                command.IsHtml,
                command.IsDefault,
                command.Status,
                command.ActorId,
                command.RowVersion
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<bool> DeleteTemplateAsync(Guid id, Guid? actorId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var affected = await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            "dbo.sp_NotificationTemplate_Delete",
            new { Id = id, ActorId = actorId },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
        return affected > 0;
    }

    public async Task<IReadOnlyList<NotificationTemplateVariableRecord>> GetTemplateVariablesAsync(string? templateType, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<NotificationTemplateVariableRecord>(new CommandDefinition(
            "dbo.sp_NotificationTemplateVariables_List",
            new { TemplateType = templateType },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<NotificationQueueRecord?> EnqueueAsync(NotificationEnqueueCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<NotificationQueueRecord>(new CommandDefinition(
            "dbo.sp_NotificationQueue_Enqueue",
            command,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<NotificationQueueListResult> GetQueueAsync(NotificationQueueListCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = (await connection.QueryAsync<NotificationQueueRecord>(new CommandDefinition(
            "dbo.sp_NotificationQueue_List",
            command,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken))).ToList();

        return new NotificationQueueListResult
        {
            Items = rows,
            TotalCount = ReadTotalCount(rows)
        };
    }

    public async Task<NotificationQueueRecord?> GetQueueItemAsync(Guid id, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<NotificationQueueRecord>(new CommandDefinition(
            "dbo.sp_NotificationQueue_Get",
            new { Id = id },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<NotificationQueueRecord>> ClaimDueQueueAsync(NotificationClaimDueCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<NotificationQueueRecord>(new CommandDefinition(
            "dbo.sp_NotificationQueue_ClaimDue",
            command,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<IReadOnlyList<NotificationQueueRecord>> RetryFailedDueAsync(NotificationRetryFailedDueCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<NotificationQueueRecord>(new CommandDefinition(
            "dbo.sp_NotificationQueue_RetryFailedDue",
            command,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task MarkSentAsync(NotificationMarkSentCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            "dbo.sp_NotificationQueue_MarkSent",
            command,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task MarkFailedAsync(NotificationMarkFailedCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            "dbo.sp_NotificationQueue_MarkFailed",
            command,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<NotificationQueueRecord?> RetryAsync(Guid id, Guid? actorId, string? reason, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<NotificationQueueRecord>(new CommandDefinition(
            "dbo.sp_NotificationQueue_Retry",
            new { Id = id, ActorId = actorId, Reason = reason },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<NotificationQueueRecord?> CancelAsync(Guid id, Guid? actorId, string? reason, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<NotificationQueueRecord>(new CommandDefinition(
            "dbo.sp_NotificationQueue_Cancel",
            new { Id = id, ActorId = actorId, Reason = reason },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<NotificationQueueRecord?> MarkSkippedAsync(Guid id, Guid? actorId, string? reason, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<NotificationQueueRecord>(new CommandDefinition(
            "dbo.sp_NotificationQueue_MarkSkipped",
            new { Id = id, ActorId = actorId, Reason = reason },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<NotificationLogListResult> GetLogsAsync(NotificationLogListCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = (await connection.QueryAsync<NotificationLogRecord>(new CommandDefinition(
            "dbo.sp_NotificationLogs_List",
            command,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken))).ToList();

        return new NotificationLogListResult
        {
            Items = rows,
            TotalCount = ReadTotalCount(rows)
        };
    }

    public async Task<NotificationLogRecord?> GetLogAsync(Guid id, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<NotificationLogRecord>(new CommandDefinition(
            "dbo.sp_NotificationLogs_Get",
            new { Id = id },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<NotificationLogRecord?> CreateLogAsync(NotificationCreateLogCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<NotificationLogRecord>(new CommandDefinition(
            "dbo.sp_NotificationLogs_Create",
            new
            {
                command.Id,
                command.QueueId,
                command.HotelId,
                command.EventCode,
                command.Channel,
                command.RecipientType,
                command.RecipientName,
                command.RecipientAddress,
                command.Subject,
                command.Body,
                command.RelatedEntityType,
                command.TemplateId,
                command.LanguageCode,
                command.RelatedEntityId,
                command.DeliveryStatus,
                command.ProviderName,
                command.ProviderMessageId,
                command.ErrorMessage,
                command.SentOnUtc,
                command.DeliveredOnUtc,
                command.FailedOnUtc,
                CreatedOnUtc = command.CreatedOnUtc == default ? (DateTime?)null : command.CreatedOnUtc
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<NotificationQueueRecord?> ResendLogAsync(Guid logId, Guid? actorId, string? reason, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<NotificationQueueRecord>(new CommandDefinition(
            "dbo.sp_NotificationLogs_Resend",
            new { LogId = logId, ActorId = actorId, Reason = reason },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<NotificationProviderSettingRecord>> GetProviderSettingsAsync(Guid? hotelId, string? channel, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<NotificationProviderSettingRecord>(new CommandDefinition(
            "dbo.sp_NotificationProviderSettings_List",
            new { HotelId = hotelId, Channel = channel },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<NotificationProviderSettingRecord?> SaveProviderSettingAsync(NotificationProviderSettingSaveCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<NotificationProviderSettingRecord>(new CommandDefinition(
            "dbo.sp_NotificationProviderSettings_Save",
            command,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<InAppNotificationListResult> GetInAppNotificationsAsync(InAppNotificationListCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = (await connection.QueryAsync<InAppNotificationRecord>(new CommandDefinition(
            "dbo.sp_InAppNotifications_List",
            command,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken))).ToList();

        return new InAppNotificationListResult
        {
            Items = rows,
            TotalCount = ReadTotalCount(rows)
        };
    }

    public async Task<int> GetUnreadInAppCountAsync(InAppUnreadCountCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            "dbo.sp_InAppNotifications_UnreadCount",
            command,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<InAppNotificationRecord?> GetInAppNotificationAsync(InAppNotificationGetCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<InAppNotificationRecord>(new CommandDefinition(
            "dbo.sp_InAppNotifications_Get",
            command,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<InAppNotificationRecord?> CreateInAppNotificationAsync(InAppNotificationCreateCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<InAppNotificationRecord>(new CommandDefinition(
            "dbo.sp_InAppNotifications_Create",
            command,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<InAppNotificationRecord?> MarkInAppNotificationReadAsync(Guid id, Guid actorId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<InAppNotificationRecord>(new CommandDefinition(
            "dbo.sp_InAppNotifications_MarkRead",
            new { Id = id, ActorId = actorId },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<InAppNotificationRecord?> MarkInAppNotificationUnreadAsync(Guid id, Guid actorId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<InAppNotificationRecord>(new CommandDefinition(
            "dbo.sp_InAppNotifications_MarkUnread",
            new { Id = id, ActorId = actorId },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<InAppNotificationBulkUpdateResult> MarkAllInAppNotificationsReadAsync(InAppNotificationBulkStateCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleAsync<InAppNotificationBulkUpdateResult>(new CommandDefinition(
            "dbo.sp_InAppNotifications_MarkAllRead",
            command,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<InAppNotificationRecord?> ArchiveInAppNotificationAsync(Guid id, Guid actorId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<InAppNotificationRecord>(new CommandDefinition(
            "dbo.sp_InAppNotifications_Archive",
            new { Id = id, ActorId = actorId },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<InAppNotificationBulkUpdateResult> ArchiveAllInAppNotificationsAsync(InAppNotificationBulkStateCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleAsync<InAppNotificationBulkUpdateResult>(new CommandDefinition(
            "dbo.sp_InAppNotifications_ArchiveAll",
            command,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<UserNotificationDeviceRecord?> UpsertUserNotificationDeviceAsync(UserNotificationDeviceUpsertCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<UserNotificationDeviceRecord>(new CommandDefinition(
            "dbo.sp_UserNotificationDevices_Upsert",
            command,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<UserNotificationDeviceListResult> ListUserNotificationDevicesAsync(UserNotificationDeviceListCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = (await connection.QueryAsync<UserNotificationDeviceRecord>(new CommandDefinition(
            "dbo.sp_UserNotificationDevices_List",
            command,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken))).ToList();

        return new UserNotificationDeviceListResult
        {
            Items = rows,
            TotalCount = ReadTotalCount(rows)
        };
    }

    public async Task<bool> UnregisterUserNotificationDeviceAsync(UserNotificationDeviceUnregisterCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var affected = await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            "dbo.sp_UserNotificationDevices_Unregister",
            command,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
        return affected > 0;
    }

    public async Task<UserNotificationDeviceRecord?> MarkUserNotificationDeviceInvalidAsync(UserNotificationDeviceInvalidCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<UserNotificationDeviceRecord>(new CommandDefinition(
            "dbo.sp_UserNotificationDevices_MarkInvalid",
            command,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<NotificationPreferenceListResult> GetNotificationPreferencesAsync(NotificationPreferenceListCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = (await connection.QueryAsync<NotificationPreferenceRecord>(new CommandDefinition(
            "dbo.sp_NotificationPreferences_Get",
            command,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken))).ToList();

        return new NotificationPreferenceListResult
        {
            Items = rows,
            TotalCount = ReadTotalCount(rows)
        };
    }

    public async Task<NotificationPreferenceRecord?> SaveNotificationPreferenceAsync(NotificationPreferenceSaveCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<NotificationPreferenceRecord>(new CommandDefinition(
            "dbo.sp_NotificationPreferences_Save",
            new
            {
                command.Id,
                command.UserId,
                command.CustomerAccountId,
                command.HotelId,
                command.EventCode,
                command.AllowInApp,
                command.AllowPush,
                command.AllowEmail,
                command.AllowSms,
                command.AllowWhatsApp,
                command.IsMuted,
                command.MutedUntilUtc,
                command.PreferredLanguageCode,
                command.ActorId
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<NotificationReminderScheduleListResult> GetReminderSchedulesAsync(NotificationReminderScheduleListCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = (await connection.QueryAsync<NotificationReminderScheduleRecord>(new CommandDefinition(
            "dbo.sp_NotificationReminderSchedules_List",
            command,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken))).ToList();

        return new NotificationReminderScheduleListResult
        {
            Items = rows,
            TotalCount = ReadTotalCount(rows)
        };
    }

    public async Task<NotificationReminderScheduleRecord?> SaveReminderScheduleAsync(NotificationReminderScheduleSaveCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<NotificationReminderScheduleRecord>(new CommandDefinition(
            "dbo.sp_NotificationReminderSchedules_Save",
            new
            {
                command.Id,
                command.HotelId,
                command.ReminderCode,
                command.ReminderName,
                command.EventCode,
                command.Channel,
                command.RecipientType,
                command.TriggerType,
                command.OffsetMinutes,
                command.IsEnabled,
                command.Status,
                command.ActorId
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<ManagerSummaryScheduleListResult> GetManagerSummarySchedulesAsync(Guid? hotelId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = (await connection.QueryAsync<ManagerSummaryScheduleRecord>(new CommandDefinition(
            "dbo.sp_ManagerSummarySchedules_List",
            new { HotelId = hotelId },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken))).ToList();

        return new ManagerSummaryScheduleListResult
        {
            Items = rows,
            TotalCount = ReadTotalCount(rows)
        };
    }

    public async Task<ManagerSummaryScheduleRecord?> SaveManagerSummaryScheduleAsync(ManagerSummaryScheduleSaveCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<ManagerSummaryScheduleRecord>(new CommandDefinition(
            "dbo.sp_ManagerSummarySchedules_Save",
            new
            {
                command.Id,
                command.HotelId,
                command.ScheduleName,
                command.SendTimeLocal,
                command.SummaryPeriod,
                command.Channel,
                command.RecipientUserId,
                command.RecipientEmail,
                command.RecipientMobile,
                command.IsEnabled,
                command.Status,
                command.ActorId
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<NotificationRuleListResult> GetRulesAsync(NotificationRuleListCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = (await connection.QueryAsync<NotificationRuleRecord>(new CommandDefinition(
            "dbo.sp_NotificationRules_List",
            command,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken))).ToList();

        return new NotificationRuleListResult
        {
            Items = rows,
            TotalCount = ReadTotalCount(rows)
        };
    }

    public async Task<NotificationRuleRecord?> SaveRuleAsync(NotificationRuleSaveCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<NotificationRuleRecord>(new CommandDefinition(
            "dbo.sp_NotificationRules_Save",
            new
            {
                command.Id,
                command.HotelId,
                command.EventCode,
                command.Channel,
                command.RecipientType,
                command.TemplateId,
                command.IsEnabled,
                command.SendImmediately,
                command.DelayMinutes,
                command.Status,
                command.ActorId
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    private static int ReadTotalCount(IReadOnlyList<InAppNotificationRecord> rows) =>
        rows.FirstOrDefault()?.TotalCount ?? rows.Count;

    private static int ReadTotalCount(IReadOnlyList<UserNotificationDeviceRecord> rows) =>
        rows.FirstOrDefault()?.TotalCount ?? rows.Count;

    private static int ReadTotalCount(IReadOnlyList<NotificationPreferenceRecord> rows) =>
        rows.FirstOrDefault()?.TotalCount ?? rows.Count;

    private static int ReadTotalCount(IReadOnlyList<NotificationReminderScheduleRecord> rows) =>
        rows.FirstOrDefault()?.TotalCount ?? rows.Count;

    private static int ReadTotalCount(IReadOnlyList<ManagerSummaryScheduleRecord> rows) =>
        rows.FirstOrDefault()?.TotalCount ?? rows.Count;

    private static int ReadTotalCount(IReadOnlyList<NotificationRuleRecord> rows) =>
        rows.FirstOrDefault()?.TotalCount ?? rows.Count;

    private static int ReadTotalCount(IReadOnlyList<NotificationQueueRecord> rows) =>
        rows.FirstOrDefault()?.TotalCount ?? rows.Count;

    private static int ReadTotalCount(IReadOnlyList<NotificationLogRecord> rows) =>
        rows.FirstOrDefault()?.TotalCount ?? rows.Count;

    private static int ReadTotalCount(IReadOnlyList<NotificationTemplateRecord> rows) =>
        rows.FirstOrDefault()?.TotalCount ?? rows.Count;
}
