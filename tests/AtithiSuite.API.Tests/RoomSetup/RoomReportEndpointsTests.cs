using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AtithiSuite.API.Tests.TestSupport;
using AtithiSuite.Core.Entities;
using Xunit;

namespace AtithiSuite.API.Tests.RoomSetup;

public class RoomReportEndpointsTests : IClassFixture<AtithiSuiteApiFactory>
{
    private static readonly Guid SecondRoomId = Guid.Parse("33333333-3333-3333-3333-333333333334");
    private readonly AtithiSuiteApiFactory _factory;

    public RoomReportEndpointsTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task RoomListAndStatusReports_ApplyFilters()
    {
        await _factory.ResetDatabaseAsync(SeedReportRooms);
        var client = _factory.CreateAuthorizedClient();

        var list = await client.GetAsync($"/api/v1/room-reports/room-list?hotelId={RoomSetupTestData.HotelId}&search=102&page=1&size=10");
        Assert.Equal(HttpStatusCode.OK, list.StatusCode);
        var listPayload = await list.Content.ReadFromJsonAsync<JsonElement>();
        var listRow = listPayload.GetProperty("items").EnumerateArray().Single();
        Assert.Equal("102", listRow.GetProperty("roomNumber").GetString());

        var status = await client.GetAsync($"/api/v1/room-reports/status?hotelId={RoomSetupTestData.HotelId}&occupancyStatus=Occupied&page=1&size=10");
        Assert.Equal(HttpStatusCode.OK, status.StatusCode);
        var statusPayload = await status.Content.ReadFromJsonAsync<JsonElement>();
        var statusRow = statusPayload.GetProperty("items").EnumerateArray().Single();
        Assert.Equal("Occupied", statusRow.GetProperty("occupancyStatus").GetString());
    }

    [Fact]
    public async Task FloorWiseAndRoomTypeWiseReports_ReturnGroupedCounts()
    {
        await _factory.ResetDatabaseAsync(SeedReportRooms);
        var client = _factory.CreateAuthorizedClient();

        var floorWise = await client.GetAsync($"/api/v1/room-reports/floor-wise?hotelId={RoomSetupTestData.HotelId}&page=1&size=10");
        Assert.Equal(HttpStatusCode.OK, floorWise.StatusCode);
        var floorPayload = await floorWise.Content.ReadFromJsonAsync<JsonElement>();
        var floorRow = floorPayload.GetProperty("items").EnumerateArray()
            .Single(row => row.GetProperty("groupName").GetString() == "First Floor");
        Assert.Equal(2, floorRow.GetProperty("totalRooms").GetInt32());

        var typeWise = await client.GetAsync($"/api/v1/room-reports/room-type-wise?hotelId={RoomSetupTestData.HotelId}&page=1&size=10");
        Assert.Equal(HttpStatusCode.OK, typeWise.StatusCode);
        var typePayload = await typeWise.Content.ReadFromJsonAsync<JsonElement>();
        var typeNames = typePayload.GetProperty("items").EnumerateArray()
            .Select(row => row.GetProperty("groupName").GetString())
            .ToArray();
        Assert.Contains("Deluxe", typeNames);
        Assert.Contains("Standard", typeNames);
    }

    private static void SeedReportRooms(TestDataStore context)
    {
        RoomSetupTestData.SeedRoomSetup(context);
        context.Rooms.Add(new Room
        {
            RoomId = SecondRoomId,
            HotelId = RoomSetupTestData.HotelId,
            BuildingId = RoomSetupTestData.MainBuildingId,
            FloorId = RoomSetupTestData.FirstFloorId,
            RoomTypeId = RoomSetupTestData.AlternateRoomTypeId,
            RoomNumber = "102",
            Floor = 1,
            RoomName = "Standard 102",
            OccupancyStatus = "Occupied",
            HousekeepingStatus = "Dirty",
            MaintenanceStatus = "None",
            OperationalStatus = "Active",
            IsAvailableForBooking = false,
            IsActive = true,
            CreatedOnUtc = DateTime.UtcNow
        });
    }
}
