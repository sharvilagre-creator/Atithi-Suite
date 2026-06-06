using System.Text.Json;
using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class OtaModificationApplyServiceTests
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task ApplyAsync_AppliesLowRiskGuestAndRequestChangesWithoutAriQueue()
    {
        var repository = new FakeOtaRepository();
        var review = AddReview(repository, canAutoApply: true, status: "Validated", impact: new OtaModificationImpactSummaryDto());
        repository.ModificationChanges.Add(new OtaModificationChangeRecord { OtaModificationReviewId = review.OtaModificationReviewId, ChangeGroup = "Request", FieldName = "SpecialRequest" });
        var service = new OtaModificationApplyService(repository, new OtaModificationAriImpactService());

        var result = await service.ApplyAsync(review.OtaModificationReviewId, new OtaModificationApplyRequest { Remarks = "safe" }, Guid.NewGuid());

        Assert.True(result.Success);
        Assert.Equal("AutoApplied", result.Data!.ReviewStatus);
        Assert.Single(repository.AppliedModificationCommands);
        Assert.Empty(repository.Queue);
        Assert.All(repository.ModificationChanges, change => Assert.Equal("Applied", change.ApplyStatus));
    }

    [Fact]
    public async Task ApplyAsync_QueuesOldAndNewAriRangesAfterBookingApply()
    {
        var repository = new FakeOtaRepository();
        var oldRoom = Guid.NewGuid();
        var newRoom = Guid.NewGuid();
        var review = AddReview(repository, canAutoApply: false, status: "Approved", impact: new OtaModificationImpactSummaryDto
        {
            AriImpact = true,
            OldRoomTypeId = oldRoom,
            NewRoomTypeId = newRoom,
            OldFromDate = new DateOnly(2026, 6, 1),
            OldToDate = new DateOnly(2026, 6, 3),
            NewFromDate = new DateOnly(2026, 6, 2),
            NewToDate = new DateOnly(2026, 6, 5)
        });
        var service = new OtaModificationApplyService(repository, new OtaModificationAriImpactService());

        var result = await service.ApplyAsync(review.OtaModificationReviewId, new OtaModificationApplyRequest { Remarks = "approved" }, Guid.NewGuid());

        Assert.True(result.Success);
        Assert.Equal("Applied", result.Data!.ReviewStatus);
        Assert.True(result.Data.AriQueued);
        Assert.Equal(2, result.Data.AriQueueIds.Count);
        Assert.Equal(2, repository.Queue.Count);
        Assert.All(repository.Queue, item => Assert.Equal("OtaModification", item.RelatedEntityType));
    }

    [Theory]
    [InlineData("Failed")]
    [InlineData("Rejected")]
    [InlineData("Duplicate")]
    [InlineData("Ignored")]
    [InlineData("NeedsReview")]
    public async Task ApplyAsync_DoesNotQueueAriForClosedOrUnapprovedStatuses(string status)
    {
        var repository = new FakeOtaRepository();
        var review = AddReview(repository, canAutoApply: false, status: status, impact: new OtaModificationImpactSummaryDto
        {
            AriImpact = true,
            OldFromDate = new DateOnly(2026, 6, 1),
            OldToDate = new DateOnly(2026, 6, 3)
        });
        var service = new OtaModificationApplyService(repository, new OtaModificationAriImpactService());

        var result = await service.ApplyAsync(review.OtaModificationReviewId, new OtaModificationApplyRequest(), Guid.NewGuid());

        Assert.False(result.Success);
        Assert.Empty(repository.Queue);
        Assert.Empty(repository.AppliedModificationCommands);
    }

    [Fact]
    public async Task ApplyAsync_RecordsFailureWhenBookingTransactionIsBlocked()
    {
        var repository = new FakeOtaRepository { ApplyModificationException = new InvalidOperationException("Booking status 'CheckedIn' does not allow OTA modification apply.") };
        var review = AddReview(repository, canAutoApply: false, status: "Approved", impact: new OtaModificationImpactSummaryDto());
        var service = new OtaModificationApplyService(repository, new OtaModificationAriImpactService());

        var result = await service.ApplyAsync(review.OtaModificationReviewId, new OtaModificationApplyRequest(), Guid.NewGuid());

        Assert.False(result.Success);
        Assert.Equal("Failed", review.ReviewStatus);
        Assert.Contains(repository.Errors, error => error.ErrorCode == "OTA_MODIFICATION_APPLY_FAILED");
        Assert.Empty(repository.Queue);
    }

    [Fact]
    public async Task ApplyAsync_RejectsStaleReviewRowVersion()
    {
        var repository = new FakeOtaRepository();
        var review = AddReview(repository, canAutoApply: false, status: "Approved", impact: new OtaModificationImpactSummaryDto());
        review.ModifiedOnUtc = new DateTime(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);
        var service = new OtaModificationApplyService(repository, new OtaModificationAriImpactService());

        var result = await service.ApplyAsync(review.OtaModificationReviewId, new OtaModificationApplyRequest { RowVersion = "stale" }, Guid.NewGuid());

        Assert.False(result.Success);
        Assert.Empty(repository.Queue);
        Assert.Empty(repository.AppliedModificationCommands);
    }

    private static OtaModificationReviewRecord AddReview(
        FakeOtaRepository repository,
        bool canAutoApply,
        string status,
        OtaModificationImpactSummaryDto impact)
    {
        var review = new OtaModificationReviewRecord
        {
            OtaModificationReviewId = Guid.NewGuid(),
            OtaReservationImportId = Guid.NewGuid(),
            OtaConnectionId = repository.Connection.OtaConnectionId,
            HotelId = repository.Connection.HotelId,
            OtaChannelId = repository.Connection.OtaChannelId,
            BookingId = Guid.NewGuid(),
            ExternalReservationId = "res-1",
            ReviewStatus = status,
            ValidationStatus = "Valid",
            CanAutoApply = canAutoApply,
            CurrentBookingSnapshotJson = JsonSerializer.Serialize(Snapshot("Old request"), JsonOptions),
            OtaModifiedSnapshotJson = JsonSerializer.Serialize(Snapshot("Late arrival"), JsonOptions),
            ImpactSummaryJson = JsonSerializer.Serialize(impact, JsonOptions),
            CreatedOnUtc = DateTime.UtcNow,
            ModifiedOnUtc = DateTime.UtcNow
        };
        repository.ModificationReviews.Add(review);
        return review;
    }

    private static OtaModificationBookingSnapshotDto Snapshot(string request) => new()
    {
        CheckInDate = new DateOnly(2026, 6, 1),
        CheckoutDate = new DateOnly(2026, 6, 3),
        ExternalRoomTypeCode = "DLX",
        ExternalRatePlanCode = "BAR",
        Adults = 1,
        Children = 0,
        GuestName = "Ada Lovelace",
        TotalAmount = 12000m,
        CurrencyCode = "INR",
        PaymentCollectType = "HotelCollect",
        SpecialRequest = request
    };
}
