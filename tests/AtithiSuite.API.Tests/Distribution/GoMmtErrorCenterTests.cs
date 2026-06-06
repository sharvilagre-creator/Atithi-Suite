using AtithiSuite.API.Controllers;
using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace AtithiSuite.API.Tests.Distribution;

public sealed class GoMmtErrorCenterTests
{
    [Fact]
    public async Task Errors_ReturnsGoMmtCancellationAndModificationCodes()
    {
        var service = new GoMmtErrorCenterServiceStub();
        var controller = new OtaErrorCenterController(service, new FakeOtaReconciliationService());

        var result = await controller.Errors(new OtaListQueryDto { Search = "GO_MMT", Status = "Warning" }, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var payload = Assert.IsType<OtaPagedResult<OtaErrorLogDto>>(ok.Value);
        Assert.Equal("GO_MMT", service.LastQuery?.Search);
        Assert.Contains(payload.Items, item => item.ErrorCode == "GO_MMT_CANCELLATION_BOOKING_NOT_FOUND" && item.SuggestedRetryAction == "OpenCancellationReview");
        Assert.Contains(payload.Items, item => item.ErrorCode == "GO_MMT_MODIFICATION_NEEDS_REVIEW" && item.RelatedActionLabel == "Open Go-MMT modification");
    }

    [Fact]
    public async Task ErrorDetail_ReturnsGoMmtRelatedEntityLink()
    {
        var id = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
        var controller = new OtaErrorCenterController(new GoMmtErrorCenterServiceStub(), new FakeOtaReconciliationService());

        var result = await controller.Error(id, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var payload = Assert.IsType<OtaErrorLogDto>(ok.Value);
        Assert.Equal("GO_MMT_CANCELLATION_BOOKING_NOT_FOUND", payload.ErrorCode);
        Assert.Equal("/distribution/ota-imports?importId=dddddddd-dddd-dddd-dddd-dddddddddddd", payload.RelatedLink);
    }

    [Fact]
    public async Task Resolve_RecordsGoMmtRetryAction()
    {
        var id = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
        var service = new GoMmtErrorCenterServiceStub();
        var controller = new OtaErrorCenterController(service, new FakeOtaReconciliationService());

        var result = await controller.Resolve(id, new OtaErrorResolutionRequest { ResolutionAction = "OpenModificationReview", Note = "reviewed" }, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var payload = Assert.IsType<OtaApiResponse<OtaErrorLogDto>>(ok.Value);
        Assert.True(payload.Success);
        Assert.Equal("OpenModificationReview", service.LastResolutionAction);
    }

    [Theory]
    [InlineData("MarkResolved")]
    [InlineData("Ignore")]
    [InlineData("RetryInvoiceUpload")]
    public async Task Resolve_RecordsGoMmtResolutionActions(string action)
    {
        var service = new GoMmtErrorCenterServiceStub();
        var controller = new OtaErrorCenterController(service, new FakeOtaReconciliationService());

        var result = await controller.Resolve(Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"), new OtaErrorResolutionRequest { ResolutionAction = action, Note = "safe note" }, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.True(Assert.IsType<OtaApiResponse<OtaErrorLogDto>>(ok.Value).Data!.IsResolved);
        Assert.Equal(action, service.LastResolutionAction);
    }

    [Fact]
    public async Task Errors_ReturnSafePayloadSummaryWithoutRawPaymentData()
    {
        var controller = new OtaErrorCenterController(new GoMmtErrorCenterServiceStub(), new FakeOtaReconciliationService());

        var result = await controller.Errors(new OtaListQueryDto { Search = "GO_MMT" }, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var payload = Assert.IsType<OtaPagedResult<OtaErrorLogDto>>(ok.Value);
        Assert.All(payload.Items, item =>
        {
            Assert.DoesNotContain("4111111111111111", item.ErrorMessage, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("cvv", item.ErrorMessage, StringComparison.OrdinalIgnoreCase);
            Assert.NotNull(item.RelatedActionLabel);
        });
    }

    private sealed class GoMmtErrorCenterServiceStub : IOtaErrorCenterService
    {
        public OtaListQueryDto? LastQuery { get; private set; }
        public string? LastResolutionAction { get; private set; }

        public Task<OtaDashboardSummaryDto> GetDashboardAsync(Guid? hotelId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new OtaDashboardSummaryDto { OpenErrorCount = 2 });

        public Task<OtaPagedResult<OtaErrorLogDto>> ListErrorsAsync(OtaListQueryDto query, CancellationToken cancellationToken = default)
        {
            LastQuery = query;
            return Task.FromResult(new OtaPagedResult<OtaErrorLogDto>
            {
                Items = [CancellationError(), ModificationError()],
                TotalCount = 2,
                Page = 1,
                PageSize = 25
            });
        }

        public Task<OtaErrorLogDto?> GetErrorAsync(Guid errorId, CancellationToken cancellationToken = default) =>
            Task.FromResult<OtaErrorLogDto?>(CancellationError(errorId));

        public Task<OtaApiResponse<OtaErrorLogDto>> ResolveErrorAsync(Guid errorId, OtaErrorResolutionRequest request, Guid actorId, CancellationToken cancellationToken = default)
        {
            LastResolutionAction = request.ResolutionAction;
            return Task.FromResult(new OtaApiResponse<OtaErrorLogDto>
            {
                Success = true,
                Message = "Go-MMT error resolved.",
                Data = ModificationError(errorId, resolved: true)
            });
        }

        public Task<OtaPagedResult<OtaModificationReportRowDto>> ListModificationReportAsync(OtaModificationReportQueryDto query, CancellationToken cancellationToken = default) =>
            Task.FromResult(new OtaPagedResult<OtaModificationReportRowDto>
            {
                Items = [new() { OtaModificationReviewId = Guid.NewGuid(), OtaChannelName = "MakeMyTrip / Goibibo", ChannelCode = "GO_MMT", ReviewStatus = "NeedsReview", CreatedOnUtc = DateTime.UtcNow }],
                TotalCount = 1,
                Page = 1,
                PageSize = 25
            });

        private static OtaErrorLogDto CancellationError(Guid? id = null) => new()
        {
            OtaErrorLogId = id ?? Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
            OtaChannelId = 4,
            ChannelCode = "GO_MMT",
            ErrorSource = "Cancellation",
            Severity = "Warning",
            ErrorCode = "GO_MMT_CANCELLATION_BOOKING_NOT_FOUND",
            ErrorMessage = "Go-MMT cancellation could not be matched.",
            ErrorCategory = "GoMmtCancellation",
            RelatedEntityType = "OtaReservationImport",
            RelatedEntityId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd"),
            RelatedLink = "/distribution/ota-imports?importId=dddddddd-dddd-dddd-dddd-dddddddddddd",
            RelatedActionLabel = "Open Go-MMT cancellation review",
            SuggestedRetryAction = "OpenCancellationReview",
            CreatedOnUtc = DateTime.UtcNow
        };

        private static OtaErrorLogDto ModificationError(Guid? id = null, bool resolved = false) => new()
        {
            OtaErrorLogId = id ?? Guid.NewGuid(),
            OtaChannelId = 4,
            ChannelCode = "GO_MMT",
            ErrorSource = "Modification",
            Severity = "Warning",
            ErrorCode = "GO_MMT_MODIFICATION_NEEDS_REVIEW",
            ErrorMessage = "Go-MMT modification requires operations review.",
            ErrorCategory = "GoMmtModification",
            RelatedEntityType = "OtaModification",
            RelatedEntityId = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee"),
            RelatedLink = "/distribution/ota-modifications/eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee",
            RelatedActionLabel = "Open Go-MMT modification",
            SuggestedRetryAction = "OpenModificationReview",
            IsResolved = resolved,
            CreatedOnUtc = DateTime.UtcNow
        };
    }
}
