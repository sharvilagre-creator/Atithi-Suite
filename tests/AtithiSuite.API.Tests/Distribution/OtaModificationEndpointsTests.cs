using AtithiSuite.API.Controllers;
using AtithiSuite.Application.DTOs.Distribution;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Xunit;

namespace AtithiSuite.API.Tests.Distribution;

public sealed class OtaModificationEndpointsTests
{
    [Fact]
    public async Task List_ReturnsPagedModificationReviews()
    {
        var controller = new OtaModificationsController(new FakeOtaModificationReviewService());

        var result = await controller.List(new OtaModificationQueryDto(), CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var payload = Assert.IsType<OtaPagedResult<OtaModificationReviewSummaryDto>>(ok.Value);
        Assert.Single(payload.Items);
    }

    [Fact]
    public async Task Detail_ReturnsModificationComparisonPayload()
    {
        var controller = new OtaModificationsController(new FakeOtaModificationReviewService());

        var result = await controller.Detail(Guid.Parse("33333333-3333-3333-3333-333333333333"), includeRawPayload: false, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var payload = Assert.IsType<OtaModificationReviewDetailDto>(ok.Value);
        Assert.Equal("NeedsReview", payload.ReviewStatus);
    }

    [Fact]
    public async Task Detail_HidesRawPayloadWithoutRawPayloadPermission()
    {
        var controller = new OtaModificationsController(new FakeOtaModificationReviewService())
        {
            ControllerContext = new ControllerContext { HttpContext = StaffContext() }
        };

        var result = await controller.Detail(Guid.Parse("33333333-3333-3333-3333-333333333333"), includeRawPayload: true, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var payload = Assert.IsType<OtaModificationReviewDetailDto>(ok.Value);
        Assert.Null(payload.RawPayloadJson);
    }

    [Fact]
    public async Task Detail_ReturnsRawPayloadForAdmin()
    {
        var controller = new OtaModificationsController(new FakeOtaModificationReviewService())
        {
            ControllerContext = new ControllerContext { HttpContext = AdminContext() }
        };

        var result = await controller.Detail(Guid.Parse("33333333-3333-3333-3333-333333333333"), includeRawPayload: true, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var payload = Assert.IsType<OtaModificationReviewDetailDto>(ok.Value);
        Assert.Equal("{}", payload.RawPayloadJson);
    }

    [Fact]
    public async Task Apply_ReturnsAriQueueStatusAndQueueIds()
    {
        var reviewId = Guid.Parse("33333333-3333-3333-3333-333333333333");
        var controller = new OtaModificationsController(new FakeOtaModificationReviewService());

        var result = await controller.Apply(reviewId, new OtaModificationApplyRequest { RowVersion = "rv" }, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var payload = Assert.IsType<OtaApiResponse<OtaModificationApplyResultDto>>(ok.Value);
        Assert.True(payload.Data!.AriQueued);
        Assert.Contains(Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"), payload.Data.AriQueueIds);
    }

    [Fact]
    public async Task Commands_ReturnExpectedStatusCodesForSuccessAndConflict()
    {
        var reviewId = Guid.Parse("33333333-3333-3333-3333-333333333333");
        var service = new FakeOtaModificationReviewService();
        var controller = new OtaModificationsController(service);

        Assert.IsType<OkObjectResult>(await controller.Validate(reviewId, CancellationToken.None));
        Assert.IsType<OkObjectResult>(await controller.Approve(reviewId, new OtaModificationDecisionRequest(), CancellationToken.None));
        Assert.IsType<OkObjectResult>(await controller.Reject(reviewId, new OtaModificationDecisionRequest(), CancellationToken.None));
        Assert.IsType<AcceptedResult>(await controller.Retry(reviewId, CancellationToken.None));

        service.ApplyResponse = new OtaApiResponse<OtaModificationApplyResultDto> { Success = false, Message = "Stale", Data = new OtaModificationApplyResultDto { ReviewStatus = "OTA_MODIFICATION_ROWVERSION_CONFLICT" } };
        Assert.IsType<ConflictObjectResult>(await controller.Apply(reviewId, new OtaModificationApplyRequest { RowVersion = "stale" }, CancellationToken.None));
    }

    private static DefaultHttpContext StaffContext() => Context(new ClaimsIdentity([new Claim(ClaimTypes.Role, "Staff")], "Test"));

    private static DefaultHttpContext AdminContext() => Context(new ClaimsIdentity([new Claim(ClaimTypes.Role, "Admin")], "Test"));

    private static DefaultHttpContext Context(ClaimsIdentity identity) => new()
    {
        User = new ClaimsPrincipal(identity)
    };
}
