using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.Housekeeping;

public sealed class HousekeepingOpenApiTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public HousekeepingOpenApiTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task SwaggerJson_ExposesHousekeepingMaintenanceBlockAndHistoryEndpoints()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/swagger/v1/swagger.json");
        var swagger = await response.Content.ReadAsStringAsync();

        response.EnsureSuccessStatusCode();
        Assert.Contains("/api/v1/hotels/{hotelId}/housekeeping/dashboard", swagger);
        Assert.Contains("/api/v1/hotels/{hotelId}/housekeeping/tasks", swagger);
        Assert.Contains("/api/v1/housekeeping/tasks", swagger);
        Assert.Contains("/api/v1/housekeeping/tasks/{taskId}/assign", swagger);
        Assert.Contains("/api/v1/housekeeping/tasks/{taskId}/start", swagger);
        Assert.Contains("/api/v1/housekeeping/tasks/{taskId}/complete", swagger);
        Assert.Contains("/api/v1/housekeeping/tasks/{taskId}/inspect", swagger);
        Assert.Contains("/api/v1/housekeeping/tasks/{taskId}/fail-inspection", swagger);
        Assert.Contains("/api/v1/housekeeping/tasks/{taskId}/cancel", swagger);
        Assert.Contains("/api/v1/hotels/{hotelId}/maintenance/requests", swagger);
        Assert.Contains("/api/v1/maintenance/requests", swagger);
        Assert.Contains("/api/v1/maintenance/requests/{requestId}/assign", swagger);
        Assert.Contains("/api/v1/maintenance/requests/{requestId}/start", swagger);
        Assert.Contains("/api/v1/maintenance/requests/{requestId}/complete", swagger);
        Assert.Contains("/api/v1/maintenance/requests/{requestId}/reopen", swagger);
        Assert.Contains("/api/v1/maintenance/requests/{requestId}/cancel", swagger);
        Assert.Contains("/api/v1/hotels/{hotelId}/room-blocks", swagger);
        Assert.Contains("/api/v1/rooms/{roomId}/blocks", swagger);
        Assert.Contains("/api/v1/room-blocks/{blockId}/release", swagger);
        Assert.Contains("/api/v1/room-blocks/{blockId}/cancel", swagger);
        Assert.Contains("/api/v1/hotels/{hotelId}/housekeeping/room-status-board", swagger);
        Assert.Contains("/api/v1/rooms/{roomId}/status-history", swagger);
        Assert.Contains("HousekeepingDashboardResponse", swagger);
        Assert.Contains("HousekeepingTaskListResponse", swagger);
        Assert.Contains("MaintenanceRequestListResponse", swagger);
        Assert.Contains("RoomBlockListResponse", swagger);
        Assert.Contains("CreateRoomBlockRequest", swagger);
        Assert.Contains("ReleaseRoomBlockRequest", swagger);
        Assert.Contains("RoomMaintenanceBlockDto", swagger);
        Assert.Contains("\"400\"", swagger);
        Assert.Contains("\"404\"", swagger);
        Assert.Contains("\"409\"", swagger);
        Assert.Contains("RoomStatusHistoryResponse", swagger);
    }
}
