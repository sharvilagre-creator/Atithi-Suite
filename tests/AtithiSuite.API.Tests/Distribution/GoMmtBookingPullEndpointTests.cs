using AtithiSuite.API.Controllers;
using AtithiSuite.Application.DTOs.Distribution;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace AtithiSuite.API.Tests.Distribution;

public sealed class GoMmtBookingPullEndpointTests
{
    [Fact]
    public async Task PullGoMmtBookings_ReturnsAcceptedWithImportSummary()
    {
        var controller = new OtaConnectionsController(new FakeOtaConnectionService(), null, null, new FakeGoMmtIntegrationService());

        var result = await controller.PullGoMmtBookings(Guid.NewGuid(), Request(), CancellationToken.None);

        var accepted = Assert.IsType<AcceptedResult>(result);
        var body = Assert.IsType<OtaApiResponse<GoMmtBookingPullResponse>>(accepted.Value);
        Assert.Equal("Pulled", body.Data!.Status);
        Assert.Equal(1, body.Data.ProcessedCount);
        Assert.Single(body.Data.ImportIds);
    }

    [Fact]
    public async Task PullGoMmtBookings_ReturnsBadRequestWhenNotSupportedOrInvalid()
    {
        var controller = new OtaConnectionsController(new FakeOtaConnectionService(), null, null, new FakeGoMmtIntegrationService { BookingPullSucceeds = false });

        var result = await controller.PullGoMmtBookings(Guid.NewGuid(), Request(), CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(result);
    }

    private static GoMmtBookingPullRequest Request() => new()
    {
        FromUtc = DateTime.UtcNow.AddHours(-1),
        ToUtc = DateTime.UtcNow,
        Brand = "MAKEMYTRIP"
    };
}
