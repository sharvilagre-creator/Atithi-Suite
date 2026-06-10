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
    private readonly IRealtimeNotificationSender? _realtimeSender;
    private readonly IIdentityAccessRepository? _identityRepository;
    private readonly ILogger<NotificationEventPublisher> _logger;

    public NotificationEventPublisher(
        INotificationRepository repository,
        ILogger<NotificationEventPublisher> logger,
        INotificationRenderingService? renderer = null,
        IRealtimeNotificationSender? realtimeSender = null,
        IIdentityAccessRepository? identityRepository = null)
    {
        _repository = repository;
        _logger = logger;
        _renderer = renderer ?? new NotificationRenderingService();
        _realtimeSender = realtimeSender;
        _identityRepository = identityRepository;
    }

    public async Task PublishAsync(NotificationEventPayload payload, CancellationToken cancellationToken = default)
    {
        try
        {
            var primary = await RenderForChannelAsync(payload, payload.Channel, payload.Subject, payload.Body, cancellationToken);
            var recipients = await ResolveRecipientsAsync(payload, cancellationToken);
            var hasUserRecipients = recipients.Count > 0;

            if (hasUserRecipients && !payload.Channel.Equals("Push", StringComparison.OrdinalIgnoreCase))
            {
                foreach (var recipient in recipients)
                {
                    await CreateAndPublishInAppAsync(payload, recipient, primary.Subject, primary.Body, cancellationToken);
                }
            }

            if (payload.Channel.Equals("InApp", StringComparison.OrdinalIgnoreCase))
            {
                if (hasUserRecipients)
                {
                    var push = await RenderForChannelAsync(payload, "Push", primary.Subject, primary.Body, cancellationToken);
                    foreach (var recipient in recipients)
                    {
                        await EnqueuePushAsync(payload, recipient, push, cancellationToken);
                    }
                }
                else
                {
                    await CreateSkippedLogAsync(payload, "In-app recipient user could not be resolved.", "InApp", primary.Subject, primary.Body, primary.TemplateId, primary.LanguageCode, cancellationToken);
                }

                return;
            }

            if (payload.Channel.Equals("Push", StringComparison.OrdinalIgnoreCase))
            {
                if (hasUserRecipients)
                {
                    foreach (var recipient in recipients)
                    {
                        await EnqueuePushAsync(payload, recipient, primary, cancellationToken);
                    }
                }
                else if (!string.IsNullOrWhiteSpace(payload.RecipientAddress))
                {
                    await EnqueueAsync(payload, primary, payload.RecipientAddress.Trim(), cancellationToken);
                }
                else
                {
                    await CreateSkippedLogAsync(payload, "Push recipient user id is missing or invalid.", "Push", primary.Subject, primary.Body, primary.TemplateId, primary.LanguageCode, cancellationToken);
                }

                return;
            }

            if (string.IsNullOrWhiteSpace(payload.RecipientAddress))
            {
                await CreateSkippedLogAsync(payload, "Recipient address is missing.", payload.Channel, primary.Subject, primary.Body, primary.TemplateId, primary.LanguageCode, cancellationToken);
                return;
            }

            await EnqueueAsync(payload, primary, payload.RecipientAddress.Trim(), cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Notification event {EventCode} could not be queued for {RelatedEntityType} {RelatedEntityId}", payload.EventCode, payload.RelatedEntityType, payload.RelatedEntityId);
        }
    }

    private async Task<RenderedNotification> RenderForChannelAsync(
        NotificationEventPayload payload,
        string channel,
        string? fallbackSubject,
        string fallbackBody,
        CancellationToken cancellationToken)
    {
        var languageCode = NormalizeLanguageCode(payload.LanguageCode);
        var subject = fallbackSubject;
        var body = fallbackBody;
        Guid? templateId = channel.Equals(payload.Channel, StringComparison.OrdinalIgnoreCase) ? payload.TemplateId : null;

        try
        {
            var template = await ResolveTemplateAsync(payload, channel, languageCode, cancellationToken);
            if (template is not null)
            {
                var rendered = _renderer.RenderProduction(template, payload.Variables);
                subject = string.IsNullOrWhiteSpace(subject) ? rendered.Subject : subject;
                body = string.IsNullOrWhiteSpace(body) ? rendered.Body : body;
                templateId = template.Id;
                languageCode = rendered.LanguageCode;
            }
        }
        catch (NotificationRenderingException ex)
        {
            _logger.LogWarning(ex, "Notification template for event {EventCode} and channel {Channel} could not be rendered; using fallback text.", payload.EventCode, channel);
        }

        return new RenderedNotification(subject, body, templateId, languageCode);
    }

    private async Task<NotificationTemplateRecord?> ResolveTemplateAsync(NotificationEventPayload payload, string channel, string languageCode, CancellationToken cancellationToken)
    {
        if (payload.TemplateId.HasValue && channel.Equals(payload.Channel, StringComparison.OrdinalIgnoreCase))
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
            Channel = channel,
            LanguageCode = languageCode,
            HotelDefaultLanguageCode = payload.HotelDefaultLanguageCode
        }, cancellationToken);
    }

    private async Task CreateAndPublishInAppAsync(
        NotificationEventPayload payload,
        NotificationRecipient recipient,
        string? subject,
        string body,
        CancellationToken cancellationToken)
    {
        var userId = recipient.UserId;
        var preferenceSkip = await GetPreferenceSkipReasonAsync(payload, userId, channel: "InApp", cancellationToken);
        if (!string.IsNullOrWhiteSpace(preferenceSkip))
        {
            await CreateSkippedLogAsync(payload, preferenceSkip, "InApp", subject, body, null, NormalizeLanguageCode(payload.LanguageCode), cancellationToken, recipient);
            return;
        }

        var notification = await _repository.CreateInAppNotificationAsync(new InAppNotificationCreateCommand
        {
            HotelId = payload.HotelId,
            UserId = userId,
            EventCode = payload.EventCode,
            Title = FirstNonEmpty(subject, payload.Title, payload.EventCode),
            Message = SafeInAppMessage(FirstNonEmpty(body, payload.Body, payload.EventCode)),
            Priority = payload.Priority,
            Severity = payload.Severity,
            RelatedEntityType = payload.RelatedEntityType,
            RelatedEntityId = payload.RelatedEntityId,
            DeepLink = payload.DeepLink,
            IdempotencyKey = BuildIdempotencyKey(payload, "InApp", userId),
            CreatedBy = payload.ActorId
        }, cancellationToken);

        if (notification is null || _realtimeSender is null)
        {
            return;
        }

        var unreadCount = await _repository.GetUnreadInAppCountAsync(new InAppUnreadCountCommand
        {
            UserId = userId,
            HotelId = payload.HotelId
        }, cancellationToken);

        await _realtimeSender.SendNotificationReceivedAsync(
            userId,
            new RealtimeNotificationPayload
            {
                Id = notification.Id,
                EventCode = notification.EventCode,
                Title = notification.Title,
                Message = notification.Message,
                Priority = notification.Priority,
                Severity = notification.Severity,
                DeepLink = notification.DeepLink,
                CreatedOnUtc = notification.CreatedOnUtc,
                IsRead = notification.IsRead
            },
            unreadCount,
            cancellationToken);
    }

    private async Task EnqueuePushAsync(
        NotificationEventPayload payload,
        NotificationRecipient recipient,
        RenderedNotification rendered,
        CancellationToken cancellationToken)
    {
        var command = new NotificationEventPayload
        {
            EventCode = payload.EventCode,
            HotelId = payload.HotelId,
            Channel = "Push",
            RecipientType = "User",
            RecipientName = recipient.Name ?? payload.RecipientName,
            RecipientAddress = recipient.UserId.ToString("D"),
            RecipientUserId = recipient.UserId,
            Subject = rendered.Subject,
            Body = SafePushMessage(rendered.Body),
            TemplateId = rendered.TemplateId,
            LanguageCode = rendered.LanguageCode,
            HotelDefaultLanguageCode = payload.HotelDefaultLanguageCode,
            RelatedEntityType = payload.RelatedEntityType,
            RelatedEntityId = payload.RelatedEntityId,
            Priority = payload.Priority,
            Severity = payload.Severity,
            DeepLink = payload.DeepLink,
            IdempotencyKey = payload.IdempotencyKey is null ? null : $"{payload.IdempotencyKey.Trim().ToLowerInvariant()}:push:{recipient.UserId:N}",
            ScheduledOnUtc = payload.ScheduledOnUtc,
            ActorId = payload.ActorId,
            Variables = payload.Variables
        };

        await EnqueueAsync(
            command,
            new RenderedNotification(rendered.Subject, SafePushMessage(rendered.Body), rendered.TemplateId, rendered.LanguageCode),
            recipient.UserId.ToString("D"),
            cancellationToken);
    }

    private async Task EnqueueAsync(
        NotificationEventPayload payload,
        RenderedNotification rendered,
        string recipientAddress,
        CancellationToken cancellationToken)
    {
        await _repository.EnqueueAsync(new NotificationEnqueueCommand
        {
            HotelId = payload.HotelId,
            EventCode = payload.EventCode,
            Channel = payload.Channel,
            RecipientType = payload.RecipientType,
            RecipientName = payload.RecipientName,
            RecipientAddress = recipientAddress,
            Subject = rendered.Subject,
            Body = rendered.Body,
            TemplateId = rendered.TemplateId,
            LanguageCode = rendered.LanguageCode,
            RelatedEntityType = payload.RelatedEntityType,
            RelatedEntityId = payload.RelatedEntityId,
            Priority = payload.Priority,
            ScheduledOnUtc = payload.ScheduledOnUtc,
            IdempotencyKey = BuildIdempotencyKey(payload),
            CreatedBy = payload.ActorId
        }, cancellationToken);
    }

    private async Task CreateSkippedLogAsync(
        NotificationEventPayload payload,
        string reason,
        string channel,
        string? subject,
        string body,
        Guid? templateId,
        string languageCode,
        CancellationToken cancellationToken,
        NotificationRecipient? recipient = null)
    {
        await _repository.CreateLogAsync(new NotificationCreateLogCommand
        {
            HotelId = payload.HotelId,
            EventCode = payload.EventCode,
            Channel = channel,
            RecipientType = recipient is null ? payload.RecipientType : "User",
            RecipientName = recipient?.Name ?? payload.RecipientName,
            RecipientAddress = recipient?.UserId.ToString("D") ?? payload.RecipientAddress ?? string.Empty,
            Subject = subject,
            Body = body,
            TemplateId = templateId,
            LanguageCode = languageCode,
            RelatedEntityType = payload.RelatedEntityType,
            RelatedEntityId = payload.RelatedEntityId,
            DeliveryStatus = "Skipped",
            ErrorMessage = reason,
            CreatedOnUtc = DateTime.UtcNow
        }, cancellationToken);
    }

    private async Task<string?> GetPreferenceSkipReasonAsync(
        NotificationEventPayload payload,
        Guid userId,
        string channel,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await _repository.GetNotificationPreferencesAsync(new NotificationPreferenceListCommand
            {
                UserId = userId,
                HotelId = payload.HotelId,
                EventCode = payload.EventCode
            }, cancellationToken);

            var preference = result.Items
                .Where(item => item.EventCode.Equals(payload.EventCode, StringComparison.OrdinalIgnoreCase))
                .OrderBy(item => item.HotelId == payload.HotelId ? 0 : 1)
                .FirstOrDefault();

            if (preference is null)
            {
                return null;
            }

            var muted = preference.IsMuted && (!preference.MutedUntilUtc.HasValue || preference.MutedUntilUtc.Value > DateTime.UtcNow);
            if (channel.Equals("InApp", StringComparison.OrdinalIgnoreCase) && (!preference.AllowInApp || muted))
            {
                return muted
                    ? "In-app notification skipped because the event is muted by user preference."
                    : "In-app notification skipped because in-app delivery is disabled by user preference.";
            }
        }
        catch (NotSupportedException)
        {
            return null;
        }

        return null;
    }

    private async Task<IReadOnlyList<NotificationRecipient>> ResolveRecipientsAsync(
        NotificationEventPayload payload,
        CancellationToken cancellationToken)
    {
        var recipients = new Dictionary<Guid, NotificationRecipient>();

        if (payload.RecipientUserId is { } directUserId && directUserId != Guid.Empty)
        {
            recipients[directUserId] = new NotificationRecipient(directUserId, payload.RecipientName);
        }

        if (recipients.Count == 0 && ShouldResolveRole(payload) && _identityRepository is not null)
        {
            var users = await _identityRepository.ListUsersAsync(new SecurityUserListCommand
            {
                PageNumber = 1,
                PageSize = 100,
                Status = "Active",
                ExcludeUserType = "Customer"
            }, cancellationToken);

            foreach (var user in users.Items.Where(user => user.Status.Equals("Active", StringComparison.OrdinalIgnoreCase)))
            {
                if (!await MatchesRecipientAsync(user, payload, cancellationToken))
                {
                    continue;
                }

                if (payload.HotelId.HasValue && !await _identityRepository.HasHotelAccessAsync(user.UserId, payload.HotelId.Value, cancellationToken))
                {
                    continue;
                }

                recipients[user.UserId] = new NotificationRecipient(user.UserId, FirstNonEmpty(user.FullName, user.UserName, user.Email));
            }
        }

        if (recipients.Count == 0 && payload.ActorId is { } actorId && actorId != Guid.Empty)
        {
            recipients[actorId] = new NotificationRecipient(actorId, payload.RecipientName);
        }

        return recipients.Values.ToList();
    }

    private async Task<bool> MatchesRecipientAsync(SecurityUserListRecord user, NotificationEventPayload payload, CancellationToken cancellationToken)
    {
        var target = FirstNonEmpty(payload.RecipientAddress, payload.RecipientName, payload.RecipientType);
        if (string.IsNullOrWhiteSpace(target))
        {
            return false;
        }

        if (ContainsToken(user.Roles, target) ||
            ContainsToken(user.Department, target) ||
            ContainsToken(user.UserType, target))
        {
            return true;
        }

        var permission = ResolveOperationalPermission(target);
        return permission is not null &&
            _identityRepository is not null &&
            await _identityRepository.HasPermissionAsync(user.UserId, permission, cancellationToken);
    }

    private static bool ShouldResolveRole(NotificationEventPayload payload) =>
        payload.RecipientType.Equals("Role", StringComparison.OrdinalIgnoreCase) ||
        payload.RecipientType.Equals("Manager", StringComparison.OrdinalIgnoreCase) ||
        payload.RecipientType.Equals("Department", StringComparison.OrdinalIgnoreCase) ||
        payload.RecipientType.Equals("Staff", StringComparison.OrdinalIgnoreCase);

    private static string? ResolveOperationalPermission(string value)
    {
        var normalized = NormalizeRoutingToken(value);
        return normalized switch
        {
            "otaoperations" or "otaalerts" or "otasupport" => "ota.alert.view",
            "financeoperations" or "accounting" or "accountingposting" or "finance" => "finance.posting.view",
            "notificationmanagers" or "notificationmanager" => "notification.manage",
            _ => null
        };
    }

    private static bool ContainsToken(string? source, string value)
    {
        if (string.IsNullOrWhiteSpace(source))
        {
            return false;
        }

        var token = NormalizeRoutingToken(value);
        return source
            .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Any(part => NormalizeRoutingToken(part).Equals(token, StringComparison.OrdinalIgnoreCase));
    }

    private static string NormalizeRoutingToken(string value) =>
        new(value.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());

    private static string NormalizeLanguageCode(string? value) =>
        string.IsNullOrWhiteSpace(value) ? "en-IN" : value.Trim();

    public static string BuildIdempotencyKey(NotificationEventPayload payload)
    {
        var recipient = payload.RecipientUserId ?? (Guid.TryParse(payload.RecipientAddress, out var parsed) ? parsed : null);
        return BuildIdempotencyKey(payload, payload.Channel, recipient);
    }

    private static string BuildIdempotencyKey(NotificationEventPayload payload, string channel, Guid? recipientUserId)
    {
        if (!string.IsNullOrWhiteSpace(payload.IdempotencyKey))
        {
            return $"{payload.IdempotencyKey.Trim().ToLowerInvariant()}:{channel.ToLowerInvariant()}:{recipientUserId?.ToString("N") ?? "none"}";
        }

        var hotel = payload.HotelId?.ToString("N") ?? "global";
        var entity = payload.RelatedEntityId?.ToString("N") ?? "none";
        var recipient = recipientUserId?.ToString("N") ?? payload.RecipientAddress ?? "none";
        return $"{hotel}:{payload.EventCode}:{channel}:{payload.RelatedEntityType}:{entity}:{recipient}".ToLowerInvariant();
    }

    private static string FirstNonEmpty(params string?[] values) =>
        values.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value))?.Trim() ?? string.Empty;

    private static string SafeInAppMessage(string message) =>
        message.Length <= 1000 ? message : message[..1000];

    private static string SafePushMessage(string message) =>
        message.Length <= 220 ? message : message[..220];

    private sealed record RenderedNotification(string? Subject, string Body, Guid? TemplateId, string LanguageCode);
    private sealed record NotificationRecipient(Guid UserId, string? Name);
}

public sealed class NotificationEventPayload
{
    public string EventCode { get; set; } = string.Empty;
    public Guid? HotelId { get; set; }
    public string Channel { get; set; } = "Email";
    public string RecipientType { get; set; } = "Guest";
    public string? RecipientName { get; set; }
    public string? RecipientAddress { get; set; }
    public Guid? RecipientUserId { get; set; }
    public string? Subject { get; set; }
    public string? Title { get; set; }
    public string Body { get; set; } = string.Empty;
    public Guid? TemplateId { get; set; }
    public string? LanguageCode { get; set; }
    public string? HotelDefaultLanguageCode { get; set; }
    public string? RelatedEntityType { get; set; }
    public Guid? RelatedEntityId { get; set; }
    public string Priority { get; set; } = "Normal";
    public string? Severity { get; set; }
    public string? DeepLink { get; set; }
    public string? IdempotencyKey { get; set; }
    public DateTime? ScheduledOnUtc { get; set; }
    public Guid? ActorId { get; set; }
    public Dictionary<string, string?> Variables { get; set; } = [];
}
