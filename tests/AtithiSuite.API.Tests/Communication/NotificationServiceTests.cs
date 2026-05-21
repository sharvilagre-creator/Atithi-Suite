using AtithiSuite.API.Tests.TestSupport;
using AtithiSuite.Application.DTOs.Communication;
using AtithiSuite.Application.Services;
using AtithiSuite.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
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

    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"notification-service-{Guid.NewGuid():N}")
            .Options;
        return new AppDbContext(options);
    }
}
