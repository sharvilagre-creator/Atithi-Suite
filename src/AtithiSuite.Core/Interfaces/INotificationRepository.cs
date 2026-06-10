namespace AtithiSuite.Core.Interfaces;

public interface INotificationRepository
{
    Task<NotificationDashboardRecord> GetDashboardAsync(Guid? hotelId, CancellationToken cancellationToken = default);
    Task<NotificationTemplateListResult> GetTemplatesAsync(NotificationTemplateListCommand command, CancellationToken cancellationToken = default);
    Task<NotificationTemplateRecord?> GetTemplateAsync(Guid id, CancellationToken cancellationToken = default);
    async Task<NotificationTemplateRecord?> FindTemplateAsync(NotificationTemplateLookupCommand command, CancellationToken cancellationToken = default)
    {
        var requestedLanguage = NormalizeLanguage(command.LanguageCode);
        var hotelDefaultLanguage = NormalizeLanguage(command.HotelDefaultLanguageCode);
        var templateCode = NormalizeCode(command.TemplateCode);
        var channel = NormalizeCode(command.Channel);
        if (string.IsNullOrWhiteSpace(templateCode) || string.IsNullOrWhiteSpace(channel))
        {
            return null;
        }

        var result = await GetTemplatesAsync(new NotificationTemplateListCommand
        {
            Page = 1,
            PageSize = 200,
            TemplateCode = templateCode,
            Channel = channel,
            Status = "Active"
        }, cancellationToken);

        return result.Items
            .Where(row => row.HotelId == command.HotelId || row.HotelId is null)
            .OrderBy(row => TemplateLanguageRank(row, command.HotelId, requestedLanguage, hotelDefaultLanguage))
            .ThenByDescending(row => row.IsDefault)
            .FirstOrDefault();

        static string NormalizeLanguage(string? value) =>
            string.IsNullOrWhiteSpace(value) ? "en-IN" : value.Trim();

        static string NormalizeCode(string? value) =>
            string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim().ToUpperInvariant();

        static int TemplateLanguageRank(NotificationTemplateRecord row, Guid? hotelId, string requestedLanguage, string hotelDefaultLanguage)
        {
            var language = NormalizeLanguage(row.LanguageCode);
            var hotelRank = row.HotelId == hotelId ? 0 : 1;
            var languageRank =
                language.Equals(requestedLanguage, StringComparison.OrdinalIgnoreCase) ? 0 :
                language.Equals(hotelDefaultLanguage, StringComparison.OrdinalIgnoreCase) ? 1 :
                language.Equals("en-IN", StringComparison.OrdinalIgnoreCase) ? 2 : 3;
            return (languageRank * 10) + hotelRank;
        }
    }
    Task<NotificationTemplateRecord?> SaveTemplateAsync(NotificationTemplateSaveCommand command, CancellationToken cancellationToken = default);
    Task<bool> DeleteTemplateAsync(Guid id, Guid? actorId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<NotificationTemplateVariableRecord>> GetTemplateVariablesAsync(string? templateType, CancellationToken cancellationToken = default);
    Task<NotificationQueueRecord?> EnqueueAsync(NotificationEnqueueCommand command, CancellationToken cancellationToken = default);
    Task<NotificationQueueListResult> GetQueueAsync(NotificationQueueListCommand command, CancellationToken cancellationToken = default);
    Task<NotificationQueueRecord?> GetQueueItemAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<NotificationQueueRecord>> ClaimDueQueueAsync(NotificationClaimDueCommand command, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<NotificationQueueRecord>> RetryFailedDueAsync(NotificationRetryFailedDueCommand command, CancellationToken cancellationToken = default);
    Task MarkSentAsync(NotificationMarkSentCommand command, CancellationToken cancellationToken = default);
    Task MarkFailedAsync(NotificationMarkFailedCommand command, CancellationToken cancellationToken = default);
    Task<NotificationQueueRecord?> RetryAsync(Guid id, Guid? actorId, string? reason, CancellationToken cancellationToken = default);
    Task<NotificationQueueRecord?> CancelAsync(Guid id, Guid? actorId, string? reason, CancellationToken cancellationToken = default);
    Task<NotificationQueueRecord?> MarkSkippedAsync(Guid id, Guid? actorId, string? reason, CancellationToken cancellationToken = default);
    Task<NotificationLogListResult> GetLogsAsync(NotificationLogListCommand command, CancellationToken cancellationToken = default);
    Task<NotificationLogRecord?> GetLogAsync(Guid id, CancellationToken cancellationToken = default);
    Task<NotificationLogRecord?> CreateLogAsync(NotificationCreateLogCommand command, CancellationToken cancellationToken = default);
    Task<NotificationQueueRecord?> ResendLogAsync(Guid logId, Guid? actorId, string? reason, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<NotificationProviderSettingRecord>> GetProviderSettingsAsync(Guid? hotelId, string? channel, CancellationToken cancellationToken = default);
    Task<NotificationProviderSettingRecord?> SaveProviderSettingAsync(NotificationProviderSettingSaveCommand command, CancellationToken cancellationToken = default);
    Task<InAppNotificationListResult> GetInAppNotificationsAsync(InAppNotificationListCommand command, CancellationToken cancellationToken = default);
    Task<int> GetUnreadInAppCountAsync(InAppUnreadCountCommand command, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("Unread in-app count is not implemented by this notification repository.");
    Task<InAppNotificationRecord?> GetInAppNotificationAsync(InAppNotificationGetCommand command, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("In-app notification detail is not implemented by this notification repository.");
    Task<InAppNotificationRecord?> CreateInAppNotificationAsync(InAppNotificationCreateCommand command, CancellationToken cancellationToken = default);
    Task<InAppNotificationRecord?> MarkInAppNotificationReadAsync(Guid id, Guid actorId, CancellationToken cancellationToken = default);
    Task<InAppNotificationRecord?> MarkInAppNotificationUnreadAsync(Guid id, Guid actorId, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("Marking in-app notifications unread is not implemented by this notification repository.");
    Task<InAppNotificationBulkUpdateResult> MarkAllInAppNotificationsReadAsync(InAppNotificationBulkStateCommand command, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("Bulk read state updates are not implemented by this notification repository.");
    Task<InAppNotificationRecord?> ArchiveInAppNotificationAsync(Guid id, Guid actorId, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("Archiving in-app notifications is not implemented by this notification repository.");
    Task<InAppNotificationBulkUpdateResult> ArchiveAllInAppNotificationsAsync(InAppNotificationBulkStateCommand command, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("Bulk archive updates are not implemented by this notification repository.");
    Task<UserNotificationDeviceRecord?> UpsertUserNotificationDeviceAsync(UserNotificationDeviceUpsertCommand command, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("Push device registration is not implemented by this notification repository.");
    Task<UserNotificationDeviceListResult> ListUserNotificationDevicesAsync(UserNotificationDeviceListCommand command, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("Push device listing is not implemented by this notification repository.");
    Task<bool> UnregisterUserNotificationDeviceAsync(UserNotificationDeviceUnregisterCommand command, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("Push device unregister is not implemented by this notification repository.");
    Task<UserNotificationDeviceRecord?> MarkUserNotificationDeviceInvalidAsync(UserNotificationDeviceInvalidCommand command, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("Push device invalid-token handling is not implemented by this notification repository.");
    Task<NotificationPreferenceListResult> GetNotificationPreferencesAsync(NotificationPreferenceListCommand command, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("Notification preferences are not implemented by this notification repository.");
    Task<NotificationPreferenceRecord?> SaveNotificationPreferenceAsync(NotificationPreferenceSaveCommand command, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("Notification preferences are not implemented by this notification repository.");
    Task<NotificationReminderScheduleListResult> GetReminderSchedulesAsync(NotificationReminderScheduleListCommand command, CancellationToken cancellationToken = default);
    Task<NotificationReminderScheduleRecord?> SaveReminderScheduleAsync(NotificationReminderScheduleSaveCommand command, CancellationToken cancellationToken = default);
    Task<ManagerSummaryScheduleListResult> GetManagerSummarySchedulesAsync(Guid? hotelId, CancellationToken cancellationToken = default);
    Task<ManagerSummaryScheduleRecord?> SaveManagerSummaryScheduleAsync(ManagerSummaryScheduleSaveCommand command, CancellationToken cancellationToken = default);
    Task<NotificationRuleListResult> GetRulesAsync(NotificationRuleListCommand command, CancellationToken cancellationToken = default);
    Task<NotificationRuleRecord?> SaveRuleAsync(NotificationRuleSaveCommand command, CancellationToken cancellationToken = default);
}

public sealed class NotificationDashboardRecord
{
    public int PendingCount { get; set; }
    public int FailedCount { get; set; }
    public int SentTodayCount { get; set; }
    public int SkippedTodayCount { get; set; }
    public int UnreadInAppCount { get; set; }
    public int ActiveTemplateCount { get; set; }
    public int ActiveRuleCount { get; set; }
    public int EnabledReminderCount { get; set; }
}

public sealed class NotificationTemplateListCommand
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public Guid? HotelId { get; set; }
    public string? TemplateCode { get; set; }
    public string? TemplateType { get; set; }
    public string? Channel { get; set; }
    public string? LanguageCode { get; set; }
    public string? Status { get; set; }
    public string? Search { get; set; }
    public string? Sort { get; set; }
}

public sealed class NotificationTemplateListResult
{
    public IReadOnlyList<NotificationTemplateRecord> Items { get; set; } = [];
    public int TotalCount { get; set; }
}

public sealed class NotificationTemplateLookupCommand
{
    public Guid? HotelId { get; set; }
    public string TemplateCode { get; set; } = string.Empty;
    public string Channel { get; set; } = "Email";
    public string? LanguageCode { get; set; }
    public string? HotelDefaultLanguageCode { get; set; }
}

public class NotificationTemplateRecord
{
    public Guid Id { get; set; }
    public Guid? HotelId { get; set; }
    public string? HotelName { get; set; }
    public string TemplateCode { get; set; } = string.Empty;
    public string TemplateName { get; set; } = string.Empty;
    public string TemplateType { get; set; } = string.Empty;
    public string Channel { get; set; } = "Email";
    public string? LanguageCode { get; set; }
    public string? SubjectTemplate { get; set; }
    public string BodyTemplate { get; set; } = string.Empty;
    public bool IsHtml { get; set; }
    public bool IsDefault { get; set; }
    public string Status { get; set; } = "Active";
    public byte[] RowVersion { get; set; } = [];
    public int TotalCount { get; set; }
}

public sealed class NotificationTemplateSaveCommand : NotificationTemplateRecord
{
    public Guid? ActorId { get; set; }
}

public sealed class NotificationTemplateVariableRecord
{
    public int Id { get; set; }
    public string TemplateType { get; set; } = string.Empty;
    public string VariableName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? ExampleValue { get; set; }
    public string Status { get; set; } = "Active";
}

public sealed class NotificationEnqueueCommand
{
    public Guid? HotelId { get; set; }
    public string EventCode { get; set; } = string.Empty;
    public string Channel { get; set; } = "Email";
    public string RecipientType { get; set; } = "Guest";
    public string? RecipientName { get; set; }
    public string RecipientAddress { get; set; } = string.Empty;
    public string? Subject { get; set; }
    public string Body { get; set; } = string.Empty;
    public Guid? TemplateId { get; set; }
    public string LanguageCode { get; set; } = "en-IN";
    public string? RelatedEntityType { get; set; }
    public Guid? RelatedEntityId { get; set; }
    public string Priority { get; set; } = "Normal";
    public DateTime? ScheduledOnUtc { get; set; }
    public int MaxAttempts { get; set; } = 3;
    public string? IdempotencyKey { get; set; }
    public Guid? CreatedBy { get; set; }
}

public sealed class NotificationQueueListCommand
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public Guid? HotelId { get; set; }
    public string? EventCode { get; set; }
    public string? Channel { get; set; }
    public string? QueueStatus { get; set; }
    public string? Recipient { get; set; }
    public DateTime? ScheduledFromUtc { get; set; }
    public DateTime? ScheduledToUtc { get; set; }
    public string? RelatedEntityType { get; set; }
    public Guid? RelatedEntityId { get; set; }
}

public sealed class NotificationQueueListResult
{
    public IReadOnlyList<NotificationQueueRecord> Items { get; set; } = [];
    public int TotalCount { get; set; }
}

public sealed class NotificationQueueRecord
{
    public Guid Id { get; set; }
    public Guid? HotelId { get; set; }
    public string EventCode { get; set; } = string.Empty;
    public string Channel { get; set; } = "Email";
    public string RecipientType { get; set; } = "Guest";
    public string? RecipientName { get; set; }
    public string RecipientAddress { get; set; } = string.Empty;
    public string? Subject { get; set; }
    public string Body { get; set; } = string.Empty;
    public Guid? TemplateId { get; set; }
    public string LanguageCode { get; set; } = "en-IN";
    public string? RelatedEntityType { get; set; }
    public Guid? RelatedEntityId { get; set; }
    public string Priority { get; set; } = "Normal";
    public string QueueStatus { get; set; } = "Pending";
    public DateTime ScheduledOnUtc { get; set; }
    public DateTime? SentOnUtc { get; set; }
    public int AttemptCount { get; set; }
    public int MaxAttempts { get; set; } = 3;
    public DateTime? LastAttemptOnUtc { get; set; }
    public string? LastError { get; set; }
    public string? ProviderName { get; set; }
    public string? ProviderMessageId { get; set; }
    public string? IdempotencyKey { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public int TotalCount { get; set; }
}

public sealed class NotificationClaimDueCommand
{
    public int BatchSize { get; set; } = 25;
    public DateTime NowUtc { get; set; } = DateTime.UtcNow;
    public int ProcessingTimeoutMinutes { get; set; } = 10;
}

public sealed class NotificationRetryFailedDueCommand
{
    public int BatchSize { get; set; } = 25;
    public DateTime NowUtc { get; set; } = DateTime.UtcNow;
}

public sealed class NotificationMarkSentCommand
{
    public Guid QueueId { get; set; }
    public string ProviderName { get; set; } = string.Empty;
    public string? ProviderMessageId { get; set; }
    public DateTime SentOnUtc { get; set; } = DateTime.UtcNow;
    public int? ExpectedAttemptCount { get; set; }
}

public sealed class NotificationMarkFailedCommand
{
    public Guid QueueId { get; set; }
    public string ProviderName { get; set; } = string.Empty;
    public string ErrorMessage { get; set; } = string.Empty;
    public DateTime FailedOnUtc { get; set; } = DateTime.UtcNow;
    public int RetryDelayMinutes { get; set; } = 5;
    public int? ExpectedAttemptCount { get; set; }
}

public sealed class NotificationLogListCommand
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public Guid? HotelId { get; set; }
    public DateTime? FromUtc { get; set; }
    public DateTime? ToUtc { get; set; }
    public string? EventCode { get; set; }
    public string? Channel { get; set; }
    public string? DeliveryStatus { get; set; }
    public string? Recipient { get; set; }
    public string? RelatedEntityType { get; set; }
    public Guid? RelatedEntityId { get; set; }
}

public sealed class NotificationLogListResult
{
    public IReadOnlyList<NotificationLogRecord> Items { get; set; } = [];
    public int TotalCount { get; set; }
}

public class NotificationLogRecord
{
    public Guid Id { get; set; }
    public Guid? QueueId { get; set; }
    public Guid? HotelId { get; set; }
    public string EventCode { get; set; } = string.Empty;
    public string Channel { get; set; } = string.Empty;
    public string RecipientType { get; set; } = string.Empty;
    public string? RecipientName { get; set; }
    public string RecipientAddress { get; set; } = string.Empty;
    public string? Subject { get; set; }
    public string? Body { get; set; }
    public Guid? TemplateId { get; set; }
    public string LanguageCode { get; set; } = "en-IN";
    public string? RelatedEntityType { get; set; }
    public Guid? RelatedEntityId { get; set; }
    public string DeliveryStatus { get; set; } = string.Empty;
    public string? ProviderName { get; set; }
    public string? ProviderMessageId { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime? SentOnUtc { get; set; }
    public DateTime? DeliveredOnUtc { get; set; }
    public DateTime? FailedOnUtc { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public int TotalCount { get; set; }
}

public sealed class NotificationCreateLogCommand : NotificationLogRecord
{
}

public class NotificationProviderSettingRecord
{
    public Guid Id { get; set; }
    public Guid? HotelId { get; set; }
    public string Channel { get; set; } = string.Empty;
    public string ProviderName { get; set; } = string.Empty;
    public string? ApiBaseUrl { get; set; }
    public string? ApiKeyReference { get; set; }
    public string? SecretReference { get; set; }
    public string? SenderName { get; set; }
    public string? SenderEmail { get; set; }
    public string? SenderPhone { get; set; }
    public string Environment { get; set; } = "Sandbox";
    public bool IsEnabled { get; set; }
    public string Status { get; set; } = "Active";
}

public sealed class NotificationProviderSettingSaveCommand : NotificationProviderSettingRecord
{
    public bool IsDefault { get; set; }
    public Guid? ActorId { get; set; }
}

public sealed class InAppNotificationListCommand
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public Guid? HotelId { get; set; }
    public Guid? UserId { get; set; }
    public bool? IsRead { get; set; }
    public string? Priority { get; set; }
    public string? EventCode { get; set; }
    public DateTime? FromUtc { get; set; }
    public DateTime? ToUtc { get; set; }
    public bool IncludeArchived { get; set; }
}

public sealed class InAppNotificationListResult
{
    public IReadOnlyList<InAppNotificationRecord> Items { get; set; } = [];
    public int TotalCount { get; set; }
}

public sealed class InAppNotificationRecord
{
    public Guid Id { get; set; }
    public Guid? HotelId { get; set; }
    public Guid UserId { get; set; }
    public string EventCode { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Priority { get; set; } = "Normal";
    public string? Severity { get; set; }
    public string? RelatedEntityType { get; set; }
    public Guid? RelatedEntityId { get; set; }
    public string? DeepLink { get; set; }
    public string? IdempotencyKey { get; set; }
    public bool IsRead { get; set; }
    public DateTime? ReadOnUtc { get; set; }
    public bool IsArchived { get; set; }
    public DateTime? ArchivedOnUtc { get; set; }
    public DateTime? DeliveredInAppOnUtc { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public int TotalCount { get; set; }
}

public sealed class InAppNotificationGetCommand
{
    public Guid Id { get; set; }
    public Guid? UserId { get; set; }
    public Guid? HotelId { get; set; }
}

public sealed class InAppNotificationCreateCommand
{
    public Guid? HotelId { get; set; }
    public Guid UserId { get; set; }
    public string EventCode { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Priority { get; set; } = "Normal";
    public string? Severity { get; set; }
    public string? RelatedEntityType { get; set; }
    public Guid? RelatedEntityId { get; set; }
    public string? DeepLink { get; set; }
    public string? IdempotencyKey { get; set; }
    public Guid? CreatedBy { get; set; }
}

public sealed class InAppUnreadCountCommand
{
    public Guid UserId { get; set; }
    public Guid? HotelId { get; set; }
}

public sealed class InAppNotificationBulkStateCommand
{
    public Guid UserId { get; set; }
    public Guid? HotelId { get; set; }
    public string? EventCode { get; set; }
    public Guid? ActorId { get; set; }
}

public sealed class InAppNotificationBulkUpdateResult
{
    public int UpdatedCount { get; set; }
    public int UnreadCount { get; set; }
}

public sealed class UserNotificationDeviceListCommand
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
    public Guid? UserId { get; set; }
    public Guid? CustomerAccountId { get; set; }
    public Guid? HotelId { get; set; }
    public bool? IsActive { get; set; }
    public string? PushProvider { get; set; }
}

public sealed class UserNotificationDeviceListResult
{
    public IReadOnlyList<UserNotificationDeviceRecord> Items { get; set; } = [];
    public int TotalCount { get; set; }
}

public sealed class UserNotificationDeviceRecord
{
    public Guid Id { get; set; }
    public Guid? UserId { get; set; }
    public Guid? CustomerAccountId { get; set; }
    public Guid? CustomerId { get; set; }
    public Guid? GuestId { get; set; }
    public Guid? HotelId { get; set; }
    public string DeviceToken { get; set; } = string.Empty;
    public string DeviceTokenHash { get; set; } = string.Empty;
    public string Platform { get; set; } = "Web";
    public string PushProvider { get; set; } = "FCM";
    public string? DeviceName { get; set; }
    public string? BrowserName { get; set; }
    public string? AppVersion { get; set; }
    public string? OsVersion { get; set; }
    public bool IsActive { get; set; }
    public DateTime? LastSeenOnUtc { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }
    public int TotalCount { get; set; }
}

public sealed class UserNotificationDeviceUpsertCommand
{
    public Guid? UserId { get; set; }
    public Guid? CustomerAccountId { get; set; }
    public Guid? CustomerId { get; set; }
    public Guid? GuestId { get; set; }
    public Guid? HotelId { get; set; }
    public string DeviceToken { get; set; } = string.Empty;
    public string DeviceTokenHash { get; set; } = string.Empty;
    public string Platform { get; set; } = "Web";
    public string PushProvider { get; set; } = "FCM";
    public string? DeviceName { get; set; }
    public string? BrowserName { get; set; }
    public string? AppVersion { get; set; }
    public string? OsVersion { get; set; }
}

public sealed class UserNotificationDeviceUnregisterCommand
{
    public Guid? UserId { get; set; }
    public Guid? CustomerAccountId { get; set; }
    public Guid? HotelId { get; set; }
    public Guid? DeviceId { get; set; }
    public string? DeviceTokenHash { get; set; }
}

public sealed class UserNotificationDeviceInvalidCommand
{
    public Guid DeviceId { get; set; }
    public string? Reason { get; set; }
}

public sealed class NotificationPreferenceListCommand
{
    public Guid? UserId { get; set; }
    public Guid? CustomerAccountId { get; set; }
    public Guid? HotelId { get; set; }
    public string? EventCode { get; set; }
}

public sealed class NotificationPreferenceListResult
{
    public IReadOnlyList<NotificationPreferenceRecord> Items { get; set; } = [];
    public int TotalCount { get; set; }
}

public class NotificationPreferenceRecord
{
    public Guid Id { get; set; }
    public Guid? UserId { get; set; }
    public Guid? CustomerAccountId { get; set; }
    public Guid? HotelId { get; set; }
    public string EventCode { get; set; } = string.Empty;
    public bool AllowInApp { get; set; } = true;
    public bool AllowPush { get; set; } = true;
    public bool AllowEmail { get; set; } = true;
    public bool AllowSms { get; set; } = true;
    public bool AllowWhatsApp { get; set; } = true;
    public bool IsMuted { get; set; }
    public DateTime? MutedUntilUtc { get; set; }
    public string PreferredLanguageCode { get; set; } = "en-IN";
    public DateTime CreatedOnUtc { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }
    public int TotalCount { get; set; }
}

public sealed class NotificationPreferenceSaveCommand : NotificationPreferenceRecord
{
    public Guid? ActorId { get; set; }
}

public sealed class NotificationReminderScheduleListCommand
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
    public Guid? HotelId { get; set; }
    public string? ReminderCode { get; set; }
    public string? Channel { get; set; }
    public string? Status { get; set; }
}

public sealed class NotificationReminderScheduleListResult
{
    public IReadOnlyList<NotificationReminderScheduleRecord> Items { get; set; } = [];
    public int TotalCount { get; set; }
}

public class NotificationReminderScheduleRecord
{
    public Guid Id { get; set; }
    public Guid HotelId { get; set; }
    public string ReminderCode { get; set; } = string.Empty;
    public string ReminderName { get; set; } = string.Empty;
    public string EventCode { get; set; } = string.Empty;
    public string Channel { get; set; } = "Email";
    public string RecipientType { get; set; } = "Guest";
    public string TriggerType { get; set; } = string.Empty;
    public int OffsetMinutes { get; set; }
    public bool IsEnabled { get; set; }
    public string Status { get; set; } = "Active";
    public DateTime CreatedOnUtc { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }
    public int TotalCount { get; set; }
}

public sealed class NotificationReminderScheduleSaveCommand : NotificationReminderScheduleRecord
{
    public Guid? ActorId { get; set; }
}

public sealed class ManagerSummaryScheduleListResult
{
    public IReadOnlyList<ManagerSummaryScheduleRecord> Items { get; set; } = [];
    public int TotalCount { get; set; }
}

public class ManagerSummaryScheduleRecord
{
    public Guid Id { get; set; }
    public Guid HotelId { get; set; }
    public string ScheduleName { get; set; } = string.Empty;
    public TimeOnly SendTimeLocal { get; set; }
    public string SummaryPeriod { get; set; } = "PreviousDay";
    public string Channel { get; set; } = "Email";
    public Guid? RecipientUserId { get; set; }
    public string? RecipientEmail { get; set; }
    public string? RecipientMobile { get; set; }
    public bool IsEnabled { get; set; }
    public string Status { get; set; } = "Active";
    public int TotalCount { get; set; }
}

public sealed class ManagerSummaryScheduleSaveCommand : ManagerSummaryScheduleRecord
{
    public Guid? ActorId { get; set; }
}

public sealed class NotificationRuleListCommand
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
    public Guid? HotelId { get; set; }
    public string? EventCode { get; set; }
    public string? Channel { get; set; }
    public string? RecipientType { get; set; }
    public string? Status { get; set; }
}

public sealed class NotificationRuleListResult
{
    public IReadOnlyList<NotificationRuleRecord> Items { get; set; } = [];
    public int TotalCount { get; set; }
}

public class NotificationRuleRecord
{
    public Guid Id { get; set; }
    public Guid HotelId { get; set; }
    public string EventCode { get; set; } = string.Empty;
    public string Channel { get; set; } = "Email";
    public string RecipientType { get; set; } = "Guest";
    public Guid? TemplateId { get; set; }
    public bool IsEnabled { get; set; }
    public bool SendImmediately { get; set; }
    public int? DelayMinutes { get; set; }
    public string Status { get; set; } = "Active";
    public int TotalCount { get; set; }
}

public sealed class NotificationRuleSaveCommand : NotificationRuleRecord
{
    public Guid? ActorId { get; set; }
}
