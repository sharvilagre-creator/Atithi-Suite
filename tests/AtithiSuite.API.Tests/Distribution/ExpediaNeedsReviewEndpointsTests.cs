using AtithiSuite.API.Controllers;
using AtithiSuite.Application.DTOs.Distribution;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace AtithiSuite.API.Tests.Distribution;

public sealed class ExpediaNeedsReviewEndpointsTests
{
    [Fact]
    public async Task NeedsReview_ReturnsExpediaReviewItems()
    {
        var controller = new OtaReservationImportsController(new FakeOtaReservationImportService(), new FakeOtaNeedsReviewService());

        var result = await controller.NeedsReview(new OtaListQueryDto { Status = "Open", Search = "EXPEDIA" }, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var page = Assert.IsType<OtaPagedResult<OtaNeedsReviewItemDto>>(ok.Value);
        var item = Assert.Single(page.Items);
        Assert.Equal("Open", item.ReviewStatus);
        Assert.Contains("ARI", item.AriQueueMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("Retry")]
    [InlineData("LinkBooking")]
    [InlineData("Ignore")]
    [InlineData("MarkResolved")]
    public async Task ResolveNeedsReview_PassesExpediaResolutionActionAndAuditNote(string action)
    {
        var service = new FakeOtaNeedsReviewService();
        var controller = new OtaReservationImportsController(new FakeOtaReservationImportService(), service);

        var result = await controller.ResolveNeedsReview(Guid.NewGuid(), new OtaNeedsReviewResolutionRequest
        {
            ResolutionAction = action,
            BookingId = Guid.NewGuid(),
            Note = "Expedia operator decision"
        }, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var response = Assert.IsType<OtaApiResponse<OtaNeedsReviewItemDto>>(ok.Value);
        Assert.True(response.Success);
        Assert.Equal(action, service.LastResolutionAction);
        Assert.Equal("Expedia operator decision", service.LastResolutionNote);
    }
}
