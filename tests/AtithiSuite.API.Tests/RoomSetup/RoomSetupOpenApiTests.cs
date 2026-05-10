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
    }
}
