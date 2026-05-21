namespace AtithiSuite.Core.Interfaces;

public interface INotificationProvider
{
    string Channel { get; }
    string ProviderName { get; }
    Task<NotificationProviderSendResult> SendAsync(NotificationProviderMessage message, CancellationToken cancellationToken = default);
}

public sealed class NotificationProviderMessage
{
    public Guid QueueId { get; set; }
    public Guid? HotelId { get; set; }
    public string Channel { get; set; } = "Email";
    public string RecipientAddress { get; set; } = string.Empty;
    public string? RecipientName { get; set; }
    public string? Subject { get; set; }
    public string Body { get; set; } = string.Empty;
    public IReadOnlyList<NotificationProviderAttachment> Attachments { get; set; } = [];
}

public sealed class NotificationProviderAttachment
{
    public string FileName { get; set; } = string.Empty;
    public string? FileUrl { get; set; }
    public string? FileStoragePath { get; set; }
    public string? ContentType { get; set; }
}

public sealed class NotificationProviderSendResult
{
    public bool Success { get; set; }
    public string ProviderName { get; set; } = string.Empty;
    public string? ProviderMessageId { get; set; }
    public string? ErrorMessage { get; set; }

    public static NotificationProviderSendResult Accepted(string providerName, string? providerMessageId = null) =>
        new() { Success = true, ProviderName = providerName, ProviderMessageId = providerMessageId };

    public static NotificationProviderSendResult Failed(string providerName, string errorMessage) =>
        new() { Success = false, ProviderName = providerName, ErrorMessage = errorMessage };
}
