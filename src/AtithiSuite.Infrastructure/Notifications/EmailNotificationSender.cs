using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace AtithiSuite.Infrastructure.Notifications;

public sealed class EmailNotificationSender : INotificationProvider
{
    private readonly ILogger<EmailNotificationSender> _logger;

    public EmailNotificationSender(ILogger<EmailNotificationSender> logger) => _logger = logger;

    public string Channel => "Email";
    public string ProviderName => "LocalEmail";

    public Task<NotificationProviderSendResult> SendAsync(NotificationProviderMessage message, CancellationToken cancellationToken = default)
    {
        if (!message.Channel.Equals(Channel, StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult(NotificationProviderSendResult.Failed(ProviderName, $"Provider does not support channel {message.Channel}."));
        }

        if (string.IsNullOrWhiteSpace(message.RecipientAddress))
        {
            return Task.FromResult(NotificationProviderSendResult.Failed(ProviderName, "Recipient address is required."));
        }

        _logger.LogInformation("Local email provider accepted notification {QueueId} for {RecipientAddress}", message.QueueId, message.RecipientAddress);
        return Task.FromResult(NotificationProviderSendResult.Accepted(ProviderName, $"local-{message.QueueId:N}"));
    }
}
