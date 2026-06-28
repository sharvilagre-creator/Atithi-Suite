using Xunit;

namespace AtithiSuite.API.Tests.RoomSetup;

public class RoomSetupOpenApiTests : IClassFixture<TestSupport.AtithiSuiteApiFactory>
{
    private readonly TestSupport.AtithiSuiteApiFactory _factory;

    public RoomSetupOpenApiTests(TestSupport.AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task SwaggerJson_ExposesRoomSetupMasterEndpointPaths()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/swagger/v1/swagger.json");
        var swagger = await response.Content.ReadAsStringAsync();

        response.EnsureSuccessStatusCode();
        Assert.Contains("/api/v1/bed-types", swagger);
        Assert.Contains("/api/v1/room-view-types", swagger);
        Assert.Contains("/api/v1/hotels/{hotelId}/buildings", swagger);
        Assert.Contains("/api/v1/hotels/{hotelId}/floors", swagger);
        Assert.Contains("/api/v1/hotels/{hotelId}/room-types", swagger);
        Assert.Contains("/api/v1/hotels/{hotelId}/rooms", swagger);
        Assert.Contains("/api/v1/rooms", swagger);
        Assert.Contains("/api/v1/rooms/{roomId}", swagger);
        Assert.Contains("/api/v1/rooms/{roomId}/status", swagger);
        Assert.Contains("/api/v1/rooms/{roomId}/status-history", swagger);
        Assert.Contains("/api/v1/rooms/{roomId}/assignment-eligibility", swagger);
        Assert.Contains("/api/v1/rooms/{roomId}/photos", swagger);
        Assert.Contains("/api/v1/rooms/{roomId}/photos/{photoId}", swagger);
        Assert.Contains("/api/v1/rooms/{roomId}/photos/{photoId}/primary", swagger);
        Assert.Contains("/api/v1/rooms/{roomId}/amenities", swagger);
        Assert.Contains("multipart/form-data", swagger);
        Assert.Contains("/api/v1/room-reports/room-list", swagger);
        Assert.Contains("/api/v1/room-reports/status", swagger);
        Assert.Contains("/api/v1/room-reports/floor-wise", swagger);
        Assert.Contains("/api/v1/room-reports/room-type-wise", swagger);
        Assert.Contains("/api/v1/room-reports/housekeeping-status", swagger);
        Assert.Contains("/api/v1/room-reports/out-of-order", swagger);
        Assert.Contains("/api/v1/room-reports/out-of-service", swagger);
        Assert.Contains("/api/v1/room-reports/maintenance-history", swagger);
        Assert.Contains("/api/v1/room-reports/assignment-history", swagger);
        Assert.Contains("/api/v1/rooms/bulk-preview", swagger);
        Assert.Contains("/api/v1/rooms/bulk-create", swagger);
        Assert.Contains("/api/v1/hotels/{hotelId}/rooms/bulk-preview", swagger);
        Assert.Contains("/api/v1/hotels/{hotelId}/rooms/bulk-create", swagger);
        Assert.Contains("/api/v1/rooms/import-template", swagger);
        Assert.Contains("/api/v1/rooms/import/validate", swagger);
        Assert.Contains("/api/v1/rooms/import/{batchId}/commit", swagger);
    }

    [Fact]
    public async Task SwaggerJson_DoesNotExposeLegacyRoomCalendarEndpoint()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/swagger/v1/swagger.json");
        var swagger = await response.Content.ReadAsStringAsync();
        var legacyCalendar = "Room" + "Availability";

        response.EnsureSuccessStatusCode();
        Assert.DoesNotContain("/api/rooms/{roomId}/" + "availability", swagger, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(legacyCalendar, swagger, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Block" + "DatesRequest", swagger, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("/api/v1/rooms/{roomId}/blocks", swagger, StringComparison.OrdinalIgnoreCase);
    }
}
