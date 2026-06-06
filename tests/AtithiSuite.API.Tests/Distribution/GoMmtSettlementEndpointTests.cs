using AtithiSuite.API.Auth;
using AtithiSuite.API.Controllers;
using AtithiSuite.Application.DTOs.Distribution;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace AtithiSuite.API.Tests.Distribution;

public sealed class GoMmtSettlementEndpointTests
{
    [Fact]
    public async Task Settlements_ReturnsSearchPage()
    {
        var controller = new GoMmtOtaController(new FakeGoMmtIntegrationService());

        var result = await controller.Settlements(new OtaListQueryDto { Status = "Pending", Search = "MMT" }, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var page = Assert.IsType<GoMmtSettlementPage>(ok.Value);
        var item = Assert.Single(page.Items);
        Assert.Equal("MAKEMYTRIP", item.BrandCode);
        Assert.Equal("Pending", item.SettlementStatus);
    }

    [Fact]
    public async Task ReconcileSettlement_ReturnsUpdatedRecord()
    {
        var controller = new GoMmtOtaController(new FakeGoMmtIntegrationService());

        var result = await controller.ReconcileSettlement(Guid.NewGuid(), new GoMmtSettlementReconcileRequest { Action = "MarkReconciled" }, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var body = Assert.IsType<OtaApiResponse<GoMmtSettlementRecordDto>>(ok.Value);
        Assert.Equal("Reconciled", body.Data!.SettlementStatus);
    }

    [Fact]
    public async Task ReconcileSettlement_ReturnsBadRequestWhenServiceRejects()
    {
        var controller = new GoMmtOtaController(new FakeGoMmtIntegrationService { SettlementActionSucceeds = false });

        var result = await controller.ReconcileSettlement(Guid.NewGuid(), new GoMmtSettlementReconcileRequest { Action = "Dispute" }, CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Theory]
    [InlineData(nameof(GoMmtOtaController.Health), ProductionPermissions.GoMmtHealthView)]
    [InlineData(nameof(GoMmtOtaController.Settlements), ProductionPermissions.GoMmtSettlementManage)]
    [InlineData(nameof(GoMmtOtaController.ReconcileSettlement), ProductionPermissions.GoMmtSettlementManage)]
    public void GoMmtOperationsEndpoints_DeclareExpectedSettlementPermissions(string actionName, string permission)
    {
        var method = typeof(GoMmtOtaController).GetMethods().Single(item => item.Name == actionName);

        var attribute = method.GetCustomAttributes(typeof(RequirePermissionAttribute), inherit: false)
            .Cast<RequirePermissionAttribute>()
            .Single();

        Assert.Equal(PermissionPolicyProvider.PolicyPrefix + permission, attribute.Policy);
    }
}
