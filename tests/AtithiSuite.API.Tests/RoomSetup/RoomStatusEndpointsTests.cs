using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.RoomSetup;

public class RoomStatusEndpointsTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public RoomStatusEndpointsTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task UpdateRoomStatus_ChangesStatusesAndWritesHistory()
    {
        await _factory.ResetDatabaseAsync(RoomSetupTestData.SeedRoomSetup);
        var client = _factory.CreateAuthorizedClient();

        var update = await client.PostAsJsonAsync($"/api/v1/rooms/{RoomSetupTestData.RoomId}/status", new
        {
            housekeepingStatus = "Dirty",
            reason = "Checkout cleaning",
            effectiveFrom = "2026-05-31"
        });

        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        var updated = await update.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Dirty", updated.GetProperty("housekeepingStatus").GetString());
        Assert.False(updated.GetProperty("isAssignmentEligible").GetBoolean());

        var history = await client.GetAsync($"/api/v1/rooms/{RoomSetupTestData.RoomId}/status-history?pageNumber=1&pageSize=10");
        Assert.Equal(HttpStatusCode.OK, history.StatusCode);
        var historyPayload = await history.Content.ReadFromJsonAsync<JsonElement>();
        var row = historyPayload.GetProperty("items").EnumerateArray().Single();
        Assert.Contains("Dirty", row.GetProperty("newStatus").GetString());
        Assert.Equal("Checkout cleaning", row.GetProperty("reason").GetString());
    }
}
