using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AtithiSuite.API.Auth;
using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.RoomSetup;

public class RoomStatusOverrideEndpointsTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public RoomStatusOverrideEndpointsTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task AssignmentEligibility_AllowsDirtyRoomOverrideOnlyForAuthorizedManagerRoles()
    {
        await _factory.ResetDatabaseAsync(context =>
        {
            RoomSetupTestData.SeedRoomSetup(context);
            var room = context.Rooms.Local.Single(x => x.RoomId == RoomSetupTestData.RoomId);
            room.HousekeepingStatus = "Dirty";
        });

        var ownerClient = _factory.CreateAuthorizedClient("Owner");
        ownerClient.DefaultRequestHeaders.Add(TestAuthHandler.PermissionsHeader, ProductionPermissions.AdminManage);
        var ownerResponse = await ownerClient.PostAsJsonAsync($"/api/v1/rooms/{RoomSetupTestData.RoomId}/assignment-eligibility", new
        {
            allowDirtyOverride = true
        });

        Assert.Equal(HttpStatusCode.OK, ownerResponse.StatusCode);
        var ownerPayload = await ownerResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(ownerPayload.GetProperty("canAssign").GetBoolean());
        Assert.True(ownerPayload.GetProperty("requiresManagerOverride").GetBoolean());

        var managerClient = _factory.CreateAuthorizedClient("Manager");
        managerClient.DefaultRequestHeaders.Add(TestAuthHandler.PermissionsHeader, ProductionPermissions.AdminManage);
        var managerResponse = await managerClient.PostAsJsonAsync($"/api/v1/rooms/{RoomSetupTestData.RoomId}/assignment-eligibility", new
        {
            allowDirtyOverride = true
        });

        Assert.Equal(HttpStatusCode.OK, managerResponse.StatusCode);
        var managerPayload = await managerResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(managerPayload.GetProperty("canAssign").GetBoolean());
        Assert.False(managerPayload.GetProperty("requiresManagerOverride").GetBoolean());
    }
}
