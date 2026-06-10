using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.API.Tests.TestSupport;

public sealed class InMemoryNotificationRepository : INotificationRepository
{
    private readonly TestDataStore _context;
    private readonly List<NotificationQueueRecord> _queue = [];
    private readonly List<NotificationCreateLogCommand> _logs = [];
    private readonly List<InAppNotificationRecord> _inAppNotifications = [];
    private readonly List<UserNotificationDeviceRecord> _devices = [];
    private readonly List<NotificationPreferenceRecord> _preferences = [];

    public InMemoryNotificationRepository(TestDataStore context) => _context = context;

    public IReadOnlyList<NotificationCreateLogCommand> LogCommands => _logs;

    public Task<NotificationDashboardRecord> GetDashboardAsync(Guid? hotelId, CancellationToken cancellationToken = default) =>
        Task.FromResult(new NotificationDashboardRecord());

    public Task<NotificationTemplateListResult> GetTemplatesAsync(NotificationTemplateListCommand command, CancellationToken cancellationToken = default)
    {
        var rows = _context.NotificationTemplates.Where(x => !x.IsDeleted);
        if (command.HotelId.HasValue) rows = rows.Where(x => x.HotelId == command.HotelId);
        if (!string.IsNullOrWhiteSpace(command.TemplateCode)) rows = rows.Where(x => Same(x.TemplateCode, command.TemplateCode));
        if (!string.IsNullOrWhiteSpace(command.TemplateType)) rows = rows.Where(x => Same(x.TemplateType, command.TemplateType));
        if (!string.IsNullOrWhiteSpace(command.Channel)) rows = rows.Where(x => Same(x.Channel, command.Channel));
        if (!string.IsNullOrWhiteSpace(command.LanguageCode)) rows = rows.Where(x => Same(x.LanguageCode, command.LanguageCode));
        if (!string.IsNullOrWhiteSpace(command.Status)) rows = rows.Where(x => Same(x.Status, command.Status));
        if (!string.IsNullOrWhiteSpace(command.Search))
        {
            var search = command.Search.Trim().ToLowerInvariant();
            rows = rows.Where(x => x.TemplateCode.ToLower().Contains(search) || x.TemplateName.ToLower().Contains(search));
        }

        var page = Math.Max(1, command.Page);
        var pageSize = Math.Clamp(command.PageSize <= 0 ? 20 : command.PageSize, 1, 100);
        var total = rows.Count();
        var items = rows
            .OrderBy(x => x.TemplateCode)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => ToRecord(x, total))
            .ToList();

        return Task.FromResult(new NotificationTemplateListResult { Items = items, TotalCount = total });
    }

    public Task<NotificationTemplateRecord?> GetTemplateAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var row = _context.NotificationTemplates.FirstOrDefault(x => x.Id == id && !x.IsDeleted);
        return Task.FromResult(row is null ? null : ToRecord(row, 1));
    }

    public async Task<NotificationTemplateRecord?> SaveTemplateAsync(NotificationTemplateSaveCommand command, CancellationToken cancellationToken = default)
    {
        var row = _context.NotificationTemplates.FirstOrDefault(x => x.Id == command.Id && !x.IsDeleted);
        if (row is null)
        {
            row = new NotificationTemplate
            {
                Id = command.Id == Guid.Empty ? Guid.NewGuid() : command.Id,
                CreatedOnUtc = DateTime.UtcNow
            };
            _context.NotificationTemplates.Add(row);
        }

        row.HotelId = command.HotelId;
        row.TemplateCode = command.TemplateCode;
        row.TemplateName = command.TemplateName;
        row.TemplateType = command.TemplateType;
        row.Channel = command.Channel;
        row.Subject = command.SubjectTemplate;
        row.Body = command.BodyTemplate;
        row.LanguageCode = command.LanguageCode;
        row.IsDefault = command.IsDefault;
        row.Status = command.Status;
        row.ModifiedOnUtc = row.CreatedOnUtc == default ? null : DateTime.UtcNow;
        await _context.PersistAsync(cancellationToken);

        return ToRecord(row, 1);
    }

    public async Task<bool> DeleteTemplateAsync(Guid id, Guid? actorId, CancellationToken cancellationToken = default)
    {
        var row = _context.NotificationTemplates.FirstOrDefault(x => x.Id == id && !x.IsDeleted);
        if (row is null) return false;
        row.IsDeleted = true;
        row.Status = "Inactive";
        row.IsDefault = false;
        await _context.PersistAsync(cancellationToken);
        return true;
    }

    public Task<IReadOnlyList<NotificationTemplateVariableRecord>> GetTemplateVariablesAsync(string? templateType, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<NotificationTemplateVariableRecord> rows =
        [
            new() { TemplateType = "BookingConfirmation", VariableName = "GuestName" },
            new() { TemplateType = "BookingConfirmation", VariableName = "BookingNumber" },
            new() { TemplateType = "PaymentReceipt", VariableName = "Amount" },
            new() { TemplateType = "PaymentReceipt", VariableName = "BookingNumber" },
            new() { TemplateType = "PaymentReceipt", VariableName = "PaymentStatus" }
        ];

        return Task.FromResult(string.IsNullOrWhiteSpace(templateType)
            ? rows
            : rows.Where(x => x.TemplateType.Equals(templateType, StringComparison.OrdinalIgnoreCase)).ToList());
    }

    public Task<NotificationQueueRecord?> EnqueueAsync(NotificationEnqueueCommand command, CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrWhiteSpace(command.IdempotencyKey))
        {
            var existing = _queue.FirstOrDefault(row =>
                string.Equals(row.IdempotencyKey, command.IdempotencyKey, StringComparison.OrdinalIgnoreCase) &&
                row.HotelId == command.HotelId &&
                row.Channel.Equals(command.Channel, StringComparison.OrdinalIgnoreCase));
            if (existing is not null)
            {
                return Task.FromResult<NotificationQueueRecord?>(existing);
            }
        }

        var record = new NotificationQueueRecord
        {
            Id = Guid.NewGuid(),
            HotelId = command.HotelId,
            EventCode = command.EventCode,
            Channel = command.Channel,
            RecipientType = command.RecipientType,
            RecipientName = command.RecipientName,
            RecipientAddress = command.RecipientAddress,
            Subject = command.Subject,
            Body = command.Body,
            TemplateId = command.TemplateId,
            LanguageCode = string.IsNullOrWhiteSpace(command.LanguageCode) ? "en-IN" : command.LanguageCode,
            RelatedEntityType = command.RelatedEntityType,
            RelatedEntityId = command.RelatedEntityId,
            Priority = command.Priority,
            QueueStatus = "Pending",
            ScheduledOnUtc = command.ScheduledOnUtc ?? DateTime.UtcNow,
            MaxAttempts = command.MaxAttempts,
            IdempotencyKey = command.IdempotencyKey,
            CreatedOnUtc = DateTime.UtcNow
        };
        _queue.Add(record);
        return Task.FromResult<NotificationQueueRecord?>(record);
    }

    public Task<NotificationQueueListResult> GetQueueAsync(NotificationQueueListCommand command, CancellationToken cancellationToken = default)
    {
        var rows = _queue
            .Where(row => command.HotelId is null || row.HotelId == command.HotelId)
            .Where(row => command.EventCode is null || Same(row.EventCode, command.EventCode))
            .Where(row => command.Channel is null || Same(row.Channel, command.Channel))
            .Where(row => command.QueueStatus is null || Same(row.QueueStatus, command.QueueStatus))
            .Where(row => command.Recipient is null || row.RecipientAddress.Contains(command.Recipient, StringComparison.OrdinalIgnoreCase))
            .Where(row => command.ScheduledFromUtc is null || row.ScheduledOnUtc >= command.ScheduledFromUtc)
            .Where(row => command.ScheduledToUtc is null || row.ScheduledOnUtc <= command.ScheduledToUtc)
            .Where(row => command.RelatedEntityType is null || Same(row.RelatedEntityType, command.RelatedEntityType))
            .Where(row => command.RelatedEntityId is null || row.RelatedEntityId == command.RelatedEntityId)
            .OrderByDescending(row => row.CreatedOnUtc)
            .ToList();
        SetTotal(rows);

        var page = Math.Max(1, command.Page);
        var pageSize = Math.Clamp(command.PageSize <= 0 ? 20 : command.PageSize, 1, 100);
        return Task.FromResult(new NotificationQueueListResult
        {
            Items = rows.Skip((page - 1) * pageSize).Take(pageSize).ToList(),
            TotalCount = rows.Count
        });
    }

    public Task<NotificationQueueRecord?> GetQueueItemAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_queue.FirstOrDefault(row => row.Id == id));

    public Task<IReadOnlyList<NotificationQueueRecord>> ClaimDueQueueAsync(NotificationClaimDueCommand command, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<NotificationQueueRecord>>([]);

    public Task<IReadOnlyList<NotificationQueueRecord>> RetryFailedDueAsync(NotificationRetryFailedDueCommand command, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<NotificationQueueRecord>>([]);

    public Task MarkSentAsync(NotificationMarkSentCommand command, CancellationToken cancellationToken = default)
    {
        var row = _queue.FirstOrDefault(item => item.Id == command.QueueId);
        if (row is not null)
        {
            row.QueueStatus = "Sent";
            row.SentOnUtc = command.SentOnUtc;
            row.LastAttemptOnUtc = command.SentOnUtc;
            row.ProviderName = command.ProviderName;
            row.ProviderMessageId = command.ProviderMessageId;
            AddLog(row, "Sent", command.ProviderName, command.ProviderMessageId, null, command.SentOnUtc);
        }

        return Task.CompletedTask;
    }

    public Task MarkFailedAsync(NotificationMarkFailedCommand command, CancellationToken cancellationToken = default)
    {
        var row = _queue.FirstOrDefault(item => item.Id == command.QueueId);
        if (row is not null)
        {
            row.QueueStatus = "Failed";
            row.LastAttemptOnUtc = command.FailedOnUtc;
            row.LastError = command.ErrorMessage;
            row.ProviderName = command.ProviderName;
            AddLog(row, "Failed", command.ProviderName, null, command.ErrorMessage, failedOnUtc: command.FailedOnUtc);
        }

        return Task.CompletedTask;
    }
    public Task<NotificationQueueRecord?> RetryAsync(Guid id, Guid? actorId, string? reason, CancellationToken cancellationToken = default) => Task.FromResult<NotificationQueueRecord?>(null);
    public Task<NotificationQueueRecord?> CancelAsync(Guid id, Guid? actorId, string? reason, CancellationToken cancellationToken = default) => Task.FromResult<NotificationQueueRecord?>(null);
    public Task<NotificationQueueRecord?> MarkSkippedAsync(Guid id, Guid? actorId, string? reason, CancellationToken cancellationToken = default)
    {
        var row = _queue.FirstOrDefault(item => item.Id == id);
        if (row is not null)
        {
            row.QueueStatus = "Skipped";
            row.LastError = reason;
            AddLog(row, "Skipped", null, null, reason);
        }

        return Task.FromResult<NotificationQueueRecord?>(row);
    }

    public Task<NotificationLogListResult> GetLogsAsync(NotificationLogListCommand command, CancellationToken cancellationToken = default)
    {
        var rows = _logs
            .Cast<NotificationLogRecord>()
            .Where(row => command.HotelId is null || row.HotelId == command.HotelId)
            .Where(row => command.EventCode is null || Same(row.EventCode, command.EventCode))
            .Where(row => command.Channel is null || Same(row.Channel, command.Channel))
            .Where(row => command.DeliveryStatus is null || Same(row.DeliveryStatus, command.DeliveryStatus))
            .Where(row => command.Recipient is null || row.RecipientAddress.Contains(command.Recipient, StringComparison.OrdinalIgnoreCase))
            .Where(row => command.RelatedEntityType is null || Same(row.RelatedEntityType, command.RelatedEntityType))
            .Where(row => command.RelatedEntityId is null || row.RelatedEntityId == command.RelatedEntityId)
            .OrderByDescending(row => row.CreatedOnUtc)
            .ToList();
        SetTotal(rows);

        var page = Math.Max(1, command.Page);
        var pageSize = Math.Clamp(command.PageSize <= 0 ? 20 : command.PageSize, 1, 100);
        return Task.FromResult(new NotificationLogListResult
        {
            Items = rows.Skip((page - 1) * pageSize).Take(pageSize).ToList(),
            TotalCount = rows.Count
        });
    }

    public Task<NotificationLogRecord?> GetLogAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult<NotificationLogRecord?>(_logs.FirstOrDefault(row => row.Id == id));

    public Task<NotificationLogRecord?> CreateLogAsync(NotificationCreateLogCommand command, CancellationToken cancellationToken = default)
    {
        command.Id = command.Id == Guid.Empty ? Guid.NewGuid() : command.Id;
        command.CreatedOnUtc = command.CreatedOnUtc == default ? DateTime.UtcNow : command.CreatedOnUtc;
        _logs.Add(command);
        return Task.FromResult<NotificationLogRecord?>(command);
    }
    public Task<NotificationQueueRecord?> ResendLogAsync(Guid logId, Guid? actorId, string? reason, CancellationToken cancellationToken = default) => Task.FromResult<NotificationQueueRecord?>(null);
    public Task<IReadOnlyList<NotificationProviderSettingRecord>> GetProviderSettingsAsync(Guid? hotelId, string? channel, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<NotificationProviderSettingRecord>>([]);
    public Task<NotificationProviderSettingRecord?> SaveProviderSettingAsync(NotificationProviderSettingSaveCommand command, CancellationToken cancellationToken = default) => Task.FromResult<NotificationProviderSettingRecord?>(command);
    public Task<InAppNotificationListResult> GetInAppNotificationsAsync(InAppNotificationListCommand command, CancellationToken cancellationToken = default)
    {
        var rows = _inAppNotifications
            .Where(row => command.HotelId is null || row.HotelId == command.HotelId)
            .Where(row => command.UserId is null || row.UserId == command.UserId)
            .Where(row => command.IsRead is null || row.IsRead == command.IsRead)
            .Where(row => command.Priority is null || Same(row.Priority, command.Priority))
            .Where(row => command.EventCode is null || Same(row.EventCode, command.EventCode))
            .Where(row => command.FromUtc is null || row.CreatedOnUtc >= command.FromUtc)
            .Where(row => command.ToUtc is null || row.CreatedOnUtc <= command.ToUtc)
            .Where(row => command.IncludeArchived || !row.IsArchived)
            .OrderByDescending(row => row.CreatedOnUtc)
            .ToList();
        SetTotal(rows);

        var page = Math.Max(1, command.Page);
        var pageSize = Math.Clamp(command.PageSize <= 0 ? 20 : command.PageSize, 1, 100);
        return Task.FromResult(new InAppNotificationListResult
        {
            Items = rows.Skip((page - 1) * pageSize).Take(pageSize).ToList(),
            TotalCount = rows.Count
        });
    }

    public Task<int> GetUnreadInAppCountAsync(InAppUnreadCountCommand command, CancellationToken cancellationToken = default) =>
        Task.FromResult(CountUnread(command.UserId, command.HotelId));

    public Task<InAppNotificationRecord?> GetInAppNotificationAsync(InAppNotificationGetCommand command, CancellationToken cancellationToken = default) =>
        Task.FromResult(_inAppNotifications.FirstOrDefault(row =>
            row.Id == command.Id &&
            (command.UserId is null || row.UserId == command.UserId) &&
            (command.HotelId is null || row.HotelId == command.HotelId)));

    public Task<InAppNotificationRecord?> CreateInAppNotificationAsync(InAppNotificationCreateCommand command, CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrWhiteSpace(command.IdempotencyKey))
        {
            var existing = _inAppNotifications.FirstOrDefault(row =>
                row.UserId == command.UserId &&
                row.HotelId == command.HotelId &&
                Same(row.IdempotencyKey, command.IdempotencyKey));
            if (existing is not null)
            {
                return Task.FromResult<InAppNotificationRecord?>(existing);
            }
        }

        var record = new InAppNotificationRecord
        {
            Id = Guid.NewGuid(),
            HotelId = command.HotelId,
            UserId = command.UserId,
            EventCode = command.EventCode,
            Title = command.Title,
            Message = command.Message,
            Priority = command.Priority,
            Severity = command.Severity,
            RelatedEntityType = command.RelatedEntityType,
            RelatedEntityId = command.RelatedEntityId,
            DeepLink = command.DeepLink,
            IdempotencyKey = command.IdempotencyKey,
            DeliveredInAppOnUtc = DateTime.UtcNow,
            CreatedOnUtc = DateTime.UtcNow
        };
        _inAppNotifications.Add(record);
        return Task.FromResult<InAppNotificationRecord?>(record);
    }

    public Task<InAppNotificationRecord?> MarkInAppNotificationReadAsync(Guid id, Guid actorId, CancellationToken cancellationToken = default)
    {
        var row = FindInAppForActor(id, actorId);
        if (row is not null)
        {
            row.IsRead = true;
            row.ReadOnUtc ??= DateTime.UtcNow;
        }

        return Task.FromResult(row);
    }

    public Task<InAppNotificationRecord?> MarkInAppNotificationUnreadAsync(Guid id, Guid actorId, CancellationToken cancellationToken = default)
    {
        var row = FindInAppForActor(id, actorId);
        if (row is not null)
        {
            row.IsRead = false;
            row.ReadOnUtc = null;
        }

        return Task.FromResult(row);
    }

    public Task<InAppNotificationBulkUpdateResult> MarkAllInAppNotificationsReadAsync(InAppNotificationBulkStateCommand command, CancellationToken cancellationToken = default)
    {
        var rows = BulkInAppRows(command).Where(row => !row.IsRead).ToList();
        foreach (var row in rows)
        {
            row.IsRead = true;
            row.ReadOnUtc ??= DateTime.UtcNow;
        }

        return Task.FromResult(new InAppNotificationBulkUpdateResult
        {
            UpdatedCount = rows.Count,
            UnreadCount = CountUnread(command.UserId, command.HotelId)
        });
    }

    public Task<InAppNotificationRecord?> ArchiveInAppNotificationAsync(Guid id, Guid actorId, CancellationToken cancellationToken = default)
    {
        var row = FindInAppForActor(id, actorId);
        if (row is not null)
        {
            row.IsArchived = true;
            row.ArchivedOnUtc ??= DateTime.UtcNow;
            row.IsRead = true;
            row.ReadOnUtc ??= DateTime.UtcNow;
        }

        return Task.FromResult(row);
    }

    public Task<InAppNotificationBulkUpdateResult> ArchiveAllInAppNotificationsAsync(InAppNotificationBulkStateCommand command, CancellationToken cancellationToken = default)
    {
        var rows = BulkInAppRows(command).Where(row => !row.IsArchived).ToList();
        foreach (var row in rows)
        {
            row.IsArchived = true;
            row.ArchivedOnUtc ??= DateTime.UtcNow;
            row.IsRead = true;
            row.ReadOnUtc ??= DateTime.UtcNow;
        }

        return Task.FromResult(new InAppNotificationBulkUpdateResult
        {
            UpdatedCount = rows.Count,
            UnreadCount = CountUnread(command.UserId, command.HotelId)
        });
    }

    public Task<UserNotificationDeviceRecord?> UpsertUserNotificationDeviceAsync(UserNotificationDeviceUpsertCommand command, CancellationToken cancellationToken = default)
    {
        var row = _devices.FirstOrDefault(device =>
            device.UserId == command.UserId &&
            device.CustomerAccountId == command.CustomerAccountId &&
            device.HotelId == command.HotelId &&
            device.DeviceTokenHash.Equals(command.DeviceTokenHash, StringComparison.OrdinalIgnoreCase));
        if (row is null)
        {
            row = new UserNotificationDeviceRecord
            {
                Id = Guid.NewGuid(),
                CreatedOnUtc = DateTime.UtcNow
            };
            _devices.Add(row);
        }

        row.UserId = command.UserId;
        row.CustomerAccountId = command.CustomerAccountId;
        row.CustomerId = command.CustomerId;
        row.GuestId = command.GuestId;
        row.HotelId = command.HotelId;
        row.DeviceToken = command.DeviceToken;
        row.DeviceTokenHash = command.DeviceTokenHash;
        row.Platform = command.Platform;
        row.PushProvider = command.PushProvider;
        row.DeviceName = command.DeviceName;
        row.BrowserName = command.BrowserName;
        row.AppVersion = command.AppVersion;
        row.OsVersion = command.OsVersion;
        row.IsActive = true;
        row.LastSeenOnUtc = DateTime.UtcNow;
        row.ModifiedOnUtc = DateTime.UtcNow;
        return Task.FromResult<UserNotificationDeviceRecord?>(row);
    }

    public Task<UserNotificationDeviceListResult> ListUserNotificationDevicesAsync(UserNotificationDeviceListCommand command, CancellationToken cancellationToken = default)
    {
        var rows = _devices
            .Where(row => command.UserId is null || row.UserId == command.UserId)
            .Where(row => command.CustomerAccountId is null || row.CustomerAccountId == command.CustomerAccountId)
            .Where(row => command.HotelId is null || row.HotelId == command.HotelId)
            .Where(row => command.IsActive is null || row.IsActive == command.IsActive)
            .Where(row => command.PushProvider is null || Same(row.PushProvider, command.PushProvider))
            .OrderByDescending(row => row.LastSeenOnUtc ?? row.CreatedOnUtc)
            .ToList();
        SetTotal(rows);

        var page = Math.Max(1, command.Page);
        var pageSize = Math.Clamp(command.PageSize <= 0 ? 50 : command.PageSize, 1, 100);
        return Task.FromResult(new UserNotificationDeviceListResult
        {
            Items = rows.Skip((page - 1) * pageSize).Take(pageSize).ToList(),
            TotalCount = rows.Count
        });
    }

    public Task<bool> UnregisterUserNotificationDeviceAsync(UserNotificationDeviceUnregisterCommand command, CancellationToken cancellationToken = default)
    {
        var row = _devices.FirstOrDefault(device =>
            (command.DeviceId is null || device.Id == command.DeviceId) &&
            (command.DeviceTokenHash is null || device.DeviceTokenHash.Equals(command.DeviceTokenHash, StringComparison.OrdinalIgnoreCase)) &&
            (command.UserId is null || device.UserId == command.UserId) &&
            (command.CustomerAccountId is null || device.CustomerAccountId == command.CustomerAccountId) &&
            (command.HotelId is null || device.HotelId == command.HotelId));
        if (row is null)
        {
            return Task.FromResult(false);
        }

        row.IsActive = false;
        row.ModifiedOnUtc = DateTime.UtcNow;
        return Task.FromResult(true);
    }

    public Task<UserNotificationDeviceRecord?> MarkUserNotificationDeviceInvalidAsync(UserNotificationDeviceInvalidCommand command, CancellationToken cancellationToken = default)
    {
        var row = _devices.FirstOrDefault(device => device.Id == command.DeviceId);
        if (row is not null)
        {
            row.IsActive = false;
            row.ModifiedOnUtc = DateTime.UtcNow;
        }

        return Task.FromResult(row);
    }

    public Task<NotificationPreferenceListResult> GetNotificationPreferencesAsync(NotificationPreferenceListCommand command, CancellationToken cancellationToken = default)
    {
        var rows = _preferences
            .Where(row => command.UserId is null || row.UserId == command.UserId)
            .Where(row => command.CustomerAccountId is null || row.CustomerAccountId == command.CustomerAccountId)
            .Where(row => command.HotelId is null || row.HotelId == command.HotelId)
            .Where(row => command.EventCode is null || Same(row.EventCode, command.EventCode))
            .OrderBy(row => row.EventCode)
            .ToList();
        SetTotal(rows);
        return Task.FromResult(new NotificationPreferenceListResult { Items = rows, TotalCount = rows.Count });
    }

    public Task<NotificationPreferenceRecord?> SaveNotificationPreferenceAsync(NotificationPreferenceSaveCommand command, CancellationToken cancellationToken = default)
    {
        var row = _preferences.FirstOrDefault(item =>
            (command.Id != Guid.Empty && item.Id == command.Id) ||
            (item.UserId == command.UserId &&
             item.CustomerAccountId == command.CustomerAccountId &&
             item.HotelId == command.HotelId &&
             Same(item.EventCode, command.EventCode)));
        if (row is null)
        {
            row = new NotificationPreferenceRecord
            {
                Id = command.Id == Guid.Empty ? Guid.NewGuid() : command.Id,
                CreatedOnUtc = DateTime.UtcNow
            };
            _preferences.Add(row);
        }

        row.UserId = command.UserId;
        row.CustomerAccountId = command.CustomerAccountId;
        row.HotelId = command.HotelId;
        row.EventCode = command.EventCode;
        row.AllowInApp = command.AllowInApp;
        row.AllowPush = command.AllowPush;
        row.AllowEmail = command.AllowEmail;
        row.AllowSms = command.AllowSms;
        row.AllowWhatsApp = command.AllowWhatsApp;
        row.IsMuted = command.IsMuted;
        row.MutedUntilUtc = command.MutedUntilUtc;
        row.PreferredLanguageCode = command.PreferredLanguageCode;
        row.ModifiedOnUtc = DateTime.UtcNow;
        return Task.FromResult<NotificationPreferenceRecord?>(row);
    }
    public Task<NotificationReminderScheduleListResult> GetReminderSchedulesAsync(NotificationReminderScheduleListCommand command, CancellationToken cancellationToken = default) => Task.FromResult(new NotificationReminderScheduleListResult());
    public Task<NotificationReminderScheduleRecord?> SaveReminderScheduleAsync(NotificationReminderScheduleSaveCommand command, CancellationToken cancellationToken = default) => Task.FromResult<NotificationReminderScheduleRecord?>(command);
    public Task<ManagerSummaryScheduleListResult> GetManagerSummarySchedulesAsync(Guid? hotelId, CancellationToken cancellationToken = default) => Task.FromResult(new ManagerSummaryScheduleListResult());
    public Task<ManagerSummaryScheduleRecord?> SaveManagerSummaryScheduleAsync(ManagerSummaryScheduleSaveCommand command, CancellationToken cancellationToken = default) => Task.FromResult<ManagerSummaryScheduleRecord?>(command);
    public Task<NotificationRuleListResult> GetRulesAsync(NotificationRuleListCommand command, CancellationToken cancellationToken = default) => Task.FromResult(new NotificationRuleListResult());
    public Task<NotificationRuleRecord?> SaveRuleAsync(NotificationRuleSaveCommand command, CancellationToken cancellationToken = default) => Task.FromResult<NotificationRuleRecord?>(command);

    private static NotificationTemplateRecord ToRecord(NotificationTemplate row, int totalCount) => new()
    {
        Id = row.Id,
        HotelId = row.HotelId,
        HotelName = row.Hotel?.Name,
        TemplateCode = row.TemplateCode,
        TemplateName = row.TemplateName,
        TemplateType = row.TemplateType,
        Channel = row.Channel,
        LanguageCode = row.LanguageCode,
        SubjectTemplate = row.Subject,
        BodyTemplate = row.Body,
        IsHtml = false,
        IsDefault = row.IsDefault,
        Status = row.Status,
        RowVersion = row.RowVersion,
        TotalCount = totalCount
    };

    private static bool Same(string? left, string? right) =>
        string.Equals(left?.Trim(), right?.Trim(), StringComparison.OrdinalIgnoreCase);

    private InAppNotificationRecord? FindInAppForActor(Guid id, Guid actorId) =>
        _inAppNotifications.FirstOrDefault(row => row.Id == id && row.UserId == actorId);

    private IEnumerable<InAppNotificationRecord> BulkInAppRows(InAppNotificationBulkStateCommand command) =>
        _inAppNotifications
            .Where(row => row.UserId == command.UserId)
            .Where(row => command.HotelId is null || row.HotelId == command.HotelId)
            .Where(row => command.EventCode is null || Same(row.EventCode, command.EventCode));

    private int CountUnread(Guid userId, Guid? hotelId) =>
        _inAppNotifications.Count(row =>
            row.UserId == userId &&
            (hotelId is null || row.HotelId == hotelId) &&
            !row.IsRead &&
            !row.IsArchived);

    private void AddLog(
        NotificationQueueRecord row,
        string deliveryStatus,
        string? providerName,
        string? providerMessageId,
        string? errorMessage,
        DateTime? sentOnUtc = null,
        DateTime? failedOnUtc = null)
    {
        _logs.Add(new NotificationCreateLogCommand
        {
            Id = Guid.NewGuid(),
            QueueId = row.Id,
            HotelId = row.HotelId,
            EventCode = row.EventCode,
            Channel = row.Channel,
            RecipientType = row.RecipientType,
            RecipientName = row.RecipientName,
            RecipientAddress = row.RecipientAddress,
            Subject = row.Subject,
            Body = row.Body,
            TemplateId = row.TemplateId,
            LanguageCode = row.LanguageCode,
            RelatedEntityType = row.RelatedEntityType,
            RelatedEntityId = row.RelatedEntityId,
            DeliveryStatus = deliveryStatus,
            ProviderName = providerName,
            ProviderMessageId = providerMessageId,
            ErrorMessage = errorMessage,
            SentOnUtc = sentOnUtc,
            FailedOnUtc = failedOnUtc,
            CreatedOnUtc = DateTime.UtcNow
        });
    }

    private static void SetTotal<T>(IReadOnlyCollection<T> rows)
    {
        foreach (var row in rows)
        {
            switch (row)
            {
                case NotificationQueueRecord queue:
                    queue.TotalCount = rows.Count;
                    break;
                case NotificationLogRecord log:
                    log.TotalCount = rows.Count;
                    break;
                case InAppNotificationRecord notification:
                    notification.TotalCount = rows.Count;
                    break;
                case UserNotificationDeviceRecord device:
                    device.TotalCount = rows.Count;
                    break;
                case NotificationPreferenceRecord preference:
                    preference.TotalCount = rows.Count;
                    break;
            }
        }
    }
}
