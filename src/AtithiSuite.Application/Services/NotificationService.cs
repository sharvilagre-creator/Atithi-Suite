using AtithiSuite.Application.DTOs.Communication;
using AtithiSuite.Application.Services.Localization;
using AtithiSuite.Core.Interfaces;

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
    Task<InAppNotificationListResponse> GetInAppNotificationsAsync(InAppNotificationListQuery query, Guid actorId, CancellationToken cancellationToken = default);
    Task<InAppNotificationDto> CreateInAppNotificationAsync(CreateInAppNotificationRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<InAppNotificationDto> MarkInAppNotificationReadAsync(Guid id, Guid actorId, CancellationToken cancellationToken = default);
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
    private static readonly HashSet<string> DeliveryStatuses = new(StringComparer.OrdinalIgnoreCase) { "Sent", "Delivered", "Failed", "Skipped", "Cancelled" };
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

    public NotificationService(INotificationRepository repository, INotificationRenderingService renderer, IAuditLogService? auditLogService = null)
    {
        _repository = repository;
        _renderer = renderer;
        _auditLogService = auditLogService;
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
            UserId = query.UserId ?? (actorId == Guid.Empty ? null : actorId),
            IsRead = query.IsRead,
            Priority = NormalizeOptional(query.Priority),
            EventCode = NormalizeOptional(query.EventCode)
        }, cancellationToken);

        return new InAppNotificationListResponse
        {
            Items = result.Items.Select(Map).ToList(),
            TotalCount = result.TotalCount,
            Page = page,
            PageSize = pageSize
        };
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
            RelatedEntityType = NormalizeOptional(request.RelatedEntityType),
            RelatedEntityId = request.RelatedEntityId,
            DeepLink = NormalizeOptional(request.DeepLink)
        }, cancellationToken);

        return record is null ? throw new NotificationNotFoundException("In-app notification was not created.") : Map(record);
    }

    public async Task<InAppNotificationDto> MarkInAppNotificationReadAsync(Guid id, Guid actorId, CancellationToken cancellationToken = default)
    {
        if (id == Guid.Empty) throw NotificationValidationException.For("id", "In-app notification is required.");
        var record = await _repository.MarkInAppNotificationReadAsync(id, actorId, cancellationToken);
        return record is null ? throw new NotificationNotFoundException("In-app notification was not found.") : Map(record);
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

    private static InAppNotificationDto Map(InAppNotificationRecord row) => new()
    {
        Id = row.Id,
        HotelId = row.HotelId,
        UserId = row.UserId,
        EventCode = row.EventCode,
        Title = row.Title,
        Message = row.Message,
        Priority = row.Priority,
        RelatedEntityType = row.RelatedEntityType,
        RelatedEntityId = row.RelatedEntityId,
        DeepLink = row.DeepLink,
        IsRead = row.IsRead,
        ReadOnUtc = row.ReadOnUtc,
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
