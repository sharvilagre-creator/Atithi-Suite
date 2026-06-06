using AtithiSuite.API.Controllers;
using AtithiSuite.Application.DTOs.Distribution;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace AtithiSuite.API.Tests.Distribution;

public sealed class OtaErrorCenterEndpointsTests
{
    [Fact]
    public async Task Dashboard_ReturnsHealthSummary()
    {
        var controller = new OtaErrorCenterController(new FakeOtaErrorCenterService(), new FakeOtaReconciliationService());

        var result = await controller.Dashboard(null, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.Equal(1, Assert.IsType<OtaDashboardSummaryDto>(ok.Value).ActiveConnections);
    }

    [Fact]
    public async Task CreateReconciliationRun_ReturnsAccepted()
    {
        var controller = new OtaErrorCenterController(new FakeOtaErrorCenterService(), new FakeOtaReconciliationService());

        var result = await controller.CreateReconciliationRun(new OtaReconciliationRunRequest
        {
            HotelId = Guid.NewGuid(),
            OtaConnectionId = Guid.NewGuid(),
            RunType = "BookingReference"
        }, CancellationToken.None);

        Assert.IsType<AcceptedResult>(result);
    }
}
