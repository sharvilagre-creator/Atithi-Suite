using System.Security.Claims;
using AtithiSuite.API.Auth;
using AtithiSuite.API.Controllers;
using AtithiSuite.Application.DTOs.Distribution;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace AtithiSuite.API.Tests.Distribution;

public sealed class OtaSettlementMatchingEndpointsTests
{
    [Fact]
    public async Task MatchingEndpoints_ReturnExpectedResults()
    {
        var service = new FakeOtaSettlementFinanceService();
        var controller = new OtaSettlementController(service);
        SetUser(controller, ProductionPermissions.OtaSettlementRawPayloadView);

        Assert.IsType<OkObjectResult>(await controller.Lines(new OtaSettlementLineQueryDto(), CancellationToken.None));
        Assert.IsType<OkObjectResult>(await controller.Line(service.LineId, includeRawPayload: true, CancellationToken.None));
        Assert.IsType<OkObjectResult>(await controller.AutoMatch(service.BatchId, new OtaSettlementActionRequest(), CancellationToken.None));
        Assert.IsType<OkObjectResult>(await controller.MatchLine(service.LineId, new OtaSettlementManualMatchRequest { BookingId = Guid.NewGuid(), Reason = "manual" }, CancellationToken.None));
        Assert.IsType<OkObjectResult>(await controller.UnmatchLine(service.LineId, new OtaSettlementUnmatchRequest { Reason = "undo" }, CancellationToken.None));
    }

    [Fact]
    public async Task Line_ReturnsNotFoundWhenServiceMisses()
    {
        var controller = new OtaSettlementController(new FakeOtaSettlementFinanceService { NotFound = true });

        var result = await controller.Line(Guid.NewGuid(), includeRawPayload: false, CancellationToken.None);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task Line_ForbidsRawPayloadWithoutRawPayloadPermission()
    {
        var controller = new OtaSettlementController(new FakeOtaSettlementFinanceService());
        SetUser(controller, ProductionPermissions.OtaSettlementBatchView);

        var result = await controller.Line(Guid.NewGuid(), includeRawPayload: true, CancellationToken.None);

        Assert.IsType<ForbidResult>(result);
    }

    [Theory]
    [InlineData(nameof(OtaSettlementController.AutoMatch), ProductionPermissions.OtaSettlementAutoMatch)]
    [InlineData(nameof(OtaSettlementController.MatchLine), ProductionPermissions.OtaSettlementManualMatch)]
    [InlineData(nameof(OtaSettlementController.UnmatchLine), ProductionPermissions.OtaSettlementManualMatch)]
    public void MatchingEndpoints_DeclareExpectedPermissions(string actionName, string permission)
    {
        var method = typeof(OtaSettlementController).GetMethods().Single(method => method.Name == actionName);
        var attribute = method.GetCustomAttributes(typeof(RequirePermissionAttribute), inherit: false)
            .Cast<RequirePermissionAttribute>()
            .Single();

        Assert.Equal(PermissionPolicyProvider.PolicyPrefix + permission, attribute.Policy);
    }

    private static void SetUser(OtaSettlementController controller, string permission)
    {
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(
                [
                    new Claim("permission", permission),
                    new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString())
                ], "Test"))
            }
        };
    }
}
