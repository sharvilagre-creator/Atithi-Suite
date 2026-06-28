using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AtithiSuite.API.Tests.TestSupport;
using AtithiSuite.Core.Entities;
using Xunit;

namespace AtithiSuite.API.Tests.RoomSetup;

public class RoomHistoryReportEndpointsTests : IClassFixture<AtithiSuiteApiFactory>
{
    private static readonly Guid MaintenanceHistoryId = Guid.Parse("88888888-8888-8888-8888-888888888881");
    private readonly AtithiSuiteApiFactory _factory;

    public RoomHistoryReportEndpointsTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task MaintenanceHistoryReport_ReturnsMaintenanceStatusChanges()
    {
        await _factory.ResetDatabaseAsync(SeedHistoryData);
        var client = _factory.CreateAuthorizedClient();

        var response = await client.GetAsync($"/api/v1/room-reports/maintenance-history?hotelId={RoomSetupTestData.HotelId}&page=1&size=10");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        var row = payload.GetProperty("items").EnumerateArray().Single();
        Assert.Equal("101", row.GetProperty("roomNumber").GetString());
        Assert.Equal("OutOfOrder", row.GetProperty("newMaintenanceStatus").GetString());
        Assert.Equal("AC repair", row.GetProperty("reason").GetString());
    }

    [Fact]
    public async Task AssignmentHistoryReport_ReturnsBookingRoomAssignments()
    {
        await _factory.ResetDatabaseAsync(SeedHistoryData);
        var client = _factory.CreateAuthorizedClient();

        var response = await client.GetAsync($"/api/v1/room-reports/assignment-history?hotelId={RoomSetupTestData.HotelId}&page=1&size=10");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        var row = payload.GetProperty("items").EnumerateArray().Single();
        Assert.Equal(RoomSetupTestData.BookingId, row.GetProperty("bookingId").GetGuid());
        Assert.Equal("101", row.GetProperty("roomNumber").GetString());
        Assert.Equal("Confirmed", row.GetProperty("bookingStatus").GetString());
        Assert.Equal("Test Owner", row.GetProperty("guestName").GetString());
    }

    [Fact]
    public void AssignmentHistoryReport_UsesBookingRoomAssignmentsAsSource()
    {
        var source = RepositorySourceAssertions.ReadSource(
            "src",
            "AtithiSuite.Infrastructure",
            "Persistence",
            "Sql",
            "RoomSetup",
            "room-setup-dapper-stored-procedures.sql");

        Assert.Contains("sp_RoomSetup_Reports_Assignments_List", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("BookingRoomAssignments", source, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Room" + "Availability", source, StringComparison.OrdinalIgnoreCase);
    }

    private static void SeedHistoryData(TestDataStore context)
    {
        RoomSetupTestData.SeedRoomSetupWithBookingHistory(context);
        context.RoomStatusHistory.Add(new RoomStatusHistory
        {
            Id = MaintenanceHistoryId,
            RoomId = RoomSetupTestData.RoomId,
            PreviousOccupancyStatus = "Vacant",
            NewOccupancyStatus = "Vacant",
            PreviousHousekeepingStatus = "Clean",
            NewHousekeepingStatus = "Clean",
            PreviousMaintenanceStatus = "None",
            NewMaintenanceStatus = "OutOfOrder",
            PreviousOperationalStatus = "Active",
            NewOperationalStatus = "Active",
            PreviousIsAvailableForBooking = true,
            NewIsAvailableForBooking = false,
            EffectiveFrom = DateOnly.FromDateTime(DateTime.UtcNow),
            Reason = "AC repair",
            CreatedBy = AmenityTestData.OwnerId,
            CreatedOnUtc = DateTime.UtcNow
        });
    }
}
