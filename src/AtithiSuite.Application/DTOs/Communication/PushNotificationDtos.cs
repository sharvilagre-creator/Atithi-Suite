namespace AtithiSuite.Application.DTOs.Communication;

public sealed class NotificationUnreadCountResponse
{
    public int UnreadCount { get; set; }
}

public sealed class InAppNotificationBulkActionRequest
{
    public Guid? HotelId { get; set; }
    public string? EventCode { get; set; }
}

public sealed class InAppNotificationBulkActionResponse
{
    public int UpdatedCount { get; set; }
    public int UnreadCount { get; set; }
}

public sealed class RealtimeNotificationDto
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

public sealed class RealtimeNotificationReceivedDto
{
    public RealtimeNotificationDto Notification { get; set; } = new();
    public int UnreadCount { get; set; }
}

public sealed class RealtimeNotificationReadStateDto
{
    public Guid NotificationId { get; set; }
    public bool IsRead { get; set; }
    public bool IsArchived { get; set; }
    public int UnreadCount { get; set; }
}

public sealed class PushDeviceRegistrationRequest
{
    public string DeviceToken { get; set; } = string.Empty;
    public string Platform { get; set; } = "Web";
    public string PushProvider { get; set; } = "FCM";
    public string? DeviceName { get; set; }
    public string? BrowserName { get; set; }
    public string? AppVersion { get; set; }
    public string? OsVersion { get; set; }
    public Guid? HotelId { get; set; }
}

public sealed class PushDeviceUnregisterRequest
{
    public Guid? DeviceId { get; set; }
    public string? DeviceToken { get; set; }
    public Guid? HotelId { get; set; }
}

public sealed class PushDeviceDto
{
    public Guid Id { get; set; }
    public Guid? HotelId { get; set; }
    public string DeviceTokenHash { get; set; } = string.Empty;
    public string Platform { get; set; } = "Web";
    public string PushProvider { get; set; } = "FCM";
    public string? DeviceName { get; set; }
    public string? BrowserName { get; set; }
    public string? AppVersion { get; set; }
    public string? OsVersion { get; set; }
    public bool IsActive { get; set; }
    public DateTime? LastSeenOnUtc { get; set; }
    public DateTime CreatedOnUtc { get; set; }
}

public sealed class PushDeviceListResponse
{
    public IReadOnlyList<PushDeviceDto> Items { get; set; } = [];
    public int TotalCount { get; set; }
}

public sealed class PushTestRequest
{
    public Guid? DeviceId { get; set; }
    public string Title { get; set; } = "Atithi Suite test";
    public string Message { get; set; } = "Push notifications are enabled.";
}

public sealed class PushTestResponse
{
    public Guid? QueueId { get; set; }
    public Guid? LogId { get; set; }
    public string DeliveryStatus { get; set; } = "Skipped";
    public string Message { get; set; } = string.Empty;
}

public sealed class NotificationPreferenceDto
{
    public Guid Id { get; set; }
    public Guid? HotelId { get; set; }
    public string EventCode { get; set; } = string.Empty;
    public bool AllowInApp { get; set; } = true;
    public bool AllowPush { get; set; } = true;
    public bool AllowEmail { get; set; } = true;
    public bool AllowSms { get; set; } = true;
    public bool AllowWhatsApp { get; set; } = true;
    public bool IsMuted { get; set; }
    public DateTime? MutedUntilUtc { get; set; }
    public string PreferredLanguageCode { get; set; } = "en-IN";
}

public sealed class NotificationPreferenceListResponse
{
    public IReadOnlyList<NotificationPreferenceDto> Items { get; set; } = [];
    public int TotalCount { get; set; }
}

public sealed class NotificationPreferenceUpsertRequest
{
    public Guid? Id { get; set; }
    public Guid? HotelId { get; set; }
    public string EventCode { get; set; } = "GENERAL";
    public bool AllowInApp { get; set; } = true;
    public bool AllowPush { get; set; } = true;
    public bool AllowEmail { get; set; } = true;
    public bool AllowSms { get; set; } = true;
    public bool AllowWhatsApp { get; set; } = true;
    public bool IsMuted { get; set; }
    public DateTime? MutedUntilUtc { get; set; }
    public string PreferredLanguageCode { get; set; } = "en-IN";
}
