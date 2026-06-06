using System.Text.Json;
using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Distribution;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class ExpediaCancellationModificationTests
{
    [Fact]
    public void Parser_NormalizesExpediaCancellationAndModificationFields()
    {
        var parser = new ExpediaReservationParser(new ExpediaPaymentMapper());

        var result = parser.Parse(new OtaWebhookRequest
        {
            Context = Context(),
            RawPayload = """
            {
              "eventType": "Modify",
              "reservation": {
                "id": "EXP-MOD-1",
                "roomTypeCode": "STE",
                "ratePlanCode": "NRF",
                "checkInDate": "2026-06-12",
                "checkoutDate": "2026-06-15",
                "guestName": "Expedia Modified",
                "adults": 2,
                "children": 1,
                "totalAmount": 15000,
                "businessModel": "Pay Now",
                "virtualCard": { "status": "Updated" }
              }
            }
            """
        });

        var normalized = JsonSerializer.Deserialize<OtaNormalizedReservationDto>(result.NormalizedPayloadJson!, new JsonSerializerOptions(JsonSerializerDefaults.Web));

        Assert.True(result.Success);
        Assert.Equal("Modify", normalized!.ReservationAction);
        Assert.Equal("STE", normalized.ExternalRoomTypeCode);
        Assert.Equal("NRF", normalized.ExternalRatePlanCode);
        Assert.Equal(new DateOnly(2026, 6, 12), normalized.CheckInDate);
        Assert.Equal(2, normalized.Adults);
        Assert.Equal(1, normalized.Children);
        Assert.Equal(15000m, normalized.TotalAmount);
        Assert.Equal("PayNow", normalized.PaymentCollectType);
        Assert.Equal("Updated", normalized.VirtualCardStatus);
    }

    [Fact]
    public async Task CancellationWithExistingReferenceProcessesAndQueuesAri()
    {
        var repository = ExpediaRepository();
        repository.References.Add(Reference(repository, "EXP-CANCEL-OK", Guid.NewGuid()));
        var service = Service(repository, new ExpediaActionAdapter("Cancel", "EXP-CANCEL-OK"));

        var result = await service.ReceiveWebhookAsync("expedia", Payload("EXP-CANCEL-OK"), Headers("evt-cancel-ok"));

        Assert.Equal("Processed", result.Status);
        Assert.Contains(repository.Queue, item => item.RelatedEntityType == "OtaCancellation");
    }

    [Theory]
    [InlineData("CheckedIn")]
    [InlineData("CheckedOut")]
    [InlineData("NoShow")]
    [InlineData("Invoiced")]
    [InlineData("AlreadyCancelled")]
    public async Task CancellationForUnsafeLifecycleMovesToNeedsReview(string bookingStatus)
    {
        var repository = ExpediaRepository();
        repository.References.Add(Reference(repository, "EXP-CANCEL-RISK", Guid.NewGuid()));
        var service = Service(repository, new ExpediaActionAdapter("Cancel", "EXP-CANCEL-RISK", bookingStatus: bookingStatus));

        var result = await service.ReceiveWebhookAsync("expedia", Payload("EXP-CANCEL-RISK", bookingStatus), Headers($"evt-{bookingStatus}"));

        Assert.Equal("NeedsReview", result.Status);
        Assert.Empty(repository.Queue);
        Assert.Contains(repository.NeedsReview, item => item.ReviewReason.Contains("Expedia cancellation", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task CancellationMissingBookingReferenceMovesToNeedsReview()
    {
        var repository = ExpediaRepository();
        var service = Service(repository, new ExpediaActionAdapter("Cancel", "EXP-CANCEL-MISSING"));

        var result = await service.ReceiveWebhookAsync("expedia", Payload("EXP-CANCEL-MISSING"), Headers("evt-cancel-missing"));

        Assert.Equal("NeedsReview", result.Status);
        Assert.Single(repository.NeedsReview);
    }

    [Fact]
    public void ExpediaPaymentAndVirtualCardModificationIsCriticalAndManualReview()
    {
        var comparison = new OtaModificationComparisonService().Compare(new OtaReservationImportRecord
        {
            ReservationAction = "Modify",
            ExternalReservationId = "EXP-MOD-RISK",
            ExternalRoomTypeCode = "DLX",
            ExternalRatePlanCode = "BAR",
            PaymentCollectType = "HotelCollect",
            ExpediaBusinessModel = "HotelCollect",
            VirtualCardStatus = "NotProvided",
            ProviderConfirmationStatus = "Pending",
            CurrencyCode = "INR",
            NormalizedPayloadJson = """{"paymentCollectType":"ExpediaCollect","expediaBusinessModel":"ExpediaCollect","virtualCardStatus":"Updated","providerConfirmationStatus":"Pending"}"""
        }, Reference(ExpediaRepository(), "EXP-MOD-RISK", Guid.NewGuid()));

        var decision = new OtaModificationRiskService().Classify(comparison.Changes, ExpediaRepository().Connection);

        Assert.Contains(comparison.Changes, change => change.FieldName == "VirtualCardStatus");
        Assert.Equal("Critical", decision.RiskLevel);
        Assert.False(decision.CanAutoApply);
    }

    [Fact]
    public async Task DuplicateAndStaleExpediaModificationMessagesDoNotMutateBookingOrAri()
    {
        var repository = ExpediaRepository();
        var reference = Reference(repository, "EXP-MOD-DUP", Guid.NewGuid());
        reference.LastExternalModifiedOnUtc = new DateTime(2026, 6, 3, 0, 0, 0, DateTimeKind.Utc);
        repository.References.Add(reference);
        var service = FullService(repository, new ExpediaModificationAdapter("EXP-MOD-DUP", "msg-1", new DateTime(2026, 6, 2, 0, 0, 0, DateTimeKind.Utc)));

        var stale = await service.ReceiveWebhookAsync("expedia", Payload("EXP-MOD-DUP"), Headers("evt-mod-stale"));
        var duplicate = await service.ReceiveWebhookAsync("expedia", Payload("EXP-MOD-DUP"), Headers("evt-mod-stale"));

        Assert.Equal("Ignored", stale.Status);
        Assert.Equal("Duplicate", duplicate.Status);
        Assert.Empty(repository.AppliedModificationCommands);
        Assert.DoesNotContain(repository.Queue, item => item.RelatedEntityType == "OtaModification");
    }

    private static FakeOtaRepository ExpediaRepository()
    {
        var repository = new FakeOtaRepository();
        repository.Connection.OtaChannelId = 3;
        repository.Connection.ChannelCode = "EXPEDIA";
        repository.Connection.ChannelName = "Expedia";
        repository.Connection.ExternalHotelCode = "EXP100";
        repository.Connection.ProviderMode = "EXPEDIA_CONNECT";
        repository.Connection.ReservationManagementMode = "BookingNotification";
        repository.Connection.CredentialReference = "vault://expedia/credentials";
        repository.Connection.WebhookSecretReference = null;
        repository.Connection.IsReservationImportEnabled = true;
        repository.Connection.AutoConfirmOtaBookings = true;
        repository.Connection.AutoCancelOnOtaCancellation = true;
        repository.Connection.AutoApplyOtaModifications = false;
        return repository;
    }

    private static OtaReservationImportService Service(FakeOtaRepository repository, IOtaProviderAdapter adapter) =>
        new(
            repository,
            new FakeOtaProviderFactory { Adapter = adapter },
            new OtaAriSyncService(repository),
            bookingImportService: new RecordingOtaBookingImportApplicationService());

    private static OtaReservationImportService FullService(FakeOtaRepository repository, IOtaProviderAdapter adapter) =>
        new(
            repository,
            new FakeOtaProviderFactory { Adapter = adapter },
            ariSyncService: new OtaAriSyncService(repository),
            modificationComparisonService: new OtaModificationComparisonService(),
            modificationRiskService: new OtaModificationRiskService(),
            modificationValidationService: new OtaModificationValidationService(repository),
            modificationApplyService: new OtaModificationApplyService(repository, new OtaModificationAriImpactService()),
            modificationMatchingService: new OtaModificationMatchingService(repository),
            bookingImportService: new RecordingOtaBookingImportApplicationService());

    private static OtaConnectionContext Context() => new()
    {
        OtaCode = "EXPEDIA",
        ExternalHotelCode = "EXP100",
        ProviderMode = "EXPEDIA_CONNECT",
        CredentialReference = "vault://expedia/credentials"
    };

    private static OtaBookingReferenceRecord Reference(FakeOtaRepository repository, string reservationId, Guid bookingId) => new()
    {
        OtaBookingReferenceId = Guid.NewGuid(),
        BookingId = bookingId,
        HotelId = repository.Connection.HotelId,
        OtaConnectionId = repository.Connection.OtaConnectionId,
        OtaChannelId = repository.Connection.OtaChannelId,
        ExternalReservationId = reservationId,
        CreatedOnUtc = DateTime.UtcNow
    };

    private static IReadOnlyDictionary<string, string> Headers(string eventId) =>
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["X-Expedia-Signature"] = "signature",
            ["X-Expedia-Hotel-Id"] = "EXP100",
            ["X-Expedia-Event-Id"] = eventId
        };

    private static string Payload(string reservationId, string? bookingStatus = null) =>
        bookingStatus is null
            ? $$$"""{"reservation":{"id":"{{{reservationId}}}","hotelId":"EXP100"}}"""
            : $$$"""{"reservation":{"id":"{{{reservationId}}}","hotelId":"EXP100","bookingStatus":"{{{bookingStatus}}}"}}""";

    private sealed class ExpediaActionAdapter : FakeOtaProviderAdapter
    {
        private readonly string _action;
        private readonly string _reservationId;
        private readonly string? _bookingStatus;

        public ExpediaActionAdapter(string action, string reservationId, string? bookingStatus = null)
        {
            _action = action;
            _reservationId = reservationId;
            _bookingStatus = bookingStatus;
        }

        public override Task<OtaWebhookParseResult> ParseWebhookAsync(OtaWebhookRequest request, CancellationToken cancellationToken = default) =>
            Task.FromResult(new OtaWebhookParseResult
            {
                Success = true,
                EventType = _action,
                ExternalReservationId = _reservationId,
                NormalizedPayloadJson = $$"""{"reservationAction":"{{_action}}","externalReservationId":"{{_reservationId}}","externalRoomTypeCode":"DLX","externalRatePlanCode":"BAR","checkInDate":"2026-06-01","checkoutDate":"2026-06-03","guestName":"Expedia Guest","currencyCode":"INR","bookingStatus":"{{_bookingStatus}}"}"""
            });
    }

    private sealed class ExpediaModificationAdapter : FakeOtaProviderAdapter
    {
        private readonly string _reservationId;
        private readonly string _messageId;
        private readonly DateTime _modifiedOnUtc;

        public ExpediaModificationAdapter(string reservationId, string messageId, DateTime modifiedOnUtc)
        {
            _reservationId = reservationId;
            _messageId = messageId;
            _modifiedOnUtc = modifiedOnUtc;
        }

        public override Task<OtaWebhookParseResult> ParseWebhookAsync(OtaWebhookRequest request, CancellationToken cancellationToken = default) =>
            Task.FromResult(new OtaWebhookParseResult
            {
                Success = true,
                EventType = "Modify",
                ExternalReservationId = _reservationId,
                EventId = _messageId,
                NormalizedPayloadJson = $$"""{"reservationAction":"Modify","externalReservationId":"{{_reservationId}}","externalMessageId":"{{_messageId}}","externalModifiedOnUtc":"{{_modifiedOnUtc:O}}","externalRoomTypeCode":"DLX","externalRatePlanCode":"BAR","guestName":"Expedia Guest","currencyCode":"INR","paymentCollectType":"ExpediaCollect","expediaBusinessModel":"ExpediaCollect","virtualCardStatus":"Updated"}"""
            });
    }
}
