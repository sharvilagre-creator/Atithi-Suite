namespace AtithiSuite.Core.Entities;

public class NotificationTemplate
{
    public Guid Id { get; set; }
    public Guid? HotelId { get; set; }
    public string TemplateCode { get; set; } = string.Empty;
    public string TemplateName { get; set; } = string.Empty;
    public string TemplateType { get; set; } = "BookingConfirmation";
    public string Channel { get; set; } = "Email";
    public string? Subject { get; set; }
    public string Body { get; set; } = string.Empty;
    public string? VariablesJson { get; set; }
    public string? LanguageCode { get; set; }
    public bool IsDefault { get; set; }
    public string Status { get; set; } = "Active";
    public Guid? CreatedBy { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public Guid? ModifiedBy { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }
    public bool IsDeleted { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public Hotel? Hotel { get; set; }
}

public class NotificationTemplateVariable
{
    public int Id { get; set; }
    public string TemplateType { get; set; } = string.Empty;
    public string VariableName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? ExampleValue { get; set; }
    public string Status { get; set; } = "Active";
}

public class NotificationRule
{
    public Guid Id { get; set; }
    public Guid HotelId { get; set; }
    public string EventCode { get; set; } = string.Empty;
    public string Channel { get; set; } = "Email";
    public string RecipientType { get; set; } = "Guest";
    public Guid? TemplateId { get; set; }
    public bool IsEnabled { get; set; } = true;
    public bool SendImmediately { get; set; } = true;
    public int? DelayMinutes { get; set; }
    public string Status { get; set; } = "Active";
    public Guid? CreatedBy { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public Guid? ModifiedBy { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }
}

public class NotificationQueueItem
{
    public Guid Id { get; set; }
    public Guid? HotelId { get; set; }
    public string EventCode { get; set; } = string.Empty;
    public string Channel { get; set; } = "Email";
    public string RecipientType { get; set; } = "Guest";
    public string? RecipientName { get; set; }
    public string RecipientAddress { get; set; } = string.Empty;
    public string? Subject { get; set; }
    public string Body { get; set; } = string.Empty;
    public Guid? TemplateId { get; set; }
    public string? RelatedEntityType { get; set; }
    public Guid? RelatedEntityId { get; set; }
    public string Priority { get; set; } = "Normal";
    public string QueueStatus { get; set; } = "Pending";
    public DateTime ScheduledOnUtc { get; set; }
    public DateTime? SentOnUtc { get; set; }
    public int AttemptCount { get; set; }
    public int MaxAttempts { get; set; } = 3;
    public DateTime? LastAttemptOnUtc { get; set; }
    public string? LastError { get; set; }
    public string? ProviderName { get; set; }
    public string? ProviderMessageId { get; set; }
    public string? IdempotencyKey { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}

public class NotificationLog
{
    public Guid Id { get; set; }
    public Guid? QueueId { get; set; }
    public Guid? HotelId { get; set; }
    public string EventCode { get; set; } = string.Empty;
    public string Channel { get; set; } = "Email";
    public string RecipientType { get; set; } = "Guest";
    public string? RecipientName { get; set; }
    public string RecipientAddress { get; set; } = string.Empty;
    public string? Subject { get; set; }
    public string? RelatedEntityType { get; set; }
    public Guid? RelatedEntityId { get; set; }
    public string DeliveryStatus { get; set; } = "Sent";
    public string? ProviderName { get; set; }
    public string? ProviderMessageId { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime? SentOnUtc { get; set; }
    public DateTime? DeliveredOnUtc { get; set; }
    public DateTime? FailedOnUtc { get; set; }
    public DateTime CreatedOnUtc { get; set; }
}

public class NotificationAttachment
{
    public Guid Id { get; set; }
    public Guid QueueId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string? FileUrl { get; set; }
    public string? FileStoragePath { get; set; }
    public string? ContentType { get; set; }
    public long? FileSizeInBytes { get; set; }
    public DateTime CreatedOnUtc { get; set; }
}
