using System.Text.Json;
using AtithiSuite.Application.DTOs.Availability;
using AtithiSuite.Application.DTOs.Booking;
using AtithiSuite.Application.DTOs.Customer;
using AtithiSuite.Application.DTOs.Payments;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AtithiSuite.API.Tests.Customer;

public sealed class CustomerCancellationServiceTests
{
    private static readonly Guid ActorUserId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid BookingId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid HotelId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
    private static readonly byte[] OriginalRowVersion = [1, 2, 3, 4, 5, 6, 7, 8];
    private static readonly byte[] CancelledRowVersion = [8, 7, 6, 5, 4, 3, 2, 1];

    [Fact]
    public async Task QuoteCancellationAsync_MapsPolicyQuoteForOwnedBooking()
    {
        var context = TestContext.Create();

        var result = await context.Service.QuoteCancellationAsync(BookingId, new CustomerCancellationQuoteRequest
        {
            CancellationReason = " Guest plan changed "
        }, ActorUserId);

        Assert.True(result.CancellationAllowed);
        Assert.Equal(BookingId, result.BookingId);
        Assert.Equal("BK-1001", result.BookingNumber);
        Assert.Equal(250m, result.CancellationCharge);
        Assert.Equal(1750m, result.RefundDueAmount);
        Assert.Equal(RowVersion(OriginalRowVersion), result.RowVersion);
        Assert.Equal("Guest plan changed", context.Lifecycle.LastQuoteRequest?.CancellationReason);
        Assert.Equal(1, context.Lifecycle.QuoteCallCount);
    }

    [Fact]
    public async Task CancelAsync_CancelsEligibleBookingReturnsRefundAndQueuesNotification()
    {
        var context = TestContext.Create();

        var result = await context.Service.CancelAsync(BookingId, new CustomerCancelBookingRequest
        {
            RowVersion = RowVersion(OriginalRowVersion),
            CancellationReason = " Guest plan changed ",
            CancellationRemarks = " Please process refund "
        }, ActorUserId);

        Assert.Equal("Cancelled", result.BookingStatus);
        Assert.Equal("RefundDue", result.PaymentStatus);
        Assert.Equal(1750m, result.RefundDueAmount);
        Assert.Equal(RowVersion(CancelledRowVersion), result.RowVersion);
        Assert.Equal(1, context.Lifecycle.CancelCallCount);
        Assert.Equal("Guest plan changed", context.Lifecycle.LastCancelRequest?.CancellationReason);
        Assert.Equal("Please process refund", context.Lifecycle.LastCancelRequest?.CancellationRemarks);
        Assert.Single(context.Notifications.Payloads);
        Assert.Equal("BookingCancelled", context.Notifications.Payloads[0].EventCode);
        Assert.Equal(BookingId, context.Notifications.Payloads[0].RelatedEntityId);
    }

    [Fact]
    public async Task CancellationAsync_DeniesNonOwnerBeforeLifecycleCall()
    {
        var context = TestContext.Create();
        context.Repository.Booking = null;

        await Assert.ThrowsAsync<CustomerApiNotFoundException>(() =>
            context.Service.QuoteCancellationAsync(BookingId, new CustomerCancellationQuoteRequest { CancellationReason = "Change" }, ActorUserId));
        await Assert.ThrowsAsync<CustomerApiNotFoundException>(() =>
            context.Service.CancelAsync(BookingId, new CustomerCancelBookingRequest { RowVersion = RowVersion(OriginalRowVersion), CancellationReason = "Change" }, ActorUserId));

        Assert.Equal(0, context.Lifecycle.QuoteCallCount);
        Assert.Equal(0, context.Lifecycle.CancelCallCount);
    }

    [Theory]
    [InlineData("CheckedIn")]
    [InlineData("CheckedOut")]
    [InlineData("Cancelled")]
    public async Task CancelAsync_DeniesClosedStatusesWithoutLifecycleMutation(string bookingStatus)
    {
        var context = TestContext.Create();
        context.Repository.Booking!.BookingStatus = bookingStatus;

        var exception = await Assert.ThrowsAsync<CustomerApiConflictException>(() =>
            context.Service.CancelAsync(BookingId, new CustomerCancelBookingRequest
            {
                RowVersion = RowVersion(OriginalRowVersion),
                CancellationReason = "Change"
            }, ActorUserId));

        Assert.Contains("cannot be cancelled", exception.Message);
        Assert.Equal(0, context.Lifecycle.CancelCallCount);
    }

    [Fact]
    public async Task QuoteCancellationAsync_ReturnsSafeDeniedQuoteForClosedStatus()
    {
        var context = TestContext.Create();
        context.Repository.Booking!.BookingStatus = "CheckedIn";

        var result = await context.Service.QuoteCancellationAsync(BookingId, new CustomerCancellationQuoteRequest
        {
            CancellationReason = "Change"
        }, ActorUserId);

        Assert.False(result.CancellationAllowed);
        Assert.Equal("CheckedIn", result.BookingStatus);
        Assert.Equal("Booking status does not allow cancellation.", result.DenialReason);
        Assert.Equal(0, context.Lifecycle.QuoteCallCount);
    }

    [Fact]
    public async Task CancelAsync_MapsStaleRowVersionToCustomerConflict()
    {
        var context = TestContext.Create();
        context.Lifecycle.CancelException = new BookingLifecycleConflictException("Booking was updated by another user.");

        var exception = await Assert.ThrowsAsync<CustomerApiConflictException>(() =>
            context.Service.CancelAsync(BookingId, new CustomerCancelBookingRequest
            {
                RowVersion = RowVersion(OriginalRowVersion),
                CancellationReason = "Change"
            }, ActorUserId));

        Assert.Contains("updated", exception.Message);
        Assert.Equal(1, context.Lifecycle.CancelCallCount);
    }

    [Fact]
    public async Task CancelAsync_RejectsCustomerOverrideFieldsBeforeLifecycleMutation()
    {
        var context = TestContext.Create();

        var exception = await Assert.ThrowsAsync<CustomerApiValidationException>(() =>
            context.Service.CancelAsync(BookingId, new CustomerCancelBookingRequest
            {
                RowVersion = RowVersion(OriginalRowVersion),
                CancellationReason = "Change",
                AdditionalData = new Dictionary<string, JsonElement>
                {
                    ["refundDueAmount"] = JsonSerializer.SerializeToElement(999m),
                    ["inventoryRelease"] = JsonSerializer.SerializeToElement(false)
                }
            }, ActorUserId));

        Assert.Contains("admin/internal", exception.Errors["request"][0]);
        Assert.Equal(0, context.Lifecycle.CancelCallCount);
    }

    [Fact]
    public async Task QuoteCancellationAsync_ReturnsSafeDeniedQuoteForPolicyDenial()
    {
        var context = TestContext.Create();
        context.Lifecycle.QuoteException = new BookingLifecycleValidationException(
            "Cancellation/no-show policy is not active.",
            new Dictionary<string, string[]> { ["policy"] = ["Policy must be active."] });

        var result = await context.Service.QuoteCancellationAsync(BookingId, new CustomerCancellationQuoteRequest
        {
            CancellationReason = "Change"
        }, ActorUserId);

        Assert.False(result.CancellationAllowed);
        Assert.Equal("Cancellation/no-show policy is not active.", result.DenialReason);
        Assert.Equal(1, context.Lifecycle.QuoteCallCount);
    }

    private static string RowVersion(byte[] value) => Convert.ToBase64String(value);

    private sealed class TestContext
    {
        public required CustomerBookingService Service { get; init; }
        public required RecordingCustomerBookingRepository Repository { get; init; }
        public required RecordingLifecycleService Lifecycle { get; init; }
        public required RecordingNotifications Notifications { get; init; }

        public static TestContext Create()
        {
            var repository = new RecordingCustomerBookingRepository();
            var lifecycle = new RecordingLifecycleService(repository);
            var notifications = new RecordingNotifications();
            var service = new CustomerBookingService(
                repository,
                new FixedScopeService(),
                new ThrowingAvailabilitySearchService(),
                new ThrowingBookingQuoteService(),
                new ThrowingReservationService(),
                lifecycle,
                notifications,
                new ThrowingPaymentGatewayApplicationService(),
                NullLogger<CustomerBookingService>.Instance);

            return new TestContext
            {
                Service = service,
                Repository = repository,
                Lifecycle = lifecycle,
                Notifications = notifications
            };
        }
    }

    private sealed class FixedScopeService : ICustomerIdentityScopeService
    {
        public Task<CustomerIdentityScopeRecord> ResolveAsync(Guid userId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new CustomerIdentityScopeRecord
            {
                UserId = userId,
                CustomerAccountId = Guid.Parse("ffffffff-ffff-ffff-ffff-ffffffffffff"),
                CustomerIds = [Guid.Parse("11111111-1111-1111-1111-111111111111")],
                GuestIds = [Guid.Parse("22222222-2222-2222-2222-222222222222")],
                Email = "asha@example.test",
                MobileNumber = "+919876543210"
            });
    }

    private sealed class RecordingCustomerBookingRepository : ICustomerBookingRepository
    {
        public CustomerOwnedBookingRecord? Booking { get; set; } = new()
        {
            BookingId = BookingId,
            BookingNumber = "BK-1001",
            HotelId = HotelId,
            HotelName = "Shiv Sai",
            RoomTypeName = "Deluxe Room",
            CheckInDate = new DateOnly(2026, 6, 10),
            CheckoutDate = new DateOnly(2026, 6, 12),
            Nights = 2,
            Rooms = 1,
            Guests = 2,
            BookingStatus = "Confirmed",
            PaymentStatus = "Paid",
            CurrencyCode = "INR",
            GrandTotalAmount = 2000m,
            PaidAmount = 2000m,
            BalanceAmount = 0m,
            RefundDueAmount = 0m,
            GuestName = "Asha Patel",
            GuestEmail = "asha@example.test",
            GuestMobileNumber = "+919876543210",
            RowVersion = OriginalRowVersion
        };

        public Task<CustomerIdentityScopeRecord> GetCustomerScopeAsync(Guid userId, CancellationToken cancellationToken = default) =>
            new FixedScopeService().ResolveAsync(userId, cancellationToken);

        public Task<CustomerOwnedBookingRecord?> GetOwnedBookingAsync(Guid bookingId, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default) =>
            Task.FromResult(bookingId == BookingId ? Booking : null);

        public Task<IReadOnlyList<CustomerOwnedBookingRoomRecord>> GetOwnedBookingRoomsAsync(Guid bookingId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<CustomerOwnedBookingRoomRecord>>([]);

        public Task<IReadOnlyList<CustomerOwnedPaymentRecord>> GetOwnedBookingPaymentsAsync(Guid bookingId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<CustomerOwnedPaymentRecord>>([]);

        public Task<CustomerPagedResultRecord<PublicHotelRecord>> SearchPublicHotelsAsync(PublicHotelSearchCriteria criteria, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<PublicHotelRecord?> GetPublicHotelAsync(Guid hotelId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<PublicRoomTypeRecord?> GetPublicRoomTypeAsync(Guid hotelId, Guid roomTypeId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<int?> GetPublicBookingSourceIdAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<int?> GetDefaultCustomerTypeIdAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<int?> GetDefaultGuestTypeIdAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<bool> IsPayAtHotelAllowedAsync(Guid hotelId, Guid ratePlanId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerOwnedBookingRecord?> GetOwnedBookingByNumberAsync(string bookingNumber, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerPagedResultRecord<CustomerOwnedBookingRecord>> ListOwnedBookingsAsync(CustomerBookingListCriteria criteria, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerOwnedPaymentRecord?> GetOwnedPaymentAsync(Guid paymentId, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerPaymentSessionRecord> CreatePaymentSessionAsync(CustomerPaymentSessionCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerProfileRecord?> GetProfileAsync(CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerProfileRecord> UpsertProfileAsync(CustomerProfileUpdateCommand command, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    private sealed class RecordingLifecycleService : IBookingLifecycleService
    {
        private readonly RecordingCustomerBookingRepository _repository;

        public RecordingLifecycleService(RecordingCustomerBookingRepository repository) => _repository = repository;

        public int QuoteCallCount { get; private set; }
        public int CancelCallCount { get; private set; }
        public CancellationQuoteRequest? LastQuoteRequest { get; private set; }
        public CancelBookingRequest? LastCancelRequest { get; private set; }
        public Exception? QuoteException { get; set; }
        public Exception? CancelException { get; set; }

        public Task<CancellationQuoteResponse> QuoteCancellationAsync(Guid bookingId, CancellationQuoteRequest request, Guid actorId, CancellationToken cancellationToken = default)
        {
            QuoteCallCount++;
            LastQuoteRequest = request;
            if (QuoteException is not null) throw QuoteException;
            return Task.FromResult(new CancellationQuoteResponse
            {
                BookingId = bookingId,
                BookingNumber = "BK-1001",
                BookingStatus = "Confirmed",
                PaymentStatus = "Paid",
                GrandTotalAmount = 2000m,
                PaidAmount = 2000m,
                CancellationCharge = 250m,
                RefundDueAmount = 1750m,
                BalanceToCollect = 0m,
                InventoryWillBeReleased = true,
                PolicyId = 7,
                PolicyName = "Flexible",
                RowVersion = RowVersion(OriginalRowVersion)
            });
        }

        public Task<CancelBookingResponse> CancelAsync(Guid bookingId, CancelBookingRequest request, Guid actorId, CancellationToken cancellationToken = default)
        {
            CancelCallCount++;
            LastCancelRequest = request;
            if (CancelException is not null) throw CancelException;

            if (_repository.Booking is not null)
            {
                _repository.Booking.BookingStatus = "Cancelled";
                _repository.Booking.PaymentStatus = "RefundDue";
                _repository.Booking.RefundDueAmount = 1750m;
                _repository.Booking.RowVersion = CancelledRowVersion;
            }

            return Task.FromResult(new CancelBookingResponse
            {
                BookingId = bookingId,
                BookingNumber = "BK-1001",
                BookingStatus = "Cancelled",
                PaymentStatus = "RefundDue",
                GrandTotalAmount = 2000m,
                PaidAmount = 2000m,
                CancellationCharge = 250m,
                RefundDueAmount = 1750m,
                BalanceToCollect = 0m,
                InventoryReleased = true,
                CancelledOnUtc = DateTime.UtcNow,
                StatusHistoryId = Guid.NewGuid(),
                SnapshotId = Guid.NewGuid(),
                RowVersion = RowVersion(CancelledRowVersion)
            });
        }

        public Task<NoShowCandidatesResponse> GetNoShowCandidatesAsync(Guid hotelId, DateOnly selectedDate, Guid actorId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<NoShowQuoteResponse> QuoteNoShowAsync(Guid bookingId, NoShowQuoteRequest request, Guid actorId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<MarkNoShowResponse> MarkNoShowAsync(Guid bookingId, MarkNoShowRequest request, Guid actorId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    private sealed class RecordingNotifications : INotificationEventPublisher
    {
        public List<NotificationEventPayload> Payloads { get; } = [];
        public Task PublishAsync(NotificationEventPayload payload, CancellationToken cancellationToken = default)
        {
            Payloads.Add(payload);
            return Task.CompletedTask;
        }
    }

    private sealed class ThrowingAvailabilitySearchService : IAvailabilitySearchService
    {
        public Task<AvailabilitySearchResponse> SearchAsync(AvailabilitySearchRequest request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    private sealed class ThrowingBookingQuoteService : IBookingQuoteService
    {
        public Task<BookingQuoteResponse> QuoteAsync(BookingQuoteRequest request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    private sealed class ThrowingReservationService : INewReservationService
    {
        public Task<NewReservationResponse> CreateAsync(NewReservationRequest request, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ConfirmReservationResponse> ConfirmAsync(Guid bookingId, ConfirmReservationRequest request, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    private sealed class ThrowingPaymentGatewayApplicationService : IPaymentGatewayApplicationService
    {
        public long ToSubUnits(decimal amount, string currencyCode) => (long)(amount * 100);
        public Task<PaymentSessionDto> CreatePaymentSessionForBookingAsync(CustomerOwnedBookingRecord booking, CreateCustomerPaymentSessionRequest request, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<PaymentSessionDto> GetPaymentSessionAsync(Guid paymentSessionId, Guid actorUserId, Func<Guid, Guid, CancellationToken, Task<bool>> ownershipCheck, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<PaymentSessionDto> ConfirmCustomerPaymentAsync(Guid paymentSessionId, string? providerOrderId, string? providerPaymentId, string? providerSignature, Guid actorUserId, Func<Guid, Guid, CancellationToken, Task<bool>> ownershipCheck, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<BookingPaymentStatusDto> GetBookingPaymentStatusAsync(CustomerOwnedBookingRecord booking, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<PaymentGatewayWebhookResult> ProcessWebhookAsync(string providerCode, string rawPayload, IReadOnlyDictionary<string, string> headers, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<PaymentGatewayProviderDto>> ListProvidersAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<PaymentGatewaySettingDto>> ListSettingsAsync(Guid? hotelId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<PaymentGatewaySettingDto> SaveSettingAsync(SavePaymentGatewaySettingRequest request, Guid actorId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<PaymentGatewayPagedResult<PaymentSessionDto>> ListSessionsAsync(PaymentSessionListQueryDto query, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<PaymentGatewayPagedResult<PaymentGatewayEventDto>> ListEventsAsync(PaymentGatewayEventListQueryDto query, bool includePayload, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<PaymentGatewayEventDto?> GetEventAsync(Guid eventId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<PaymentReconcileResponse> ReconcileAsync(Guid paymentSessionId, Guid actorId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<PaymentGatewayRefundDto> CreateRefundAsync(Guid bookingId, CreatePaymentGatewayRefundRequest request, Guid actorId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<int> ExpireHoldsAsync(DateTime utcNow, Guid actorId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
