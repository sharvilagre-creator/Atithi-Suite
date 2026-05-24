using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AtithiSuite.API.Tests.NewReservation;

public sealed class BookingNotificationEventTests
{
    [Fact]
    public async Task PublishAsync_QueuesBookingConfirmationWithDeterministicIdempotencyKey()
    {
        var repository = new CapturingNotificationRepository();
        var publisher = new NotificationEventPublisher(repository, NullLogger<NotificationEventPublisher>.Instance);
        var hotelId = Guid.NewGuid();
        var bookingId = Guid.NewGuid();

        await publisher.PublishAsync(new NotificationEventPayload
        {
            HotelId = hotelId,
            EventCode = "BOOKING_CONFIRMED",
            Channel = "Email",
            RecipientType = "Guest",
            RecipientName = "Raj Patel",
            RecipientAddress = "guest@example.com",
            Subject = "Booking confirmed",
            Body = "Your booking is confirmed.",
            RelatedEntityType = "Booking",
            RelatedEntityId = bookingId
        });

        Assert.Single(repository.EnqueueCommands);
        var command = repository.EnqueueCommands[0];
        Assert.Equal("BOOKING_CONFIRMED", command.EventCode);
        Assert.Equal("Email", command.Channel);
        Assert.Equal("Guest", command.RecipientType);
        Assert.Equal("Booking", command.RelatedEntityType);
        Assert.Equal(bookingId, command.RelatedEntityId);
        Assert.Equal($"{{0}}:booking_confirmed:email:booking:{{1}}:guest@example.com".Replace("{0}", hotelId.ToString("N")).Replace("{1}", bookingId.ToString("N")), command.IdempotencyKey);
    }

    [Fact]
    public async Task PublishAsync_CreatesSkippedLog_WhenRecipientIsMissing()
    {
        var repository = new CapturingNotificationRepository();
        var publisher = new NotificationEventPublisher(repository, NullLogger<NotificationEventPublisher>.Instance);

        await publisher.PublishAsync(new NotificationEventPayload
        {
            EventCode = "BOOKING_CONFIRMED",
            Channel = "Email",
            RecipientType = "Guest",
            Body = "Your booking is confirmed.",
            RelatedEntityType = "Booking",
            RelatedEntityId = Guid.NewGuid()
        });

        Assert.Empty(repository.EnqueueCommands);
        Assert.Single(repository.LogCommands);
        Assert.Equal("Skipped", repository.LogCommands[0].DeliveryStatus);
        Assert.Contains("Recipient address is missing", repository.LogCommands[0].ErrorMessage);
    }

    [Theory]
    [InlineData("BOOKING_CONFIRMED", "Booking")]
    [InlineData("PAYMENT_RECEIVED", "Payment")]
    [InlineData("REFUND_PROCESSED", "Refund")]
    [InlineData("INVOICE_GENERATED", "Invoice")]
    public async Task PublishAsync_PreservesRelatedEntityContext_ForOperationalTraceability(string eventCode, string entityType)
    {
        var repository = new CapturingNotificationRepository();
        var publisher = new NotificationEventPublisher(repository, NullLogger<NotificationEventPublisher>.Instance);
        var entityId = Guid.NewGuid();

        await publisher.PublishAsync(new NotificationEventPayload
        {
            EventCode = eventCode,
            Channel = "Email",
            RecipientType = "Guest",
            RecipientAddress = "guest@example.com",
            Subject = "Guest notification",
            Body = "Notification body",
            RelatedEntityType = entityType,
            RelatedEntityId = entityId
        });

        Assert.Single(repository.EnqueueCommands);
        Assert.Equal(eventCode, repository.EnqueueCommands[0].EventCode);
        Assert.Equal(entityType, repository.EnqueueCommands[0].RelatedEntityType);
        Assert.Equal(entityId, repository.EnqueueCommands[0].RelatedEntityId);
    }

    private sealed class CapturingNotificationRepository : INotificationRepository
    {
        public List<NotificationEnqueueCommand> EnqueueCommands { get; } = [];
        public List<NotificationCreateLogCommand> LogCommands { get; } = [];

        public Task<NotificationQueueRecord?> EnqueueAsync(NotificationEnqueueCommand command, CancellationToken cancellationToken = default)
        {
            EnqueueCommands.Add(command);
            return Task.FromResult<NotificationQueueRecord?>(new NotificationQueueRecord
            {
                Id = Guid.NewGuid(),
                EventCode = command.EventCode,
                Channel = command.Channel,
                RecipientType = command.RecipientType,
                RecipientAddress = command.RecipientAddress,
                Body = command.Body,
                QueueStatus = "Pending",
                ScheduledOnUtc = command.ScheduledOnUtc ?? DateTime.UtcNow
            });
        }

        public Task<NotificationLogRecord?> CreateLogAsync(NotificationCreateLogCommand command, CancellationToken cancellationToken = default)
        {
            LogCommands.Add(command);
            return Task.FromResult<NotificationLogRecord?>(command);
        }

        public Task<NotificationDashboardRecord> GetDashboardAsync(Guid? hotelId, CancellationToken cancellationToken = default) => Task.FromResult(new NotificationDashboardRecord());
        public Task<NotificationTemplateListResult> GetTemplatesAsync(NotificationTemplateListCommand command, CancellationToken cancellationToken = default) => Task.FromResult(new NotificationTemplateListResult());
        public Task<NotificationTemplateRecord?> GetTemplateAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult<NotificationTemplateRecord?>(null);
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
