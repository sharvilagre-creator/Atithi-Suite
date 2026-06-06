using AtithiSuite.API.Controllers;
using AtithiSuite.Application.DTOs.Distribution;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace AtithiSuite.API.Tests.Distribution;

public sealed class OtaMonitoringEndpointsTests
{
    [Fact]
    public async Task HealthDashboardAndAlertRoutes_ReturnData()
    {
        var health = new FakeOtaConnectionHealthService();
        var alerts = new FakeOtaOperationalAlertService();
        var controller = new OtaMonitoringController(health, alerts);

        var healthList = await controller.Health(new OtaListQueryDto(), CancellationToken.None);
        var healthDetail = await controller.HealthDetail(health.ConnectionId, CancellationToken.None);
        var capture = await controller.CaptureHealth(health.ConnectionId, CancellationToken.None);
        var dashboard = await controller.Dashboard(null, CancellationToken.None);
        var alertList = await controller.Alerts(new OtaListQueryDto(), CancellationToken.None);
        var ack = await controller.AcknowledgeAlert(alerts.AlertId, new OtaReadinessActionRequest(), CancellationToken.None);
        var resolve = await controller.ResolveAlert(alerts.AlertId, new OtaReadinessActionRequest(), CancellationToken.None);
        var ignore = await controller.IgnoreAlert(alerts.AlertId, new OtaReadinessActionRequest(), CancellationToken.None);
        var escalate = await controller.EscalateAlert(alerts.AlertId, new OtaReadinessActionRequest(), CancellationToken.None);

        Assert.IsType<OkObjectResult>(healthList);
        Assert.IsType<OkObjectResult>(healthDetail);
        Assert.IsType<OkObjectResult>(capture);
        Assert.IsType<OkObjectResult>(dashboard);
        Assert.IsType<OkObjectResult>(alertList);
        Assert.IsType<OkObjectResult>(ack);
        Assert.IsType<OkObjectResult>(resolve);
        Assert.IsType<OkObjectResult>(ignore);
        Assert.IsType<OkObjectResult>(escalate);
    }

    [Fact]
    public async Task AlertMutation_ReturnsNotFoundWhenAlertMissing()
    {
        var alerts = new FakeOtaOperationalAlertService { ReturnMissing = true };
        var controller = new OtaMonitoringController(new FakeOtaConnectionHealthService(), alerts);

        var result = await controller.ResolveAlert(alerts.AlertId, new OtaReadinessActionRequest(), CancellationToken.None);

        Assert.IsType<NotFoundObjectResult>(result);
    }
}
