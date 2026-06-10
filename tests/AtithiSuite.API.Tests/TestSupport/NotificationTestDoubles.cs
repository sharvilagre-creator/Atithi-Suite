using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.API.Tests.TestSupport;

public sealed class RecordingRealtimeNotificationSender : IRealtimeNotificationSender
{
    public List<(Guid UserId, RealtimeNotificationPayload Notification, int UnreadCount)> Notifications { get; } = [];
    public List<(Guid UserId, int UnreadCount)> UnreadCounts { get; } = [];
    public List<(Guid UserId, NotificationReadStateChangedPayload Payload)> ReadStates { get; } = [];

    public Task SendNotificationReceivedAsync(
        Guid userId,
        RealtimeNotificationPayload notification,
        int unreadCount,
        CancellationToken cancellationToken = default)
    {
        Notifications.Add((userId, notification, unreadCount));
        return Task.CompletedTask;
    }

    public Task SendUnreadCountChangedAsync(
        Guid userId,
        int unreadCount,
        CancellationToken cancellationToken = default)
    {
        UnreadCounts.Add((userId, unreadCount));
        return Task.CompletedTask;
    }

    public Task SendReadStateChangedAsync(
        Guid userId,
        NotificationReadStateChangedPayload payload,
        CancellationToken cancellationToken = default)
    {
        ReadStates.Add((userId, payload));
        return Task.CompletedTask;
    }
}

public sealed class RecordingPushNotificationSender : IPushNotificationSender
{
    private readonly Queue<PushNotificationSendResult> _queuedResults = new();

    public List<PushNotificationSendCommand> Sends { get; } = [];

    public void QueueResult(PushNotificationSendResult result) => _queuedResults.Enqueue(result);

    public Task<PushNotificationSendResult> SendAsync(
        PushNotificationSendCommand command,
        CancellationToken cancellationToken = default)
    {
        Sends.Add(command);
        return Task.FromResult(_queuedResults.Count > 0
            ? _queuedResults.Dequeue()
            : PushNotificationSendResult.Sent("FakeFCM", $"fake-{Sends.Count}"));
    }
}
