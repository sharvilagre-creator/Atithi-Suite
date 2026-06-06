using AtithiSuite.API.Auth;
using AtithiSuite.API.Controllers;
using AtithiSuite.Application.DTOs.Distribution;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace AtithiSuite.API.Tests.Distribution;

public sealed class OtaGoLiveReadinessEndpointsTests
{
    [Fact]
    public async Task ChecklistRoutes_ReturnExpectedResults()
    {
        var readiness = new FakeOtaGoLiveReadinessService();
        var controller = new OtaGoLiveController(readiness, new FakeOtaCertificationScenarioService());

        var list = await controller.Checklists(new OtaListQueryDto(), CancellationToken.None);
        var detail = await controller.Checklist(readiness.ChecklistId, CancellationToken.None);
        var created = await controller.CreateChecklist(new CreateOtaGoLiveChecklistRequest { OtaConnectionId = readiness.ConnectionId }, CancellationToken.None);
        var validation = await controller.RunValidation(readiness.ChecklistId, new OtaReadinessActionRequest { Note = "validate" }, CancellationToken.None);

        Assert.IsType<OkObjectResult>(list);
        Assert.IsType<OkObjectResult>(detail);
        Assert.IsType<CreatedAtActionResult>(created);
        Assert.IsType<OkObjectResult>(validation);
    }

    [Fact]
    public async Task ChecklistDetail_ReturnsNotFoundWhenMissing()
    {
        var readiness = new FakeOtaGoLiveReadinessService { ReturnMissingDetail = true };
        var controller = new OtaGoLiveController(readiness, new FakeOtaCertificationScenarioService());

        var result = await controller.Checklist(readiness.ChecklistId, CancellationToken.None);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task ValidationAndMarkLive_ReturnConflictForBusinessRuleFailures()
    {
        var readiness = new FakeOtaGoLiveReadinessService { ReturnConflict = true };
        var controller = new OtaGoLiveController(readiness, new FakeOtaCertificationScenarioService());

        var validation = await controller.RunValidation(readiness.ChecklistId, new OtaReadinessActionRequest(), CancellationToken.None);
        var markLive = await controller.MarkLive(readiness.ChecklistId, new OtaReadinessActionRequest(), CancellationToken.None);

        Assert.IsType<ConflictObjectResult>(validation);
        Assert.IsType<ConflictObjectResult>(markLive);
    }

    [Fact]
    public async Task TransitionRoutes_ReturnOk()
    {
        var readiness = new FakeOtaGoLiveReadinessService();
        var controller = new OtaGoLiveController(readiness, new FakeOtaCertificationScenarioService());

        var approve = await controller.Approve(readiness.ChecklistId, new OtaReadinessActionRequest(), CancellationToken.None);
        var markLive = await controller.MarkLive(readiness.ChecklistId, new OtaReadinessActionRequest(), CancellationToken.None);
        var suspend = await controller.Suspend(readiness.ChecklistId, new OtaReadinessActionRequest(), CancellationToken.None);
        var disable = await controller.Disable(readiness.ChecklistId, new OtaReadinessActionRequest(), CancellationToken.None);

        Assert.IsType<OkObjectResult>(approve);
        Assert.IsType<OkObjectResult>(markLive);
        Assert.IsType<OkObjectResult>(suspend);
        Assert.IsType<OkObjectResult>(disable);
    }

    [Theory]
    [InlineData(nameof(OtaGoLiveController.Checklists), ProductionPermissions.OtaGoLiveView)]
    [InlineData(nameof(OtaGoLiveController.RunValidation), ProductionPermissions.OtaGoLiveValidate)]
    [InlineData(nameof(OtaGoLiveController.Approve), ProductionPermissions.OtaGoLiveApprove)]
    [InlineData(nameof(OtaGoLiveController.MarkLive), ProductionPermissions.OtaGoLiveMarkLive)]
    [InlineData(nameof(OtaGoLiveController.Suspend), ProductionPermissions.OtaGoLiveSuspend)]
    [InlineData(nameof(OtaGoLiveController.Disable), ProductionPermissions.OtaGoLiveSuspend)]
    public void GoLiveRoutes_DeclareRequiredPermission(string methodName, string permission)
    {
        var method = typeof(OtaGoLiveController).GetMethods().Single(item => item.Name == methodName);
        var attribute = method.GetCustomAttributes(typeof(RequirePermissionAttribute), inherit: false).Cast<RequirePermissionAttribute>().Single();

        Assert.Contains(permission, attribute.Policy, StringComparison.OrdinalIgnoreCase);
    }
}
