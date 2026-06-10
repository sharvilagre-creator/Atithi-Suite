namespace AtithiSuite.Application.DTOs.Communication;

public static class NotificationPermissions
{
    public const string TemplateView = "notification.template.view";
    public const string TemplateCreate = "notification.template.create";
    public const string TemplateEdit = "notification.template.edit";
    public const string TemplateDelete = "notification.template.delete";
    public const string TemplateTest = "notification.template.test";
    public const string QueueView = "notification.queue.view";
    public const string QueueRetry = "notification.queue.retry";
    public const string QueueCancel = "notification.queue.cancel";
    public const string LogView = "notification.log.view";
    public const string LogResend = "notification.log.resend";
    public const string InAppView = "notification.in-app.view";
    public const string InAppSend = "notification.in-app.send";
    public const string PushDevicesManage = "notification.push-devices.manage";
    public const string PreferencesManage = "notification.preferences.manage";
    public const string RulesManage = "notification.rules.manage";
    public const string RemindersManage = "notification.reminders.manage";
    public const string ManualSend = "notification.manual-send";
    public const string ProviderSettingsManage = "notification.provider-settings.manage";
}

public sealed class NotificationDashboardQuery
{
    public Guid? HotelId { get; set; }
}

public sealed class NotificationDashboardResponse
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

public sealed class NotificationTemplatePreviewRequest
{
    public string? LanguageCode { get; set; }
    public Dictionary<string, string?> Variables { get; set; } = [];
}

public sealed class NotificationTemplatePreviewResponse
{
    public string LanguageCode { get; set; } = "en-IN";
    public string? Subject { get; set; }
    public string Body { get; set; } = string.Empty;
    public IReadOnlyList<string> MissingVariables { get; set; } = [];
    public IReadOnlyList<string> Warnings { get; set; } = [];
}

public sealed class NotificationTemplateTestSendRequest
{
    public string RecipientAddress { get; set; } = string.Empty;
    public string? RecipientName { get; set; }
    public string? LanguageCode { get; set; }
    public Dictionary<string, string?> Variables { get; set; } = [];
}

public sealed class NotificationQueueListQuery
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

public sealed class NotificationQueueListResponse
{
    public IReadOnlyList<NotificationQueueItemDto> Items { get; set; } = [];
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}

public class NotificationQueueItemDto
{
    public Guid Id { get; set; }
    public Guid? HotelId { get; set; }
    public string EventCode { get; set; } = string.Empty;
    public string Channel { get; set; } = string.Empty;
    public string RecipientType { get; set; } = string.Empty;
    public string? RecipientName { get; set; }
    public string RecipientAddress { get; set; } = string.Empty;
    public string? Subject { get; set; }
    public Guid? TemplateId { get; set; }
    public string LanguageCode { get; set; } = "en-IN";
    public string? RelatedEntityType { get; set; }
    public Guid? RelatedEntityId { get; set; }
    public string Priority { get; set; } = "Normal";
    public string QueueStatus { get; set; } = "Pending";
    public DateTime ScheduledOnUtc { get; set; }
    public DateTime? SentOnUtc { get; set; }
    public int AttemptCount { get; set; }
    public int MaxAttempts { get; set; }
    public string? LastError { get; set; }
    public string? ProviderName { get; set; }
    public string? ProviderMessageId { get; set; }
    public DateTime CreatedOnUtc { get; set; }
}

public sealed class NotificationQueueDetailDto : NotificationQueueItemDto
{
    public string Body { get; set; } = string.Empty;
    public IReadOnlyList<NotificationAttachmentDto> Attachments { get; set; } = [];
}

public sealed class NotificationLogListQuery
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

public sealed class NotificationLogListResponse
{
    public IReadOnlyList<NotificationLogDto> Items { get; set; } = [];
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}

public class NotificationLogDto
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
}

public sealed class NotificationLogDetailDto : NotificationLogDto
{
    public string? Body { get; set; }
}

public sealed class NotificationAttachmentDto
{
    public Guid Id { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string? FileUrl { get; set; }
    public string? FileStoragePath { get; set; }
    public string? ContentType { get; set; }
    public long? FileSizeInBytes { get; set; }
}

public sealed class NotificationActionRequest
{
    public string? Reason { get; set; }
}

public sealed class ManualNotificationRequest
{
    public Guid? HotelId { get; set; }
    public string Channel { get; set; } = "Email";
    public string RecipientType { get; set; } = "Guest";
    public Guid? RecipientUserId { get; set; }
    public string? RecipientName { get; set; }
    public string RecipientAddress { get; set; } = string.Empty;
    public Guid? TemplateId { get; set; }
    public string? LanguageCode { get; set; }
    public string? Subject { get; set; }
    public string? Message { get; set; }
    public string? RelatedEntityType { get; set; }
    public Guid? RelatedEntityId { get; set; }
    public Dictionary<string, string?> Variables { get; set; } = [];
}

public sealed class NotificationOperationResponse
{
    public Guid? QueueId { get; set; }
    public string QueueStatus { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}

public sealed class NotificationProviderLookupDto
{
    public Guid? Id { get; set; }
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
    public string Status { get; set; } = string.Empty;
}

public sealed class NotificationProviderSettingsRequest
{
    public Guid? Id { get; set; }
    public Guid? HotelId { get; set; }
    public string Channel { get; set; } = "Email";
    public string ProviderName { get; set; } = string.Empty;
    public string? ApiBaseUrl { get; set; }
    public string? ApiKeyReference { get; set; }
    public string? SecretReference { get; set; }
    public string? SenderName { get; set; }
    public string? SenderEmail { get; set; }
    public string? SenderPhone { get; set; }
    public string Environment { get; set; } = "Sandbox";
    public bool IsDefault { get; set; }
    public bool IsEnabled { get; set; } = true;
    public string Status { get; set; } = "Active";
}

public sealed class InAppNotificationListQuery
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

public sealed class InAppNotificationListResponse
{
    public IReadOnlyList<InAppNotificationDto> Items { get; set; } = [];
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}

public sealed class InAppNotificationDto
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
    public bool IsRead { get; set; }
    public DateTime? ReadOnUtc { get; set; }
    public bool IsArchived { get; set; }
    public DateTime? ArchivedOnUtc { get; set; }
    public DateTime? DeliveredInAppOnUtc { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public int TotalCount { get; set; }
}

public sealed class CreateInAppNotificationRequest
{
    public Guid? HotelId { get; set; }
    public Guid UserId { get; set; }
    public string EventCode { get; set; } = "BROADCAST_MESSAGE";
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Priority { get; set; } = "Normal";
    public string? Severity { get; set; }
    public string? RelatedEntityType { get; set; }
    public Guid? RelatedEntityId { get; set; }
    public string? DeepLink { get; set; }
    public string? IdempotencyKey { get; set; }
}

public sealed class NotificationReminderScheduleListQuery
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
    public Guid? HotelId { get; set; }
    public string? ReminderCode { get; set; }
    public string? Channel { get; set; }
    public string? Status { get; set; }
}

public sealed class NotificationReminderScheduleListResponse
{
    public IReadOnlyList<NotificationReminderScheduleDto> Items { get; set; } = [];
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}

public sealed class NotificationReminderScheduleDto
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
}

public sealed class UpsertNotificationReminderScheduleRequest
{
    public Guid? Id { get; set; }
    public Guid HotelId { get; set; }
    public string ReminderCode { get; set; } = string.Empty;
    public string ReminderName { get; set; } = string.Empty;
    public string EventCode { get; set; } = string.Empty;
    public string Channel { get; set; } = "Email";
    public string RecipientType { get; set; } = "Guest";
    public string TriggerType { get; set; } = "BeforeCheckIn";
    public int OffsetMinutes { get; set; }
    public bool IsEnabled { get; set; } = true;
    public string Status { get; set; } = "Active";
}

public sealed class ManagerSummaryScheduleListResponse
{
    public IReadOnlyList<ManagerSummaryScheduleDto> Items { get; set; } = [];
    public int TotalCount { get; set; }
}

public sealed class ManagerSummaryScheduleDto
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
}

public sealed class UpsertManagerSummaryScheduleRequest
{
    public Guid? Id { get; set; }
    public Guid HotelId { get; set; }
    public string ScheduleName { get; set; } = string.Empty;
    public TimeOnly SendTimeLocal { get; set; } = new(8, 0);
    public string SummaryPeriod { get; set; } = "PreviousDay";
    public string Channel { get; set; } = "Email";
    public Guid? RecipientUserId { get; set; }
    public string? RecipientEmail { get; set; }
    public string? RecipientMobile { get; set; }
    public bool IsEnabled { get; set; } = true;
    public string Status { get; set; } = "Active";
}

public sealed class NotificationRuleListQuery
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
    public Guid? HotelId { get; set; }
    public string? EventCode { get; set; }
    public string? Channel { get; set; }
    public string? RecipientType { get; set; }
    public string? Status { get; set; }
}

public sealed class NotificationRuleListResponse
{
    public IReadOnlyList<NotificationRuleDto> Items { get; set; } = [];
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}

public sealed class NotificationRuleDto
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

public sealed class UpsertNotificationRuleRequest
{
    public Guid? Id { get; set; }
    public Guid HotelId { get; set; }
    public string EventCode { get; set; } = string.Empty;
    public string Channel { get; set; } = "Email";
    public string RecipientType { get; set; } = "Guest";
    public Guid? TemplateId { get; set; }
    public bool IsEnabled { get; set; } = true;
    public bool SendImmediately { get; set; } = true;
    public int? DelayMinutes { get; set; }
    public string Status { get; set; } = "Active";
}
