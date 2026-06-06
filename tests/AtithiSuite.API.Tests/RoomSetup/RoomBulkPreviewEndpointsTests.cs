using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.RoomSetup;

public class RoomBulkPreviewEndpointsTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public RoomBulkPreviewEndpointsTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task BulkPreview_GeneratesRowsAndDetectsExistingRoomNumbers()
    {
        await _factory.ResetDatabaseAsync(RoomSetupTestData.SeedRoomSetup);
        var client = _factory.CreateAuthorizedClient();

        var response = await client.PostAsJsonAsync("/api/v1/rooms/bulk-preview", new
        {
            hotelId = RoomSetupTestData.HotelId,
            buildingId = RoomSetupTestData.MainBuildingId,
            floorId = RoomSetupTestData.FirstFloorId,
            roomTypeId = RoomSetupTestData.RoomTypeId,
            startNumber = 101,
            endNumber = 102,
            numberPadding = 0,
            occupancyStatus = "Vacant",
            housekeepingStatus = "Clean",
            maintenanceStatus = "None",
            operationalStatus = "Active",
            isAvailableForBooking = true
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, payload.GetProperty("successCount").GetInt32());
        Assert.Equal(1, payload.GetProperty("failedCount").GetInt32());

        var existing = payload.GetProperty("rows").EnumerateArray()
            .Single(row => row.GetProperty("roomNumber").GetString() == "101");
        Assert.Equal("AlreadyExists", existing.GetProperty("status").GetString());
        Assert.Equal(RoomSetupTestData.RoomId, existing.GetProperty("roomId").GetGuid());
    }
}
