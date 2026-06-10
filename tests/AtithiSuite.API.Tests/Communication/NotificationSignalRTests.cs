using AtithiSuite.API.Tests.TestSupport;
using AtithiSuite.Application.DTOs.Communication;
using AtithiSuite.Application.Services;
using Xunit;

namespace AtithiSuite.API.Tests.Communication;

public sealed class NotificationSignalRTests
{
    [Fact]
    public void NotificationHub_RequiresAuthenticationAndMaintainsUserGroupMembership()
    {
        var hub = RepositorySourceAssertions.ReadSource("src", "AtithiSuite.API", "Hubs", "NotificationHub.cs");
        var program = RepositorySourceAssertions.ReadSource("src", "AtithiSuite.API", "Program.cs");

        Assert.Contains("[Authorize]", hub, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Groups.AddToGroupAsync", hub, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Groups.RemoveFromGroupAsync", hub, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("$\"user:{userId:D}\"", hub, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("MapHub<NotificationHub>(\"/hubs/notifications\")", program, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("access_token", program, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("StartsWithSegments(\"/hubs/notifications\")", program, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void RealtimeSender_PublishesOnlyToTargetUserGroupWithStableEventNames()
    {
        var sender = RepositorySourceAssertions.ReadSource("src", "AtithiSuite.API", "Hubs", "SignalRNotificationSender.cs");

        Assert.Equal(3, Count(sender, "Group(NotificationHub.UserGroup(userId))"));
        Assert.DoesNotContain(".All", sender, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("notificationReceived", sender, StringComparison.Ordinal);
        Assert.Contains("unreadCountChanged", sender, StringComparison.Ordinal);
        Assert.Contains("notificationReadStateChanged", sender, StringComparison.Ordinal);
    }

    [Fact]
    public async Task DisconnectedFallback_UsesUnreadCountAndLatestInAppListScopedToActor()
    {
        await using var context = new TestDataStore();
        var repository = new InMemoryNotificationRepository(context);
        var service = new NotificationService(repository, new NotificationRenderingService());
        var userA = Guid.NewGuid();
        var userB = Guid.NewGuid();

        await service.CreateInAppNotificationAsync(BuildNotification(userA, "A latest"), Guid.NewGuid());
        await service.CreateInAppNotificationAsync(BuildNotification(userB, "B private"), Guid.NewGuid());

        var unread = await service.GetUnreadCountAsync(null, userA);
        var latest = await service.GetInAppNotificationsAsync(new InAppNotificationListQuery { Page = 1, PageSize = 5 }, userA);

        Assert.Equal(1, unread.UnreadCount);
        var notification = Assert.Single(latest.Items);
        Assert.Equal(userA, notification.UserId);
        Assert.Equal("A latest", notification.Title);
        Assert.DoesNotContain(latest.Items, item => item.UserId == userB);
    }

    private static CreateInAppNotificationRequest BuildNotification(Guid userId, string title) => new()
    {
        UserId = userId,
        EventCode = "GENERAL",
        Title = title,
        Message = $"{title} message",
        Priority = "Normal"
    };

    private static int Count(string source, string value)
    {
        var count = 0;
        var index = 0;
        while ((index = source.IndexOf(value, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += value.Length;
        }

        return count;
    }
}
