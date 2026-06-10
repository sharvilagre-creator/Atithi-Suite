using AtithiSuite.API.Tests.TestSupport;
using AtithiSuite.Application.DTOs.Communication;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Logging.Abstractions;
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

    [Fact]
    public async Task CreateInAppNotificationAsync_PersistsBeforeRealtimeAndUpdatesUnreadCount()
    {
        await using var context = CreateContext();
        var repository = new InMemoryNotificationRepository(context);
        var realtime = new RecordingRealtimeNotificationSender();
        var service = new NotificationService(repository, new NotificationRenderingService(), realtimeSender: realtime);
        var hotelId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var created = await service.CreateInAppNotificationAsync(new CreateInAppNotificationRequest
        {
            HotelId = hotelId,
            UserId = userId,
            EventCode = "room_ready",
            Title = "Room ready",
            Message = "Room 101 is ready.",
            Priority = "High",
            DeepLink = "/admin/housekeeping/rooms/101"
        }, Guid.NewGuid());

        var unread = await service.GetUnreadCountAsync(hotelId, userId);
        var latest = await service.GetInAppNotificationsAsync(new InAppNotificationListQuery { HotelId = hotelId }, userId);
        var pushed = Assert.Single(realtime.Notifications);

        Assert.Equal(1, unread.UnreadCount);
        Assert.Equal(created.Id, Assert.Single(latest.Items).Id);
        Assert.Equal(created.Id, pushed.Notification.Id);
        Assert.Equal(1, pushed.UnreadCount);
    }

    [Fact]
    public async Task ReadAllUnreadAndArchive_UpdateUnreadCountAndRealtimeState()
    {
        await using var context = CreateContext();
        var repository = new InMemoryNotificationRepository(context);
        var realtime = new RecordingRealtimeNotificationSender();
        var service = new NotificationService(repository, new NotificationRenderingService(), realtimeSender: realtime);
        var userId = Guid.NewGuid();

        var first = await service.CreateInAppNotificationAsync(BuildInApp(userId, "CHECKIN_READY"), Guid.NewGuid());
        await service.CreateInAppNotificationAsync(BuildInApp(userId, "PAYMENT_RECEIVED"), Guid.NewGuid());

        var readAll = await service.MarkAllInAppNotificationsReadAsync(new InAppNotificationBulkActionRequest(), userId);
        var unread = await service.MarkInAppNotificationUnreadAsync(first.Id, userId);
        var archived = await service.ArchiveInAppNotificationAsync(first.Id, userId);

        Assert.Equal(2, readAll.UpdatedCount);
        Assert.Equal(0, readAll.UnreadCount);
        Assert.True(unread.IsRead is false);
        Assert.True(archived.IsArchived);
        Assert.True(archived.IsRead);
        Assert.Contains(realtime.UnreadCounts, item => item.UserId == userId && item.UnreadCount == 0);
        Assert.Contains(realtime.ReadStates, item => item.UserId == userId && item.Payload.NotificationId == first.Id && item.Payload.IsArchived);
    }

    [Fact]
    public async Task NotificationEventPublisher_DeduplicatesInAppEventsByIdempotencyKey()
    {
        await using var context = CreateContext();
        var repository = new InMemoryNotificationRepository(context);
        var realtime = new RecordingRealtimeNotificationSender();
        var publisher = new NotificationEventPublisher(
            repository,
            NullLogger<NotificationEventPublisher>.Instance,
            realtimeSender: realtime);
        var service = new NotificationService(repository, new NotificationRenderingService());
        var userId = Guid.NewGuid();
        var relatedEntityId = Guid.NewGuid();
        var payload = new NotificationEventPayload
        {
            EventCode = "PAYMENT_FAILED",
            Channel = "InApp",
            RecipientType = "User",
            RecipientUserId = userId,
            Title = "Payment failed",
            Body = "Payment could not be collected.",
            RelatedEntityType = "Booking",
            RelatedEntityId = relatedEntityId,
            Priority = "Urgent"
        };

        await publisher.PublishAsync(payload);
        await publisher.PublishAsync(payload);

        var latest = await service.GetInAppNotificationsAsync(new InAppNotificationListQuery(), userId);
        Assert.Single(latest.Items);
        Assert.Equal("PAYMENT_FAILED", latest.Items[0].EventCode);
    }

    [Fact]
    public async Task NotificationEventPublisher_CreatesInAppAndQueuesPushForDirectUserEvents()
    {
        await using var context = CreateContext();
        var repository = new InMemoryNotificationRepository(context);
        var realtime = new RecordingRealtimeNotificationSender();
        var publisher = new NotificationEventPublisher(
            repository,
            NullLogger<NotificationEventPublisher>.Instance,
            realtimeSender: realtime);
        var service = new NotificationService(repository, new NotificationRenderingService());
        var userId = Guid.NewGuid();
        var bookingId = Guid.NewGuid();

        await publisher.PublishAsync(new NotificationEventPayload
        {
            EventCode = "PAYMENT_FAILED",
            HotelId = Guid.NewGuid(),
            Channel = "InApp",
            RecipientType = "User",
            RecipientUserId = userId,
            Subject = "Payment failed",
            Body = "Payment could not be collected.",
            RelatedEntityType = "Booking",
            RelatedEntityId = bookingId,
            Priority = "Urgent",
            DeepLink = $"/admin/bookings/{bookingId:D}/payments"
        });

        var latest = await service.GetInAppNotificationsAsync(new InAppNotificationListQuery(), userId);
        var queuedPush = await repository.GetQueueAsync(new NotificationQueueListCommand { Channel = "Push", QueueStatus = "Pending" });

        Assert.Single(latest.Items);
        var push = Assert.Single(queuedPush.Items);
        Assert.Equal(userId.ToString("D"), push.RecipientAddress);
        Assert.Equal("PAYMENT_FAILED", push.EventCode);
        Assert.Equal("Payment failed", push.Subject);
        Assert.Equal(1, Assert.Single(realtime.Notifications).UnreadCount);
    }

    [Fact]
    public async Task NotificationEventPublisher_RespectsInAppPreferenceButStillQueuesPush()
    {
        await using var context = CreateContext();
        var repository = new InMemoryNotificationRepository(context);
        var publisher = new NotificationEventPublisher(
            repository,
            NullLogger<NotificationEventPublisher>.Instance);
        var service = new NotificationService(repository, new NotificationRenderingService());
        var userId = Guid.NewGuid();
        await service.SavePreferenceAsync(new NotificationPreferenceUpsertRequest
        {
            EventCode = "ROOM_READY",
            AllowInApp = false,
            AllowPush = true
        }, userId);

        await publisher.PublishAsync(new NotificationEventPayload
        {
            EventCode = "ROOM_READY",
            Channel = "InApp",
            RecipientType = "User",
            RecipientUserId = userId,
            Subject = "Room ready",
            Body = "Room 101 is ready.",
            RelatedEntityType = "HousekeepingTask",
            RelatedEntityId = Guid.NewGuid()
        });

        var latest = await service.GetInAppNotificationsAsync(new InAppNotificationListQuery(), userId);
        var queuedPush = await repository.GetQueueAsync(new NotificationQueueListCommand { Channel = "Push", QueueStatus = "Pending" });
        var skippedInApp = await repository.GetLogsAsync(new NotificationLogListCommand { Channel = "InApp", DeliveryStatus = "Skipped" });

        Assert.Empty(latest.Items);
        Assert.Single(queuedPush.Items);
        Assert.Contains("disabled by user preference", Assert.Single(skippedInApp.Items).ErrorMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task NotificationEventPublisher_ResolvesRoleRecipientsForInAppAndPush()
    {
        await using var context = CreateContext();
        var repository = new InMemoryNotificationRepository(context);
        var identity = new InMemoryIdentityAccessRepository(context);
        var publisher = new NotificationEventPublisher(
            repository,
            NullLogger<NotificationEventPublisher>.Instance,
            identityRepository: identity);
        var service = new NotificationService(repository, new NotificationRenderingService());
        var hotelId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        context.Hotels.Add(new Hotel { HotelId = hotelId, Name = "Atithi Grand", CreatedAt = DateTime.UtcNow });
        context.Users.Add(new User { UserId = userId, FirstName = "Ota", LastName = "Lead", Email = "ota@example.com", CreatedAt = DateTime.UtcNow });
        context.Roles.Add(new Role { RoleId = 77, RoleName = "OTA operations" });
        context.UserRoles.Add(new UserRole { UserId = userId, RoleId = 77 });
        context.HotelStaffAssignments.Add(new HotelStaffAssignment { Id = Guid.NewGuid(), HotelId = hotelId, UserId = userId, CanAccessHotel = true, Status = "Active" });

        await publisher.PublishAsync(new NotificationEventPayload
        {
            EventCode = "OTA_IMPORT_FAILED",
            HotelId = hotelId,
            Channel = "InApp",
            RecipientType = "Role",
            RecipientName = "OTA operations",
            RecipientAddress = "ota-operations",
            Subject = "OTA import failed",
            Body = "An OTA import needs review.",
            RelatedEntityType = "OtaReservationImport",
            RelatedEntityId = Guid.NewGuid(),
            Priority = "High"
        });

        var latest = await service.GetInAppNotificationsAsync(new InAppNotificationListQuery { HotelId = hotelId }, userId);
        var queuedPush = await repository.GetQueueAsync(new NotificationQueueListCommand { Channel = "Push", QueueStatus = "Pending" });

        Assert.Equal("OTA_IMPORT_FAILED", Assert.Single(latest.Items).EventCode);
        Assert.Equal(userId.ToString("D"), Assert.Single(queuedPush.Items).RecipientAddress);
    }

    [Fact]
    public async Task SendPushTestAsync_SkipsWithoutActiveDeviceAndWritesDeliveryLog()
    {
        await using var context = CreateContext();
        var repository = new InMemoryNotificationRepository(context);
        var service = new NotificationService(repository, new NotificationRenderingService());

        var result = await service.SendPushTestAsync(new PushTestRequest { Title = "Test", Message = "Hello" }, Guid.NewGuid());

        Assert.Equal("Skipped", result.DeliveryStatus);
        Assert.Contains("No active push device", result.Message, StringComparison.OrdinalIgnoreCase);
        var log = Assert.Single(repository.LogCommands);
        Assert.Equal("PUSH_TEST", log.EventCode);
        Assert.Equal("Skipped", log.DeliveryStatus);
    }

    [Fact]
    public async Task SendPushTestAsync_DeactivatesInvalidTokenDevice()
    {
        await using var context = CreateContext();
        var repository = new InMemoryNotificationRepository(context);
        var push = new RecordingPushNotificationSender();
        var service = new NotificationService(repository, new NotificationRenderingService(), pushSender: push);
        var userId = Guid.NewGuid();
        var device = await service.RegisterPushDeviceAsync(new PushDeviceRegistrationRequest
        {
            DeviceToken = "raw-device-token",
            Platform = "Web",
            PushProvider = "FCM"
        }, userId);
        push.QueueResult(PushNotificationSendResult.Failed("FCM", "UNREGISTERED", invalidToken: true));

        var result = await service.SendPushTestAsync(new PushTestRequest { DeviceId = device.Id, Title = "Test", Message = "Hello" }, userId);
        var devices = await service.GetPushDevicesAsync(userId);

        Assert.Equal("InvalidToken", result.DeliveryStatus);
        Assert.DoesNotContain(devices.Items, item => item.IsActive);
        Assert.Equal("raw-device-token", Assert.Single(push.Sends).DeviceToken);
    }

    [Fact]
    public async Task SavePreferenceAsync_NormalizesEventCodeAndCanBeReadBack()
    {
        await using var context = CreateContext();
        var service = new NotificationService(new InMemoryNotificationRepository(context), new NotificationRenderingService());
        var userId = Guid.NewGuid();

        var saved = await service.SavePreferenceAsync(new NotificationPreferenceUpsertRequest
        {
            EventCode = "payment_failed",
            AllowPush = false,
            IsMuted = true,
            PreferredLanguageCode = "mr-IN"
        }, userId);
        var preferences = await service.GetPreferencesAsync("PAYMENT_FAILED", userId);

        Assert.Equal("PAYMENT_FAILED", saved.EventCode);
        Assert.False(saved.AllowPush);
        Assert.True(saved.IsMuted);
        Assert.Equal("mr-IN", saved.PreferredLanguageCode);
        Assert.Equal(saved.Id, Assert.Single(preferences.Items).Id);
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

    private static CreateInAppNotificationRequest BuildInApp(Guid userId, string eventCode) => new()
    {
        UserId = userId,
        EventCode = eventCode,
        Title = eventCode.Replace('_', ' '),
        Message = $"Message for {eventCode}.",
        Priority = "Normal"
    };

    private static TestDataStore CreateContext()
    {
        return new TestDataStore();
    }
}
