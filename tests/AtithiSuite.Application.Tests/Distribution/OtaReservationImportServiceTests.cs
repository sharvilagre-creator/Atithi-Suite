using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class OtaReservationImportServiceTests
{
    [Fact]
    public async Task ReceiveWebhook_StoresImportAndCreatesBookingReferenceWhenMappingsAreComplete()
    {
        var repository = new FakeOtaRepository();
        var bookingImport = new RecordingOtaBookingImportApplicationService();
        var service = ImportService(repository, new ReservationActionAdapter("Create", "res-cancel"), bookingImport);

        var result = await service.ReceiveWebhookAsync("booking-com", """{"reservation":{"id":"res-1","room_type_code":"DLX","rate_plan_code":"BAR"}}""", SignedHeaders());

        Assert.True(result.Accepted);
        Assert.Equal("Processed", result.Status);
        Assert.Single(bookingImport.CreateRequests);
        Assert.Single(repository.Imports);
        Assert.Single(repository.References);
        Assert.Single(repository.Queue);
        Assert.Equal("Availability", repository.Queue[0].SyncType);
    }

    [Fact]
    public async Task ReceiveWebhook_MovesMissingMappingsToNeedsReview()
    {
        var repository = new FakeOtaRepository { MappingComplete = false };
        var bookingImport = new RecordingOtaBookingImportApplicationService();
        var service = ImportService(repository, new ReservationActionAdapter("Create", "res-cancel"), bookingImport);

        var result = await service.ReceiveWebhookAsync("BOOKING_COM", """{"reservation":{"id":"res-1","room_type_code":"DLX","rate_plan_code":"BAR"}}""", SignedHeaders());

        Assert.True(result.Accepted);
        Assert.Equal("NeedsReview", result.Status);
        Assert.Empty(bookingImport.CreateRequests);
        Assert.Single(repository.NeedsReview);
    }

    [Fact]
    public async Task ReceiveWebhook_DuplicateReservationDoesNotCreateSecondAriQueueItem()
    {
        var repository = new FakeOtaRepository();
        var bookingImport = new RecordingOtaBookingImportApplicationService();
        var service = ImportService(repository, new ReservationActionAdapter("Create", "res-cancel"), bookingImport);

        await service.ReceiveWebhookAsync("booking-com", """{"reservation":{"id":"res-1","room_type_code":"DLX","rate_plan_code":"BAR"}}""", SignedHeaders());
        var duplicate = await service.ReceiveWebhookAsync("booking-com", """{"reservation":{"id":"res-1","room_type_code":"DLX","rate_plan_code":"BAR"}}""", SignedHeaders());

        Assert.Equal("Duplicate", duplicate.Status);
        Assert.Single(bookingImport.CreateRequests);
        Assert.Single(repository.Queue);
        Assert.Equal(2, repository.WebhookEvents.Count);
        Assert.Contains(repository.WebhookEvents, webhook => webhook.IsDuplicate && webhook.ProcessingStatus == "Duplicate");
    }

    [Fact]
    public async Task ReceiveWebhook_SourceSkipPolicySuppressesImportAriQueue()
    {
        var repository = new FakeOtaRepository();
        repository.Connection.SkipSourceOtaAfterOtaBookingImport = true;
        var service = ImportService(repository, new ReservationActionAdapter("Create", "res-cancel"));

        var result = await service.ReceiveWebhookAsync("booking-com", """{"reservation":{"id":"res-skip","room_type_code":"DLX","rate_plan_code":"BAR"}}""", SignedHeaders());

        Assert.Equal("Processed", result.Status);
        Assert.Empty(repository.Queue);
        Assert.Contains(repository.Errors, error => error.ErrorCode == "OTA_ARI_SOURCE_SKIP_POLICY");
    }

    [Fact]
    public async Task ReceiveWebhook_EligibleCancellationQueuesAvailabilityAfterImportCommit()
    {
        var repository = new FakeOtaRepository();
        var bookingImport = new RecordingOtaBookingImportApplicationService();
        var service = ImportService(repository, new ReservationActionAdapter("Create", "res-cancel"), bookingImport);
        await service.ReceiveWebhookAsync("booking-com", """{"reservation":{"id":"res-cancel","room_type_code":"DLX","rate_plan_code":"BAR"}}""", SignedHeaders());
        service = ImportService(repository, new ReservationActionAdapter("Cancel", "res-cancel"), bookingImport);

        var result = await service.ReceiveWebhookAsync("booking-com", """{"reservation":{"id":"res-cancel","status":"cancelled"}}""", SignedHeaders());

        Assert.Equal("Processed", result.Status);
        Assert.Single(bookingImport.CancelRequests);
        Assert.Equal(2, repository.Queue.Count);
        Assert.Contains(repository.Queue, item => item.RelatedEntityType == "OtaCancellation");
    }

    [Fact]
    public async Task ReceiveWebhook_UnmatchedCancellationMovesToNeedsReviewWithoutAriQueue()
    {
        var repository = new FakeOtaRepository();
        var factory = new FakeOtaProviderFactory { Adapter = new ReservationActionAdapter("Cancel", "missing-reservation") };
        var bookingImport = new RecordingOtaBookingImportApplicationService();
        var service = ImportService(repository, new ReservationActionAdapter("Cancel", "missing-reservation"), bookingImport);

        var result = await service.ReceiveWebhookAsync("booking-com", """{"reservation":{"id":"missing-reservation","status":"cancelled"}}""", SignedHeaders());

        Assert.Equal("NeedsReview", result.Status);
        Assert.Empty(bookingImport.CancelRequests);
        Assert.Empty(repository.Queue);
        Assert.Single(repository.NeedsReview);
    }

    [Fact]
    public async Task ReceiveWebhook_SafeModificationQueuesAvailabilityWhenAutoApplyIsEnabled()
    {
        var repository = new FakeOtaRepository();
        repository.Connection.AutoApplyOtaModifications = true;
        var service = ImportService(repository, new ReservationActionAdapter("Create", "res-mod"));
        await service.ReceiveWebhookAsync("booking-com", """{"reservation":{"id":"res-mod","room_type_code":"DLX","rate_plan_code":"BAR"}}""", SignedHeaders());
        service = ImportService(repository, new ReservationActionAdapter("Modify", "res-mod"));

        var result = await service.ReceiveWebhookAsync("booking-com", """{"reservation":{"id":"res-mod","room_type_code":"DLX","rate_plan_code":"BAR","modified":true}}""", SignedHeaders());

        Assert.Equal("Processed", result.Status);
        Assert.Contains(repository.Queue, item => item.RelatedEntityType == "OtaModification");
    }

    [Fact]
    public async Task ReceiveWebhook_RiskyModificationMovesToNeedsReviewWithoutAriQueue()
    {
        var repository = new FakeOtaRepository();
        var service = ImportService(repository, new ReservationActionAdapter("Create", "res-risk"));
        await service.ReceiveWebhookAsync("booking-com", """{"reservation":{"id":"res-risk","room_type_code":"DLX","rate_plan_code":"BAR"}}""", SignedHeaders());
        repository.Queue.Clear();
        service = ImportService(repository, new ReservationActionAdapter("Modify", "res-risk"));

        var result = await service.ReceiveWebhookAsync("booking-com", """{"reservation":{"id":"res-risk","modified":true}}""", SignedHeaders());

        Assert.Equal("NeedsReview", result.Status);
        Assert.Empty(repository.Queue);
    }

    [Fact]
    public async Task ReceiveWebhook_RawModificationPayloadDoesNotMutateBookingWithoutComparisonAndValidation()
    {
        var repository = new FakeOtaRepository();
        repository.References.Add(Reference(repository, "res-raw-only", Guid.NewGuid()));
        var service = new OtaReservationImportService(
            repository,
            new FakeOtaProviderFactory { Adapter = new ModificationAdapter("res-raw-only", "msg-raw", new DateTime(2026, 6, 2, 10, 0, 0, DateTimeKind.Utc)) },
            new OtaAriSyncService(repository));

        var result = await service.ReceiveWebhookAsync("booking-com", """{"card_number":"4111111111111111","reservation":{"id":"res-raw-only"}}""", SignedHeaders());

        Assert.Equal("NeedsReview", result.Status);
        Assert.Empty(repository.AppliedModificationCommands);
    }

    [Fact]
    public async Task ReceiveWebhook_ModificationStoresRawPayloadAndCreatesReviewBeforeAcknowledgement()
    {
        var repository = new FakeOtaRepository();
        var bookingId = Guid.NewGuid();
        repository.References.Add(Reference(repository, "res-durable", bookingId));
        var rawPayload = """{"reservation":{"id":"res-durable","message_id":"msg-durable","special_request":"Late arrival"}}""";
        var service = FullModificationService(repository, new ModificationAdapter("res-durable", "msg-durable", new DateTime(2026, 6, 2, 10, 0, 0, DateTimeKind.Utc)));

        var result = await service.ReceiveWebhookAsync("booking-com", rawPayload, SignedHeaders());

        Assert.True(result.Accepted);
        var import = Assert.Single(repository.Imports);
        Assert.Equal(rawPayload, import.RawPayloadJson);
        var review = Assert.Single(repository.ModificationReviews);
        Assert.Equal(import.OtaReservationImportId, review.OtaReservationImportId);
        Assert.Equal(rawPayload, review.RawPayloadJson);
        Assert.Contains(repository.ModificationStatusHistory, item => item.OtaModificationReviewId == review.OtaModificationReviewId);
    }

    [Fact]
    public async Task ReceiveWebhook_DuplicateModificationUsesExternalMessageIdAndDoesNotQueueAri()
    {
        var repository = new FakeOtaRepository();
        repository.References.Add(Reference(repository, "res-duplicate", Guid.NewGuid()));
        var service = FullModificationService(repository, new ModificationAdapter("res-duplicate", "msg-dup", new DateTime(2026, 6, 2, 10, 0, 0, DateTimeKind.Utc)));

        await service.ReceiveWebhookAsync("booking-com", """{"reservation":{"id":"res-duplicate","message_id":"msg-dup"}}""", SignedHeaders());
        var duplicate = await service.ReceiveWebhookAsync("booking-com", """{"reservation":{"id":"res-duplicate","message_id":"msg-dup","retry":true}}""", SignedHeaders());

        Assert.Equal("Duplicate", duplicate.Status);
        Assert.Single(repository.ModificationReviews);
        Assert.Equal(2, repository.WebhookEvents.Count);
        Assert.Contains(repository.WebhookEvents, webhook => webhook.IsDuplicate && webhook.ProcessingStatus == "Duplicate");
        Assert.DoesNotContain(repository.Queue, item => item.RelatedEntityType == "OtaModification");
    }

    [Fact]
    public async Task ReceiveWebhook_StaleModificationUsesExternalModifiedOnUtcAndIsIgnored()
    {
        var repository = new FakeOtaRepository();
        var reference = Reference(repository, "res-stale", Guid.NewGuid());
        reference.LastExternalModifiedOnUtc = new DateTime(2026, 6, 3, 10, 0, 0, DateTimeKind.Utc);
        repository.References.Add(reference);
        var service = FullModificationService(repository, new ModificationAdapter("res-stale", "msg-old", new DateTime(2026, 6, 2, 10, 0, 0, DateTimeKind.Utc)));

        var result = await service.ReceiveWebhookAsync("booking-com", """{"reservation":{"id":"res-stale","message_id":"msg-old"}}""", SignedHeaders());

        Assert.Equal("Ignored", result.Status);
        Assert.Equal("Ignored", Assert.Single(repository.ModificationReviews).ReviewStatus);
        Assert.Contains(repository.Errors, error => error.ErrorCode == "OLDER_MODIFICATION_IGNORED");
        Assert.Empty(repository.AppliedModificationCommands);
    }

    [Fact]
    public async Task ReceiveWebhook_ModificationComparisonUsesCurrentPmsSnapshot()
    {
        var repository = new FakeOtaRepository();
        var bookingId = Guid.NewGuid();
        repository.References.Add(Reference(repository, "res-current", bookingId));
        repository.CurrentBookingSnapshots.Add(CurrentSnapshot(repository, bookingId, checkInDate: new DateOnly(2026, 6, 1), checkoutDate: new DateOnly(2026, 6, 3)));
        var service = FullModificationService(repository, new PayloadModificationAdapter(
            "res-current",
            "msg-current",
            """{"reservationAction":"Modify","externalReservationId":"res-current","externalMessageId":"msg-current","externalModifiedOnUtc":"2026-06-02T10:00:00Z","externalRoomTypeCode":"DLX","externalRatePlanCode":"BAR","checkInDate":"2026-06-02","checkoutDate":"2026-06-05","guestName":"Ada Lovelace","adults":1,"children":0,"totalAmount":12000,"currencyCode":"INR","paymentCollectType":"HotelCollect"}"""));

        var result = await service.ReceiveWebhookAsync("booking-com", """{"reservation":{"id":"res-current","message_id":"msg-current"}}""", SignedHeaders());

        Assert.Equal("NeedsReview", result.Status);
        var change = Assert.Single(repository.ModificationChanges, item => item.ChangeGroup == "Stay" && item.FieldName == "CheckInDate");
        Assert.Equal("2026-06-01", change.OldValue);
        Assert.Equal("2026-06-02", change.NewValue);
        var review = Assert.Single(repository.ModificationReviews);
        Assert.Contains("\"oldFromDate\":\"2026-06-01\"", review.ImpactSummaryJson);
        Assert.Contains("\"newFromDate\":\"2026-06-02\"", review.ImpactSummaryJson);
    }

    [Fact]
    public async Task ReceiveWebhook_ModificationsWithoutMessageIdCreateSeparateReviews()
    {
        var repository = new FakeOtaRepository();
        var bookingId = Guid.NewGuid();
        repository.References.Add(Reference(repository, "res-no-message", bookingId));
        repository.CurrentBookingSnapshots.Add(CurrentSnapshot(repository, bookingId));
        var service = FullModificationService(repository, new PayloadModificationAdapter(
            "res-no-message",
            "evt-no-message-1",
            """{"reservationAction":"Modify","externalReservationId":"res-no-message","externalModifiedOnUtc":"2026-06-02T10:00:00Z","externalRoomTypeCode":"DLX","externalRatePlanCode":"BAR","checkInDate":"2026-06-01","checkoutDate":"2026-06-03","guestName":"Ada One","adults":1,"children":0,"totalAmount":12000,"currencyCode":"INR","paymentCollectType":"HotelCollect"}"""));

        await service.ReceiveWebhookAsync("booking-com", """{"reservation":{"id":"res-no-message","sequence":1}}""", SignedHeaders());
        service = FullModificationService(repository, new PayloadModificationAdapter(
            "res-no-message",
            "evt-no-message-2",
            """{"reservationAction":"Modify","externalReservationId":"res-no-message","externalModifiedOnUtc":"2026-06-02T11:00:00Z","externalRoomTypeCode":"DLX","externalRatePlanCode":"BAR","checkInDate":"2026-06-01","checkoutDate":"2026-06-03","guestName":"Ada Two","adults":1,"children":0,"totalAmount":12000,"currencyCode":"INR","paymentCollectType":"HotelCollect"}"""));

        var second = await service.ReceiveWebhookAsync("booking-com", """{"reservation":{"id":"res-no-message","sequence":2}}""", SignedHeaders());

        Assert.NotEqual("Duplicate", second.Status);
        Assert.Equal(2, repository.Imports.Count);
        Assert.Equal(2, repository.ModificationReviews.Count);
    }

    [Fact]
    public async Task ReceiveWebhook_FailedAutoApplyDoesNotAdvanceBookingReferenceVersion()
    {
        var repository = new FakeOtaRepository { ApplyModificationException = new InvalidOperationException("blocked") };
        repository.Connection.AutoApplyLowRiskModifications = true;
        var bookingId = Guid.NewGuid();
        var reference = Reference(repository, "res-auto-fail", bookingId);
        repository.References.Add(reference);
        repository.CurrentBookingSnapshots.Add(CurrentSnapshot(repository, bookingId, specialRequest: "Old request"));
        var service = FullModificationService(repository, new PayloadModificationAdapter(
            "res-auto-fail",
            "msg-auto-fail",
            """{"reservationAction":"Modify","externalReservationId":"res-auto-fail","externalMessageId":"msg-auto-fail","externalModifiedOnUtc":"2026-06-02T10:00:00Z","externalRoomTypeCode":"DLX","externalRatePlanCode":"BAR","checkInDate":"2026-06-01","checkoutDate":"2026-06-03","guestName":"Ada Lovelace","adults":1,"children":0,"totalAmount":12000,"currencyCode":"INR","paymentCollectType":"HotelCollect","specialRequest":"Late arrival"}"""));

        var result = await service.ReceiveWebhookAsync("booking-com", """{"reservation":{"id":"res-auto-fail","message_id":"msg-auto-fail"}}""", SignedHeaders());

        Assert.Equal("Failed", result.Status);
        Assert.Null(reference.LastExternalModifiedOnUtc);
        Assert.Null(reference.LastExternalMessageId);
    }

    [Fact]
    public async Task RetryAsync_ReprocessesExistingFailedReviewAndAdvancesVersionAfterSuccessfulApply()
    {
        var repository = new FakeOtaRepository { ApplyModificationException = new InvalidOperationException("blocked") };
        repository.Connection.AutoApplyLowRiskModifications = true;
        var bookingId = Guid.NewGuid();
        var reference = Reference(repository, "res-retry", bookingId);
        repository.References.Add(reference);
        repository.CurrentBookingSnapshots.Add(CurrentSnapshot(repository, bookingId, specialRequest: "Old request"));
        var adapter = new PayloadModificationAdapter(
            "res-retry",
            "msg-retry",
            """{"reservationAction":"Modify","externalReservationId":"res-retry","externalMessageId":"msg-retry","externalModifiedOnUtc":"2026-06-02T10:00:00Z","externalRoomTypeCode":"DLX","externalRatePlanCode":"BAR","checkInDate":"2026-06-01","checkoutDate":"2026-06-03","guestName":"Ada Lovelace","adults":1,"children":0,"totalAmount":12000,"currencyCode":"INR","paymentCollectType":"HotelCollect","specialRequest":"Late arrival"}""");
        var importService = FullModificationService(repository, adapter);
        await importService.ReceiveWebhookAsync("booking-com", """{"reservation":{"id":"res-retry","message_id":"msg-retry"}}""", SignedHeaders());
        var reviewId = Assert.Single(repository.ModificationReviews).OtaModificationReviewId;
        repository.ApplyModificationException = null;
        var applyService = new OtaModificationApplyService(repository, new OtaModificationAriImpactService());
        var reviewService = new OtaModificationReviewService(
            repository,
            new OtaModificationValidationService(repository),
            applyService,
            reservationImportService: FullModificationService(repository, adapter));

        var retry = await reviewService.RetryAsync(reviewId, Guid.NewGuid());

        Assert.True(retry.Success);
        Assert.Single(repository.ModificationReviews);
        Assert.Equal("AutoApplied", Assert.Single(repository.ModificationReviews).ReviewStatus);
        Assert.Equal(new DateTime(2026, 6, 2, 10, 0, 0, DateTimeKind.Utc), reference.LastExternalModifiedOnUtc);
        Assert.Equal("msg-retry", reference.LastExternalMessageId);
    }

    private static Dictionary<string, string> SignedHeaders() => new()
    {
        ["X-Booking-Signature"] = "test",
        ["X-External-Hotel-Code"] = "H100"
    };

    private static OtaReservationImportService FullModificationService(FakeOtaRepository repository, IOtaProviderAdapter adapter) =>
        new(
            repository,
            new FakeOtaProviderFactory { Adapter = adapter },
            ariSyncService: new OtaAriSyncService(repository),
            modificationComparisonService: new OtaModificationComparisonService(),
            modificationRiskService: new OtaModificationRiskService(),
            modificationValidationService: new OtaModificationValidationService(repository),
            modificationApplyService: new OtaModificationApplyService(repository, new OtaModificationAriImpactService()),
            modificationMatchingService: new OtaModificationMatchingService(repository));

    private static OtaReservationImportService ImportService(
        FakeOtaRepository repository,
        IOtaProviderAdapter adapter,
        RecordingOtaBookingImportApplicationService? bookingImport = null) =>
        new(
            repository,
            new FakeOtaProviderFactory { Adapter = adapter },
            ariSyncService: new OtaAriSyncService(repository),
            bookingImportService: bookingImport ?? new RecordingOtaBookingImportApplicationService());

    private static OtaBookingReferenceRecord Reference(FakeOtaRepository repository, string externalReservationId, Guid bookingId) => new()
    {
        OtaBookingReferenceId = Guid.NewGuid(),
        BookingId = bookingId,
        HotelId = repository.Connection.HotelId,
        OtaConnectionId = repository.Connection.OtaConnectionId,
        OtaChannelId = repository.Connection.OtaChannelId,
        ExternalReservationId = externalReservationId,
        CreatedOnUtc = DateTime.UtcNow
    };

    private static OtaCurrentBookingSnapshotRecord CurrentSnapshot(
        FakeOtaRepository repository,
        Guid bookingId,
        DateOnly? checkInDate = null,
        DateOnly? checkoutDate = null,
        string? guestName = "Ada Lovelace",
        string? specialRequest = null) => new()
    {
        BookingId = bookingId,
        HotelId = repository.Connection.HotelId,
        CheckInDate = checkInDate ?? new DateOnly(2026, 6, 1),
        CheckoutDate = checkoutDate ?? new DateOnly(2026, 6, 3),
        RoomTypeId = Guid.Parse("33333333-3333-3333-3333-333333333333"),
        RoomTypeName = "Deluxe",
        RatePlanId = Guid.Parse("44444444-4444-4444-4444-444444444444"),
        RatePlanName = "BAR",
        ExternalRoomTypeCode = "DLX",
        ExternalRatePlanCode = "BAR",
        Adults = 1,
        Children = 0,
        GuestName = guestName,
        GuestEmail = "ada@example.test",
        GuestMobile = "9999999999",
        TotalAmount = 12000m,
        TaxAmount = 0,
        CurrencyCode = "INR",
        PaymentCollectType = "HotelCollect",
        SpecialRequest = specialRequest,
        BookingStatus = "Confirmed"
    };

    private sealed class ReservationActionAdapter : FakeOtaProviderAdapter
    {
        private readonly string _action;
        private readonly string _reservationId;

        public ReservationActionAdapter(string action, string reservationId)
        {
            _action = action;
            _reservationId = reservationId;
        }

        public override Task<OtaWebhookParseResult> ParseWebhookAsync(OtaWebhookRequest request, CancellationToken cancellationToken = default) =>
            Task.FromResult(new OtaWebhookParseResult
            {
                Success = true,
                EventId = $"{_action}-{_reservationId}",
                EventType = _action,
                ExternalReservationId = _reservationId,
                NormalizedPayloadJson = $$"""{"reservationAction":"{{_action}}","externalReservationId":"{{_reservationId}}","externalRoomTypeCode":"DLX","externalRatePlanCode":"BAR","checkInDate":"2026-06-01","checkoutDate":"2026-06-03","guestName":"Ada Lovelace","adults":1,"children":0,"currencyCode":"INR"}"""
            });
    }

    private sealed class ModificationAdapter : FakeOtaProviderAdapter
    {
        private readonly string _reservationId;
        private readonly string _messageId;
        private readonly DateTime _modifiedOnUtc;

        public ModificationAdapter(string reservationId, string messageId, DateTime modifiedOnUtc)
        {
            _reservationId = reservationId;
            _messageId = messageId;
            _modifiedOnUtc = modifiedOnUtc;
        }

        public override Task<OtaWebhookParseResult> ParseWebhookAsync(OtaWebhookRequest request, CancellationToken cancellationToken = default) =>
            Task.FromResult(new OtaWebhookParseResult
            {
                Success = true,
                EventId = _messageId,
                EventType = "Modify",
                ExternalReservationId = _reservationId,
                NormalizedPayloadJson = $$"""{"reservationAction":"Modify","externalReservationId":"{{_reservationId}}","externalMessageId":"{{_messageId}}","externalModifiedOnUtc":"{{_modifiedOnUtc:O}}","externalRoomTypeCode":"DLX","externalRatePlanCode":"BAR","checkInDate":"2026-06-01","checkoutDate":"2026-06-03","guestName":"Ada Lovelace","guestEmail":"ada@example.test","guestMobile":"9999999999","adults":1,"children":0,"totalAmount":12000,"currencyCode":"INR","paymentCollectType":"HotelCollect","specialRequest":"Late arrival"}"""
            });
    }

    private sealed class PayloadModificationAdapter : FakeOtaProviderAdapter
    {
        private readonly string _reservationId;
        private readonly string _eventId;
        private readonly string _normalizedPayloadJson;

        public PayloadModificationAdapter(string reservationId, string eventId, string normalizedPayloadJson)
        {
            _reservationId = reservationId;
            _eventId = eventId;
            _normalizedPayloadJson = normalizedPayloadJson;
        }

        public override Task<OtaWebhookParseResult> ParseWebhookAsync(OtaWebhookRequest request, CancellationToken cancellationToken = default) =>
            Task.FromResult(new OtaWebhookParseResult
            {
                Success = true,
                EventId = _eventId,
                EventType = "Modify",
                ExternalReservationId = _reservationId,
                NormalizedPayloadJson = _normalizedPayloadJson
            });
    }
}
