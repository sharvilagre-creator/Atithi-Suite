using AtithiSuite.API.Auth;
using AtithiSuite.API.Controllers;
using AtithiSuite.Application.DTOs.Distribution;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace AtithiSuite.API.Tests.Distribution;

public sealed class GoMmtSyncEndpointsTests
{
    [Fact]
    public async Task QueueGoMmtAri_ReturnsAcceptedWhenServiceQueues()
    {
        var controller = new OtaSyncController(new FakeOtaAriSyncService(), new FakeGoMmtIntegrationService());

        var result = await controller.QueueGoMmtAri(Guid.NewGuid(), Request(), CancellationToken.None);

        var accepted = Assert.IsType<AcceptedResult>(result);
        var body = Assert.IsType<OtaApiResponse<GoMmtAriSyncResponse>>(accepted.Value);
        Assert.Equal(1, body.Data!.QueuedCount);
    }

    [Fact]
    public async Task QueueGoMmtAri_ReturnsBadRequestForMissingMappingOrApproval()
    {
        var controller = new OtaSyncController(new FakeOtaAriSyncService(), new FakeGoMmtIntegrationService { AriSyncSucceeds = false });

        var result = await controller.QueueGoMmtAri(Guid.NewGuid(), Request(), CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public void QueueGoMmtAri_DeclaresGoMmtPermission()
    {
        var method = typeof(OtaSyncController).GetMethods().Single(item => item.Name == nameof(OtaSyncController.QueueGoMmtAri));

        var attribute = method.GetCustomAttributes(typeof(RequirePermissionAttribute), inherit: false)
            .Cast<RequirePermissionAttribute>()
            .Single();

        Assert.Equal(PermissionPolicyProvider.PolicyPrefix + ProductionPermissions.GoMmtConnectionManage, attribute.Policy);
    }

    private static GoMmtAriSyncRequest Request() => new()
    {
        FromDate = DateOnly.FromDateTime(DateTime.Today),
        ToDate = DateOnly.FromDateTime(DateTime.Today.AddDays(1)),
        SyncTypes = ["Availability", "Rate", "Restriction"]
    };
}
