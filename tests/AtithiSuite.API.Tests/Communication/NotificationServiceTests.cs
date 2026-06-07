using AtithiSuite.API.Tests.TestSupport;
using AtithiSuite.Application.DTOs.Communication;
using AtithiSuite.Application.Services;
using Xunit;

namespace AtithiSuite.API.Tests.Communication;

public sealed class NotificationServiceTests
{
    [Fact]
    public async Task SendManualAsync_RequiresEmailSubject_WhenNoTemplateProvidesOne()
    {
        await using var context = CreateContext();
        var service = new NotificationService(new InMemoryNotificationRepository(context), new NotificationRenderingService());

        var request = new ManualNotificationRequest
        {
            Channel = "Email",
            RecipientType = "Guest",
            RecipientAddress = "guest@example.com",
            Message = "Welcome to Atithi Suite.",
            Variables = new Dictionary<string, string?>()
        };

        var ex = await Assert.ThrowsAsync<NotificationValidationException>(() => service.SendManualAsync(request, Guid.NewGuid()));

        Assert.Contains("subject", ex.Errors.Keys);
    }

    [Fact]
    public async Task SaveProviderSettingsAsync_PreservesSecretReferencesOnly()
    {
        await using var context = CreateContext();
        var service = new NotificationService(new InMemoryNotificationRepository(context), new NotificationRenderingService());

        var result = await service.SaveProviderSettingsAsync(new NotificationProviderSettingsRequest
        {
            Channel = "WhatsApp",
            ProviderName = "Meta",
            ApiKeyReference = "kv/whatsapp/api-key",
            SecretReference = "kv/whatsapp/app-secret",
            Environment = "Sandbox",
            IsEnabled = true,
            Status = "Active"
        }, Guid.NewGuid());

        Assert.Equal("kv/whatsapp/api-key", result.ApiKeyReference);
        Assert.Equal("kv/whatsapp/app-secret", result.SecretReference);
        Assert.DoesNotContain("password", string.Join('|', result.ApiKeyReference, result.SecretReference), StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("Email", "recipientEmail")]
    [InlineData("SMS", "recipientMobile")]
    [InlineData("WhatsApp", "recipientMobile")]
    public async Task SaveManagerSummaryScheduleAsync_RequiresRecipientForSelectedChannel(string channel, string expectedField)
    {
        await using var context = CreateContext();
        var service = new NotificationService(new InMemoryNotificationRepository(context), new NotificationRenderingService());
        var request = BuildManagerSummaryScheduleRequest(channel);

        var ex = await Assert.ThrowsAsync<NotificationValidationException>(() => service.SaveManagerSummaryScheduleAsync(request, Guid.NewGuid()));

        Assert.Contains(expectedField, ex.Errors.Keys);
    }

    [Fact]
    public async Task SaveManagerSummaryScheduleAsync_RequiresInAppRecipientUser()
    {
        await using var context = CreateContext();
        var service = new NotificationService(new InMemoryNotificationRepository(context), new NotificationRenderingService());
        var request = BuildManagerSummaryScheduleRequest("InApp");

        var ex = await Assert.ThrowsAsync<NotificationValidationException>(() => service.SaveManagerSummaryScheduleAsync(request, Guid.NewGuid()));

        Assert.Contains("recipientUserId", ex.Errors.Keys);
    }

    [Fact]
    public async Task SaveManagerSummaryScheduleAsync_RejectsPushChannel()
    {
        await using var context = CreateContext();
        var service = new NotificationService(new InMemoryNotificationRepository(context), new NotificationRenderingService());
        var request = BuildManagerSummaryScheduleRequest("Push");
        request.RecipientUserId = Guid.NewGuid();

        var ex = await Assert.ThrowsAsync<NotificationValidationException>(() => service.SaveManagerSummaryScheduleAsync(request, Guid.NewGuid()));

        Assert.Contains("channel", ex.Errors.Keys);
        Assert.Contains("Push is not supported", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task SaveManagerSummaryScheduleAsync_SavesInAppSchedule_WhenRecipientUserProvided()
    {
        await using var context = CreateContext();
        var service = new NotificationService(new InMemoryNotificationRepository(context), new NotificationRenderingService());
        var userId = Guid.NewGuid();
        var request = BuildManagerSummaryScheduleRequest("InApp");
        request.RecipientUserId = userId;

        var result = await service.SaveManagerSummaryScheduleAsync(request, Guid.NewGuid());

        Assert.Equal("InApp", result.Channel);
        Assert.Equal(userId, result.RecipientUserId);
    }

    private static UpsertManagerSummaryScheduleRequest BuildManagerSummaryScheduleRequest(string channel) => new()
    {
        HotelId = Guid.NewGuid(),
        ScheduleName = "Morning manager summary",
        SendTimeLocal = new TimeOnly(8, 0),
        SummaryPeriod = "PreviousDay",
        Channel = channel,
        IsEnabled = true,
        Status = "Active"
    };

    private static TestDataStore CreateContext()
    {
        return new TestDataStore();
    }
}
