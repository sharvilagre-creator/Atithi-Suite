using System.Net;
using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.Communication;

public sealed class NotificationOpenApiTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public NotificationOpenApiTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task SwaggerJson_ExposesNotificationQueueLogAndProviderEndpoints()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/swagger/v1/swagger.json");
        var swagger = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("/api/v1/notifications/queue", swagger);
        Assert.Contains("/api/v1/notifications/queue/{id}", swagger);
        Assert.Contains("/api/v1/notifications/queue/{id}/retry", swagger);
        Assert.Contains("/api/v1/notifications/queue/{id}/cancel", swagger);
        Assert.Contains("/api/v1/notifications/queue/{id}/mark-skipped", swagger);
        Assert.Contains("/api/v1/notifications/logs", swagger);
        Assert.Contains("/api/v1/notifications/logs/{id}", swagger);
        Assert.Contains("/api/v1/notifications/logs/{id}/resend", swagger);
        Assert.Contains("/api/v1/notifications/providers", swagger);
        Assert.Contains("/api/v1/notifications/dashboard", swagger);
        Assert.Contains("/api/v1/notifications/manual-send", swagger);
        Assert.Contains("/api/v1/notifications/in-app", swagger);
        Assert.Contains("/api/v1/notifications/in-app/{id}/mark-read", swagger);
        Assert.Contains("/api/v1/notifications/reminder-schedules", swagger);
        Assert.Contains("/api/v1/notifications/manager-summary-schedules", swagger);
        Assert.Contains("/api/v1/notifications/rules", swagger);
        Assert.Contains("/api/v1/notification-templates/{id}/preview", swagger);
        Assert.Contains("/api/v1/notification-templates/{id}/test-send", swagger);
        Assert.Contains("NotificationQueueListResponse", swagger);
        Assert.Contains("NotificationLogListResponse", swagger);
        Assert.Contains("NotificationOperationResponse", swagger);
        Assert.Contains("NotificationDashboardResponse", swagger);
        Assert.Contains("InAppNotificationListResponse", swagger);
    }
}
