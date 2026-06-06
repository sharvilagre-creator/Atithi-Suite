using AtithiSuite.API.Controllers;
using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace AtithiSuite.API.Tests.Distribution;

public sealed class GoMmtModificationEndpointsTests
{
    private static readonly Guid ReviewId = Guid.Parse("44444444-4444-4444-4444-444444444444");

    [Fact]
    public async Task List_ReturnsGoMmtModificationReviewFields()
    {
        var service = new GoMmtModificationReviewServiceStub();
        var controller = new OtaModificationsController(service);

        var result = await controller.List(new OtaModificationQueryDto { Search = "GO_MMT", RiskLevel = "High" }, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var payload = Assert.IsType<OtaPagedResult<OtaModificationReviewSummaryDto>>(ok.Value);
        var item = Assert.Single(payload.Items);
        Assert.Equal("GO_MMT", service.LastQuery?.Search);
        Assert.Equal("MakeMyTrip / Goibibo", item.OtaChannelName);
        Assert.Equal("Paid", item.GoMmtPaymentStatus);
        Assert.Equal("Pending", item.GoMmtInvoiceStatus);
        Assert.True(item.IsMyBizBooking);
    }

    [Fact]
    public async Task Detail_ReturnsGoMmtComparisonAndAuditHistory()
    {
        var controller = new OtaModificationsController(new GoMmtModificationReviewServiceStub());

        var result = await controller.Detail(ReviewId, includeRawPayload: false, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var payload = Assert.IsType<OtaModificationReviewDetailDto>(ok.Value);
        Assert.Equal("GO_MMT", payload.Changes[0].ChangeGroup);
        Assert.Contains(payload.Changes, change => change.FieldName == "GoMmtPaymentStatus");
        Assert.Contains(payload.StatusHistory, item => item.NewStatus == "NeedsReview");
        Assert.Null(payload.RawPayloadJson);
    }

    [Fact]
    public async Task ApplyIgnoreAndRetryReturnGoMmtOperationalStatuses()
    {
        var service = new GoMmtModificationReviewServiceStub();
        var controller = new OtaModificationsController(service);

        var apply = await controller.Apply(ReviewId, new OtaModificationApplyRequest { Remarks = "approved" }, CancellationToken.None);
        var ignore = await controller.Ignore(ReviewId, new OtaModificationDecisionRequest { Remarks = "duplicate in PMS" }, CancellationToken.None);
        var retry = await controller.Retry(ReviewId, CancellationToken.None);

        var applyOk = Assert.IsType<OkObjectResult>(apply);
        Assert.Equal("Applied", Assert.IsType<OtaApiResponse<OtaModificationApplyResultDto>>(applyOk.Value).Data!.ReviewStatus);
        var ignoreOk = Assert.IsType<OkObjectResult>(ignore);
        Assert.Equal("Ignored", Assert.IsType<OtaApiResponse<OtaModificationReviewDetailDto>>(ignoreOk.Value).Data!.ReviewStatus);
        Assert.IsType<AcceptedResult>(retry);
        Assert.Equal("duplicate in PMS", service.LastIgnoreRemarks);
    }

    [Fact]
    public async Task FailedApplyReturnsConflictForGoMmtReview()
    {
        var service = new GoMmtModificationReviewServiceStub { ApplySucceeds = false };
        var controller = new OtaModificationsController(service);

        var result = await controller.Apply(ReviewId, new OtaModificationApplyRequest { RowVersion = "stale" }, CancellationToken.None);

        Assert.IsType<ConflictObjectResult>(result);
    }

    private sealed class GoMmtModificationReviewServiceStub : IOtaModificationReviewService
    {
        public OtaModificationQueryDto? LastQuery { get; private set; }
        public string? LastIgnoreRemarks { get; private set; }
        public bool ApplySucceeds { get; set; } = true;

        public Task<OtaPagedResult<OtaModificationReviewSummaryDto>> ListAsync(OtaModificationQueryDto query, CancellationToken cancellationToken = default)
        {
            LastQuery = query;
            return Task.FromResult(new OtaPagedResult<OtaModificationReviewSummaryDto>
            {
                Items = [Summary("NeedsReview")],
                TotalCount = 1,
                Page = 1,
                PageSize = 25
            });
        }

        public Task<OtaModificationReviewDetailDto?> GetAsync(Guid reviewId, bool includeRawPayload = false, CancellationToken cancellationToken = default) =>
            Task.FromResult<OtaModificationReviewDetailDto?>(Detail(reviewId, "NeedsReview", includeRawPayload));

        public Task<OtaApiResponse<OtaModificationValidationResultDto>> ValidateAsync(Guid reviewId, Guid actorId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new OtaApiResponse<OtaModificationValidationResultDto>
            {
                Success = true,
                Message = "Validated",
                Data = new OtaModificationValidationResultDto { ReviewId = reviewId, ValidationStatus = "Valid" }
            });

        public Task<OtaApiResponse<OtaModificationReviewDetailDto>> ApproveAsync(Guid reviewId, OtaModificationDecisionRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
            Task.FromResult(Response(reviewId, "Approved"));

        public Task<OtaApiResponse<OtaModificationApplyResultDto>> ApplyAsync(Guid reviewId, OtaModificationApplyRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new OtaApiResponse<OtaModificationApplyResultDto>
            {
                Success = ApplySucceeds,
                Message = ApplySucceeds ? "Applied" : "Row version conflict",
                Data = new OtaModificationApplyResultDto
                {
                    ReviewId = reviewId,
                    ReviewStatus = ApplySucceeds ? "Applied" : "OTA_MODIFICATION_ROWVERSION_CONFLICT",
                    AriQueued = ApplySucceeds,
                    AriQueueIds = ApplySucceeds ? [Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb")] : []
                }
            });

        public Task<OtaApiResponse<OtaModificationReviewDetailDto>> RejectAsync(Guid reviewId, OtaModificationDecisionRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
            Task.FromResult(Response(reviewId, "Rejected"));

        public Task<OtaApiResponse<OtaModificationReviewDetailDto>> IgnoreAsync(Guid reviewId, OtaModificationDecisionRequest request, Guid actorId, CancellationToken cancellationToken = default)
        {
            LastIgnoreRemarks = request.Remarks;
            return Task.FromResult(Response(reviewId, "Ignored"));
        }

        public Task<OtaApiResponse<OtaModificationReviewDetailDto>> RetryAsync(Guid reviewId, Guid actorId, CancellationToken cancellationToken = default) =>
            Task.FromResult(Response(reviewId, "NeedsReview", "Retry queued"));

        private static OtaApiResponse<OtaModificationReviewDetailDto> Response(Guid reviewId, string status, string message = "Saved") => new()
        {
            Success = true,
            Message = message,
            Data = Detail(reviewId, status, includeRawPayload: false)
        };

        private static OtaModificationReviewSummaryDto Summary(string status) => new()
        {
            OtaModificationReviewId = ReviewId,
            OtaReservationImportId = Guid.NewGuid(),
            OtaConnectionId = Guid.NewGuid(),
            HotelId = Guid.NewGuid(),
            OtaChannelId = 4,
            OtaChannelName = "MakeMyTrip / Goibibo",
            ExternalReservationId = "MMT-MOD-API",
            GuestName = "Ada Lovelace",
            ModificationType = "Mixed",
            RiskLevel = "High",
            ReviewStatus = status,
            GoMmtPaymentStatus = "Paid",
            GoMmtInvoiceStatus = "Pending",
            IsMyBizBooking = true,
            IsMyPartnerBooking = false,
            CreatedOnUtc = DateTime.UtcNow
        };

        private static OtaModificationReviewDetailDto Detail(Guid reviewId, string status, bool includeRawPayload)
        {
            var summary = Summary(status);
            return new OtaModificationReviewDetailDto
            {
                OtaModificationReviewId = reviewId,
                OtaReservationImportId = summary.OtaReservationImportId,
                OtaConnectionId = summary.OtaConnectionId,
                HotelId = summary.HotelId,
                OtaChannelId = summary.OtaChannelId,
                OtaChannelName = summary.OtaChannelName,
                ExternalReservationId = summary.ExternalReservationId,
                GuestName = summary.GuestName,
                ModificationType = summary.ModificationType,
                RiskLevel = summary.RiskLevel,
                ReviewStatus = summary.ReviewStatus,
                GoMmtPaymentStatus = summary.GoMmtPaymentStatus,
                GoMmtInvoiceStatus = summary.GoMmtInvoiceStatus,
                IsMyBizBooking = summary.IsMyBizBooking,
                RequiresApproval = true,
                CurrentBookingSnapshot = Snapshot("Pending"),
                OtaModifiedSnapshot = Snapshot("Paid"),
                Changes =
                [
                    new() { ChangeGroup = "GO_MMT", FieldName = "GoMmtPaymentStatus", OldValue = "Pending", NewValue = "Paid", ChangeSeverity = "High" },
                    new() { ChangeGroup = "GST", FieldName = "GoMmtInvoiceStatus", OldValue = "NotRequired", NewValue = "Pending", ChangeSeverity = "High" }
                ],
                StatusHistory =
                [
                    new() { NewStatus = "NeedsReview", Reason = "Go-MMT modification compared and validated.", ChangedOnUtc = DateTime.UtcNow }
                ],
                RawPayloadJson = includeRawPayload ? """{"bookingId":"MMT-MOD-API"}""" : null,
                CreatedOnUtc = DateTime.UtcNow
            };
        }

        private static OtaModificationBookingSnapshotDto Snapshot(string paymentStatus) => new()
        {
            CheckInDate = new DateOnly(2026, 6, 10),
            CheckoutDate = new DateOnly(2026, 6, 12),
            ExternalRoomTypeCode = "DLX",
            ExternalRatePlanCode = "BAR",
            ExternalPackageCode = "DLX-BAR-BF",
            GuestName = "Ada Lovelace",
            TotalAmount = 7200,
            CurrencyCode = "INR",
            GoMmtPaymentStatus = paymentStatus,
            GoMmtInvoiceStatus = "Pending",
            IsMyBizBooking = true
        };
    }
}
