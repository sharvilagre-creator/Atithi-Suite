using AtithiSuite.API.Controllers;
using AtithiSuite.Application.DTOs.Distribution;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace AtithiSuite.API.Tests.Distribution;

public sealed class OtaNeedsReviewEndpointsTests
{
    [Fact]
    public async Task ResolveNeedsReview_ReturnsResolvedResponse()
    {
        var controller = new OtaReservationImportsController(new FakeOtaReservationImportService(), new FakeOtaNeedsReviewService());

        var result = await controller.ResolveNeedsReview(Guid.NewGuid(), new OtaNeedsReviewResolutionRequest { ResolutionAction = "MarkResolved" }, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var response = Assert.IsType<OtaApiResponse<OtaNeedsReviewItemDto>>(ok.Value);
        Assert.True(response.Success);
        Assert.Contains("ARI", response.Data!.AriQueueMessage);
    }
}
