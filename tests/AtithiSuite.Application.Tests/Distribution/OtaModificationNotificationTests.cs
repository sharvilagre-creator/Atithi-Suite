using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class OtaModificationNotificationTests
{
    [Fact]
    public async Task Import_PublishesReceivedAndNeedsReviewNotifications()
    {
        var repository = new FakeOtaRepository();
        repository.References.Add(Reference(repository, "res-review"));
        var notifications = new RecordingNotifications();
        var service = Service(repository, notifications, new StubComparisonService(Change("Stay", "CheckoutDate", "High", inventory: true)));

        await service.ReceiveWebhookAsync("booking-com", """{"reservation":{"id":"res-review"}}""", Headers());

        Assert.Contains(notifications.Events, item => item.EventCode == "OTA_MODIFICATION_RECEIVED");
        Assert.Contains(notifications.Events, item => item.EventCode == "OTA_MODIFICATION_NEEDS_REVIEW");
        Assert.All(notifications.Events, item => Assert.Equal("OtaModification", item.RelatedEntityType));
    }

    [Fact]
    public async Task Import_PublishesAutoAppliedNotificationForConfiguredLowRiskChange()
    {
        var repository = new FakeOtaRepository();
        repository.Connection.AutoApplyLowRiskModifications = true;
        repository.References.Add(Reference(repository, "res-auto"));
        var notifications = new RecordingNotifications();
        var service = Service(repository, notifications, new StubComparisonService(Change("Request", "SpecialRequest", "Low")));

        await service.ReceiveWebhookAsync("booking-com", """{"reservation":{"id":"res-auto"}}""", Headers());

        Assert.Contains(notifications.Events, item => item.EventCode == "OTA_MODIFICATION_AUTO_APPLIED");
        Assert.Contains(repository.AppliedModificationCommands, command => command.OtaModificationReviewId == repository.ModificationReviews[0].OtaModificationReviewId);
    }

    [Fact]
    public async Task Import_PublishesFailedNotificationForBlockingValidation()
    {
        var repository = new FakeOtaRepository();
        var notifications = new RecordingNotifications();
        var service = Service(repository, notifications, new StubComparisonService(Change("Room", "ExternalRoomTypeCode", "Critical", inventory: true)));

        await service.ReceiveWebhookAsync("booking-com", """{"reservation":{"id":"res-failed"}}""", Headers());

        Assert.Contains(notifications.Events, item => item.EventCode == "OTA_MODIFICATION_FAILED");
    }

    [Fact]
    public async Task ReviewDecision_PublishesExpediaNotificationToOtaOperations()
    {
        var repository = new FakeOtaRepository();
        repository.Connection.OtaChannelId = 3;
        repository.Connection.ChannelCode = "EXPEDIA";
        repository.Connection.ChannelName = "Expedia";
        var review = Review(repository);
        repository.ModificationReviews.Add(review);
        var notifications = new RecordingNotifications();
        var service = new OtaModificationReviewService(
            repository,
            new OtaModificationValidationService(repository),
            new OtaModificationApplyService(repository, new OtaModificationAriImpactService()),
            notificationPublisher: notifications);

        await service.ApproveAsync(review.OtaModificationReviewId, new OtaModificationDecisionRequest { Remarks = "Approved" }, Guid.NewGuid());

        var published = Assert.Single(notifications.Events);
        Assert.Equal("OTA_EXPEDIA_MODIFICATION_APPROVE", published.EventCode);
        Assert.Equal("Role", published.RecipientType);
        Assert.Equal("OTA operations", published.RecipientName);
        Assert.Equal("ota-operations", published.RecipientAddress);
        Assert.Equal($"/admin/distribution/ota-modifications/{review.OtaModificationReviewId}", published.Variables["ReviewLink"]);
    }

    [Fact]
    public async Task ReviewDecision_RejectsStaleRowVersionAndAcceptsCurrentRowVersion()
    {
        var repository = new FakeOtaRepository();
        var review = Review(repository);
        review.RowVersion = Convert.FromBase64String("AQIDBA==");
        repository.ModificationReviews.Add(review);
        var service = new OtaModificationReviewService(
            repository,
            new OtaModificationValidationService(repository),
            new OtaModificationApplyService(repository, new OtaModificationAriImpactService()));

        var stale = await service.ApproveAsync(
            review.OtaModificationReviewId,
            new OtaModificationDecisionRequest
            {
                Remarks = "Approved",
                RowVersion = Convert.ToBase64String([9, 9, 9, 9])
            },
            Guid.NewGuid());

        Assert.False(stale.Success);
        Assert.Equal("NeedsReview", review.ReviewStatus);

        var current = await service.ApproveAsync(
            review.OtaModificationReviewId,
            new OtaModificationDecisionRequest
            {
                Remarks = "Approved",
                RowVersion = Convert.ToBase64String(review.RowVersion!)
            },
            Guid.NewGuid());

        Assert.True(current.Success);
        Assert.Equal("Approved", review.ReviewStatus);
    }

    [Fact]
    public void RenderingData_IncludesOperationalModificationVariables()
    {
        var variables = NotificationRenderingData.ForOtaModification(
            "res-1",
            "BK-1",
            "NeedsReview",
            "High",
            "Ada Lovelace",
            new DateOnly(2026, 6, 1),
            new DateOnly(2026, 6, 3),
            1500m,
            "/distribution/ota-modifications/review-1");

        Assert.Equal("res-1", variables["ExternalReservationId"]);
        Assert.Equal("High", variables["RiskLevel"]);
        Assert.Equal("1500", variables["FinancialImpactAmount"]);
        Assert.Equal("/distribution/ota-modifications/review-1", variables["ReviewLink"]);
    }

    private static OtaReservationImportService Service(
        FakeOtaRepository repository,
        RecordingNotifications notifications,
        IOtaModificationComparisonService comparisonService) =>
        new(
            repository,
            new FakeOtaProviderFactory { Adapter = new ModificationAdapter() },
            ariSyncService: new OtaAriSyncService(repository),
            modificationComparisonService: comparisonService,
            modificationRiskService: new OtaModificationRiskService(),
            modificationValidationService: new OtaModificationValidationService(repository),
            modificationApplyService: new OtaModificationApplyService(repository, new OtaModificationAriImpactService()),
            modificationMatchingService: new OtaModificationMatchingService(repository),
            notificationPublisher: notifications,
            bookingImportService: new RecordingOtaBookingImportApplicationService());

    private static OtaBookingReferenceRecord Reference(FakeOtaRepository repository, string externalReservationId) => new()
    {
        OtaBookingReferenceId = Guid.NewGuid(),
        BookingId = Guid.NewGuid(),
        HotelId = repository.Connection.HotelId,
        OtaConnectionId = repository.Connection.OtaConnectionId,
        OtaChannelId = repository.Connection.OtaChannelId,
        ExternalReservationId = externalReservationId,
        CreatedOnUtc = DateTime.UtcNow
    };

    private static OtaModificationReviewRecord Review(FakeOtaRepository repository) => new()
    {
        OtaModificationReviewId = Guid.NewGuid(),
        OtaReservationImportId = Guid.NewGuid(),
        HotelId = repository.Connection.HotelId,
        OtaConnectionId = repository.Connection.OtaConnectionId,
        OtaChannelId = repository.Connection.OtaChannelId,
        OtaChannelName = repository.Connection.ChannelName,
        ExternalReservationId = "EXP-MOD-1",
        ModificationType = "Mixed",
        ReviewStatus = "NeedsReview",
        RiskLevel = "High",
        OtaModifiedSnapshotJson = """{"guestName":"Ada Lovelace","checkInDate":"2026-06-01","checkoutDate":"2026-06-03"}""",
        ImpactSummaryJson = """{"amountDifference":1500,"summaryText":"Financial impact 1500"}""",
        CreatedOnUtc = DateTime.UtcNow,
        ModifiedOnUtc = DateTime.UtcNow
    };

    private static OtaModificationChangeDto Change(string group, string field, string severity, bool inventory = false) => new()
    {
        ChangeGroup = group,
        FieldName = field,
        OldValue = "old",
        NewValue = "new",
        ChangeSeverity = severity,
        RequiresInventoryRecheck = inventory,
        RequiresRateRecalculation = inventory,
        ApplyStatus = "Pending"
    };

    private static Dictionary<string, string> Headers() => new()
    {
        ["X-Booking-Signature"] = "test",
        ["X-External-Hotel-Code"] = "H100"
    };

    private sealed class RecordingNotifications : INotificationEventPublisher
    {
        public List<NotificationEventPayload> Events { get; } = [];

        public Task PublishAsync(NotificationEventPayload payload, CancellationToken cancellationToken = default)
        {
            Events.Add(payload);
            return Task.CompletedTask;
        }
    }

    private sealed class StubComparisonService : IOtaModificationComparisonService
    {
        private readonly OtaModificationChangeDto _change;

        public StubComparisonService(OtaModificationChangeDto change) => _change = change;

        public OtaModificationComparisonResult Compare(
            OtaReservationImportRecord import,
            OtaBookingReferenceRecord? bookingReference,
            OtaCurrentBookingSnapshotRecord? currentBookingSnapshot = null) => new()
        {
            CurrentSnapshot = Snapshot("old"),
            ModifiedSnapshot = Snapshot("new"),
            Changes = [_change],
            ModificationType = _change.ChangeGroup == "Request" ? "GuestDetails" : "Mixed",
            ImpactSummary = new OtaModificationImpactSummaryDto
            {
                InventoryImpact = _change.RequiresInventoryRecheck,
                AriImpact = _change.RequiresInventoryRecheck,
                OldFromDate = new DateOnly(2026, 6, 1),
                OldToDate = new DateOnly(2026, 6, 3),
                NewFromDate = new DateOnly(2026, 6, 1),
                NewToDate = new DateOnly(2026, 6, 3),
                SummaryText = "Modification impact"
            }
        };

        private static OtaModificationBookingSnapshotDto Snapshot(string request) => new()
        {
            CheckInDate = new DateOnly(2026, 6, 1),
            CheckoutDate = new DateOnly(2026, 6, 3),
            ExternalRoomTypeCode = "DLX",
            ExternalRatePlanCode = "BAR",
            GuestName = "Ada Lovelace",
            Adults = 1,
            Children = 0,
            TotalAmount = 12000m,
            CurrencyCode = "INR",
            PaymentCollectType = "HotelCollect",
            SpecialRequest = request
        };
    }

    private sealed class ModificationAdapter : FakeOtaProviderAdapter
    {
        public override Task<OtaWebhookParseResult> ParseWebhookAsync(OtaWebhookRequest request, CancellationToken cancellationToken = default)
        {
            var reservationId = request.RawPayload.Contains("res-auto", StringComparison.OrdinalIgnoreCase)
                ? "res-auto"
                : request.RawPayload.Contains("res-review", StringComparison.OrdinalIgnoreCase)
                    ? "res-review"
                    : "res-failed";

            return Task.FromResult(new OtaWebhookParseResult
            {
                Success = true,
                EventId = Guid.NewGuid().ToString("N"),
                EventType = "Modify",
                ExternalReservationId = reservationId,
                NormalizedPayloadJson = $$"""{"reservationAction":"Modify","externalReservationId":"{{reservationId}}","externalMessageId":"{{Guid.NewGuid():N}}","externalModifiedOnUtc":"2026-06-02T10:00:00Z","externalRoomTypeCode":"DLX","externalRatePlanCode":"BAR","checkInDate":"2026-06-01","checkoutDate":"2026-06-03","guestName":"Ada Lovelace","adults":1,"children":0,"totalAmount":12000,"currencyCode":"INR","paymentCollectType":"HotelCollect"}"""
            });
        }
    }
}
