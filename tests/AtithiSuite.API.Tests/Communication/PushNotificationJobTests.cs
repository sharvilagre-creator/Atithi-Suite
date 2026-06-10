using AtithiSuite.API.Tests.TestSupport;
using AtithiSuite.Application.DTOs.Communication;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.BackgroundJobs;
using AtithiSuite.Infrastructure.Notifications;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace AtithiSuite.API.Tests.Communication;

public sealed class PushNotificationJobTests
{
    [Fact]
    public async Task PushNotificationJob_FansOutToActiveDevicesMarksSentLogsDeliveryAndHeartbeat()
    {
        await using var context = new TestDataStore();
        var repository = new InMemoryNotificationRepository(context);
        var userId = Guid.NewGuid();
        await RegisterDeviceAsync(repository, userId, "token-1");
        await RegisterDeviceAsync(repository, userId, "token-2");
        await EnqueuePushAsync(repository, userId, "ROOM_READY");
        var push = new RecordingPushNotificationSender();
        var heartbeat = new RecordingBackgroundJobRepository();
        var job = new PushNotificationJob(
            heartbeat,
            CreateProcessor(repository, push),
            NullLogger<PushNotificationJob>.Instance);

        await job.ExecuteAsync();

        Assert.Equal(2, push.Sends.Count);
        var sent = await repository.GetQueueAsync(new NotificationQueueListCommand { Channel = "Push", QueueStatus = "Sent" });
        var queueItem = Assert.Single(sent.Items);
        Assert.Equal("fake-1,fake-2", queueItem.ProviderMessageId);
        var logs = await repository.GetLogsAsync(new NotificationLogListCommand { Channel = "Push", DeliveryStatus = "Sent" });
        Assert.Single(logs.Items);
        Assert.Equal(nameof(PushNotificationJob), heartbeat.LastJobName);
        Assert.Equal("Healthy", heartbeat.LastStatus);
        Assert.Contains("Processed 1", heartbeat.LastMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ProcessPendingAsync_SkipsNonCriticalPushWhenUserPreferenceBlocksPush()
    {
        await using var context = new TestDataStore();
        var repository = new InMemoryNotificationRepository(context);
        var userId = Guid.NewGuid();
        await RegisterDeviceAsync(repository, userId, "token-1");
        await SavePreferenceAsync(repository, userId, "ROOM_READY", allowPush: false);
        await EnqueuePushAsync(repository, userId, "ROOM_READY");
        var push = new RecordingPushNotificationSender();

        var processed = await CreateProcessor(repository, push).ProcessPendingAsync();

        Assert.Equal(1, processed);
        Assert.Empty(push.Sends);
        var skipped = await repository.GetQueueAsync(new NotificationQueueListCommand { Channel = "Push", QueueStatus = "Skipped" });
        Assert.Single(skipped.Items);
        var log = Assert.Single((await repository.GetLogsAsync(new NotificationLogListCommand { DeliveryStatus = "Skipped" })).Items);
        Assert.Contains("preference", log.ErrorMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ProcessPendingAsync_DeactivatesInvalidTokenAndMarksQueueFailed()
    {
        await using var context = new TestDataStore();
        var repository = new InMemoryNotificationRepository(context);
        var userId = Guid.NewGuid();
        var device = await RegisterDeviceAsync(repository, userId, "token-1");
        await EnqueuePushAsync(repository, userId, "ROOM_READY");
        var push = new RecordingPushNotificationSender();
        push.QueueResult(PushNotificationSendResult.Failed("FCM", "UNREGISTERED", invalidToken: true));

        await CreateProcessor(repository, push).ProcessPendingAsync();

        var activeDevices = await repository.ListUserNotificationDevicesAsync(new UserNotificationDeviceListCommand { UserId = userId, IsActive = true });
        Assert.Empty(activeDevices.Items);
        var failed = await repository.GetQueueAsync(new NotificationQueueListCommand { Channel = "Push", QueueStatus = "Failed" });
        Assert.Single(failed.Items);
        Assert.Contains(device.DeviceTokenHash, failed.Items[0].LastError, StringComparison.OrdinalIgnoreCase);
        var log = Assert.Single((await repository.GetLogsAsync(new NotificationLogListCommand { DeliveryStatus = "Failed" })).Items);
        Assert.Contains("UNREGISTERED", log.ErrorMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ProcessPendingAsync_LogsPartialDeviceFailuresWhenAnotherDeviceSucceeds()
    {
        await using var context = new TestDataStore();
        var repository = new InMemoryNotificationRepository(context);
        var userId = Guid.NewGuid();
        await RegisterDeviceAsync(repository, userId, "token-1");
        var failedDevice = await RegisterDeviceAsync(repository, userId, "token-2");
        await EnqueuePushAsync(repository, userId, "ROOM_READY");
        var push = new RecordingPushNotificationSender();
        push.QueueResult(PushNotificationSendResult.Failed("FCM", "provider timeout"));
        push.QueueResult(PushNotificationSendResult.Sent("FCM", "message-1"));

        await CreateProcessor(repository, push).ProcessPendingAsync();

        var sent = await repository.GetQueueAsync(new NotificationQueueListCommand { Channel = "Push", QueueStatus = "Sent" });
        var failedLogs = await repository.GetLogsAsync(new NotificationLogListCommand { Channel = "Push", DeliveryStatus = "Failed" });

        Assert.Single(sent.Items);
        var failedLog = Assert.Single(failedLogs.Items);
        Assert.Equal(failedDevice.DeviceTokenHash, failedLog.RecipientAddress);
        Assert.Contains("provider timeout", failedLog.ErrorMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ProcessPendingAsync_SkipsUrgentPushWhenUserPreferenceBlocksPushUntilRuleOverrideExists()
    {
        await using var context = new TestDataStore();
        var repository = new InMemoryNotificationRepository(context);
        var userId = Guid.NewGuid();
        await RegisterDeviceAsync(repository, userId, "token-1");
        await SavePreferenceAsync(repository, userId, "PAYMENT_FAILED", allowPush: false);
        await EnqueuePushAsync(repository, userId, "PAYMENT_FAILED", priority: "Urgent");
        var push = new RecordingPushNotificationSender();

        await CreateProcessor(repository, push).ProcessPendingAsync();

        Assert.Empty(push.Sends);
        var skipped = await repository.GetQueueAsync(new NotificationQueueListCommand { Channel = "Push", QueueStatus = "Skipped" });
        Assert.Single(skipped.Items);
    }

    private static async Task<PushDeviceDto> RegisterDeviceAsync(InMemoryNotificationRepository repository, Guid userId, string token)
    {
        var service = new NotificationService(repository, new NotificationRenderingService());
        return await service.RegisterPushDeviceAsync(new PushDeviceRegistrationRequest
        {
            DeviceToken = token,
            Platform = "Web",
            PushProvider = "FCM"
        }, userId);
    }

    private static async Task SavePreferenceAsync(InMemoryNotificationRepository repository, Guid userId, string eventCode, bool allowPush)
    {
        var service = new NotificationService(repository, new NotificationRenderingService());
        await service.SavePreferenceAsync(new NotificationPreferenceUpsertRequest
        {
            EventCode = eventCode,
            AllowPush = allowPush,
            AllowInApp = true,
            AllowEmail = true,
            AllowSms = true,
            AllowWhatsApp = true
        }, userId);
    }

    private static Task<NotificationQueueRecord?> EnqueuePushAsync(
        InMemoryNotificationRepository repository,
        Guid userId,
        string eventCode,
        string priority = "Normal") =>
        repository.EnqueueAsync(new NotificationEnqueueCommand
        {
            Channel = "Push",
            RecipientType = "User",
            RecipientAddress = userId.ToString("D"),
            EventCode = eventCode,
            Subject = eventCode.Replace('_', ' '),
            Body = $"Push body for {eventCode}.",
            Priority = priority,
            ScheduledOnUtc = new DateTime(2026, 6, 7, 8, 55, 0, DateTimeKind.Utc)
        });

    private static PushNotificationProcessor CreateProcessor(
        InMemoryNotificationRepository repository,
        RecordingPushNotificationSender push,
        DateTimeOffset? now = null) =>
        new(
            repository,
            push,
            Options.Create(new NotificationPushOptions { PushEnabled = true, PushBatchSize = 50 }),
            new FixedTimeProvider(now ?? new DateTimeOffset(2026, 6, 7, 9, 0, 0, TimeSpan.Zero)),
            NullLogger<PushNotificationProcessor>.Instance);

    private sealed class FixedTimeProvider : TimeProvider
    {
        private readonly DateTimeOffset _utcNow;

        public FixedTimeProvider(DateTimeOffset utcNow) => _utcNow = utcNow;

        public override DateTimeOffset GetUtcNow() => _utcNow;
    }

    private sealed class RecordingBackgroundJobRepository : IBackgroundJobRepository
    {
        public string? LastJobName { get; private set; }
        public string? LastStatus { get; private set; }
        public string? LastMessage { get; private set; }

        public Task UpdateHeartbeatAsync(string jobName, string status, string? message, CancellationToken cancellationToken = default)
        {
            LastJobName = jobName;
            LastStatus = status;
            LastMessage = message;
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<BackgroundJobDefinitionRecord>> ListDefinitionsAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<PagedResult<BackgroundJobRunRecord>> ListRunsAsync(BackgroundJobRunQuery query, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<BackgroundJobRunRecord?> CreateRunAsync(BackgroundJobRunRecord run, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<BackgroundJobRunRecord?> EnqueueScheduledRunAsync(BackgroundJobScheduleRunCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<BackgroundJobRunRecord?> ClaimNextQueuedRunAsync(BackgroundJobClaimCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<BackgroundJobRunRecord?> HeartbeatRunAsync(BackgroundJobHeartbeatCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<int> MarkStaleRunningAsync(BackgroundJobStaleRunCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<BackgroundJobRunRecord?> CompleteRunAsync(Guid runId, string status, string? errorMessage, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<BackgroundJobDefinitionRecord?> SetEnabledAsync(string jobName, bool isEnabled, Guid actorId, string? reason, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
