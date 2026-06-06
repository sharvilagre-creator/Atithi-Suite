using System.Text.Json;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Distribution;
using Microsoft.Extensions.Options;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class GoMmtCancellationModificationTests
{
    [Fact]
    public async Task CancellationWithExistingFutureBookingProcessesAndQueuesAri()
    {
        var repository = Repository();
        repository.References.Add(Reference(repository, "MMT-CANCEL-1"));
        var service = Service(repository);

        var result = await service.ReceiveWebhookAsync("go-mmt", Payload("MMT-CANCEL-1", "evt-cancel-1", "BookingCancelled"), Headers("sig-cancel-1"));

        Assert.Equal("Processed", result.Status);
        Assert.Contains(repository.Queue, item => item.RelatedEntityType == "OtaCancellation");
    }

    [Theory]
    [InlineData("CheckedIn", "checked-in")]
    [InlineData("CheckedOut", "checked-out")]
    [InlineData("NoShow", "no-show")]
    [InlineData("Invoiced", "invoiced")]
    [InlineData("Disputed", "disputed")]
    [InlineData("Unknown", "unknown")]
    [InlineData("AlreadyCancelled", "already-cancelled")]
    public async Task CancellationWithUnsafeLifecycleRoutesToNeedsReview(string lifecycleStatus, string expectedReason)
    {
        var repository = Repository();
        repository.References.Add(Reference(repository, "MMT-CANCEL-RISK"));
        var service = Service(repository);

        var result = await service.ReceiveWebhookAsync("go-mmt", Payload("MMT-CANCEL-RISK", $"evt-{lifecycleStatus}", "BookingCancelled", lifecycleStatus: lifecycleStatus), Headers($"sig-{lifecycleStatus}"));

        Assert.Equal("NeedsReview", result.Status);
        Assert.Contains(repository.NeedsReview, item => item.ReviewReason.Contains("Go-MMT", StringComparison.OrdinalIgnoreCase) && item.ReviewReason.Contains(expectedReason, StringComparison.OrdinalIgnoreCase));
        Assert.Contains(repository.Errors, item => item.ErrorCode == "GO_MMT_CANCELLATION_LIFECYCLE_BLOCKED");
    }

    [Fact]
    public async Task DuplicateCancellationEventIsAcknowledgedBeforeRetryMutation()
    {
        var repository = Repository();
        repository.References.Add(Reference(repository, "MMT-CANCEL-DUP"));
        var service = Service(repository);

        await service.ReceiveWebhookAsync("go-mmt", Payload("MMT-CANCEL-DUP", "evt-cancel-dup", "BookingCancelled"), Headers("sig-1"));
        var duplicate = await service.ReceiveWebhookAsync("go-mmt", Payload("MMT-CANCEL-DUP", "evt-cancel-dup", "BookingCancelled"), Headers("sig-2"));

        Assert.Equal("Duplicate", duplicate.Status);
        Assert.Single(repository.Imports);
        Assert.Single(repository.Queue);
    }

    [Fact]
    public async Task DuplicateCancellationPayloadHashIsAcknowledgedBeforeImportMutation()
    {
        var repository = Repository();
        repository.References.Add(Reference(repository, "MMT-CANCEL-HASH"));
        var service = Service(repository);
        var payload = PayloadWithoutEventId("MMT-CANCEL-HASH", "BookingCancelled");

        await service.ReceiveWebhookAsync("go-mmt", payload, Headers("sig-hash-1"));
        var duplicate = await service.ReceiveWebhookAsync("go-mmt", payload, Headers("sig-hash-2"));

        Assert.Equal("Duplicate", duplicate.Status);
        Assert.Single(repository.Imports);
        Assert.Single(repository.Queue);
        Assert.Equal(2, repository.WebhookEvents.Count);
        Assert.Equal("Duplicate", repository.WebhookEvents[^1].ProcessingStatus);
    }

    [Fact]
    public async Task RetryingProcessedCancellationReusesExistingAriQueueItem()
    {
        var repository = Repository();
        repository.References.Add(Reference(repository, "MMT-CANCEL-RETRY"));
        var service = Service(repository);

        var received = await service.ReceiveWebhookAsync("go-mmt", Payload("MMT-CANCEL-RETRY", "evt-cancel-retry", "BookingCancelled"), Headers("sig-retry"));
        var retried = await service.RetryImportAsync(received.ReservationImportId!.Value, Guid.NewGuid());

        Assert.True(retried.Success);
        Assert.Equal("Processed", retried.Data!.ImportStatus);
        Assert.Single(repository.Imports);
        Assert.Single(repository.Queue);
    }

    [Fact]
    public async Task CancellationWithoutMatchingBookingCreatesGoMmtErrorCenterCode()
    {
        var repository = Repository();
        var service = Service(repository);

        var result = await service.ReceiveWebhookAsync("go-mmt", Payload("MMT-CANCEL-MISSING", "evt-cancel-missing", "BookingCancelled"), Headers("sig-missing"));

        Assert.Equal("NeedsReview", result.Status);
        Assert.Contains(repository.Errors, item => item.ErrorCode == "GO_MMT_CANCELLATION_BOOKING_NOT_FOUND" && item.ErrorSource == "Cancellation");
    }

    [Fact]
    public void Parser_NormalizesGoMmtModificationFields()
    {
        var parser = new GoMmtResponseParser();

        var parsed = parser.ParseWebhook(new OtaWebhookRequest
        {
            RawPayload = """
            {
              "eventType": "BookingModified",
              "bookingId": "MMT-MOD-1",
              "eventId": "mod-msg-1",
              "modifiedOnUtc": "2026-06-02T10:30:00Z",
              "brand": "MakeMyTrip",
              "roomTypeCode": "DLX",
              "ratePlanCode": "BAR",
              "packageCode": "PKG-BF",
              "guestName": "Ada Lovelace",
              "guestEmail": "ada@example.com",
              "guestMobile": "9999999999",
              "specialRequest": "Late arrival",
              "checkInDate": "2026-06-10",
              "checkOutDate": "2026-06-12",
              "adults": 2,
              "children": 1,
              "bookingAmount": 7200,
              "payment": { "collectType": "OTACollect" },
              "paymentStatus": "Paid",
              "invoiceStatus": "Pending",
              "myBiz": true,
              "myPartner": false,
              "cancellationPolicyCode": "FLEX"
            }
            """,
            Headers = new Dictionary<string, string>()
        });

        Assert.True(parsed.Success);
        using var document = JsonDocument.Parse(parsed.NormalizedPayloadJson!);
        var root = document.RootElement;
        Assert.Equal("Modify", root.GetProperty("reservationAction").GetString());
        Assert.Equal("mod-msg-1", root.GetProperty("externalMessageId").GetString());
        Assert.Equal("2026-06-02T10:30:00Z", root.GetProperty("externalModifiedOnUtc").GetDateTime().ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ"));
        Assert.Equal("ada@example.com", root.GetProperty("guestEmail").GetString());
        Assert.Equal("9999999999", root.GetProperty("guestMobile").GetString());
        Assert.Equal("2026-06-10", root.GetProperty("checkInDate").GetString());
        Assert.Equal("2026-06-12", root.GetProperty("checkoutDate").GetString());
        Assert.Equal("DLX", root.GetProperty("externalRoomTypeCode").GetString());
        Assert.Equal("BAR", root.GetProperty("externalRatePlanCode").GetString());
        Assert.Equal("PKG-BF", root.GetProperty("externalPackageCode").GetString());
        Assert.Equal(2, root.GetProperty("adults").GetInt32());
        Assert.Equal(1, root.GetProperty("children").GetInt32());
        Assert.Equal(7200m, root.GetProperty("totalAmount").GetDecimal());
        Assert.Equal("Late arrival", root.GetProperty("specialRequest").GetString());
        Assert.Equal("OTACollect", root.GetProperty("paymentCollectType").GetString());
        Assert.Equal("Paid", root.GetProperty("goMmtPaymentStatus").GetString());
        Assert.Equal("Pending", root.GetProperty("goMmtInvoiceStatus").GetString());
        Assert.True(root.GetProperty("isMyBizBooking").GetBoolean());
        Assert.False(root.GetProperty("isMyPartnerBooking").GetBoolean());
        Assert.Equal("FLEX", root.GetProperty("cancellationPolicyCode").GetString());
    }

    [Fact]
    public void Comparison_EmitsGoMmtPackagePaymentCorporateInvoiceAndPolicyChanges()
    {
        var service = new OtaModificationComparisonService();

        var result = service.Compare(ModificationImport(), Reference(Repository(), "MMT-MOD-2"));

        Assert.Contains(result.Changes, change => change.FieldName == "ExternalPackageCode");
        Assert.Contains(result.Changes, change => change.FieldName == "GoMmtPaymentStatus");
        Assert.Contains(result.Changes, change => change.FieldName == "GoMmtInvoiceStatus");
        Assert.Contains(result.Changes, change => change.FieldName == "IsMyBizBooking");
        Assert.Contains(result.Changes, change => change.FieldName == "CancellationPolicyCode");
    }

    private static OtaReservationImportService Service(FakeOtaRepository repository) =>
        new(
            repository,
            new FakeOtaProviderFactory { Adapter = new GoMmtAdapter(Auth(), AriClient(), BookingClient(), new GoMmtResponseParser()) },
            new OtaAriSyncService(repository),
            bookingImportService: new RecordingOtaBookingImportApplicationService());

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
        repository.Connection.AutoCancelOnOtaCancellation = true;
        repository.Connection.IsReservationImportEnabled = true;
        repository.Connection.Status = "Active";
        return repository;
    }

    private static OtaBookingReferenceRecord Reference(FakeOtaRepository repository, string reservationId) => new()
    {
        OtaBookingReferenceId = Guid.NewGuid(),
        BookingId = Guid.NewGuid(),
        HotelId = repository.Connection.HotelId,
        OtaConnectionId = repository.Connection.OtaConnectionId,
        OtaChannelId = repository.Connection.OtaChannelId,
        OtaBookingBrandId = 10,
        BrandCode = "MAKEMYTRIP",
        ExternalReservationId = reservationId,
        CreatedOnUtc = DateTime.UtcNow
    };

    private static OtaReservationImportRecord ModificationImport() => new()
    {
        OtaReservationImportId = Guid.NewGuid(),
        OtaConnectionId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
        HotelId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
        OtaChannelId = 4,
        ReservationAction = "Modify",
        ExternalReservationId = "MMT-MOD-2",
        ExternalRoomTypeCode = "DLX",
        ExternalRatePlanCode = "BAR",
        CheckInDate = new DateOnly(2026, 6, 10),
        CheckoutDate = new DateOnly(2026, 6, 12),
        Adults = 1,
        Children = 0,
        GuestName = "Ada Lovelace",
        TotalAmount = 5000,
        CurrencyCode = "INR",
        PaymentCollectType = "HotelCollect",
        GoMmtPaymentStatus = "Pending",
        GoMmtInvoiceStatus = "NotRequired",
        IsMyBizBooking = false,
        NormalizedPayloadJson = """
        {
          "reservationAction":"Modify",
          "externalReservationId":"MMT-MOD-2",
          "externalPackageCode":"PKG-BF",
          "goMmtPaymentStatus":"Paid",
          "goMmtInvoiceStatus":"Pending",
          "isMyBizBooking":true,
          "cancellationPolicyCode":"FLEX",
          "totalAmount":7000,
          "currencyCode":"INR"
        }
        """
    };

    private static Dictionary<string, string> Headers(string signature) => new()
    {
        ["X-GoMmt-Signature"] = signature,
        ["X-External-Hotel-Code"] = "GOMMT100"
    };

    private static string Payload(string bookingId, string eventId, string eventType, string lifecycleStatus = "Confirmed") =>
        $$"""
        {
          "hotelCode": "GOMMT100",
          "eventId": "{{eventId}}",
          "eventType": "{{eventType}}",
          "bookingId": "{{bookingId}}",
          "brand": "MakeMyTrip",
          "roomTypeCode": "DLX",
          "ratePlanCode": "BAR",
          "checkInDate": "2026-06-10",
          "checkOutDate": "2026-06-12",
          "guestName": "Ada Lovelace",
          "bookingAmount": 5000,
          "currencyCode": "INR",
          "lifecycleStatus": "{{lifecycleStatus}}",
          "payment": { "collectType": "HotelCollect" }
        }
        """;

    private static string PayloadWithoutEventId(string bookingId, string eventType) =>
        $$"""
        {
          "hotelCode": "GOMMT100",
          "eventType": "{{eventType}}",
          "bookingId": "{{bookingId}}",
          "brand": "MakeMyTrip",
          "roomTypeCode": "DLX",
          "ratePlanCode": "BAR",
          "checkInDate": "2026-06-10",
          "checkOutDate": "2026-06-12",
          "guestName": "Ada Lovelace",
          "bookingAmount": 5000,
          "currencyCode": "INR",
          "lifecycleStatus": "Confirmed",
          "payment": { "collectType": "HotelCollect" }
        }
        """;

    private static GoMmtAuthService Auth() => new(Options.Create(new GoMmtOptions()));
    private static GoMmtAriClient AriClient() => new(Options.Create(new GoMmtOptions()), new GoMmtPayloadBuilder());
    private static GoMmtBookingClient BookingClient() => new(Options.Create(new GoMmtOptions()));
}
