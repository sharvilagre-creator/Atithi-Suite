namespace AtithiSuite.Infrastructure.Notifications;

public sealed class NotificationPushOptions
{
    public bool RealtimeEnabled { get; set; } = true;
    public bool PushEnabled { get; set; }
    public int PushBatchSize { get; set; } = 50;
    public int PushHttpTimeoutSeconds { get; set; } = 15;
    public string? FirebaseProjectId { get; set; }
    public string? FirebaseCredentialSecretReference { get; set; }
    public string? FirebaseCredentialEnvironmentVariable { get; set; }
    public string? FirebaseServiceAccountJson { get; set; }
    public string? FirebaseVapidPublicKey { get; set; }
}
