using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class ExpediaImportIdempotencyTests
{
    [Fact]
    public async Task ReceiveWebhook_DuplicateExternalReservationDoesNotCreateSecondBookingReferenceOrAriQueue()
    {
        var repository = ExpediaRepository();
        var service = Service(repository, new ExpediaCreateAdapter("EXP-IDEMP-1", "evt-1"));

        var first = await service.ReceiveWebhookAsync("expedia", Payload("EXP-IDEMP-1"), Headers("evt-1"));
        var duplicate = await service.ReceiveWebhookAsync("expedia", Payload("EXP-IDEMP-1"), Headers("evt-2"));

        Assert.Equal("Processed", first.Status);
        Assert.Equal("Duplicate", duplicate.Status);
        Assert.Single(repository.Imports);
        Assert.Single(repository.References);
        Assert.Single(repository.Queue);
    }

    [Fact]
    public async Task ReceiveWebhook_DuplicateExpediaEventIdIsAcknowledgedBeforeImportMutation()
    {
        var repository = ExpediaRepository();
        var service = Service(repository, new ExpediaCreateAdapter("EXP-EVENT-1", "evt-expedia-repeat"));

        await service.ReceiveWebhookAsync("expedia", Payload("EXP-EVENT-1"), Headers("evt-expedia-repeat"));
        var duplicate = await service.ReceiveWebhookAsync("expedia", Payload("EXP-EVENT-2"), Headers("evt-expedia-repeat"));

        Assert.Equal("Duplicate", duplicate.Status);
        Assert.Single(repository.Imports);
        Assert.Contains(repository.WebhookEvents, item => item.EventId == "evt-expedia-repeat" && item.IsDuplicate);
    }

    [Fact]
    public async Task ReceiveWebhook_DuplicatePayloadHashIsAcknowledgedWhenProviderEventIdIsMissing()
    {
        var repository = ExpediaRepository();
        var service = Service(repository, new ExpediaCreateAdapter("EXP-HASH-1", null));
        var rawPayload = Payload("EXP-HASH-1");

        await service.ReceiveWebhookAsync("expedia", rawPayload, Headers(eventId: null));
        var duplicate = await service.ReceiveWebhookAsync("expedia", rawPayload, Headers(eventId: null));

        Assert.Equal("Duplicate", duplicate.Status);
        Assert.Single(repository.Imports);
        Assert.Contains(repository.WebhookEvents, item => item.PayloadHash is not null && item.IsDuplicate);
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
        return repository;
    }

    private static OtaReservationImportService Service(FakeOtaRepository repository, IOtaProviderAdapter adapter) =>
        new(
            repository,
            new FakeOtaProviderFactory { Adapter = adapter },
            new OtaAriSyncService(repository),
            bookingImportService: new RecordingOtaBookingImportApplicationService());

    private static IReadOnlyDictionary<string, string> Headers(string? eventId) =>
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["X-Expedia-Signature"] = "signature",
            ["X-Expedia-Hotel-Id"] = "EXP100",
            ["X-Expedia-Event-Id"] = eventId ?? string.Empty
        };

    private static string Payload(string reservationId) => $$$"""{"reservation":{"id":"{{{reservationId}}}","hotelId":"EXP100"}}""";

    private sealed class ExpediaCreateAdapter : FakeOtaProviderAdapter
    {
        private readonly string _reservationId;
        private readonly string? _eventId;

        public ExpediaCreateAdapter(string reservationId, string? eventId)
        {
            _reservationId = reservationId;
            _eventId = eventId;
        }

        public override Task<OtaWebhookParseResult> ParseWebhookAsync(OtaWebhookRequest request, CancellationToken cancellationToken = default) =>
            Task.FromResult(new OtaWebhookParseResult
            {
                Success = true,
                EventId = _eventId,
                EventType = "Create",
                ExternalReservationId = _reservationId,
                NormalizedPayloadJson = $$"""{"reservationAction":"Create","externalReservationId":"{{_reservationId}}","externalRoomTypeCode":"DLX","externalRatePlanCode":"BAR","checkInDate":"2026-06-01","checkoutDate":"2026-06-03","guestName":"Expedia Guest","adults":1,"children":0,"currencyCode":"INR","paymentCollectType":"ExpediaCollect","providerConfirmationStatus":"NotRequired"}"""
            });
    }
}
