using AtithiSuite.Core.Interfaces;
using Microsoft.AspNetCore.SignalR;

namespace AtithiSuite.API.Hubs;

public sealed class SignalRNotificationSender : IRealtimeNotificationSender
{
    private readonly IHubContext<NotificationHub> _hubContext;

    public SignalRNotificationSender(IHubContext<NotificationHub> hubContext) => _hubContext = hubContext;

    public Task SendNotificationReceivedAsync(
        Guid userId,
        RealtimeNotificationPayload notification,
        int unreadCount,
        CancellationToken cancellationToken = default) =>
        _hubContext.Clients
            .Group(NotificationHub.UserGroup(userId))
            .SendAsync("notificationReceived", new { notification, unreadCount }, cancellationToken);

    public Task SendUnreadCountChangedAsync(
        Guid userId,
        int unreadCount,
        CancellationToken cancellationToken = default) =>
        _hubContext.Clients
            .Group(NotificationHub.UserGroup(userId))
            .SendAsync("unreadCountChanged", new { unreadCount }, cancellationToken);

    public Task SendReadStateChangedAsync(
        Guid userId,
        NotificationReadStateChangedPayload payload,
        CancellationToken cancellationToken = default) =>
        _hubContext.Clients
            .Group(NotificationHub.UserGroup(userId))
            .SendAsync("notificationReadStateChanged", payload, cancellationToken);
}
