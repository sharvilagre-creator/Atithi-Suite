using AtithiSuite.Application.Services;
using Xunit;

namespace AtithiSuite.API.Tests.RoomSetup;

public class RoomAssignmentEligibilityTests
{
    [Theory]
    [InlineData("Vacant", "Clean", "None", "Active", true, false, true, false)]
    [InlineData("Vacant", "Dirty", "None", "Active", true, false, false, true)]
    [InlineData("Vacant", "Dirty", "None", "Active", true, true, true, false)]
    [InlineData("Occupied", "Clean", "None", "Active", true, false, false, false)]
    [InlineData("Vacant", "Clean", "OutOfService", "Active", true, false, false, false)]
    [InlineData("Vacant", "Clean", "OutOfOrder", "Active", true, false, false, false)]
    [InlineData("Vacant", "Clean", "None", "Inactive", true, false, false, false)]
    [InlineData("Vacant", "Clean", "None", "Active", false, false, false, false)]
    public void AssignmentEligibilityMatrix_ReturnsExpectedDecision(
        string occupancyStatus,
        string housekeepingStatus,
        string maintenanceStatus,
        string operationalStatus,
        bool isAvailableForBooking,
        bool allowDirtyOverride,
        bool expectedCanAssign,
        bool expectedRequiresOverride)
    {
        var result = RoomSetupService.EvaluateAssignmentEligibility(
            occupancyStatus,
            housekeepingStatus,
            maintenanceStatus,
            operationalStatus,
            isAvailableForBooking,
            allowDirtyOverride,
            overrideAuthorized: true);

        Assert.Equal(expectedCanAssign, result.CanAssign);
        Assert.Equal(expectedRequiresOverride, result.RequiresManagerOverride);
    }
}
