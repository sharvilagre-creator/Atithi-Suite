using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace AtithiSuite.Infrastructure.Notifications;

internal static class NotificationDispatchProcessor
{
    public static async Task<int> DispatchDueAsync(
        INotificationRepository repository,
        IReadOnlyCollection<INotificationProvider> providers,
        NotificationWorkerOptions options,
        TimeProvider timeProvider,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        var dueRows = await repository.ClaimDueQueueAsync(new NotificationClaimDueCommand
        {
            BatchSize = Math.Clamp(options.BatchSize, 1, 100),
            ProcessingTimeoutMinutes = Math.Clamp(options.ProcessingTimeoutMinutes, 1, 120),
            NowUtc = UtcNow(timeProvider)
        }, cancellationToken);

        foreach (var row in dueRows)
        {
            await DispatchRowAsync(repository, providers, row, timeProvider, logger, cancellationToken);
        }

        return dueRows.Count;
    }

    private static async Task DispatchRowAsync(
        INotificationRepository repository,
        IEnumerable<INotificationProvider> providers,
        NotificationQueueRecord row,
        TimeProvider timeProvider,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        var provider = providers.FirstOrDefault(item => item.Channel.Equals(row.Channel, StringComparison.OrdinalIgnoreCase));
        if (provider is null)
        {
            var reason = $"No provider is registered for channel {row.Channel}.";
            logger.LogWarning("Notification queue item {QueueId} skipped: {Reason}", row.Id, reason);
            await repository.MarkSkippedAsync(row.Id, actorId: null, reason, cancellationToken);
            return;
        }

        NotificationProviderSendResult result;
        try
        {
            result = await provider.SendAsync(new NotificationProviderMessage
            {
                QueueId = row.Id,
                HotelId = row.HotelId,
                Channel = row.Channel,
                RecipientAddress = row.RecipientAddress,
                RecipientName = row.RecipientName,
                Subject = row.Subject,
                Body = row.Body
            }, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Notification queue item {QueueId} failed during provider dispatch", row.Id);
            await MarkFailedAsync(repository, row, provider.ProviderName, ex.Message, timeProvider, cancellationToken);
            return;
        }

        if (result.Success)
        {
            await repository.MarkSentAsync(new NotificationMarkSentCommand
            {
                QueueId = row.Id,
                ProviderName = string.IsNullOrWhiteSpace(result.ProviderName) ? provider.ProviderName : result.ProviderName,
                ProviderMessageId = result.ProviderMessageId,
                SentOnUtc = UtcNow(timeProvider),
                ExpectedAttemptCount = row.AttemptCount
            }, cancellationToken);
            return;
        }

        await MarkFailedAsync(
            repository,
            row,
            string.IsNullOrWhiteSpace(result.ProviderName) ? provider.ProviderName : result.ProviderName,
            result.ErrorMessage ?? "Provider rejected the notification.",
            timeProvider,
            cancellationToken);
    }

    private static Task MarkFailedAsync(
        INotificationRepository repository,
        NotificationQueueRecord row,
        string providerName,
        string errorMessage,
        TimeProvider timeProvider,
        CancellationToken cancellationToken) =>
        repository.MarkFailedAsync(new NotificationMarkFailedCommand
        {
            QueueId = row.Id,
            ProviderName = providerName,
            ErrorMessage = errorMessage,
            FailedOnUtc = UtcNow(timeProvider),
            RetryDelayMinutes = RetryDelayMinutes(row.AttemptCount),
            ExpectedAttemptCount = row.AttemptCount
        }, cancellationToken);

    private static DateTime UtcNow(TimeProvider timeProvider) => timeProvider.GetUtcNow().UtcDateTime;

    private static int RetryDelayMinutes(int attemptCount) =>
        attemptCount switch
        {
            <= 0 => 5,
            1 => 15,
            _ => 60
        };
}
