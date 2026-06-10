using AtithiSuite.API.Tests.TestSupport;
using AtithiSuite.Application.DTOs.Communication;
using AtithiSuite.Application.Services;
using Xunit;

namespace AtithiSuite.API.Tests.Communication;

public sealed class NotificationAuthorizationTests
{
    [Fact]
    public async Task UserCannotReadMarkArchiveOrDeepLinkToAnotherUsersNotification()
    {
        await using var context = new TestDataStore();
        var repository = new InMemoryNotificationRepository(context);
        var service = new NotificationService(repository, new NotificationRenderingService());
        var userA = Guid.NewGuid();
        var userB = Guid.NewGuid();

        await service.CreateInAppNotificationAsync(new CreateInAppNotificationRequest
        {
            UserId = userA,
            EventCode = "ROOM_READY",
            Title = "Room ready",
            Message = "Room 101 is ready.",
            DeepLink = "/admin/rooms/101"
        }, Guid.NewGuid());
        var privateNotification = await service.CreateInAppNotificationAsync(new CreateInAppNotificationRequest
        {
            UserId = userB,
            EventCode = "PAYMENT_FAILED",
            Title = "Payment failed",
            Message = "Private payment failure.",
            Priority = "Urgent",
            DeepLink = "/admin/bookings/private/payments"
        }, Guid.NewGuid());

        await Assert.ThrowsAsync<NotificationNotFoundException>(() => service.GetInAppNotificationAsync(privateNotification.Id, userA));
        await Assert.ThrowsAsync<NotificationNotFoundException>(() => service.MarkInAppNotificationReadAsync(privateNotification.Id, userA));
        await Assert.ThrowsAsync<NotificationNotFoundException>(() => service.ArchiveInAppNotificationAsync(privateNotification.Id, userA));

        var visible = await service.GetInAppNotificationsAsync(new InAppNotificationListQuery(), userA);
        Assert.Single(visible.Items);
        Assert.DoesNotContain(visible.Items, item => item.DeepLink == "/admin/bookings/private/payments");
    }
}
