using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Distribution;
using Microsoft.Extensions.Options;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class GoMmtImportIdempotencyTests
{
    [Fact]
    public async Task ReceiveWebhook_DuplicateGoMmtReservationKeepsSingleBookingReferenceAndBrand()
    {
        var repository = Repository();
        var service = Service(repository);

        var first = await service.ReceiveWebhookAsync("go-mmt", Payload("MMT-IDEMP-1", "evt-1", "MakeMyTrip"), Headers("sig-1"));
        var duplicate = await service.ReceiveWebhookAsync("go-mmt", Payload("MMT-IDEMP-1", "evt-2", "MakeMyTrip"), Headers("sig-2"));

        Assert.Equal("Processed", first.Status);
        Assert.Equal("Duplicate", duplicate.Status);
        var reference = Assert.Single(repository.References);
        Assert.Equal(10, reference.OtaBookingBrandId);
        Assert.Equal("MAKEMYTRIP", reference.BrandCode);
        var import = Assert.Single(repository.Imports);
        Assert.Equal(10, import.OtaBookingBrandId);
        Assert.Equal("MAKEMYTRIP", import.BrandCode);
        Assert.Equal("https://voucher.example/MMT-IDEMP-1", import.GoMmtBookingVoucherUrl);
        Assert.Equal("Paid", import.GoMmtPaymentStatus);
    }

    [Fact]
    public async Task ReceiveWebhook_DuplicateGoMmtEventIdIsAcknowledgedBeforeImportMutation()
    {
        var repository = Repository();
        var service = Service(repository);

        await service.ReceiveWebhookAsync("go-mmt", Payload("GI-IDEMP-1", "evt-repeat", "goibibo"), Headers("sig-1"));
        var duplicate = await service.ReceiveWebhookAsync("go-mmt", Payload("GI-IDEMP-2", "evt-repeat", "goibibo"), Headers("sig-2"));

        Assert.Equal("Duplicate", duplicate.Status);
        Assert.Single(repository.Imports);
        Assert.Single(repository.References);
        Assert.Contains(repository.WebhookEvents, item => item.EventId == "evt-repeat" && item.IsDuplicate);
    }

    [Fact]
    public async Task ReceiveWebhook_MissingGoMmtSignatureFailsBeforeImportMutation()
    {
        var repository = Repository();
        WebhookTestSignatures.ConfigureSecret();
        repository.Connection.WebhookSecretReference = WebhookTestSignatures.SecretReference;
        var service = Service(repository);

        var result = await service.ReceiveWebhookAsync("go-mmt", Payload("MMT-NOSIG-1", "evt-nosig", "MakeMyTrip"), Headers(signature: null));

        Assert.False(result.Accepted);
        Assert.Equal("Failed", result.Status);
        Assert.Empty(repository.Imports);
        Assert.Contains(repository.WebhookEvents, item => item.SignatureHeader is null && item.ProcessingStatus == "Failed");
    }

    [Fact]
    public async Task ReceiveWebhook_ValidGoMmtSignatureProcessesConfiguredSecret()
    {
        var repository = Repository();
        repository.Connection.WebhookSecretReference = WebhookTestSignatures.SecretReference;
        var service = Service(repository);
        var payload = Payload("MMT-SIGNED-1", "evt-signed", "MakeMyTrip");

        var result = await service.ReceiveWebhookAsync("go-mmt", payload, Headers(WebhookTestSignatures.Hmac(payload)));

        Assert.Equal("Processed", result.Status);
        Assert.Contains(repository.WebhookEvents, item => item.EventId == "evt-signed" && item.IsSignatureVerified);
        Assert.Single(repository.Imports);
    }

    [Fact]
    public async Task ReceiveWebhook_InvalidGoMmtSignatureFailsBeforeImportMutation()
    {
        var repository = Repository();
        WebhookTestSignatures.ConfigureSecret();
        repository.Connection.WebhookSecretReference = WebhookTestSignatures.SecretReference;
        var service = Service(repository);
        var payload = Payload("MMT-BADSIG-1", "evt-badsig", "MakeMyTrip");

        var result = await service.ReceiveWebhookAsync("go-mmt", payload, Headers("not-a-valid-signature"));

        Assert.False(result.Accepted);
        Assert.Equal("Failed", result.Status);
        Assert.Empty(repository.Imports);
        Assert.Contains(repository.WebhookEvents, item => item.EventId == "evt-badsig" && !item.IsSignatureVerified && item.ProcessingStatus == "Failed");
    }

    [Fact]
    public async Task ReceiveWebhook_StoresGoMmtRawPayloadAndHeadersSafely()
    {
        var repository = Repository();
        var service = Service(repository);

        await service.ReceiveWebhookAsync("go-mmt", Payload("MMT-RAW-1", "evt-raw", "MakeMyTrip"), Headers("sig-raw"));

        var webhook = Assert.Single(repository.WebhookEvents);
        Assert.Contains("MMT-RAW-1", webhook.RawPayload, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("X-GoMmt-Signature", webhook.HeadersJson, StringComparison.OrdinalIgnoreCase);
        var import = Assert.Single(repository.Imports);
        Assert.Contains("MMT-RAW-1", import.RawPayloadJson, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ReceiveWebhook_CreatesSettlementAndInvoiceTrackingForEligibleGoMmtBooking()
    {
        var repository = Repository();
        var service = Service(repository);

        var result = await service.ReceiveWebhookAsync("go-mmt", Payload("MMT-FIN-1", "evt-fin", "MakeMyTrip", myBiz: true), Headers("sig-fin"));

        Assert.Equal("Processed", result.Status);
        var settlement = Assert.Single(repository.GoMmtSettlements);
        Assert.Equal("MMT-FIN-1", settlement.ExternalReservationId);
        Assert.Equal("OTACollect", settlement.PaymentCollectType);
        Assert.Equal("MAKEMYTRIP", settlement.BrandCode);
        var invoice = Assert.Single(repository.GoMmtInvoiceUploads);
        Assert.Equal("MMT-FIN-1", invoice.ExternalReservationId);
        Assert.Equal("Pending", invoice.UploadStatus);
        Assert.Equal("MAKEMYTRIP", invoice.BrandCode);
    }

    [Fact]
    public async Task ReceiveWebhook_UnknownGoMmtBrandRoutesToNeedsReviewAndErrorCenter()
    {
        var repository = Repository();
        var service = Service(repository);

        var result = await service.ReceiveWebhookAsync("go-mmt", Payload("MMT-UNKNOWN-1", "evt-unknown", "unknown ota"), Headers("sig-unknown"));

        Assert.Equal("NeedsReview", result.Status);
        var import = Assert.Single(repository.Imports);
        Assert.Equal("NeedsReview", import.ImportStatus);
        Assert.Contains("brand is unknown", import.NeedsReviewReason, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(repository.Errors, error => error.ErrorCode == "GO_MMT_BRAND_UNKNOWN");
    }

    [Fact]
    public async Task ReceiveWebhook_DisabledGoMmtBrandRoutesToNeedsReview()
    {
        var repository = Repository();
        repository.GoMmtSettings = Settings(repository);
        repository.GoMmtSettings.EnableMakeMyTrip = false;
        var service = Service(repository);

        var result = await service.ReceiveWebhookAsync("go-mmt", Payload("MMT-DISABLED-1", "evt-disabled", "MakeMyTrip"), Headers("sig-disabled"));

        Assert.Equal("NeedsReview", result.Status);
        Assert.Contains(repository.NeedsReview, item => item.ReviewReason.Contains("disabled", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(repository.Errors, error => error.ErrorCode == "GO_MMT_BRAND_DISABLED");
    }

    [Fact]
    public async Task ReceiveWebhook_DefaultBrandModeUsesEnabledBrand()
    {
        var repository = Repository();
        repository.GoMmtSettings = Settings(repository);
        repository.GoMmtSettings.BrandMappingMode = "DefaultBrand";
        repository.GoMmtSettings.EnableMakeMyTrip = false;
        repository.GoMmtSettings.EnableGoibibo = true;
        var service = Service(repository);

        var result = await service.ReceiveWebhookAsync("go-mmt", Payload("GI-DEFAULT-1", "evt-default", "unknown ota"), Headers("sig-default"));

        Assert.Equal("Processed", result.Status);
        var reference = Assert.Single(repository.References);
        Assert.Equal(11, reference.OtaBookingBrandId);
        Assert.Equal("GOIBIBO", reference.BrandCode);
    }

    [Fact]
    public async Task ReceiveWebhook_PublishesGoMmtBookingNotificationWithLinks()
    {
        var repository = Repository();
        var notifications = new RecordingNotifications();
        var service = Service(repository, notifications);

        await service.ReceiveWebhookAsync("go-mmt", Payload("MMT-NOTIFY-1", "evt-notify", "MakeMyTrip"), Headers("sig-notify"));

        var notification = Assert.Single(notifications.Events);
        Assert.Equal("GO_MMT_BOOKING_IMPORTED", notification.EventCode);
        Assert.Equal("OtaReservationImport", notification.RelatedEntityType);
        Assert.Equal("/distribution/ota-imports/" + repository.Imports.Single().OtaReservationImportId, notification.Variables["ImportLink"]);
        Assert.StartsWith("/booking-operations/bookings/", notification.Variables["BookingLink"]);
    }

    private static OtaReservationImportService Service(FakeOtaRepository repository, INotificationEventPublisher? notifications = null) =>
        new(
            repository,
            new FakeOtaProviderFactory { Adapter = new GoMmtAdapter(Auth(), AriClient(), BookingClient(), new GoMmtResponseParser()) },
            new OtaAriSyncService(repository),
            notificationPublisher: notifications,
            bookingImportService: new RecordingOtaBookingImportApplicationService());

    private static GoMmtAuthService Auth() => new(Options.Create(new GoMmtOptions()));
    private static GoMmtAriClient AriClient() => new(Options.Create(new GoMmtOptions()), new GoMmtPayloadBuilder());
    private static GoMmtBookingClient BookingClient() => new(Options.Create(new GoMmtOptions()));

    private static FakeOtaRepository Repository()
    {
        var repository = new FakeOtaRepository();
        repository.Connection.OtaChannelId = 4;
        repository.Connection.ChannelCode = "GO_MMT";
        repository.Connection.ChannelName = "MakeMyTrip / Goibibo";
        repository.Connection.ExternalHotelCode = "GOMMT100";
        repository.Connection.CredentialReference = "vault://go-mmt/token";
        repository.Connection.WebhookSecretReference = null;
        repository.Connection.ProviderMode = "Manual";
        repository.Connection.IsReservationImportEnabled = true;
        repository.Connection.Status = "Active";
        return repository;
    }

    private static GoMmtConnectionSettingsRecord Settings(FakeOtaRepository repository) => new()
    {
        OtaConnectionId = repository.Connection.OtaConnectionId,
        HotelId = repository.Connection.HotelId,
        OtaChannelId = repository.Connection.OtaChannelId,
        ChannelCode = "GO_MMT",
        ExternalHotelCode = repository.Connection.ExternalHotelCode,
        ConnectionStatus = repository.Connection.Status,
        ProviderMode = repository.Connection.ProviderMode ?? "Manual",
        BrandMappingMode = "PayloadBrand",
        AccessTokenReference = repository.Connection.CredentialReference,
        EnableMakeMyTrip = true,
        EnableGoibibo = true,
        BookingImportEnabled = true,
        SettlementImportEnabled = true,
        ManualGstTrackingEnabled = true
    };

    private static Dictionary<string, string> Headers(string? signature) =>
        string.IsNullOrWhiteSpace(signature)
            ? new Dictionary<string, string> { ["X-External-Hotel-Code"] = "GOMMT100" }
            : new Dictionary<string, string>
            {
                ["X-GoMmt-Signature"] = signature,
                ["X-External-Hotel-Code"] = "GOMMT100"
            };

    private static string Payload(string bookingId, string eventId, string brand, bool myBiz = false) =>
        $$"""
        {
          "hotelCode": "GOMMT100",
          "eventId": "{{eventId}}",
          "eventType": "BookingCreated",
          "bookingId": "{{bookingId}}",
          "bookingCode": "{{bookingId}}-VCH",
          "brand": "{{brand}}",
          "voucherUrl": "https://voucher.example/{{bookingId}}",
          "roomTypeCode": "DLX",
          "ratePlanCode": "BAR",
          "checkInDate": "2026-06-10",
          "checkOutDate": "2026-06-12",
          "guestName": "Ada Lovelace",
          "adults": 1,
          "children": 0,
          "bookingAmount": 5000,
          "currencyCode": "INR",
          "paymentStatus": "Paid",
          "invoiceStatus": "Pending",
          "myBiz": {{myBiz.ToString().ToLowerInvariant()}},
          "payment": { "collectType": "OTA Collect" }
        }
        """;

    private sealed class RecordingNotifications : INotificationEventPublisher
    {
        public List<NotificationEventPayload> Events { get; } = [];

        public Task PublishAsync(NotificationEventPayload payload, CancellationToken cancellationToken = default)
        {
            Events.Add(payload);
            return Task.CompletedTask;
        }
    }
}
