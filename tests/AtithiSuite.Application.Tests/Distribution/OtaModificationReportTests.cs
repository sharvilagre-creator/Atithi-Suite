using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class OtaModificationReportTests
{
    [Fact]
    public async Task Dashboard_IncludesModificationCountsAndLatestTimestamp()
    {
        var repository = new FakeOtaRepository();
        repository.ModificationReviews.Add(Review(repository, "NeedsReview", "High"));
        repository.ModificationReviews.Add(Review(repository, "Failed", "Critical"));
        repository.ModificationReviews.Add(Review(repository, "AutoApplied", "Low"));
        var service = new OtaErrorCenterService(repository);

        var dashboard = await service.GetDashboardAsync(repository.Connection.HotelId);

        Assert.Equal(1, dashboard.ModificationNeedsReviewCount);
        Assert.Equal(1, dashboard.ModificationFailedCount);
        Assert.Equal(1, dashboard.ModificationAutoAppliedCount);
        Assert.NotNull(dashboard.LatestModificationOnUtc);
    }

    [Fact]
    public async Task ListModificationReportAsync_FiltersByStatusRiskAndAppliedBy()
    {
        var repository = new FakeOtaRepository();
        var actorId = Guid.NewGuid();
        repository.ModificationReviews.Add(Review(repository, "Applied", "High", actorId, 2500m));
        repository.ModificationReviews.Add(Review(repository, "NeedsReview", "Low", Guid.NewGuid()));
        var service = new OtaErrorCenterService(repository);

        var report = await service.ListModificationReportAsync(new()
        {
            HotelId = repository.Connection.HotelId,
            ReviewStatus = "Applied",
            RiskLevel = "High",
            AppliedBy = actorId
        });

        var row = Assert.Single(report.Items);
        Assert.Equal("Applied", row.ReviewStatus);
        Assert.Equal("High", row.RiskLevel);
        Assert.Equal(actorId, row.AppliedBy);
        Assert.Equal(2500m, row.FinancialImpactAmount);
        Assert.Equal("Financial impact 2500", row.ImpactSummary);
    }

    private static OtaModificationReviewRecord Review(FakeOtaRepository repository, string status, string risk, Guid? appliedBy = null, decimal? impactAmount = null) => new()
    {
        OtaModificationReviewId = Guid.NewGuid(),
        OtaReservationImportId = Guid.NewGuid(),
        HotelId = repository.Connection.HotelId,
        OtaConnectionId = repository.Connection.OtaConnectionId,
        OtaChannelId = repository.Connection.OtaChannelId,
        OtaChannelName = repository.Connection.ChannelName,
        ExternalReservationId = Guid.NewGuid().ToString("N"),
        ModificationType = "Mixed",
        ReviewStatus = status,
        RiskLevel = risk,
        OtaModifiedSnapshotJson = """{"guestName":"Ada Lovelace","checkInDate":"2026-06-01","checkoutDate":"2026-06-03"}""",
        ImpactSummaryJson = impactAmount.HasValue
            ? $$"""{"amountDifference":{{impactAmount.Value}},"summaryText":"Financial impact {{impactAmount.Value}}"}"""
            : null,
        AppliedBy = appliedBy,
        AppliedOnUtc = appliedBy.HasValue ? DateTime.UtcNow : null,
        CreatedOnUtc = DateTime.UtcNow,
        ModifiedOnUtc = DateTime.UtcNow
    };
}
