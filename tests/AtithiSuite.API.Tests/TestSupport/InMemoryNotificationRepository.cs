using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AtithiSuite.API.Tests.TestSupport;

public sealed class InMemoryNotificationRepository : INotificationRepository
{
    private readonly AppDbContext _context;

    public InMemoryNotificationRepository(AppDbContext context) => _context = context;

    public Task<NotificationDashboardRecord> GetDashboardAsync(Guid? hotelId, CancellationToken cancellationToken = default) =>
        Task.FromResult(new NotificationDashboardRecord());

    public async Task<NotificationTemplateListResult> GetTemplatesAsync(NotificationTemplateListCommand command, CancellationToken cancellationToken = default)
    {
        var rows = _context.NotificationTemplates.Where(x => !x.IsDeleted);
        if (command.HotelId.HasValue) rows = rows.Where(x => x.HotelId == command.HotelId);
        if (!string.IsNullOrWhiteSpace(command.TemplateCode)) rows = rows.Where(x => x.TemplateCode == command.TemplateCode);
        if (!string.IsNullOrWhiteSpace(command.TemplateType)) rows = rows.Where(x => x.TemplateType == command.TemplateType);
        if (!string.IsNullOrWhiteSpace(command.Channel)) rows = rows.Where(x => x.Channel == command.Channel);
        if (!string.IsNullOrWhiteSpace(command.LanguageCode)) rows = rows.Where(x => x.LanguageCode == command.LanguageCode);
        if (!string.IsNullOrWhiteSpace(command.Status)) rows = rows.Where(x => x.Status == command.Status);
        if (!string.IsNullOrWhiteSpace(command.Search))
        {
            var search = command.Search.Trim().ToLowerInvariant();
            rows = rows.Where(x => x.TemplateCode.ToLower().Contains(search) || x.TemplateName.ToLower().Contains(search));
        }

        var page = Math.Max(1, command.Page);
        var pageSize = Math.Clamp(command.PageSize <= 0 ? 20 : command.PageSize, 1, 100);
        var total = await rows.CountAsync(cancellationToken);
        var items = await rows
            .OrderBy(x => x.TemplateCode)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => ToRecord(x, total))
            .ToListAsync(cancellationToken);

        return new NotificationTemplateListResult { Items = items, TotalCount = total };
    }

    public async Task<NotificationTemplateRecord?> GetTemplateAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var row = await _context.NotificationTemplates.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
        return row is null ? null : ToRecord(row, 1);
    }

    public async Task<NotificationTemplateRecord?> SaveTemplateAsync(NotificationTemplateSaveCommand command, CancellationToken cancellationToken = default)
    {
        var row = await _context.NotificationTemplates.FirstOrDefaultAsync(x => x.Id == command.Id && !x.IsDeleted, cancellationToken);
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
        await _context.SaveChangesAsync(cancellationToken);

        return ToRecord(row, 1);
    }

    public async Task<bool> DeleteTemplateAsync(Guid id, Guid? actorId, CancellationToken cancellationToken = default)
    {
        var row = await _context.NotificationTemplates.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
        if (row is null) return false;
        row.IsDeleted = true;
        row.Status = "Inactive";
        row.IsDefault = false;
        await _context.SaveChangesAsync(cancellationToken);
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

    public Task<NotificationQueueRecord?> EnqueueAsync(NotificationEnqueueCommand command, CancellationToken cancellationToken = default) =>
        Task.FromResult<NotificationQueueRecord?>(new NotificationQueueRecord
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
            CreatedOnUtc = DateTime.UtcNow
        });

    public Task<NotificationQueueListResult> GetQueueAsync(NotificationQueueListCommand command, CancellationToken cancellationToken = default) =>
        Task.FromResult(new NotificationQueueListResult());

    public Task<NotificationQueueRecord?> GetQueueItemAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult<NotificationQueueRecord?>(null);

    public Task<IReadOnlyList<NotificationQueueRecord>> ClaimDueQueueAsync(NotificationClaimDueCommand command, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<NotificationQueueRecord>>([]);

    public Task<IReadOnlyList<NotificationQueueRecord>> RetryFailedDueAsync(NotificationRetryFailedDueCommand command, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<NotificationQueueRecord>>([]);

    public Task MarkSentAsync(NotificationMarkSentCommand command, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task MarkFailedAsync(NotificationMarkFailedCommand command, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task<NotificationQueueRecord?> RetryAsync(Guid id, Guid? actorId, string? reason, CancellationToken cancellationToken = default) => Task.FromResult<NotificationQueueRecord?>(null);
    public Task<NotificationQueueRecord?> CancelAsync(Guid id, Guid? actorId, string? reason, CancellationToken cancellationToken = default) => Task.FromResult<NotificationQueueRecord?>(null);
    public Task<NotificationQueueRecord?> MarkSkippedAsync(Guid id, Guid? actorId, string? reason, CancellationToken cancellationToken = default) => Task.FromResult<NotificationQueueRecord?>(null);
    public Task<NotificationLogListResult> GetLogsAsync(NotificationLogListCommand command, CancellationToken cancellationToken = default) => Task.FromResult(new NotificationLogListResult());
    public Task<NotificationLogRecord?> GetLogAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult<NotificationLogRecord?>(null);
    public Task<NotificationLogRecord?> CreateLogAsync(NotificationCreateLogCommand command, CancellationToken cancellationToken = default) => Task.FromResult<NotificationLogRecord?>(command);
    public Task<NotificationQueueRecord?> ResendLogAsync(Guid logId, Guid? actorId, string? reason, CancellationToken cancellationToken = default) => Task.FromResult<NotificationQueueRecord?>(null);
    public Task<IReadOnlyList<NotificationProviderSettingRecord>> GetProviderSettingsAsync(Guid? hotelId, string? channel, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<NotificationProviderSettingRecord>>([]);
    public Task<NotificationProviderSettingRecord?> SaveProviderSettingAsync(NotificationProviderSettingSaveCommand command, CancellationToken cancellationToken = default) => Task.FromResult<NotificationProviderSettingRecord?>(command);
    public Task<InAppNotificationListResult> GetInAppNotificationsAsync(InAppNotificationListCommand command, CancellationToken cancellationToken = default) => Task.FromResult(new InAppNotificationListResult());
    public Task<InAppNotificationRecord?> CreateInAppNotificationAsync(InAppNotificationCreateCommand command, CancellationToken cancellationToken = default) => Task.FromResult<InAppNotificationRecord?>(null);
    public Task<InAppNotificationRecord?> MarkInAppNotificationReadAsync(Guid id, Guid actorId, CancellationToken cancellationToken = default) => Task.FromResult<InAppNotificationRecord?>(null);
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
}
