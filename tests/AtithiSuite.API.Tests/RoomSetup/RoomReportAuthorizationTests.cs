using System.Reflection;
using AtithiSuite.API.Auth;
using AtithiSuite.API.Controllers;
using Xunit;

namespace AtithiSuite.API.Tests.RoomSetup;

public sealed class RoomReportAuthorizationTests
{
    [Theory]
    [InlineData(nameof(RoomSetupController.GetRoomListReport))]
    [InlineData(nameof(RoomSetupController.GetRoomStatusReport))]
    [InlineData(nameof(RoomSetupController.GetFloorWiseRoomReport))]
    [InlineData(nameof(RoomSetupController.GetRoomTypeWiseReport))]
    [InlineData(nameof(RoomSetupController.GetHousekeepingStatusReport))]
    [InlineData(nameof(RoomSetupController.GetOutOfOrderRoomsReport))]
    [InlineData(nameof(RoomSetupController.GetOutOfServiceRoomsReport))]
    [InlineData(nameof(RoomSetupController.GetRoomMaintenanceHistoryReport))]
    [InlineData(nameof(RoomSetupController.GetRoomAssignmentHistoryReport))]
    public void RoomReportEndpoints_RequireHotelAccess(string actionName)
    {
        var action = typeof(RoomSetupController)
            .GetMethods(BindingFlags.Instance | BindingFlags.Public)
            .Single(method => method.Name == actionName);

        Assert.NotNull(action.GetCustomAttribute<RequireHotelAccessAttribute>());
    }
}
