using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AtithiSuite.Infrastructure.Notifications;

public sealed class PushNotificationProcessor
{
    private readonly INotificationRepository _repository;
    private readonly IPushNotificationSender _pushSender;
    private readonly IOptions<NotificationPushOptions> _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<PushNotificationProcessor> _logger;

    public PushNotificationProcessor(
        INotificationRepository repository,
        IPushNotificationSender pushSender,
        IOptions<NotificationPushOptions> options,
        TimeProvider timeProvider,
        ILogger<PushNotificationProcessor> logger)
    {
        _repository = repository;
        _pushSender = pushSender;
        _options = options;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<int> ProcessPendingAsync(CancellationToken cancellationToken = default)
    {
        var options = _options.Value;
        if (!options.PushEnabled)
        {
            _logger.LogDebug("Push notification processing skipped because push delivery is disabled.");
            return 0;
        }

        var pending = await _repository.GetQueueAsync(new NotificationQueueListCommand
        {
            Page = 1,
            PageSize = Math.Clamp(options.PushBatchSize, 1, 100),
            Channel = "Push",
            QueueStatus = "Pending",
            ScheduledToUtc = _timeProvider.GetUtcNow().UtcDateTime
        }, cancellationToken);

        var processed = 0;
        foreach (var queueItem in pending.Items)
        {
            await ProcessQueueItemAsync(queueItem, cancellationToken);
            processed++;
        }

        return processed;
    }

    private async Task ProcessQueueItemAsync(NotificationQueueRecord queueItem, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(queueItem.RecipientAddress, out var userId))
        {
            await _repository.MarkSkippedAsync(queueItem.Id, Guid.Empty, "Push recipient user id is missing or invalid.", cancellationToken);
            return;
        }

        var skipReason = await GetPreferenceSkipReasonAsync(queueItem, userId, cancellationToken);
        if (!string.IsNullOrWhiteSpace(skipReason))
        {
            await _repository.MarkSkippedAsync(queueItem.Id, Guid.Empty, skipReason, cancellationToken);
            return;
        }

        var devices = await _repository.ListUserNotificationDevicesAsync(new UserNotificationDeviceListCommand
        {
            UserId = userId,
            HotelId = queueItem.HotelId,
            IsActive = true,
            PushProvider = "FCM",
            Page = 1,
            PageSize = 100
        }, cancellationToken);

        if (devices.Items.Count == 0)
        {
            await _repository.MarkSkippedAsync(queueItem.Id, Guid.Empty, "No active push device is registered.", cancellationToken);
            return;
        }

        var failures = new List<PushDeviceFailure>();
        var sentMessageIds = new List<string>();
        foreach (var device in devices.Items)
        {
            var result = await _pushSender.SendAsync(new PushNotificationSendCommand
            {
                NotificationId = queueItem.RelatedEntityId,
                DeviceToken = device.DeviceToken,
                PushProvider = device.PushProvider,
                Title = queueItem.Subject ?? queueItem.EventCode,
                Body = queueItem.Body,
                EventCode = queueItem.EventCode,
                Data = new Dictionary<string, string>
                {
                    ["queueId"] = queueItem.Id.ToString("D"),
                    ["eventCode"] = queueItem.EventCode
                }
            }, cancellationToken);

            if (result.InvalidToken)
            {
                await _repository.MarkUserNotificationDeviceInvalidAsync(new UserNotificationDeviceInvalidCommand
                {
                    DeviceId = device.Id,
                    Reason = result.ErrorMessage
                }, cancellationToken);
            }

            if (result.Success)
            {
                if (!string.IsNullOrWhiteSpace(result.ProviderMessageId))
                {
                    sentMessageIds.Add(result.ProviderMessageId);
                }

                continue;
            }

            failures.Add(new PushDeviceFailure(device.DeviceTokenHash, result.DeliveryStatus, result.ErrorMessage, result.InvalidToken));
        }

        if (sentMessageIds.Count > 0)
        {
            foreach (var failure in failures)
            {
                await CreateDeviceFailureLogAsync(queueItem, failure, cancellationToken);
            }

            await _repository.MarkSentAsync(new NotificationMarkSentCommand
            {
                QueueId = queueItem.Id,
                ProviderName = "FCM",
                ProviderMessageId = string.Join(",", sentMessageIds),
                SentOnUtc = _timeProvider.GetUtcNow().UtcDateTime
            }, cancellationToken);
            return;
        }

        await _repository.MarkFailedAsync(new NotificationMarkFailedCommand
        {
            QueueId = queueItem.Id,
            ProviderName = "FCM",
            ErrorMessage = failures.Count > 0
                ? string.Join("; ", failures.Select(failure => $"{failure.DeviceTokenHash}: {failure.ErrorMessage ?? failure.DeliveryStatus}"))
                : "Push provider did not return a successful delivery.",
            FailedOnUtc = _timeProvider.GetUtcNow().UtcDateTime,
            RetryDelayMinutes = 5
        }, cancellationToken);
    }

    private async Task CreateDeviceFailureLogAsync(
        NotificationQueueRecord queueItem,
        PushDeviceFailure failure,
        CancellationToken cancellationToken)
    {
        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
        await _repository.CreateLogAsync(new NotificationCreateLogCommand
        {
            QueueId = queueItem.Id,
            HotelId = queueItem.HotelId,
            EventCode = queueItem.EventCode,
            Channel = "Push",
            RecipientType = queueItem.RecipientType,
            RecipientName = queueItem.RecipientName,
            RecipientAddress = failure.DeviceTokenHash,
            Subject = queueItem.Subject,
            Body = queueItem.Body,
            TemplateId = queueItem.TemplateId,
            LanguageCode = queueItem.LanguageCode,
            RelatedEntityType = queueItem.RelatedEntityType,
            RelatedEntityId = queueItem.RelatedEntityId,
            DeliveryStatus = failure.InvalidToken ? "InvalidToken" : "Failed",
            ProviderName = "FCM",
            ErrorMessage = failure.ErrorMessage ?? failure.DeliveryStatus,
            FailedOnUtc = nowUtc,
            CreatedOnUtc = nowUtc
        }, cancellationToken);
    }

    private async Task<string?> GetPreferenceSkipReasonAsync(NotificationQueueRecord queueItem, Guid userId, CancellationToken cancellationToken)
    {
        var result = await _repository.GetNotificationPreferencesAsync(new NotificationPreferenceListCommand
        {
            UserId = userId,
            HotelId = queueItem.HotelId,
            EventCode = queueItem.EventCode
        }, cancellationToken);

        var preference = result.Items.FirstOrDefault(item =>
            item.HotelId == queueItem.HotelId ||
            (!item.HotelId.HasValue && queueItem.HotelId is null)) ?? result.Items.FirstOrDefault();

        if (preference is null)
        {
            return null;
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var muted = preference.IsMuted && (!preference.MutedUntilUtc.HasValue || preference.MutedUntilUtc.Value > now);
        var blocked = !preference.AllowPush || muted;
        if (!blocked)
        {
            return null;
        }

        return muted
            ? "Push notification skipped because the event is muted by user preference."
            : "Push notification skipped because push is disabled by user preference.";
    }

    private sealed record PushDeviceFailure(string DeviceTokenHash, string DeliveryStatus, string? ErrorMessage, bool InvalidToken);
}
