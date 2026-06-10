using AtithiSuite.Application.DTOs.Communication;
using AtithiSuite.Application.Services.Localization;
using AtithiSuite.Core.Interfaces;
using System.Security.Cryptography;
using System.Text;

namespace AtithiSuite.Application.Services;

public interface INotificationService
{
    Task<NotificationDashboardResponse> GetDashboardAsync(NotificationDashboardQuery query, CancellationToken cancellationToken = default);
    Task<NotificationQueueListResponse> GetQueueAsync(NotificationQueueListQuery query, CancellationToken cancellationToken = default);
    Task<NotificationQueueDetailDto> GetQueueItemAsync(Guid id, CancellationToken cancellationToken = default);
    Task<NotificationOperationResponse> RetryQueueItemAsync(Guid id, Guid actorId, string? reason, CancellationToken cancellationToken = default);
    Task<NotificationOperationResponse> CancelQueueItemAsync(Guid id, Guid actorId, string? reason, CancellationToken cancellationToken = default);
    Task<NotificationOperationResponse> MarkQueueItemSkippedAsync(Guid id, Guid actorId, string? reason, CancellationToken cancellationToken = default);
    Task<NotificationLogListResponse> GetLogsAsync(NotificationLogListQuery query, CancellationToken cancellationToken = default);
    Task<NotificationLogDetailDto> GetLogAsync(Guid id, CancellationToken cancellationToken = default);
    Task<NotificationOperationResponse> ResendLogAsync(Guid id, Guid actorId, string? reason, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<NotificationProviderLookupDto>> GetProviderLookupsAsync(Guid? hotelId, string? channel, CancellationToken cancellationToken = default);
    Task<NotificationProviderLookupDto> SaveProviderSettingsAsync(NotificationProviderSettingsRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<NotificationOperationResponse> SendManualAsync(ManualNotificationRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<NotificationUnreadCountResponse> GetUnreadCountAsync(Guid? hotelId, Guid actorId, CancellationToken cancellationToken = default);
    Task<InAppNotificationListResponse> GetInAppNotificationsAsync(InAppNotificationListQuery query, Guid actorId, CancellationToken cancellationToken = default);
    Task<InAppNotificationDto> GetInAppNotificationAsync(Guid id, Guid actorId, CancellationToken cancellationToken = default);
    Task<InAppNotificationDto> CreateInAppNotificationAsync(CreateInAppNotificationRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<InAppNotificationDto> MarkInAppNotificationReadAsync(Guid id, Guid actorId, CancellationToken cancellationToken = default);
    Task<InAppNotificationDto> MarkInAppNotificationUnreadAsync(Guid id, Guid actorId, CancellationToken cancellationToken = default);
    Task<InAppNotificationBulkActionResponse> MarkAllInAppNotificationsReadAsync(InAppNotificationBulkActionRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<InAppNotificationDto> ArchiveInAppNotificationAsync(Guid id, Guid actorId, CancellationToken cancellationToken = default);
    Task<InAppNotificationBulkActionResponse> ArchiveAllInAppNotificationsAsync(InAppNotificationBulkActionRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<PushDeviceListResponse> GetPushDevicesAsync(Guid actorId, CancellationToken cancellationToken = default);
    Task<PushDeviceDto> RegisterPushDeviceAsync(PushDeviceRegistrationRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task UnregisterPushDeviceAsync(PushDeviceUnregisterRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<PushTestResponse> SendPushTestAsync(PushTestRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<NotificationPreferenceListResponse> GetPreferencesAsync(string? eventCode, Guid actorId, CancellationToken cancellationToken = default);
    Task<NotificationPreferenceDto> SavePreferenceAsync(NotificationPreferenceUpsertRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<NotificationReminderScheduleListResponse> GetReminderSchedulesAsync(NotificationReminderScheduleListQuery query, CancellationToken cancellationToken = default);
    Task<NotificationReminderScheduleDto> SaveReminderScheduleAsync(UpsertNotificationReminderScheduleRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<ManagerSummaryScheduleListResponse> GetManagerSummarySchedulesAsync(Guid? hotelId, CancellationToken cancellationToken = default);
    Task<ManagerSummaryScheduleDto> SaveManagerSummaryScheduleAsync(UpsertManagerSummaryScheduleRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<NotificationRuleListResponse> GetRulesAsync(NotificationRuleListQuery query, CancellationToken cancellationToken = default);
    Task<NotificationRuleDto> SaveRuleAsync(UpsertNotificationRuleRequest request, Guid actorId, CancellationToken cancellationToken = default);
}

public sealed class NotificationService : INotificationService
{
    private static readonly HashSet<string> Channels = new(StringComparer.OrdinalIgnoreCase) { "Email", "SMS", "WhatsApp", "Push", "InApp" };
    private static readonly HashSet<string> QueueStatuses = new(StringComparer.OrdinalIgnoreCase) { "Pending", "Processing", "Sent", "Failed", "Cancelled", "Skipped" };
    private static readonly HashSet<string> DeliveryStatuses = new(StringComparer.OrdinalIgnoreCase) { "Sent", "Delivered", "Failed", "Skipped", "Cancelled", "InvalidToken" };
    private static readonly HashSet<string> Priorities = new(StringComparer.OrdinalIgnoreCase) { "Low", "Normal", "High", "Urgent" };
    private static readonly HashSet<string> Statuses = new(StringComparer.OrdinalIgnoreCase) { "Active", "Inactive" };
    private static readonly HashSet<string> RecipientTypes = new(StringComparer.OrdinalIgnoreCase) { "Guest", "Customer", "Staff", "Manager", "Department", "User" };
    private static readonly HashSet<string> TriggerTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "BeforeCheckIn",
        "OnCheckInDate",
        "BeforeCheckout",
        "OnCheckoutDate",
        "BeforeHoldExpiry",
        "AfterTaskAssigned",
        "BeforeTaskDue",
        "DailyTime"
    };
    private static readonly HashSet<string> ProviderEnvironments = new(StringComparer.OrdinalIgnoreCase) { "Sandbox", "Production" };
    private static readonly HashSet<string> SummaryPeriods = new(StringComparer.OrdinalIgnoreCase) { "PreviousDay", "CurrentDay", "CurrentMonth" };
    private readonly INotificationRepository _repository;
    private readonly INotificationRenderingService _renderer;
    private readonly IAuditLogService? _auditLogService;
    private readonly IRealtimeNotificationSender? _realtimeSender;
    private readonly IPushNotificationSender? _pushSender;

    public NotificationService(
        INotificationRepository repository,
        INotificationRenderingService renderer,
        IAuditLogService? auditLogService = null,
        IRealtimeNotificationSender? realtimeSender = null,
        IPushNotificationSender? pushSender = null)
    {
        _repository = repository;
        _renderer = renderer;
        _auditLogService = auditLogService;
        _realtimeSender = realtimeSender;
        _pushSender = pushSender;
    }

    public async Task<NotificationDashboardResponse> GetDashboardAsync(NotificationDashboardQuery query, CancellationToken cancellationToken = default)
    {
        var record = await _repository.GetDashboardAsync(query.HotelId, cancellationToken);
        return new NotificationDashboardResponse
        {
            PendingCount = record.PendingCount,
            FailedCount = record.FailedCount,
            SentTodayCount = record.SentTodayCount,
            SkippedTodayCount = record.SkippedTodayCount,
            UnreadInAppCount = record.UnreadInAppCount,
            ActiveTemplateCount = record.ActiveTemplateCount,
            ActiveRuleCount = record.ActiveRuleCount,
            EnabledReminderCount = record.EnabledReminderCount
        };
    }

    public async Task<NotificationQueueListResponse> GetQueueAsync(NotificationQueueListQuery query, CancellationToken cancellationToken = default)
    {
        ValidateChannel(query.Channel);
        ValidateChoice(query.QueueStatus, QueueStatuses, "queueStatus");
        var page = Page(query.Page);
        var pageSize = PageSize(query.PageSize);
        var result = await _repository.GetQueueAsync(new NotificationQueueListCommand
        {
            Page = page,
            PageSize = pageSize,
            HotelId = query.HotelId,
            EventCode = NormalizeOptional(query.EventCode),
            Channel = NormalizeOptional(query.Channel),
            QueueStatus = NormalizeOptional(query.QueueStatus),
            Recipient = NormalizeOptional(query.Recipient),
            ScheduledFromUtc = query.ScheduledFromUtc,
            ScheduledToUtc = query.ScheduledToUtc,
            RelatedEntityType = NormalizeOptional(query.RelatedEntityType),
            RelatedEntityId = query.RelatedEntityId
        }, cancellationToken);

        return new NotificationQueueListResponse
        {
            Items = result.Items.Select(Map).ToList(),
            TotalCount = result.TotalCount,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<NotificationQueueDetailDto> GetQueueItemAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (id == Guid.Empty) throw NotificationValidationException.For("id", "Queue item is required.");
        var record = await _repository.GetQueueItemAsync(id, cancellationToken);
        return record is null ? throw new NotificationNotFoundException("Notification queue item was not found.") : MapDetail(record);
    }

    public async Task<NotificationOperationResponse> RetryQueueItemAsync(Guid id, Guid actorId, string? reason, CancellationToken cancellationToken = default)
    {
        var record = await _repository.RetryAsync(id, actorId, NormalizeOptional(reason), cancellationToken);
        return record is null ? throw new NotificationNotFoundException("Notification queue item was not found.") : Operation(record, "Notification queued for retry.");
    }

    public async Task<NotificationOperationResponse> CancelQueueItemAsync(Guid id, Guid actorId, string? reason, CancellationToken cancellationToken = default)
    {
        var record = await _repository.CancelAsync(id, actorId, NormalizeOptional(reason), cancellationToken);
        return record is null ? throw new NotificationNotFoundException("Notification queue item was not found.") : Operation(record, "Notification cancelled.");
    }

    public async Task<NotificationOperationResponse> MarkQueueItemSkippedAsync(Guid id, Guid actorId, string? reason, CancellationToken cancellationToken = default)
    {
        var record = await _repository.MarkSkippedAsync(id, actorId, NormalizeOptional(reason), cancellationToken);
        return record is null ? throw new NotificationNotFoundException("Notification queue item was not found.") : Operation(record, "Notification marked skipped.");
    }

    public async Task<NotificationLogListResponse> GetLogsAsync(NotificationLogListQuery query, CancellationToken cancellationToken = default)
    {
        ValidateChannel(query.Channel);
        ValidateChoice(query.DeliveryStatus, DeliveryStatuses, "deliveryStatus");
        var page = Page(query.Page);
        var pageSize = PageSize(query.PageSize);
        var result = await _repository.GetLogsAsync(new NotificationLogListCommand
        {
            Page = page,
            PageSize = pageSize,
            HotelId = query.HotelId,
            FromUtc = query.FromUtc,
            ToUtc = query.ToUtc,
            EventCode = NormalizeOptional(query.EventCode),
            Channel = NormalizeOptional(query.Channel),
            DeliveryStatus = NormalizeOptional(query.DeliveryStatus),
            Recipient = NormalizeOptional(query.Recipient),
            RelatedEntityType = NormalizeOptional(query.RelatedEntityType),
            RelatedEntityId = query.RelatedEntityId
        }, cancellationToken);

        return new NotificationLogListResponse
        {
            Items = result.Items.Select(Map).ToList(),
            TotalCount = result.TotalCount,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<NotificationLogDetailDto> GetLogAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (id == Guid.Empty) throw NotificationValidationException.For("id", "Notification log is required.");
        var record = await _repository.GetLogAsync(id, cancellationToken);
        return record is null ? throw new NotificationNotFoundException("Notification log was not found.") : MapDetail(record);
    }

    public async Task<NotificationOperationResponse> ResendLogAsync(Guid id, Guid actorId, string? reason, CancellationToken cancellationToken = default)
    {
        var record = await _repository.ResendLogAsync(id, actorId, NormalizeOptional(reason), cancellationToken);
        return record is null ? throw new NotificationNotFoundException("Notification log was not found.") : Operation(record, "Notification queued for resend.");
    }

    public async Task<IReadOnlyList<NotificationProviderLookupDto>> GetProviderLookupsAsync(Guid? hotelId, string? channel, CancellationToken cancellationToken = default)
    {
        ValidateChannel(channel);
        var rows = await _repository.GetProviderSettingsAsync(hotelId, NormalizeOptional(channel), cancellationToken);
        return rows.Select(MapProvider).ToList();
    }

    public async Task<NotificationProviderLookupDto> SaveProviderSettingsAsync(NotificationProviderSettingsRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        ValidateChannel(request.Channel);
        ValidateChoice(request.Environment, ProviderEnvironments, "environment");
        ValidateChoice(request.Status, Statuses, "status");
        ValidateRequired(request.ProviderName, "Provider name is required.", "providerName");

        var record = await _repository.SaveProviderSettingAsync(new NotificationProviderSettingSaveCommand
        {
            Id = request.Id ?? Guid.Empty,
            HotelId = request.HotelId,
            Channel = NormalizeChoice(request.Channel, Channels, "channel"),
            ProviderName = request.ProviderName.Trim(),
            ApiBaseUrl = NormalizeOptional(request.ApiBaseUrl),
            ApiKeyReference = NormalizeOptional(request.ApiKeyReference),
            SecretReference = NormalizeOptional(request.SecretReference),
            SenderName = NormalizeOptional(request.SenderName),
            SenderEmail = NormalizeOptional(request.SenderEmail),
            SenderPhone = NormalizeOptional(request.SenderPhone),
            Environment = NormalizeChoice(request.Environment, ProviderEnvironments, "environment"),
            IsDefault = request.IsDefault,
            IsEnabled = request.IsEnabled,
            Status = NormalizeChoice(request.Status, Statuses, "status"),
            ActorId = actorId
        }, cancellationToken);

        if (record is null)
        {
            throw new NotificationNotFoundException("Provider settings were not saved.");
        }

        await AuditLogWriter.WriteAsync(_auditLogService, "NotificationProviderSetting", AuditLogWriter.Update, actorId, record.HotelId, record.Id, newValue: new
        {
            record.Id,
            record.HotelId,
            record.Channel,
            record.ProviderName,
            record.Environment,
            request.IsDefault,
            record.IsEnabled,
            record.Status
        }, cancellationToken: cancellationToken);

        return MapProvider(record);
    }

    public async Task<NotificationOperationResponse> SendManualAsync(ManualNotificationRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var channel = NormalizeChoice(request.Channel, Channels, "channel");
        ValidateChoice(request.RecipientType, RecipientTypes, "recipientType");
        ValidateRequired(request.RecipientAddress, "Recipient address is required.", "recipientAddress");

        string? subject = NormalizeOptional(request.Subject);
        var body = NormalizeOptional(request.Message);
        Guid? templateId = null;
        var languageCode = LocalizationService.NormalizeLanguageCode(request.LanguageCode);

        if (request.TemplateId.HasValue)
        {
            var template = await _repository.GetTemplateAsync(request.TemplateId.Value, cancellationToken)
                ?? throw new NotificationNotFoundException("Notification template was not found.");
            template = await _repository.FindTemplateAsync(new NotificationTemplateLookupCommand
            {
                HotelId = request.HotelId ?? template.HotelId,
                TemplateCode = template.TemplateCode,
                Channel = template.Channel,
                LanguageCode = languageCode
            }, cancellationToken) ?? template;
            var rendered = _renderer.RenderProduction(template, request.Variables);
            templateId = template.Id;
            languageCode = rendered.LanguageCode;
            subject ??= rendered.Subject;
            body ??= rendered.Body;
        }

        ValidateRequired(body, "Message is required.", "message");
        if (channel.Equals("Email", StringComparison.OrdinalIgnoreCase))
        {
            ValidateRequired(subject, "Subject is required for Email.", "subject");
        }

        var queued = await _repository.EnqueueAsync(new NotificationEnqueueCommand
        {
            HotelId = request.HotelId,
            EventCode = "MANUAL_SEND",
            Channel = channel,
            RecipientType = NormalizeChoice(request.RecipientType, RecipientTypes, "recipientType"),
            RecipientName = NormalizeOptional(request.RecipientName),
            RecipientAddress = request.RecipientAddress.Trim(),
            Subject = subject,
            Body = body!,
            TemplateId = templateId,
            LanguageCode = languageCode,
            RelatedEntityType = NormalizeOptional(request.RelatedEntityType),
            RelatedEntityId = request.RelatedEntityId,
            Priority = "Normal",
            ScheduledOnUtc = DateTime.UtcNow,
            IdempotencyKey = $"manual:{Guid.NewGuid():N}",
            CreatedBy = actorId
        }, cancellationToken);

        return queued is null ? throw new NotificationNotFoundException("Notification could not be queued.") : Operation(queued, "Manual notification queued.");
    }

    public async Task<NotificationUnreadCountResponse> GetUnreadCountAsync(Guid? hotelId, Guid actorId, CancellationToken cancellationToken = default)
    {
        if (actorId == Guid.Empty) throw NotificationValidationException.For("userId", "Authenticated user is required.");
        var unreadCount = await _repository.GetUnreadInAppCountAsync(new InAppUnreadCountCommand
        {
            UserId = actorId,
            HotelId = hotelId
        }, cancellationToken);
        return new NotificationUnreadCountResponse { UnreadCount = unreadCount };
    }

    public async Task<InAppNotificationListResponse> GetInAppNotificationsAsync(InAppNotificationListQuery query, Guid actorId, CancellationToken cancellationToken = default)
    {
        ValidateChoice(query.Priority, Priorities, "priority");
        var page = Page(query.Page);
        var pageSize = PageSize(query.PageSize);
        var result = await _repository.GetInAppNotificationsAsync(new InAppNotificationListCommand
        {
            Page = page,
            PageSize = pageSize,
            HotelId = query.HotelId,
            UserId = actorId == Guid.Empty ? null : actorId,
            IsRead = query.IsRead,
            Priority = NormalizeOptional(query.Priority),
            EventCode = NormalizeOptional(query.EventCode),
            FromUtc = query.FromUtc,
            ToUtc = query.ToUtc,
            IncludeArchived = query.IncludeArchived
        }, cancellationToken);

        return new InAppNotificationListResponse
        {
            Items = result.Items.Select(Map).ToList(),
            TotalCount = result.TotalCount,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<InAppNotificationDto> GetInAppNotificationAsync(Guid id, Guid actorId, CancellationToken cancellationToken = default)
    {
        if (id == Guid.Empty) throw NotificationValidationException.For("id", "In-app notification is required.");
        var record = await _repository.GetInAppNotificationAsync(new InAppNotificationGetCommand
        {
            Id = id,
            UserId = actorId == Guid.Empty ? null : actorId
        }, cancellationToken);
        return record is null ? throw new NotificationNotFoundException("In-app notification was not found.") : Map(record);
    }

    public async Task<InAppNotificationDto> CreateInAppNotificationAsync(CreateInAppNotificationRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        ValidateRequired(request.EventCode, "Event code is required.", "eventCode");
        ValidateRequired(request.Title, "Title is required.", "title");
        ValidateRequired(request.Message, "Message is required.", "message");
        ValidateChoice(request.Priority, Priorities, "priority");
        if (request.UserId == Guid.Empty) throw NotificationValidationException.For("userId", "Recipient user is required.");

        var record = await _repository.CreateInAppNotificationAsync(new InAppNotificationCreateCommand
        {
            HotelId = request.HotelId,
            UserId = request.UserId,
            EventCode = request.EventCode.Trim().ToUpperInvariant(),
            Title = request.Title.Trim(),
            Message = request.Message.Trim(),
            Priority = NormalizeChoice(request.Priority, Priorities, "priority"),
            Severity = NormalizeOptional(request.Severity),
            RelatedEntityType = NormalizeOptional(request.RelatedEntityType),
            RelatedEntityId = request.RelatedEntityId,
            DeepLink = NormalizeOptional(request.DeepLink),
            IdempotencyKey = NormalizeOptional(request.IdempotencyKey),
            CreatedBy = actorId == Guid.Empty ? null : actorId
        }, cancellationToken);

        if (record is null)
        {
            throw new NotificationNotFoundException("In-app notification was not created.");
        }

        await PublishRealtimeNotificationAsync(record, cancellationToken);
        return Map(record);
    }

    public async Task<InAppNotificationDto> MarkInAppNotificationReadAsync(Guid id, Guid actorId, CancellationToken cancellationToken = default)
    {
        if (id == Guid.Empty) throw NotificationValidationException.For("id", "In-app notification is required.");
        var record = await _repository.MarkInAppNotificationReadAsync(id, actorId, cancellationToken);
        if (record is null)
        {
            throw new NotificationNotFoundException("In-app notification was not found.");
        }

        await PublishReadStateAsync(record, cancellationToken);
        return Map(record);
    }

    public async Task<InAppNotificationDto> MarkInAppNotificationUnreadAsync(Guid id, Guid actorId, CancellationToken cancellationToken = default)
    {
        if (id == Guid.Empty) throw NotificationValidationException.For("id", "In-app notification is required.");
        var record = await _repository.MarkInAppNotificationUnreadAsync(id, actorId, cancellationToken);
        if (record is null)
        {
            throw new NotificationNotFoundException("In-app notification was not found.");
        }

        await PublishReadStateAsync(record, cancellationToken);
        return Map(record);
    }

    public async Task<InAppNotificationBulkActionResponse> MarkAllInAppNotificationsReadAsync(InAppNotificationBulkActionRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        if (actorId == Guid.Empty) throw NotificationValidationException.For("userId", "Authenticated user is required.");
        var result = await _repository.MarkAllInAppNotificationsReadAsync(new InAppNotificationBulkStateCommand
        {
            UserId = actorId,
            HotelId = request.HotelId,
            EventCode = NormalizeOptional(request.EventCode),
            ActorId = actorId
        }, cancellationToken);
        await SendUnreadCountAsync(actorId, result.UnreadCount, cancellationToken);
        return new InAppNotificationBulkActionResponse { UpdatedCount = result.UpdatedCount, UnreadCount = result.UnreadCount };
    }

    public async Task<InAppNotificationDto> ArchiveInAppNotificationAsync(Guid id, Guid actorId, CancellationToken cancellationToken = default)
    {
        if (id == Guid.Empty) throw NotificationValidationException.For("id", "In-app notification is required.");
        var record = await _repository.ArchiveInAppNotificationAsync(id, actorId, cancellationToken);
        if (record is null)
        {
            throw new NotificationNotFoundException("In-app notification was not found.");
        }

        await PublishReadStateAsync(record, cancellationToken);
        return Map(record);
    }

    public async Task<InAppNotificationBulkActionResponse> ArchiveAllInAppNotificationsAsync(InAppNotificationBulkActionRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        if (actorId == Guid.Empty) throw NotificationValidationException.For("userId", "Authenticated user is required.");
        var result = await _repository.ArchiveAllInAppNotificationsAsync(new InAppNotificationBulkStateCommand
        {
            UserId = actorId,
            HotelId = request.HotelId,
            EventCode = NormalizeOptional(request.EventCode),
            ActorId = actorId
        }, cancellationToken);
        await SendUnreadCountAsync(actorId, result.UnreadCount, cancellationToken);
        return new InAppNotificationBulkActionResponse { UpdatedCount = result.UpdatedCount, UnreadCount = result.UnreadCount };
    }

    public async Task<PushDeviceListResponse> GetPushDevicesAsync(Guid actorId, CancellationToken cancellationToken = default)
    {
        if (actorId == Guid.Empty) throw NotificationValidationException.For("userId", "Authenticated user is required.");
        var result = await _repository.ListUserNotificationDevicesAsync(new UserNotificationDeviceListCommand
        {
            UserId = actorId,
            Page = 1,
            PageSize = 100
        }, cancellationToken);

        return new PushDeviceListResponse
        {
            Items = result.Items.Select(Map).ToList(),
            TotalCount = result.TotalCount
        };
    }

    public async Task<PushDeviceDto> RegisterPushDeviceAsync(PushDeviceRegistrationRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        if (actorId == Guid.Empty) throw NotificationValidationException.For("userId", "Authenticated user is required.");
        ValidateRequired(request.DeviceToken, "Device token is required.", "deviceToken");
        ValidateRequired(request.Platform, "Platform is required.", "platform");
        ValidateRequired(request.PushProvider, "Push provider is required.", "pushProvider");

        var record = await _repository.UpsertUserNotificationDeviceAsync(new UserNotificationDeviceUpsertCommand
        {
            UserId = actorId,
            HotelId = request.HotelId,
            DeviceToken = request.DeviceToken.Trim(),
            DeviceTokenHash = HashToken(request.DeviceToken),
            Platform = request.Platform.Trim(),
            PushProvider = request.PushProvider.Trim(),
            DeviceName = NormalizeOptional(request.DeviceName),
            BrowserName = NormalizeOptional(request.BrowserName),
            AppVersion = NormalizeOptional(request.AppVersion),
            OsVersion = NormalizeOptional(request.OsVersion)
        }, cancellationToken);

        return record is null ? throw new NotificationNotFoundException("Push device was not registered.") : Map(record);
    }

    public async Task UnregisterPushDeviceAsync(PushDeviceUnregisterRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        if (actorId == Guid.Empty) throw NotificationValidationException.For("userId", "Authenticated user is required.");
        if (!request.DeviceId.HasValue && string.IsNullOrWhiteSpace(request.DeviceToken))
        {
            throw NotificationValidationException.For("device", "Device id or token is required.");
        }

        var removed = await _repository.UnregisterUserNotificationDeviceAsync(new UserNotificationDeviceUnregisterCommand
        {
            UserId = actorId,
            HotelId = request.HotelId,
            DeviceId = request.DeviceId,
            DeviceTokenHash = string.IsNullOrWhiteSpace(request.DeviceToken) ? null : HashToken(request.DeviceToken)
        }, cancellationToken);

        if (!removed)
        {
            throw new NotificationNotFoundException("Push device was not found.");
        }
    }

    public async Task<PushTestResponse> SendPushTestAsync(PushTestRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        if (actorId == Guid.Empty) throw NotificationValidationException.For("userId", "Authenticated user is required.");
        ValidateRequired(request.Title, "Title is required.", "title");
        ValidateRequired(request.Message, "Message is required.", "message");

        var devices = await _repository.ListUserNotificationDevicesAsync(new UserNotificationDeviceListCommand
        {
            UserId = actorId,
            IsActive = true,
            Page = 1,
            PageSize = 100
        }, cancellationToken);
        var device = request.DeviceId.HasValue
            ? devices.Items.FirstOrDefault(item => item.Id == request.DeviceId.Value)
            : devices.Items.FirstOrDefault();

        if (device is null)
        {
            await CreatePushTestLogAsync(actorId, "Skipped", "No active push device is registered.", request, cancellationToken);
            return new PushTestResponse { DeliveryStatus = "Skipped", Message = "No active push device is registered." };
        }

        if (_pushSender is null)
        {
            await CreatePushTestLogAsync(actorId, "Skipped", "Push sender is not configured.", request, cancellationToken);
            return new PushTestResponse { DeliveryStatus = "Skipped", Message = "Push sender is not configured." };
        }

        var result = await _pushSender.SendAsync(new PushNotificationSendCommand
        {
            DeviceToken = device.DeviceToken,
            PushProvider = device.PushProvider,
            Title = request.Title.Trim(),
            Body = request.Message.Trim(),
            EventCode = "PUSH_TEST",
            Data = new Dictionary<string, string> { ["eventCode"] = "PUSH_TEST" }
        }, cancellationToken);

        if (result.InvalidToken)
        {
            await _repository.MarkUserNotificationDeviceInvalidAsync(new UserNotificationDeviceInvalidCommand
            {
                DeviceId = device.Id,
                Reason = result.ErrorMessage
            }, cancellationToken);
        }

        var log = await CreatePushTestLogAsync(
            actorId,
            result.DeliveryStatus,
            result.ErrorMessage,
            request,
            cancellationToken,
            providerName: result.ProviderName,
            providerMessageId: result.ProviderMessageId,
            recipientAddress: device.DeviceTokenHash);

        return new PushTestResponse
        {
            LogId = log?.Id,
            DeliveryStatus = result.DeliveryStatus,
            Message = result.Success ? "Push test sent." : result.ErrorMessage ?? "Push test failed."
        };
    }

    public async Task<NotificationPreferenceListResponse> GetPreferencesAsync(string? eventCode, Guid actorId, CancellationToken cancellationToken = default)
    {
        if (actorId == Guid.Empty) throw NotificationValidationException.For("userId", "Authenticated user is required.");
        var result = await _repository.GetNotificationPreferencesAsync(new NotificationPreferenceListCommand
        {
            UserId = actorId,
            EventCode = NormalizeOptional(eventCode)
        }, cancellationToken);

        return new NotificationPreferenceListResponse
        {
            Items = result.Items.Select(Map).ToList(),
            TotalCount = result.TotalCount
        };
    }

    public async Task<NotificationPreferenceDto> SavePreferenceAsync(NotificationPreferenceUpsertRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        if (actorId == Guid.Empty) throw NotificationValidationException.For("userId", "Authenticated user is required.");
        ValidateRequired(request.EventCode, "Event code is required.", "eventCode");
        var record = await _repository.SaveNotificationPreferenceAsync(new NotificationPreferenceSaveCommand
        {
            Id = request.Id ?? Guid.Empty,
            UserId = actorId,
            HotelId = request.HotelId,
            EventCode = request.EventCode.Trim().ToUpperInvariant(),
            AllowInApp = request.AllowInApp,
            AllowPush = request.AllowPush,
            AllowEmail = request.AllowEmail,
            AllowSms = request.AllowSms,
            AllowWhatsApp = request.AllowWhatsApp,
            IsMuted = request.IsMuted,
            MutedUntilUtc = request.MutedUntilUtc,
            PreferredLanguageCode = LocalizationService.NormalizeLanguageCode(request.PreferredLanguageCode),
            ActorId = actorId
        }, cancellationToken);

        return record is null ? throw new NotificationNotFoundException("Notification preference was not saved.") : Map(record);
    }

    public async Task<NotificationReminderScheduleListResponse> GetReminderSchedulesAsync(NotificationReminderScheduleListQuery query, CancellationToken cancellationToken = default)
    {
        ValidateChannel(query.Channel);
        ValidateChoice(query.Status, Statuses, "status");
        var page = Page(query.Page);
        var pageSize = PageSize(query.PageSize);
        var result = await _repository.GetReminderSchedulesAsync(new NotificationReminderScheduleListCommand
        {
            Page = page,
            PageSize = pageSize,
            HotelId = query.HotelId,
            ReminderCode = NormalizeOptional(query.ReminderCode),
            Channel = NormalizeOptional(query.Channel),
            Status = NormalizeOptional(query.Status)
        }, cancellationToken);

        return new NotificationReminderScheduleListResponse
        {
            Items = result.Items.Select(Map).ToList(),
            TotalCount = result.TotalCount,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<NotificationReminderScheduleDto> SaveReminderScheduleAsync(UpsertNotificationReminderScheduleRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        ValidateRequired(request.ReminderCode, "Reminder code is required.", "reminderCode");
        ValidateRequired(request.ReminderName, "Reminder name is required.", "reminderName");
        ValidateRequired(request.EventCode, "Event code is required.", "eventCode");
        ValidateChannel(request.Channel);
        ValidateChoice(request.RecipientType, RecipientTypes, "recipientType");
        ValidateChoice(request.TriggerType, TriggerTypes, "triggerType");
        ValidateChoice(request.Status, Statuses, "status");
        if (request.HotelId == Guid.Empty) throw NotificationValidationException.For("hotelId", "Hotel is required.");

        var record = await _repository.SaveReminderScheduleAsync(new NotificationReminderScheduleSaveCommand
        {
            Id = request.Id ?? Guid.Empty,
            HotelId = request.HotelId,
            ReminderCode = request.ReminderCode.Trim().ToUpperInvariant(),
            ReminderName = request.ReminderName.Trim(),
            EventCode = request.EventCode.Trim().ToUpperInvariant(),
            Channel = NormalizeChoice(request.Channel, Channels, "channel"),
            RecipientType = NormalizeChoice(request.RecipientType, RecipientTypes, "recipientType"),
            TriggerType = NormalizeChoice(request.TriggerType, TriggerTypes, "triggerType"),
            OffsetMinutes = request.OffsetMinutes,
            IsEnabled = request.IsEnabled,
            Status = NormalizeChoice(request.Status, Statuses, "status"),
            ActorId = actorId
        }, cancellationToken);

        return record is null ? throw new NotificationNotFoundException("Reminder schedule was not saved.") : Map(record);
    }

    public async Task<ManagerSummaryScheduleListResponse> GetManagerSummarySchedulesAsync(Guid? hotelId, CancellationToken cancellationToken = default)
    {
        var result = await _repository.GetManagerSummarySchedulesAsync(hotelId, cancellationToken);
        return new ManagerSummaryScheduleListResponse
        {
            Items = result.Items.Select(Map).ToList(),
            TotalCount = result.TotalCount
        };
    }

    public async Task<ManagerSummaryScheduleDto> SaveManagerSummaryScheduleAsync(UpsertManagerSummaryScheduleRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        ValidateRequired(request.ScheduleName, "Schedule name is required.", "scheduleName");
        ValidateChoice(request.SummaryPeriod, SummaryPeriods, "summaryPeriod");
        ValidateChannel(request.Channel);
        ValidateChoice(request.Status, Statuses, "status");
        if (request.HotelId == Guid.Empty) throw NotificationValidationException.For("hotelId", "Hotel is required.");
        var channel = NormalizeChoice(request.Channel, Channels, "channel");
        ValidateManagerSummaryRecipient(request, channel);

        var record = await _repository.SaveManagerSummaryScheduleAsync(new ManagerSummaryScheduleSaveCommand
        {
            Id = request.Id ?? Guid.Empty,
            HotelId = request.HotelId,
            ScheduleName = request.ScheduleName.Trim(),
            SendTimeLocal = request.SendTimeLocal,
            SummaryPeriod = NormalizeChoice(request.SummaryPeriod, SummaryPeriods, "summaryPeriod"),
            Channel = channel,
            RecipientUserId = request.RecipientUserId,
            RecipientEmail = NormalizeOptional(request.RecipientEmail),
            RecipientMobile = NormalizeOptional(request.RecipientMobile),
            IsEnabled = request.IsEnabled,
            Status = NormalizeChoice(request.Status, Statuses, "status"),
            ActorId = actorId
        }, cancellationToken);

        return record is null ? throw new NotificationNotFoundException("Manager summary schedule was not saved.") : Map(record);
    }

    public async Task<NotificationRuleListResponse> GetRulesAsync(NotificationRuleListQuery query, CancellationToken cancellationToken = default)
    {
        ValidateChannel(query.Channel);
        ValidateChoice(query.RecipientType, RecipientTypes, "recipientType");
        ValidateChoice(query.Status, Statuses, "status");
        var page = Page(query.Page);
        var pageSize = PageSize(query.PageSize);
        var result = await _repository.GetRulesAsync(new NotificationRuleListCommand
        {
            Page = page,
            PageSize = pageSize,
            HotelId = query.HotelId,
            EventCode = NormalizeOptional(query.EventCode),
            Channel = NormalizeOptional(query.Channel),
            RecipientType = NormalizeOptional(query.RecipientType),
            Status = NormalizeOptional(query.Status)
        }, cancellationToken);

        return new NotificationRuleListResponse
        {
            Items = result.Items.Select(Map).ToList(),
            TotalCount = result.TotalCount,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<NotificationRuleDto> SaveRuleAsync(UpsertNotificationRuleRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        ValidateRequired(request.EventCode, "Event code is required.", "eventCode");
        ValidateChannel(request.Channel);
        ValidateChoice(request.RecipientType, RecipientTypes, "recipientType");
        ValidateChoice(request.Status, Statuses, "status");
        if (request.HotelId == Guid.Empty) throw NotificationValidationException.For("hotelId", "Hotel is required.");

        var record = await _repository.SaveRuleAsync(new NotificationRuleSaveCommand
        {
            Id = request.Id ?? Guid.Empty,
            HotelId = request.HotelId,
            EventCode = request.EventCode.Trim().ToUpperInvariant(),
            Channel = NormalizeChoice(request.Channel, Channels, "channel"),
            RecipientType = NormalizeChoice(request.RecipientType, RecipientTypes, "recipientType"),
            TemplateId = request.TemplateId,
            IsEnabled = request.IsEnabled,
            SendImmediately = request.SendImmediately,
            DelayMinutes = request.DelayMinutes,
            Status = NormalizeChoice(request.Status, Statuses, "status"),
            ActorId = actorId
        }, cancellationToken);

        return record is null ? throw new NotificationNotFoundException("Notification rule was not saved.") : Map(record);
    }

    private static NotificationProviderLookupDto MapProvider(NotificationProviderSettingRecord row) => new()
    {
        Id = row.Id,
        HotelId = row.HotelId,
        Channel = row.Channel,
        ProviderName = row.ProviderName,
        ApiBaseUrl = row.ApiBaseUrl,
        ApiKeyReference = row.ApiKeyReference,
        SecretReference = row.SecretReference,
        SenderName = row.SenderName,
        SenderEmail = row.SenderEmail,
        SenderPhone = row.SenderPhone,
        Environment = row.Environment,
        IsEnabled = row.IsEnabled,
        Status = row.Status
    };

    private static PushDeviceDto Map(UserNotificationDeviceRecord row) => new()
    {
        Id = row.Id,
        HotelId = row.HotelId,
        DeviceTokenHash = row.DeviceTokenHash,
        Platform = row.Platform,
        PushProvider = row.PushProvider,
        DeviceName = row.DeviceName,
        BrowserName = row.BrowserName,
        AppVersion = row.AppVersion,
        OsVersion = row.OsVersion,
        IsActive = row.IsActive,
        LastSeenOnUtc = row.LastSeenOnUtc,
        CreatedOnUtc = row.CreatedOnUtc
    };

    private static NotificationPreferenceDto Map(NotificationPreferenceRecord row) => new()
    {
        Id = row.Id,
        HotelId = row.HotelId,
        EventCode = row.EventCode,
        AllowInApp = row.AllowInApp,
        AllowPush = row.AllowPush,
        AllowEmail = row.AllowEmail,
        AllowSms = row.AllowSms,
        AllowWhatsApp = row.AllowWhatsApp,
        IsMuted = row.IsMuted,
        MutedUntilUtc = row.MutedUntilUtc,
        PreferredLanguageCode = row.PreferredLanguageCode
    };

    private static InAppNotificationDto Map(InAppNotificationRecord row) => new()
    {
        Id = row.Id,
        HotelId = row.HotelId,
        UserId = row.UserId,
        EventCode = row.EventCode,
        Title = row.Title,
        Message = row.Message,
        Priority = row.Priority,
        Severity = row.Severity,
        RelatedEntityType = row.RelatedEntityType,
        RelatedEntityId = row.RelatedEntityId,
        DeepLink = row.DeepLink,
        IsRead = row.IsRead,
        ReadOnUtc = row.ReadOnUtc,
        IsArchived = row.IsArchived,
        ArchivedOnUtc = row.ArchivedOnUtc,
        DeliveredInAppOnUtc = row.DeliveredInAppOnUtc,
        CreatedOnUtc = row.CreatedOnUtc,
        TotalCount = row.TotalCount
    };

    private static NotificationReminderScheduleDto Map(NotificationReminderScheduleRecord row) => new()
    {
        Id = row.Id,
        HotelId = row.HotelId,
        ReminderCode = row.ReminderCode,
        ReminderName = row.ReminderName,
        EventCode = row.EventCode,
        Channel = row.Channel,
        RecipientType = row.RecipientType,
        TriggerType = row.TriggerType,
        OffsetMinutes = row.OffsetMinutes,
        IsEnabled = row.IsEnabled,
        Status = row.Status,
        CreatedOnUtc = row.CreatedOnUtc,
        ModifiedOnUtc = row.ModifiedOnUtc
    };

    private static ManagerSummaryScheduleDto Map(ManagerSummaryScheduleRecord row) => new()
    {
        Id = row.Id,
        HotelId = row.HotelId,
        ScheduleName = row.ScheduleName,
        SendTimeLocal = row.SendTimeLocal,
        SummaryPeriod = row.SummaryPeriod,
        Channel = row.Channel,
        RecipientUserId = row.RecipientUserId,
        RecipientEmail = row.RecipientEmail,
        RecipientMobile = row.RecipientMobile,
        IsEnabled = row.IsEnabled,
        Status = row.Status
    };

    private static NotificationRuleDto Map(NotificationRuleRecord row) => new()
    {
        Id = row.Id,
        HotelId = row.HotelId,
        EventCode = row.EventCode,
        Channel = row.Channel,
        RecipientType = row.RecipientType,
        TemplateId = row.TemplateId,
        IsEnabled = row.IsEnabled,
        SendImmediately = row.SendImmediately,
        DelayMinutes = row.DelayMinutes,
        Status = row.Status,
        TotalCount = row.TotalCount
    };

    private static NotificationQueueItemDto Map(NotificationQueueRecord record) => new()
    {
        Id = record.Id,
        HotelId = record.HotelId,
        EventCode = record.EventCode,
        Channel = record.Channel,
        RecipientType = record.RecipientType,
        RecipientName = record.RecipientName,
        RecipientAddress = record.RecipientAddress,
        Subject = record.Subject,
        TemplateId = record.TemplateId,
        LanguageCode = record.LanguageCode,
        RelatedEntityType = record.RelatedEntityType,
        RelatedEntityId = record.RelatedEntityId,
        Priority = record.Priority,
        QueueStatus = record.QueueStatus,
        ScheduledOnUtc = record.ScheduledOnUtc,
        SentOnUtc = record.SentOnUtc,
        AttemptCount = record.AttemptCount,
        MaxAttempts = record.MaxAttempts,
        LastError = record.LastError,
        ProviderName = record.ProviderName,
        ProviderMessageId = record.ProviderMessageId,
        CreatedOnUtc = record.CreatedOnUtc
    };

    private static NotificationQueueDetailDto MapDetail(NotificationQueueRecord record)
    {
        var dto = new NotificationQueueDetailDto { Body = record.Body };
        Copy(Map(record), dto);
        return dto;
    }

    private static NotificationLogDto Map(NotificationLogRecord record) => new()
    {
        Id = record.Id,
        QueueId = record.QueueId,
        HotelId = record.HotelId,
        EventCode = record.EventCode,
        Channel = record.Channel,
        RecipientType = record.RecipientType,
        RecipientName = record.RecipientName,
        RecipientAddress = record.RecipientAddress,
        Subject = record.Subject,
        TemplateId = record.TemplateId,
        LanguageCode = record.LanguageCode,
        RelatedEntityType = record.RelatedEntityType,
        RelatedEntityId = record.RelatedEntityId,
        DeliveryStatus = record.DeliveryStatus,
        ProviderName = record.ProviderName,
        ProviderMessageId = record.ProviderMessageId,
        ErrorMessage = record.ErrorMessage,
        SentOnUtc = record.SentOnUtc,
        DeliveredOnUtc = record.DeliveredOnUtc,
        FailedOnUtc = record.FailedOnUtc,
        CreatedOnUtc = record.CreatedOnUtc
    };

    private static NotificationLogDetailDto MapDetail(NotificationLogRecord record)
    {
        var dto = new NotificationLogDetailDto { Body = record.Body };
        var basic = Map(record);
        dto.Id = basic.Id;
        dto.QueueId = basic.QueueId;
        dto.HotelId = basic.HotelId;
        dto.EventCode = basic.EventCode;
        dto.Channel = basic.Channel;
        dto.RecipientType = basic.RecipientType;
        dto.RecipientName = basic.RecipientName;
        dto.RecipientAddress = basic.RecipientAddress;
        dto.Subject = basic.Subject;
        dto.TemplateId = basic.TemplateId;
        dto.LanguageCode = basic.LanguageCode;
        dto.RelatedEntityType = basic.RelatedEntityType;
        dto.RelatedEntityId = basic.RelatedEntityId;
        dto.DeliveryStatus = basic.DeliveryStatus;
        dto.ProviderName = basic.ProviderName;
        dto.ProviderMessageId = basic.ProviderMessageId;
        dto.ErrorMessage = basic.ErrorMessage;
        dto.SentOnUtc = basic.SentOnUtc;
        dto.DeliveredOnUtc = basic.DeliveredOnUtc;
        dto.FailedOnUtc = basic.FailedOnUtc;
        dto.CreatedOnUtc = basic.CreatedOnUtc;
        return dto;
    }

    private static void Copy(NotificationQueueItemDto source, NotificationQueueItemDto target)
    {
        target.Id = source.Id;
        target.HotelId = source.HotelId;
        target.EventCode = source.EventCode;
        target.Channel = source.Channel;
        target.RecipientType = source.RecipientType;
        target.RecipientName = source.RecipientName;
        target.RecipientAddress = source.RecipientAddress;
        target.Subject = source.Subject;
        target.TemplateId = source.TemplateId;
        target.LanguageCode = source.LanguageCode;
        target.RelatedEntityType = source.RelatedEntityType;
        target.RelatedEntityId = source.RelatedEntityId;
        target.Priority = source.Priority;
        target.QueueStatus = source.QueueStatus;
        target.ScheduledOnUtc = source.ScheduledOnUtc;
        target.SentOnUtc = source.SentOnUtc;
        target.AttemptCount = source.AttemptCount;
        target.MaxAttempts = source.MaxAttempts;
        target.LastError = source.LastError;
        target.ProviderName = source.ProviderName;
        target.ProviderMessageId = source.ProviderMessageId;
        target.CreatedOnUtc = source.CreatedOnUtc;
    }

    private static NotificationOperationResponse Operation(NotificationQueueRecord record, string message) => new()
    {
        QueueId = record.Id,
        QueueStatus = record.QueueStatus,
        Message = message
    };

    private async Task PublishRealtimeNotificationAsync(InAppNotificationRecord record, CancellationToken cancellationToken)
    {
        if (_realtimeSender is null)
        {
            return;
        }

        var unreadCount = await _repository.GetUnreadInAppCountAsync(new InAppUnreadCountCommand
        {
            UserId = record.UserId,
            HotelId = record.HotelId
        }, cancellationToken);

        await _realtimeSender.SendNotificationReceivedAsync(
            record.UserId,
            new RealtimeNotificationPayload
            {
                Id = record.Id,
                EventCode = record.EventCode,
                Title = record.Title,
                Message = record.Message,
                Priority = record.Priority,
                Severity = record.Severity,
                DeepLink = record.DeepLink,
                CreatedOnUtc = record.CreatedOnUtc,
                IsRead = record.IsRead
            },
            unreadCount,
            cancellationToken);
    }

    private async Task PublishReadStateAsync(InAppNotificationRecord record, CancellationToken cancellationToken)
    {
        if (_realtimeSender is null)
        {
            return;
        }

        var unreadCount = await _repository.GetUnreadInAppCountAsync(new InAppUnreadCountCommand
        {
            UserId = record.UserId,
            HotelId = record.HotelId
        }, cancellationToken);

        await _realtimeSender.SendReadStateChangedAsync(
            record.UserId,
            new NotificationReadStateChangedPayload
            {
                NotificationId = record.Id,
                IsRead = record.IsRead,
                IsArchived = record.IsArchived,
                UnreadCount = unreadCount
            },
            cancellationToken);
    }

    private Task SendUnreadCountAsync(Guid userId, int unreadCount, CancellationToken cancellationToken) =>
        _realtimeSender?.SendUnreadCountChangedAsync(userId, unreadCount, cancellationToken) ?? Task.CompletedTask;

    private async Task<NotificationLogRecord?> CreatePushTestLogAsync(
        Guid actorId,
        string deliveryStatus,
        string? errorMessage,
        PushTestRequest request,
        CancellationToken cancellationToken,
        string? providerName = null,
        string? providerMessageId = null,
        string recipientAddress = "current-user")
    {
        return await _repository.CreateLogAsync(new NotificationCreateLogCommand
        {
            EventCode = "PUSH_TEST",
            Channel = "Push",
            RecipientType = "User",
            RecipientAddress = recipientAddress,
            Subject = request.Title,
            Body = request.Message,
            DeliveryStatus = deliveryStatus,
            ProviderName = providerName,
            ProviderMessageId = providerMessageId,
            ErrorMessage = errorMessage,
            SentOnUtc = deliveryStatus.Equals("Sent", StringComparison.OrdinalIgnoreCase) ? DateTime.UtcNow : null,
            FailedOnUtc = deliveryStatus.Equals("Failed", StringComparison.OrdinalIgnoreCase) || deliveryStatus.Equals("InvalidToken", StringComparison.OrdinalIgnoreCase)
                ? DateTime.UtcNow
                : null,
            CreatedOnUtc = DateTime.UtcNow
        }, cancellationToken);
    }

    private static string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token.Trim()))).ToLowerInvariant();

    private static void ValidateChannel(string? channel) => ValidateChoice(channel, Channels, "channel");

    private static void ValidateManagerSummaryRecipient(UpsertManagerSummaryScheduleRequest request, string channel)
    {
        if (channel.Equals("Push", StringComparison.OrdinalIgnoreCase))
        {
            throw NotificationValidationException.For("channel", "Push is not supported for manager summary schedules yet.");
        }

        if (channel.Equals("Email", StringComparison.OrdinalIgnoreCase))
        {
            ValidateRequired(request.RecipientEmail, "Recipient email is required.", "recipientEmail");
        }
        else if (channel.Equals("SMS", StringComparison.OrdinalIgnoreCase) ||
                 channel.Equals("WhatsApp", StringComparison.OrdinalIgnoreCase))
        {
            ValidateRequired(request.RecipientMobile, "Recipient mobile is required.", "recipientMobile");
        }
        else if (channel.Equals("InApp", StringComparison.OrdinalIgnoreCase) && !request.RecipientUserId.HasValue)
        {
            throw NotificationValidationException.For("recipientUserId", "Recipient user is required.");
        }
    }

    private static void ValidateChoice(string? value, HashSet<string> allowed, string field)
    {
        if (string.IsNullOrWhiteSpace(value)) return;
        if (!allowed.Contains(value.Trim()))
        {
            throw NotificationValidationException.For(field, $"{field} must be one of: {string.Join(", ", allowed)}.");
        }
    }

    private static string NormalizeChoice(string? value, HashSet<string> allowed, string field)
    {
        var candidate = string.IsNullOrWhiteSpace(value) ? allowed.First() : value.Trim();
        var normalized = allowed.FirstOrDefault(item => item.Equals(candidate, StringComparison.OrdinalIgnoreCase));
        if (normalized is null)
        {
            throw NotificationValidationException.For(field, $"{field} must be one of: {string.Join(", ", allowed)}.");
        }

        return normalized;
    }

    private static void ValidateRequired(string? value, string message, string field)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw NotificationValidationException.For(field, message);
        }
    }

    private static int Page(int page) => Math.Max(1, page);
    private static int PageSize(int pageSize) => Math.Clamp(pageSize <= 0 ? 20 : pageSize, 1, 100);
    private static string? NormalizeOptional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

public sealed class NotificationValidationException : Exception
{
    public NotificationValidationException(string message, IDictionary<string, string[]> errors) : base(message) => Errors = errors;
    public IDictionary<string, string[]> Errors { get; }
    public static NotificationValidationException For(string field, string message) => new(message, new Dictionary<string, string[]> { [field] = [message] });
}

public sealed class NotificationNotFoundException : Exception
{
    public NotificationNotFoundException(string message) : base(message)
    {
    }
}
