using AtithiSuite.API.Controllers;
using AtithiSuite.Application.DTOs.Distribution;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace AtithiSuite.API.Tests.Distribution;

public sealed class OtaTestScenarioEndpointsTests
{
    [Fact]
    public async Task ScenarioRoutes_ReturnListRunAndHistory()
    {
        var scenarios = new FakeOtaCertificationScenarioService();
        var controller = new OtaGoLiveController(new FakeOtaGoLiveReadinessService(), scenarios);

        var list = await controller.TestScenarios("BOOKING_COM", "Configuration", CancellationToken.None);
        var run = await controller.RunScenario(scenarios.ScenarioId, new RunOtaTestScenarioRequest { OtaConnectionId = Guid.NewGuid() }, CancellationToken.None);
        var history = await controller.TestScenarioRuns(new OtaListQueryDto(), CancellationToken.None);

        Assert.IsType<OkObjectResult>(list);
        Assert.IsType<OkObjectResult>(run);
        Assert.IsType<OkObjectResult>(history);
    }

    [Fact]
    public async Task RunScenario_ReturnsConflictWhenScenarioFails()
    {
        var scenarios = new FakeOtaCertificationScenarioService { ReturnConflict = true };
        var controller = new OtaGoLiveController(new FakeOtaGoLiveReadinessService(), scenarios);

        var result = await controller.RunScenario(scenarios.ScenarioId, new RunOtaTestScenarioRequest { OtaConnectionId = Guid.NewGuid() }, CancellationToken.None);

        Assert.IsType<ConflictObjectResult>(result);
    }
}
