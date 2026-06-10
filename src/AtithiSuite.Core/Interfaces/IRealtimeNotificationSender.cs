namespace AtithiSuite.Core.Interfaces;

public interface IRealtimeNotificationSender
{
    Task SendNotificationReceivedAsync(
        Guid userId,
        RealtimeNotificationPayload notification,
        int unreadCount,
        CancellationToken cancellationToken = default);

    Task SendUnreadCountChangedAsync(
        Guid userId,
        int unreadCount,
        CancellationToken cancellationToken = default);

    Task SendReadStateChangedAsync(
        Guid userId,
        NotificationReadStateChangedPayload payload,
        CancellationToken cancellationToken = default);
}

public sealed class RealtimeNotificationPayload
{
    public Guid Id { get; set; }
    public string EventCode { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Priority { get; set; } = "Normal";
    public string? Severity { get; set; }
    public string? DeepLink { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public bool IsRead { get; set; }
}

public sealed class NotificationReadStateChangedPayload
{
    public Guid NotificationId { get; set; }
    public bool IsRead { get; set; }
    public bool IsArchived { get; set; }
    public int UnreadCount { get; set; }
}
