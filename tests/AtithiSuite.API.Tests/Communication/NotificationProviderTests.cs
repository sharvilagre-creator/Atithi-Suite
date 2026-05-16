using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Notifications;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AtithiSuite.API.Tests.Communication;

public sealed class NotificationProviderTests
{
    [Fact]
    public async Task EmailSender_AcceptsValidEmailMessage()
    {
        var sender = new EmailNotificationSender(NullLogger<EmailNotificationSender>.Instance);
        var queueId = Guid.NewGuid();

        var result = await sender.SendAsync(new NotificationProviderMessage
        {
            QueueId = queueId,
            Channel = "Email",
            RecipientAddress = "guest@example.com",
            Subject = "Booking confirmed",
            Body = "Your booking is confirmed."
        });

        Assert.True(result.Success);
        Assert.Equal("LocalEmail", result.ProviderName);
        Assert.Equal($"local-{queueId:N}", result.ProviderMessageId);
    }

    [Fact]
    public async Task EmailSender_RejectsUnsupportedChannel()
    {
        var sender = new EmailNotificationSender(NullLogger<EmailNotificationSender>.Instance);

        var result = await sender.SendAsync(new NotificationProviderMessage
        {
            QueueId = Guid.NewGuid(),
            Channel = "SMS",
            RecipientAddress = "guest@example.com",
            Body = "Your booking is confirmed."
        });

        Assert.False(result.Success);
        Assert.Contains("does not support channel", result.ErrorMessage);
    }

    [Fact]
    public async Task EmailSender_RejectsMissingRecipientAddress()
    {
        var sender = new EmailNotificationSender(NullLogger<EmailNotificationSender>.Instance);

        var result = await sender.SendAsync(new NotificationProviderMessage
        {
            QueueId = Guid.NewGuid(),
            Channel = "Email",
            Body = "Your booking is confirmed."
        });

        Assert.False(result.Success);
        Assert.Contains("Recipient address is required", result.ErrorMessage);
    }

    [Fact]
    public void ProviderMessage_DoesNotExposeRawSecretFields()
    {
        var propertyNames = typeof(NotificationProviderMessage)
            .GetProperties()
            .Select(property => property.Name)
            .ToArray();

        Assert.DoesNotContain(propertyNames, name => name.Contains("Secret", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(propertyNames, name => name.Contains("Password", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(propertyNames, name => name.Contains("ApiKey", StringComparison.OrdinalIgnoreCase));
    }
}
