using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class OtaCancellationModificationTests
{
    [Fact]
    public async Task CancellationWithoutBookingReferenceMovesToNeedsReview()
    {
        var repository = new FakeOtaRepository();
        var adapter = new FakeOtaProviderAdapterForAction("Cancel");
        var service = ImportService(repository, adapter);

        var result = await service.ReceiveWebhookAsync("BOOKING_COM", """{"reservation":{"id":"res-cancel","room_type_code":"DLX","rate_plan_code":"BAR"}}""", SignedHeaders());

        Assert.True(result.Accepted);
        Assert.Equal("NeedsReview", result.Status);
        Assert.Contains(repository.NeedsReview, item => item.ReviewReason.Contains("Cancellation", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task ModificationMovesToNeedsReview()
    {
        var repository = new FakeOtaRepository();
        var adapter = new FakeOtaProviderAdapterForAction("Modify");
        var service = ImportService(repository, adapter);

        var result = await service.ReceiveWebhookAsync("BOOKING_COM", """{"reservation":{"id":"res-mod","room_type_code":"DLX","rate_plan_code":"BAR"}}""", SignedHeaders());

        Assert.True(result.Accepted);
        Assert.Equal("NeedsReview", result.Status);
        Assert.Contains(repository.NeedsReview, item => item.ReviewReason.Contains("modification", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task EligibleCancellationQueuesAvailabilityAfterCommit()
    {
        var repository = new FakeOtaRepository();
        var bookingImport = new RecordingOtaBookingImportApplicationService();
        var service = ImportService(repository, new FakeOtaProviderAdapterForAction("Create", "res-cancel-ok"), bookingImport);
        await service.ReceiveWebhookAsync("BOOKING_COM", """{"reservation":{"id":"res-cancel-ok","room_type_code":"DLX","rate_plan_code":"BAR"}}""", SignedHeaders());
        var adapter = new FakeOtaProviderAdapterForAction("Cancel", "res-cancel-ok");
        service = ImportService(repository, adapter, bookingImport);

        var result = await service.ReceiveWebhookAsync("BOOKING_COM", """{"reservation":{"id":"res-cancel-ok","status":"cancelled"}}""", SignedHeaders());

        Assert.Equal("Processed", result.Status);
        Assert.Single(bookingImport.CancelRequests);
        Assert.Contains(repository.Queue, item => item.RelatedEntityType == "OtaCancellation");
    }

    [Fact]
    public async Task UnknownCancellationCreatesNeedsReviewWithoutAriQueue()
    {
        var repository = new FakeOtaRepository();
        var adapter = new FakeOtaProviderAdapterForAction("Cancel", "unknown-cancel");
        var service = ImportService(repository, adapter);

        var result = await service.ReceiveWebhookAsync("BOOKING_COM", """{"reservation":{"id":"unknown-cancel","status":"cancelled"}}""", SignedHeaders());

        Assert.Equal("NeedsReview", result.Status);
        Assert.Empty(repository.Queue);
    }

    [Fact]
    public async Task SafeModificationQueuesOldAndNewAvailabilityScopeWhenAutoApplyIsEnabled()
    {
        var repository = new FakeOtaRepository();
        repository.Connection.AutoApplyOtaModifications = true;
        var service = ImportService(repository, new FakeOtaProviderAdapterForAction("Create", "res-mod-safe"));
        await service.ReceiveWebhookAsync("BOOKING_COM", """{"reservation":{"id":"res-mod-safe","room_type_code":"DLX","rate_plan_code":"BAR"}}""", SignedHeaders());
        var adapter = new FakeOtaProviderAdapterForAction("Modify", "res-mod-safe");
        service = ImportService(repository, adapter);

        var result = await service.ReceiveWebhookAsync("BOOKING_COM", """{"reservation":{"id":"res-mod-safe","modified":true}}""", SignedHeaders());

        Assert.Equal("Processed", result.Status);
        Assert.Contains(repository.Queue, item => item.RelatedEntityType == "OtaModification");
    }

    [Fact]
    public async Task NeedsReviewResolutionQueuesAriOnlyForSafeResolution()
    {
        var repository = new FakeOtaRepository();
        var import = await repository.UpsertReservationImportAsync(new UpsertOtaReservationImportCommand
        {
            OtaConnectionId = repository.Connection.OtaConnectionId,
            HotelId = repository.Connection.HotelId,
            OtaChannelId = repository.Connection.OtaChannelId,
            ReservationAction = "Modify",
            ExternalReservationId = "needs-review-1",
            ImportStatus = "NeedsReview"
        });
        var review = await repository.CreateNeedsReviewAsync(new CreateOtaNeedsReviewCommand
        {
            HotelId = repository.Connection.HotelId,
            OtaConnectionId = repository.Connection.OtaConnectionId,
            OtaReservationImportId = import.OtaReservationImportId,
            ReviewReason = "Manual resolution required."
        });
        var service = new OtaNeedsReviewService(repository, ariSyncService: new OtaAriSyncService(repository));

        var resolved = await service.ResolveAsync(review.NeedsReviewItemId, new AtithiSuite.Application.DTOs.Distribution.OtaNeedsReviewResolutionRequest { ResolutionAction = "MarkResolved" }, Guid.Empty);

        Assert.True(resolved.Success);
        Assert.Contains("queued", resolved.Data!.AriQueueMessage!, StringComparison.OrdinalIgnoreCase);
        Assert.Single(repository.Queue);
    }

    private sealed class FakeOtaProviderAdapterForAction(string action, string? reservationId = null) : FakeOtaProviderAdapter
    {
        public override Task<OtaWebhookParseResult> ParseWebhookAsync(OtaWebhookRequest request, CancellationToken cancellationToken = default) =>
            Task.FromResult(new OtaWebhookParseResult
            {
                Success = true,
                EventId = $"evt-{action}",
                EventType = action,
                ExternalReservationId = reservationId ?? $"res-{action}",
                NormalizedPayloadJson = $"{{\"reservationAction\":\"{action}\",\"externalReservationId\":\"{reservationId ?? $"res-{action}"}\",\"externalRoomTypeCode\":\"DLX\",\"externalRatePlanCode\":\"BAR\",\"checkInDate\":\"2026-06-01\",\"checkoutDate\":\"2026-06-03\",\"guestName\":\"Ada Lovelace\",\"adults\":1,\"children\":0,\"currencyCode\":\"INR\"}}"
            });
    }

    private static Dictionary<string, string> SignedHeaders() => new()
    {
        ["X-Booking-Signature"] = "test",
        ["X-External-Hotel-Code"] = "H100"
    };

    private static OtaReservationImportService ImportService(
        FakeOtaRepository repository,
        IOtaProviderAdapter adapter,
        RecordingOtaBookingImportApplicationService? bookingImport = null) =>
        new(
            repository,
            new FakeOtaProviderFactory { Adapter = adapter },
            ariSyncService: new OtaAriSyncService(repository),
            bookingImportService: bookingImport ?? new RecordingOtaBookingImportApplicationService());
}
