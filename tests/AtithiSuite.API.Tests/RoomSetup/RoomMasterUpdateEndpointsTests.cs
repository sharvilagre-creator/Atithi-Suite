using System.Net;
using System.Net.Http.Json;
using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.RoomSetup;

public class RoomMasterUpdateEndpointsTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public RoomMasterUpdateEndpointsTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task UpdateRoomType_WithFutureAssignment_ReturnsConflict()
    {
        await _factory.ResetDatabaseAsync(RoomSetupTestData.SeedRoomSetupWithBookingHistory);
        var client = _factory.CreateAuthorizedClient();

        var response = await client.PutAsJsonAsync($"/api/v1/rooms/{RoomSetupTestData.RoomId}", new
        {
            buildingId = RoomSetupTestData.MainBuildingId,
            floorId = RoomSetupTestData.FirstFloorId,
            roomTypeId = RoomSetupTestData.AlternateRoomTypeId,
            roomNumber = "101",
            occupancyStatus = "Vacant",
            housekeepingStatus = "Clean",
            maintenanceStatus = "None",
            operationalStatus = "Active",
            isAvailableForBooking = true
        });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }
}
