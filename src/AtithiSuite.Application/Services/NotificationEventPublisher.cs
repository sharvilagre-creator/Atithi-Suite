using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace AtithiSuite.Application.Services;

public interface INotificationEventPublisher
{
    Task PublishAsync(NotificationEventPayload payload, CancellationToken cancellationToken = default);
}

public sealed class NotificationEventPublisher : INotificationEventPublisher
{
    private readonly INotificationRepository _repository;
    private readonly ILogger<NotificationEventPublisher> _logger;

    public NotificationEventPublisher(INotificationRepository repository, ILogger<NotificationEventPublisher> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task PublishAsync(NotificationEventPayload payload, CancellationToken cancellationToken = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(payload.RecipientAddress))
            {
                await CreateSkippedLogAsync(payload, "Recipient address is missing.", cancellationToken);
                return;
            }

            await _repository.EnqueueAsync(new NotificationEnqueueCommand
            {
                HotelId = payload.HotelId,
                EventCode = payload.EventCode,
                Channel = payload.Channel,
                RecipientType = payload.RecipientType,
                RecipientName = payload.RecipientName,
                RecipientAddress = payload.RecipientAddress,
                Subject = payload.Subject,
                Body = payload.Body,
                TemplateId = payload.TemplateId,
                RelatedEntityType = payload.RelatedEntityType,
                RelatedEntityId = payload.RelatedEntityId,
                Priority = payload.Priority,
                ScheduledOnUtc = payload.ScheduledOnUtc,
                IdempotencyKey = BuildIdempotencyKey(payload),
                CreatedBy = payload.ActorId
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Notification event {EventCode} could not be queued for {RelatedEntityType} {RelatedEntityId}", payload.EventCode, payload.RelatedEntityType, payload.RelatedEntityId);
        }
    }

    private async Task CreateSkippedLogAsync(NotificationEventPayload payload, string reason, CancellationToken cancellationToken)
    {
        await _repository.CreateLogAsync(new NotificationCreateLogCommand
        {
            HotelId = payload.HotelId,
            EventCode = payload.EventCode,
            Channel = payload.Channel,
            RecipientType = payload.RecipientType,
            RecipientName = payload.RecipientName,
            RecipientAddress = payload.RecipientAddress ?? string.Empty,
            Subject = payload.Subject,
            RelatedEntityType = payload.RelatedEntityType,
            RelatedEntityId = payload.RelatedEntityId,
            DeliveryStatus = "Skipped",
            ErrorMessage = reason,
            CreatedOnUtc = DateTime.UtcNow
        }, cancellationToken);
    }

    public static string BuildIdempotencyKey(NotificationEventPayload payload)
    {
        var hotel = payload.HotelId?.ToString("N") ?? "global";
        var entity = payload.RelatedEntityId?.ToString("N") ?? "none";
        return $"{hotel}:{payload.EventCode}:{payload.Channel}:{payload.RelatedEntityType}:{entity}:{payload.RecipientAddress}".ToLowerInvariant();
    }
}

public sealed class NotificationEventPayload
{
    public string EventCode { get; set; } = string.Empty;
    public Guid? HotelId { get; set; }
    public string Channel { get; set; } = "Email";
    public string RecipientType { get; set; } = "Guest";
    public string? RecipientName { get; set; }
    public string? RecipientAddress { get; set; }
    public string? Subject { get; set; }
    public string Body { get; set; } = string.Empty;
    public Guid? TemplateId { get; set; }
    public string? RelatedEntityType { get; set; }
    public Guid? RelatedEntityId { get; set; }
    public string Priority { get; set; } = "Normal";
    public DateTime? ScheduledOnUtc { get; set; }
    public Guid? ActorId { get; set; }
    public Dictionary<string, string?> Variables { get; set; } = [];
}
