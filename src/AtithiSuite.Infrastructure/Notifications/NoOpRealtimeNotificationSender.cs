using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Infrastructure.Notifications;

public sealed class NoOpRealtimeNotificationSender : IRealtimeNotificationSender
{
    public Task SendNotificationReceivedAsync(
        Guid userId,
        RealtimeNotificationPayload notification,
        int unreadCount,
        CancellationToken cancellationToken = default) =>
        Task.CompletedTask;

    public Task SendUnreadCountChangedAsync(
        Guid userId,
        int unreadCount,
        CancellationToken cancellationToken = default) =>
        Task.CompletedTask;

    public Task SendReadStateChangedAsync(
        Guid userId,
        NotificationReadStateChangedPayload payload,
        CancellationToken cancellationToken = default) =>
        Task.CompletedTask;
}
