using System.Reflection;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Notifications;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace AtithiSuite.API.Tests.Communication;

public sealed class NotificationDispatchWorkerTests
{
    [Fact]
    public async Task DispatchOnceAsync_MarksQueueItemSent_WhenProviderAccepts()
    {
        var queueId = Guid.NewGuid();
        var repository = new CapturingNotificationRepository
        {
            DueRows =
            [
                new NotificationQueueRecord
                {
                    Id = queueId,
                    Channel = "Email",
                    RecipientAddress = "guest@example.com",
                    Body = "Confirmed",
                    QueueStatus = "Processing"
                }
            ]
        };

        await DispatchAsync(repository, new AcceptingProvider());

        Assert.Single(repository.SentCommands);
        Assert.Equal(queueId, repository.SentCommands[0].QueueId);
        Assert.Equal("FakeEmail", repository.SentCommands[0].ProviderName);
        Assert.Equal("provider-message-id", repository.SentCommands[0].ProviderMessageId);
        Assert.Empty(repository.FailedCommands);
    }

    [Fact]
    public async Task DispatchOnceAsync_MarksQueueItemFailed_WhenNoProviderSupportsChannel()
    {
        var queueId = Guid.NewGuid();
        var repository = new CapturingNotificationRepository
        {
            DueRows =
            [
                new NotificationQueueRecord
                {
                    Id = queueId,
                    Channel = "WhatsApp",
                    RecipientAddress = "+919876543210",
                    Body = "Confirmed",
                    QueueStatus = "Processing"
                }
            ]
        };

        await DispatchAsync(repository, new AcceptingProvider());

        Assert.Single(repository.FailedCommands);
        Assert.Equal(queueId, repository.FailedCommands[0].QueueId);
        Assert.Equal("Unsupported", repository.FailedCommands[0].ProviderName);
        Assert.Contains("No provider is registered", repository.FailedCommands[0].ErrorMessage);
    }

    [Fact]
    public async Task DispatchOnceAsync_UsesRetryDelay_WhenProviderRejects()
    {
        var queueId = Guid.NewGuid();
        var repository = new CapturingNotificationRepository
        {
            DueRows =
            [
                new NotificationQueueRecord
                {
                    Id = queueId,
                    Channel = "Email",
                    RecipientAddress = "guest@example.com",
                    Body = "Confirmed",
                    AttemptCount = 1,
                    QueueStatus = "Processing"
                }
            ]
        };

        await DispatchAsync(repository, new RejectingProvider());

        Assert.Single(repository.FailedCommands);
        Assert.Equal(queueId, repository.FailedCommands[0].QueueId);
        Assert.Equal("FakeEmail", repository.FailedCommands[0].ProviderName);
        Assert.Equal("Provider timeout.", repository.FailedCommands[0].ErrorMessage);
        Assert.Equal(15, repository.FailedCommands[0].RetryDelayMinutes);
    }

    private static async Task DispatchAsync(CapturingNotificationRepository repository, params INotificationProvider[] providers)
    {
        var services = new ServiceCollection();
        services.AddSingleton<INotificationRepository>(repository);
        foreach (var provider in providers)
        {
            services.AddSingleton(provider);
        }

        var providerRoot = services.BuildServiceProvider();
        var worker = new NotificationDispatchWorker(
            providerRoot.GetRequiredService<IServiceScopeFactory>(),
            new FixedOptionsMonitor<NotificationWorkerOptions>(new NotificationWorkerOptions
            {
                DispatchEnabled = true,
                BatchSize = 25,
                PollIntervalSeconds = 60,
                ProcessingTimeoutMinutes = 10
            }),
            NullLogger<NotificationDispatchWorker>.Instance);

        var method = typeof(NotificationDispatchWorker).GetMethod(
            "DispatchOnceAsync",
            BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
            ?? throw new MissingMethodException(nameof(NotificationDispatchWorker), "DispatchOnceAsync");

        var task = (Task)method.Invoke(worker, [new NotificationWorkerOptions { BatchSize = 25, ProcessingTimeoutMinutes = 10 }, CancellationToken.None])!;
        await task;
    }

    private sealed class AcceptingProvider : INotificationProvider
    {
        public string Channel => "Email";
        public string ProviderName => "FakeEmail";
        public Task<NotificationProviderSendResult> SendAsync(NotificationProviderMessage message, CancellationToken cancellationToken = default) =>
            Task.FromResult(NotificationProviderSendResult.Accepted(ProviderName, "provider-message-id"));
    }

    private sealed class RejectingProvider : INotificationProvider
    {
        public string Channel => "Email";
        public string ProviderName => "FakeEmail";
        public Task<NotificationProviderSendResult> SendAsync(NotificationProviderMessage message, CancellationToken cancellationToken = default) =>
            Task.FromResult(NotificationProviderSendResult.Failed(ProviderName, "Provider timeout."));
    }

    private sealed class FixedOptionsMonitor<T> : IOptionsMonitor<T>
    {
        public FixedOptionsMonitor(T value) => CurrentValue = value;
        public T CurrentValue { get; }
        public T Get(string? name) => CurrentValue;
        public IDisposable? OnChange(Action<T, string?> listener) => null;
    }

    private sealed class CapturingNotificationRepository : INotificationRepository
    {
        public IReadOnlyList<NotificationQueueRecord> DueRows { get; init; } = [];
        public List<NotificationMarkSentCommand> SentCommands { get; } = [];
        public List<NotificationMarkFailedCommand> FailedCommands { get; } = [];

        public Task<IReadOnlyList<NotificationQueueRecord>> ClaimDueQueueAsync(NotificationClaimDueCommand command, CancellationToken cancellationToken = default) =>
            Task.FromResult(DueRows);

        public Task MarkSentAsync(NotificationMarkSentCommand command, CancellationToken cancellationToken = default)
        {
            SentCommands.Add(command);
            return Task.CompletedTask;
        }

        public Task MarkFailedAsync(NotificationMarkFailedCommand command, CancellationToken cancellationToken = default)
        {
            FailedCommands.Add(command);
            return Task.CompletedTask;
        }

        public Task<NotificationDashboardRecord> GetDashboardAsync(Guid? hotelId, CancellationToken cancellationToken = default) => Task.FromResult(new NotificationDashboardRecord());
        public Task<NotificationTemplateListResult> GetTemplatesAsync(NotificationTemplateListCommand command, CancellationToken cancellationToken = default) => Task.FromResult(new NotificationTemplateListResult());
        public Task<NotificationTemplateRecord?> GetTemplateAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult<NotificationTemplateRecord?>(null);
        public Task<NotificationTemplateRecord?> SaveTemplateAsync(NotificationTemplateSaveCommand command, CancellationToken cancellationToken = default) => Task.FromResult<NotificationTemplateRecord?>(command);
        public Task<bool> DeleteTemplateAsync(Guid id, Guid? actorId, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public Task<IReadOnlyList<NotificationTemplateVariableRecord>> GetTemplateVariablesAsync(string? templateType, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<NotificationTemplateVariableRecord>>([]);
        public Task<NotificationQueueRecord?> EnqueueAsync(NotificationEnqueueCommand command, CancellationToken cancellationToken = default) => Task.FromResult<NotificationQueueRecord?>(null);
        public Task<NotificationQueueListResult> GetQueueAsync(NotificationQueueListCommand command, CancellationToken cancellationToken = default) => Task.FromResult(new NotificationQueueListResult());
        public Task<NotificationQueueRecord?> GetQueueItemAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult<NotificationQueueRecord?>(null);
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
    }
}
