using AtithiSuite.API.Controllers;
using AtithiSuite.Application.DTOs.Distribution;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace AtithiSuite.API.Tests.Distribution;

public sealed class OtaSyncEndpointsTests
{
    [Fact]
    public async Task QueueAri_ReturnsAcceptedQueueResponse()
    {
        var controller = new OtaSyncController(new FakeOtaAriSyncService());

        var result = await controller.QueueAri(Guid.NewGuid(), new OtaAriSyncRequest
        {
            SyncTypes = ["Availability"],
            FromDate = new DateOnly(2026, 6, 1),
            ToDate = new DateOnly(2026, 6, 7)
        }, CancellationToken.None);

        var accepted = Assert.IsType<AcceptedResult>(result);
        Assert.True(Assert.IsType<OtaApiResponse<OtaAriSyncQueuedDto>>(accepted.Value).Success);
    }

    [Fact]
    public async Task Retry_ReturnsAcceptedRetryResponse()
    {
        var controller = new OtaSyncController(new FakeOtaAriSyncService());

        var result = await controller.Retry(Guid.NewGuid(), CancellationToken.None);

        Assert.IsType<AcceptedResult>(result);
    }
}
