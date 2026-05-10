using System.Net;
using System.Net.Http.Json;
using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.RoomSetup;

public class RoomMasterValidationEndpointsTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public RoomMasterValidationEndpointsTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task CreateRoom_WithCrossHotelSetupRows_ReturnsBadRequest()
    {
        await _factory.ResetDatabaseAsync(RoomSetupTestData.SeedRoomSetup);
        var client = _factory.CreateAuthorizedClient();

        var buildingResponse = await client.PostAsJsonAsync("/api/v1/rooms", new
        {
            hotelId = RoomSetupTestData.HotelId,
            buildingId = RoomSetupTestData.OtherBuildingId,
            floorId = RoomSetupTestData.FirstFloorId,
            roomTypeId = RoomSetupTestData.RoomTypeId,
            roomNumber = "201"
        });
        var floorResponse = await client.PostAsJsonAsync("/api/v1/rooms", new
        {
            hotelId = RoomSetupTestData.HotelId,
            buildingId = RoomSetupTestData.MainBuildingId,
            floorId = RoomSetupTestData.OtherFloorId,
            roomTypeId = RoomSetupTestData.RoomTypeId,
            roomNumber = "202"
        });
        var roomTypeResponse = await client.PostAsJsonAsync("/api/v1/rooms", new
        {
            hotelId = RoomSetupTestData.HotelId,
            buildingId = RoomSetupTestData.MainBuildingId,
            floorId = RoomSetupTestData.FirstFloorId,
            roomTypeId = RoomSetupTestData.OtherHotelRoomTypeId,
            roomNumber = "203"
        });

        Assert.Equal(HttpStatusCode.BadRequest, buildingResponse.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, floorResponse.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, roomTypeResponse.StatusCode);
    }
}
