namespace AtithiSuite.Core.Interfaces;

public interface IPushNotificationSender
{
    Task<PushNotificationSendResult> SendAsync(
        PushNotificationSendCommand command,
        CancellationToken cancellationToken = default);
}

public sealed class PushNotificationSendCommand
{
    public Guid? NotificationId { get; set; }
    public string DeviceToken { get; set; } = string.Empty;
    public string PushProvider { get; set; } = "FCM";
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string? EventCode { get; set; }
    public string? DeepLink { get; set; }
    public IReadOnlyDictionary<string, string> Data { get; set; } = new Dictionary<string, string>();
}

public sealed class PushNotificationSendResult
{
    public bool Success { get; set; }
    public bool InvalidToken { get; set; }
    public string DeliveryStatus { get; set; } = "Failed";
    public string ProviderName { get; set; } = "FCM";
    public string? ProviderMessageId { get; set; }
    public string? ErrorMessage { get; set; }

    public static PushNotificationSendResult Sent(string providerName, string? providerMessageId) => new()
    {
        Success = true,
        DeliveryStatus = "Sent",
        ProviderName = providerName,
        ProviderMessageId = providerMessageId
    };

    public static PushNotificationSendResult Failed(string providerName, string errorMessage, bool invalidToken = false) => new()
    {
        Success = false,
        InvalidToken = invalidToken,
        DeliveryStatus = invalidToken ? "InvalidToken" : "Failed",
        ProviderName = providerName,
        ErrorMessage = errorMessage
    };
}
