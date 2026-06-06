using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.RoomSetup;

public class RoomImportEndpointsTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public RoomImportEndpointsTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task RoomImport_TemplateValidateAndCommit_CreateValidRowsOnly()
    {
        await _factory.ResetDatabaseAsync(RoomSetupTestData.SeedRoomSetup);
        var client = _factory.CreateAuthorizedClient();

        var template = await client.GetAsync("/api/v1/rooms/import-template");
        var templateContent = await template.Content.ReadAsStringAsync();
        template.EnsureSuccessStatusCode();
        Assert.Contains("HotelCode,BuildingCode,FloorCode,RoomTypeCode,RoomNumber", templateContent);

        var csv = string.Join("\n",
            "HotelCode,BuildingCode,FloorCode,RoomTypeCode,RoomNumber,RoomName,BedTypeCode,RoomViewTypeCode,PhoneExtension,SmokingAllowed,ExtraBedAllowed,OccupancyStatus,HousekeepingStatus,MaintenanceStatus,OperationalStatus,IsAvailableForBooking,Remarks",
            "HTL-TEST,MAIN,F1,DLX,205,Deluxe 205,KING,SEA,1205,false,false,Vacant,Clean,None,Active,true,Valid row",
            "HTL-TEST,MAIN,F1,DLX,101,Duplicate 101,KING,SEA,1101,false,false,Vacant,Clean,None,Active,true,Duplicate row");

        var validate = await client.PostAsJsonAsync("/api/v1/rooms/import/validate", new
        {
            fileName = "rooms.csv",
            content = csv
        });

        Assert.Equal(HttpStatusCode.OK, validate.StatusCode);
        var validationPayload = await validate.Content.ReadFromJsonAsync<JsonElement>();
        var batchId = validationPayload.GetProperty("batchId").GetGuid();
        Assert.Equal(2, validationPayload.GetProperty("totalRows").GetInt32());
        Assert.Equal(1, validationPayload.GetProperty("successCount").GetInt32());
        Assert.Equal(1, validationPayload.GetProperty("failedCount").GetInt32());

        var duplicate = validationPayload.GetProperty("rows").EnumerateArray()
            .Single(row => row.GetProperty("roomNumber").GetString() == "101");
        Assert.Equal("AlreadyExists", duplicate.GetProperty("status").GetString());

        var commit = await client.PostAsync($"/api/v1/rooms/import/{batchId}/commit", null);
        Assert.Equal(HttpStatusCode.OK, commit.StatusCode);
        var commitPayload = await commit.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, commitPayload.GetProperty("createdCount").GetInt32());
        Assert.Equal(1, commitPayload.GetProperty("failedCount").GetInt32());

        var list = await client.GetAsync($"/api/v1/hotels/{RoomSetupTestData.HotelId}/rooms?page=1&size=10&search=205");
        list.EnsureSuccessStatusCode();
        var listPayload = await list.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("205", listPayload.GetProperty("items").EnumerateArray().Single().GetProperty("roomNumber").GetString());
    }
}
