using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AtithiSuite.API.Tests.Localization;

public sealed class LocalizedNotificationTests
{
    private static readonly Guid HotelId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid EnglishTemplateId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid MarathiTemplateId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

    [Fact]
    public async Task Publisher_queues_requested_language_template_when_available()
    {
        var repository = new CapturingNotificationRepository(Templates());
        var publisher = new NotificationEventPublisher(repository, NullLogger<NotificationEventPublisher>.Instance, new NotificationRenderingService());

        await publisher.PublishAsync(new NotificationEventPayload
        {
            HotelId = HotelId,
            EventCode = "BOOKING_CONFIRMED",
            Channel = "Email",
            RecipientType = "Guest",
            RecipientAddress = "asha@example.test",
            LanguageCode = "mr-IN",
            Variables =
            {
                ["GuestName"] = "Asha",
                ["BookingNumber"] = "BK-1001",
                ["HotelName"] = "Hotel ShivSai"
            }
        });

        Assert.NotNull(repository.LastEnqueue);
        Assert.Equal(MarathiTemplateId, repository.LastEnqueue!.TemplateId);
        Assert.Equal("mr-IN", repository.LastEnqueue.LanguageCode);
        Assert.Contains("बुकिंग", repository.LastEnqueue.Subject);
        Assert.Contains("Asha", repository.LastEnqueue.Body);
    }

    [Fact]
    public async Task Publisher_falls_back_to_english_template_when_requested_language_is_missing()
    {
        var repository = new CapturingNotificationRepository(Templates().Where(template => template.LanguageCode == "en-IN").ToList());
        var publisher = new NotificationEventPublisher(repository, NullLogger<NotificationEventPublisher>.Instance, new NotificationRenderingService());

        await publisher.PublishAsync(new NotificationEventPayload
        {
            HotelId = HotelId,
            EventCode = "BOOKING_CONFIRMED",
            Channel = "Email",
            RecipientType = "Guest",
            RecipientAddress = "asha@example.test",
            LanguageCode = "mr-IN",
            Variables =
            {
                ["GuestName"] = "Asha",
                ["BookingNumber"] = "BK-1001",
                ["HotelName"] = "Hotel ShivSai"
            }
        });

        Assert.NotNull(repository.LastEnqueue);
        Assert.Equal(EnglishTemplateId, repository.LastEnqueue!.TemplateId);
        Assert.Equal("en-IN", repository.LastEnqueue.LanguageCode);
        Assert.Contains("confirmed", repository.LastEnqueue.Subject, StringComparison.OrdinalIgnoreCase);
    }

    private static IReadOnlyList<NotificationTemplateRecord> Templates() =>
    [
        new()
        {
            Id = EnglishTemplateId,
            HotelId = HotelId,
            TemplateCode = "BOOKING_CONFIRMED",
            TemplateName = "Booking confirmed",
            TemplateType = "BookingConfirmation",
            Channel = "Email",
            LanguageCode = "en-IN",
            SubjectTemplate = "Booking {{BookingNumber}} confirmed",
            BodyTemplate = "Dear {{GuestName}}, your booking {{BookingNumber}} at {{HotelName}} is confirmed.",
            IsDefault = true,
            Status = "Active"
        },
        new()
        {
            Id = MarathiTemplateId,
            HotelId = HotelId,
            TemplateCode = "BOOKING_CONFIRMED",
            TemplateName = "बुकिंग निश्चित",
            TemplateType = "BookingConfirmation",
            Channel = "Email",
            LanguageCode = "mr-IN",
            SubjectTemplate = "बुकिंग {{BookingNumber}} निश्चित",
            BodyTemplate = "प्रिय {{GuestName}}, {{HotelName}} येथील आपली बुकिंग {{BookingNumber}} निश्चित झाली आहे.",
            IsDefault = true,
            Status = "Active"
        }
    ];

    private sealed class CapturingNotificationRepository(IReadOnlyList<NotificationTemplateRecord> templates) : INotificationRepository
    {
        public NotificationEnqueueCommand? LastEnqueue { get; private set; }

        public Task<NotificationTemplateListResult> GetTemplatesAsync(NotificationTemplateListCommand command, CancellationToken cancellationToken = default)
        {
            var rows = templates
                .Where(template => string.IsNullOrWhiteSpace(command.TemplateCode) || template.TemplateCode.Equals(command.TemplateCode, StringComparison.OrdinalIgnoreCase))
                .Where(template => string.IsNullOrWhiteSpace(command.Channel) || template.Channel.Equals(command.Channel, StringComparison.OrdinalIgnoreCase))
                .Where(template => string.IsNullOrWhiteSpace(command.LanguageCode) || template.LanguageCode?.Equals(command.LanguageCode, StringComparison.OrdinalIgnoreCase) == true)
                .Where(template => string.IsNullOrWhiteSpace(command.Status) || template.Status.Equals(command.Status, StringComparison.OrdinalIgnoreCase))
                .ToList();

            return Task.FromResult(new NotificationTemplateListResult { Items = rows, TotalCount = rows.Count });
        }

        public Task<NotificationTemplateRecord?> GetTemplateAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(templates.FirstOrDefault(template => template.Id == id));

        public Task<NotificationQueueRecord?> EnqueueAsync(NotificationEnqueueCommand command, CancellationToken cancellationToken = default)
        {
            LastEnqueue = command;
            return Task.FromResult<NotificationQueueRecord?>(new NotificationQueueRecord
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
                LanguageCode = command.LanguageCode,
                QueueStatus = "Pending",
                ScheduledOnUtc = DateTime.UtcNow,
                CreatedOnUtc = DateTime.UtcNow
            });
        }

        public Task<NotificationLogRecord?> CreateLogAsync(NotificationCreateLogCommand command, CancellationToken cancellationToken = default) =>
            Task.FromResult<NotificationLogRecord?>(command);

        public Task<NotificationDashboardRecord> GetDashboardAsync(Guid? hotelId, CancellationToken cancellationToken = default) => Task.FromResult(new NotificationDashboardRecord());
        public Task<NotificationTemplateRecord?> SaveTemplateAsync(NotificationTemplateSaveCommand command, CancellationToken cancellationToken = default) => Task.FromResult<NotificationTemplateRecord?>(command);
        public Task<bool> DeleteTemplateAsync(Guid id, Guid? actorId, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public Task<IReadOnlyList<NotificationTemplateVariableRecord>> GetTemplateVariablesAsync(string? templateType, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<NotificationTemplateVariableRecord>>([]);
        public Task<NotificationQueueListResult> GetQueueAsync(NotificationQueueListCommand command, CancellationToken cancellationToken = default) => Task.FromResult(new NotificationQueueListResult());
        public Task<NotificationQueueRecord?> GetQueueItemAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult<NotificationQueueRecord?>(null);
        public Task<IReadOnlyList<NotificationQueueRecord>> ClaimDueQueueAsync(NotificationClaimDueCommand command, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<NotificationQueueRecord>>([]);
        public Task<IReadOnlyList<NotificationQueueRecord>> RetryFailedDueAsync(NotificationRetryFailedDueCommand command, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<NotificationQueueRecord>>([]);
        public Task MarkSentAsync(NotificationMarkSentCommand command, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task MarkFailedAsync(NotificationMarkFailedCommand command, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<NotificationQueueRecord?> RetryAsync(Guid id, Guid? actorId, string? reason, CancellationToken cancellationToken = default) => Task.FromResult<NotificationQueueRecord?>(null);
        public Task<NotificationQueueRecord?> CancelAsync(Guid id, Guid? actorId, string? reason, CancellationToken cancellationToken = default) => Task.FromResult<NotificationQueueRecord?>(null);
        public Task<NotificationQueueRecord?> MarkSkippedAsync(Guid id, Guid? actorId, string? reason, CancellationToken cancellationToken = default) => Task.FromResult<NotificationQueueRecord?>(null);
        public Task<NotificationLogListResult> GetLogsAsync(NotificationLogListCommand command, CancellationToken cancellationToken = default) => Task.FromResult(new NotificationLogListResult());
        public Task<NotificationLogRecord?> GetLogAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult<NotificationLogRecord?>(null);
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
    }
}
