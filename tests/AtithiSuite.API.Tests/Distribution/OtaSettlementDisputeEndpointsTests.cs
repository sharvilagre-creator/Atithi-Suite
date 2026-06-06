using AtithiSuite.API.Auth;
using AtithiSuite.API.Controllers;
using AtithiSuite.Application.DTOs.Distribution;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace AtithiSuite.API.Tests.Distribution;

public sealed class OtaSettlementDisputeEndpointsTests
{
    [Fact]
    public async Task DisputeEndpoints_ReturnExpectedResults()
    {
        var service = new FakeOtaSettlementFinanceService();
        var controller = new OtaSettlementController(service);

        Assert.IsType<OkObjectResult>(await controller.AcceptDifference(service.LineId, new OtaSettlementAcceptDifferenceRequest { AcceptedDifferenceAmount = 25m, Reason = "ok" }, CancellationToken.None));
        Assert.IsType<OkObjectResult>(await controller.Disputes(new OtaSettlementDisputeQueryDto(), CancellationToken.None));
        Assert.IsType<OkObjectResult>(await controller.CreateDispute(new OtaSettlementDisputeRequest { LineId = service.LineId, DisputeAmount = 25m, DisputeType = "AmountMismatch", Reason = "open" }, CancellationToken.None));
        Assert.IsType<OkObjectResult>(await controller.UpdateDispute(service.DisputeId, new OtaSettlementDisputeUpdateRequest { DisputeStatus = "Resolved", ResolutionNote = "done" }, CancellationToken.None));
    }

    [Fact]
    public async Task DisputeEndpoints_ReturnConflictWhenServiceRejects()
    {
        var service = new FakeOtaSettlementFinanceService { FailNext = true };
        var controller = new OtaSettlementController(service);

        var result = await controller.CreateDispute(new OtaSettlementDisputeRequest { LineId = service.LineId, DisputeAmount = 25m, DisputeType = "AmountMismatch", Reason = "open" }, CancellationToken.None);

        Assert.IsType<ConflictObjectResult>(result);
    }

    [Theory]
    [InlineData(nameof(OtaSettlementController.AcceptDifference), ProductionPermissions.OtaSettlementAcceptDifference)]
    [InlineData(nameof(OtaSettlementController.CreateDispute), ProductionPermissions.OtaSettlementCreateDispute)]
    [InlineData(nameof(OtaSettlementController.UpdateDispute), ProductionPermissions.OtaSettlementResolveDispute)]
    public void DisputeEndpoints_DeclareExpectedPermissions(string actionName, string permission)
    {
        var method = typeof(OtaSettlementController).GetMethods().Single(method => method.Name == actionName);
        var attribute = method.GetCustomAttributes(typeof(RequirePermissionAttribute), inherit: false)
            .Cast<RequirePermissionAttribute>()
            .Single();

        Assert.Equal(PermissionPolicyProvider.PolicyPrefix + permission, attribute.Policy);
    }
}
