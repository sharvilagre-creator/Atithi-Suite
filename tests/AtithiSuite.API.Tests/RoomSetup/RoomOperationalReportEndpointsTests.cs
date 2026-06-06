using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AtithiSuite.API.Tests.TestSupport;
using AtithiSuite.Core.Entities;
using Xunit;

namespace AtithiSuite.API.Tests.RoomSetup;

public class RoomOperationalReportEndpointsTests : IClassFixture<AtithiSuiteApiFactory>
{
    private static readonly Guid OutOfOrderRoomId = Guid.Parse("33333333-3333-3333-3333-333333333335");
    private static readonly Guid OutOfServiceRoomId = Guid.Parse("33333333-3333-3333-3333-333333333336");
    private readonly AtithiSuiteApiFactory _factory;

    public RoomOperationalReportEndpointsTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task HousekeepingReport_GroupsRoomsByHousekeepingStatus()
    {
        await _factory.ResetDatabaseAsync(SeedOperationalRooms);
        var client = _factory.CreateAuthorizedClient();

        var response = await client.GetAsync($"/api/v1/room-reports/housekeeping-status?hotelId={RoomSetupTestData.HotelId}&page=1&size=10");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        var dirty = payload.GetProperty("items").EnumerateArray()
            .Single(row => row.GetProperty("groupName").GetString() == "Dirty");
        Assert.Equal(1, dirty.GetProperty("dirtyRooms").GetInt32());
    }

    [Fact]
    public async Task OutOfOrderAndOutOfServiceReports_ReturnOnlyMatchingRooms()
    {
        await _factory.ResetDatabaseAsync(SeedOperationalRooms);
        var client = _factory.CreateAuthorizedClient();

        var outOfOrder = await client.GetAsync($"/api/v1/room-reports/out-of-order?hotelId={RoomSetupTestData.HotelId}&page=1&size=10");
        Assert.Equal(HttpStatusCode.OK, outOfOrder.StatusCode);
        var outOfOrderPayload = await outOfOrder.Content.ReadFromJsonAsync<JsonElement>();
        var outOfOrderRow = outOfOrderPayload.GetProperty("items").EnumerateArray().Single();
        Assert.Equal("201", outOfOrderRow.GetProperty("roomNumber").GetString());
        Assert.Equal("OutOfOrder", outOfOrderRow.GetProperty("maintenanceStatus").GetString());

        var outOfService = await client.GetAsync($"/api/v1/room-reports/out-of-service?hotelId={RoomSetupTestData.HotelId}&page=1&size=10");
        Assert.Equal(HttpStatusCode.OK, outOfService.StatusCode);
        var outOfServicePayload = await outOfService.Content.ReadFromJsonAsync<JsonElement>();
        var outOfServiceRow = outOfServicePayload.GetProperty("items").EnumerateArray().Single();
        Assert.Equal("202", outOfServiceRow.GetProperty("roomNumber").GetString());
        Assert.Equal("OutOfService", outOfServiceRow.GetProperty("maintenanceStatus").GetString());
    }

    private static void SeedOperationalRooms(TestDataStore context)
    {
        RoomSetupTestData.SeedRoomSetup(context);
        context.Rooms.AddRange(
            new Room
            {
                RoomId = OutOfOrderRoomId,
                HotelId = RoomSetupTestData.HotelId,
                BuildingId = RoomSetupTestData.MainBuildingId,
                FloorId = RoomSetupTestData.FirstFloorId,
                RoomTypeId = RoomSetupTestData.RoomTypeId,
                RoomNumber = "201",
                Floor = 1,
                RoomName = "Deluxe 201",
                OccupancyStatus = "Vacant",
                HousekeepingStatus = "Dirty",
                MaintenanceStatus = "OutOfOrder",
                OperationalStatus = "Active",
                IsAvailableForBooking = false,
                IsActive = true,
                CreatedOnUtc = DateTime.UtcNow
            },
            new Room
            {
                RoomId = OutOfServiceRoomId,
                HotelId = RoomSetupTestData.HotelId,
                BuildingId = RoomSetupTestData.MainBuildingId,
                FloorId = RoomSetupTestData.FirstFloorId,
                RoomTypeId = RoomSetupTestData.RoomTypeId,
                RoomNumber = "202",
                Floor = 1,
                RoomName = "Deluxe 202",
                OccupancyStatus = "Vacant",
                HousekeepingStatus = "Clean",
                MaintenanceStatus = "OutOfService",
                OperationalStatus = "Active",
                IsAvailableForBooking = false,
                IsActive = true,
                CreatedOnUtc = DateTime.UtcNow
            });
    }
}
