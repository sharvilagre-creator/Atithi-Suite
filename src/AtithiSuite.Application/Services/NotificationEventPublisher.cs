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
    private readonly INotificationRenderingService _renderer;
    private readonly ILogger<NotificationEventPublisher> _logger;

    public NotificationEventPublisher(INotificationRepository repository, ILogger<NotificationEventPublisher> logger, INotificationRenderingService? renderer = null)
    {
        _repository = repository;
        _logger = logger;
        _renderer = renderer ?? new NotificationRenderingService();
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

            var languageCode = NormalizeLanguageCode(payload.LanguageCode);
            var subject = payload.Subject;
            var body = payload.Body;
            var templateId = payload.TemplateId;
            var template = await ResolveTemplateAsync(payload, languageCode, cancellationToken);
            if (template is not null)
            {
                var rendered = _renderer.RenderProduction(template, payload.Variables);
                subject = string.IsNullOrWhiteSpace(subject) ? rendered.Subject : subject;
                body = string.IsNullOrWhiteSpace(body) ? rendered.Body : body;
                templateId = template.Id;
                languageCode = rendered.LanguageCode;
            }

            await _repository.EnqueueAsync(new NotificationEnqueueCommand
            {
                HotelId = payload.HotelId,
                EventCode = payload.EventCode,
                Channel = payload.Channel,
                RecipientType = payload.RecipientType,
                RecipientName = payload.RecipientName,
                RecipientAddress = payload.RecipientAddress,
                Subject = subject,
                Body = body,
                TemplateId = templateId,
                LanguageCode = languageCode,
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

    private async Task<NotificationTemplateRecord?> ResolveTemplateAsync(NotificationEventPayload payload, string languageCode, CancellationToken cancellationToken)
    {
        if (payload.TemplateId.HasValue)
        {
            var template = await _repository.GetTemplateAsync(payload.TemplateId.Value, cancellationToken);
            if (template is null)
            {
                return null;
            }

            if (template.LanguageCode?.Equals(languageCode, StringComparison.OrdinalIgnoreCase) == true)
            {
                return template;
            }

            return await _repository.FindTemplateAsync(new NotificationTemplateLookupCommand
            {
                HotelId = payload.HotelId ?? template.HotelId,
                TemplateCode = template.TemplateCode,
                Channel = template.Channel,
                LanguageCode = languageCode,
                HotelDefaultLanguageCode = payload.HotelDefaultLanguageCode
            }, cancellationToken) ?? template;
        }

        return await _repository.FindTemplateAsync(new NotificationTemplateLookupCommand
        {
            HotelId = payload.HotelId,
            TemplateCode = payload.EventCode,
            Channel = payload.Channel,
            LanguageCode = languageCode,
            HotelDefaultLanguageCode = payload.HotelDefaultLanguageCode
        }, cancellationToken);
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
            Body = payload.Body,
            TemplateId = payload.TemplateId,
            LanguageCode = NormalizeLanguageCode(payload.LanguageCode),
            RelatedEntityType = payload.RelatedEntityType,
            RelatedEntityId = payload.RelatedEntityId,
            DeliveryStatus = "Skipped",
            ErrorMessage = reason,
            CreatedOnUtc = DateTime.UtcNow
        }, cancellationToken);
    }

    private static string NormalizeLanguageCode(string? value) =>
        string.IsNullOrWhiteSpace(value) ? "en-IN" : value.Trim();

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
    public string? LanguageCode { get; set; }
    public string? HotelDefaultLanguageCode { get; set; }
    public string? RelatedEntityType { get; set; }
    public Guid? RelatedEntityId { get; set; }
    public string Priority { get; set; } = "Normal";
    public DateTime? ScheduledOnUtc { get; set; }
    public Guid? ActorId { get; set; }
    public Dictionary<string, string?> Variables { get; set; } = [];
}
