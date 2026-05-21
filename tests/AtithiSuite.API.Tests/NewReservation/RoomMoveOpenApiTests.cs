using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.NewReservation;

public sealed class RoomMoveOpenApiTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public RoomMoveOpenApiTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task SwaggerJson_ExposesRoomMoveEndpointsAndDtos()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/swagger/v1/swagger.json");
        var swagger = await response.Content.ReadAsStringAsync();

        response.EnsureSuccessStatusCode();
        Assert.Contains("/api/v1/bookings/{bookingId}/room-move-options", swagger);
        Assert.Contains("/api/v1/bookings/{bookingId}/room-move", swagger);
        Assert.Contains("/api/v1/bookings/{bookingId}/room-move-history", swagger);
        Assert.Contains("RoomMoveOptionsDto", swagger);
        Assert.Contains("RoomMoveRequest", swagger);
        Assert.Contains("RoomMoveOperationResponse", swagger);
        Assert.Contains("RoomMoveHistoryResponse", swagger);
    }
}
