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

public sealed class CustomerPaymentServiceTests
{
    private static readonly Guid ActorUserId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid BookingId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid HotelId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
    private static readonly Guid PaymentSessionId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");

    [Fact]
    public async Task InitiatePaymentAsync_UsesOwnedBookingBalanceCurrencyAndRequestMetadata()
    {
        var context = TestContext.Create();
        var booking = Assert.IsType<CustomerOwnedBookingRecord>(context.Repository.Booking);
        booking.BalanceAmount = 3456.78m;
        booking.CurrencyCode = "INR";

        var result = await context.Service.InitiatePaymentAsync(BookingId, new CustomerPaymentInitiateRequest
        {
            PaymentPurpose = " BookingPayment ",
            GatewayProviderCode = " RAZORPAY ",
            ReturnUrl = " https://app.example/success ",
            CancelUrl = " https://app.example/cancel ",
            IdempotencyKey = " payment-key-1 "
        }, ActorUserId);

        Assert.Equal(3456.78m, context.PaymentGateway.LastBooking?.BalanceAmount);
        Assert.Equal("INR", context.PaymentGateway.LastBooking?.CurrencyCode);
        Assert.Equal("BookingPayment", context.PaymentGateway.LastRequest?.PaymentPurpose);
        Assert.Equal("RAZORPAY", context.PaymentGateway.LastRequest?.ProviderCode);
        Assert.Equal("https://app.example/success", context.PaymentGateway.LastRequest?.ReturnUrl);
        Assert.Equal("payment-key-1", context.PaymentGateway.LastRequest?.IdempotencyKey);
        Assert.Equal(3456.78m, result.AmountDue);
        Assert.Equal(345678, result.AmountInSubUnits);
    }

    [Fact]
    public async Task InitiatePaymentAsync_DeniesNonOwnedBookingsBeforeGatewayCall()
    {
        var context = TestContext.Create();
        context.Repository.Booking = null;

        await Assert.ThrowsAsync<CustomerApiNotFoundException>(() =>
            context.Service.InitiatePaymentAsync(BookingId, new CustomerPaymentInitiateRequest { IdempotencyKey = "payment-key-2" }, ActorUserId));

        Assert.Equal(0, context.PaymentGateway.CreateCallCount);
    }

    [Fact]
    public async Task InitiatePaymentAsync_ReplaysCompletedIdempotentSessionWithoutGatewayCall()
    {
        var replay = Session(PaymentSessionId, 1200m);
        var context = TestContext.Create(new RecordingProductionReadinessRepository
        {
            TryCreateResult = new IdempotencyRecord
            {
                Scope = $"customer:{ActorUserId:N}:booking-{BookingId:N}-payment-session",
                IdempotencyKey = "replay-key",
                Status = "Succeeded",
                ResponseJson = JsonSerializer.Serialize(replay, new JsonSerializerOptions(JsonSerializerDefaults.Web)),
                WasCreated = false
            }
        });

        var result = await context.Service.InitiatePaymentAsync(BookingId, new CustomerPaymentInitiateRequest
        {
            IdempotencyKey = "replay-key"
        }, ActorUserId);

        Assert.Equal(PaymentSessionId.ToString(), result.PaymentSessionId);
        Assert.Equal(1200m, result.AmountDue);
        Assert.Equal(0, context.PaymentGateway.CreateCallCount);
    }

    [Fact]
    public async Task InitiatePaymentAsync_RejectsNoBalanceAndPropagatesGatewaySessionConflicts()
    {
        var context = TestContext.Create();
        var booking = Assert.IsType<CustomerOwnedBookingRecord>(context.Repository.Booking);
        booking.BalanceAmount = 0;

        await Assert.ThrowsAsync<CustomerApiConflictException>(() =>
            context.Service.InitiatePaymentAsync(BookingId, new CustomerPaymentInitiateRequest { IdempotencyKey = "no-balance-key" }, ActorUserId));
        Assert.Equal(0, context.PaymentGateway.CreateCallCount);

        context = TestContext.Create();
        context.PaymentGateway.CreateException = new PaymentGatewayConflictException("A payment session is already active.");

        await Assert.ThrowsAsync<PaymentGatewayConflictException>(() =>
            context.Service.InitiatePaymentAsync(BookingId, new CustomerPaymentInitiateRequest { IdempotencyKey = "gateway-conflict-key" }, ActorUserId));
    }

    [Fact]
    public async Task GetPaymentHistoryAsync_MasksProviderReferences()
    {
        var context = TestContext.Create();
        context.Repository.Payments =
        [
            new CustomerOwnedPaymentRecord
            {
                PaymentId = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee"),
                BookingId = BookingId,
                BookingNumber = "BK-1001",
                PaymentType = "Receipt",
                PaymentMode = "Razorpay",
                PaymentAmount = 1500m,
                CurrencyCode = "INR",
                PaymentStatus = "Paid",
                TransactionReference = "pay_1234567890"
            }
        ];

        var result = await context.Service.GetPaymentHistoryAsync(BookingId, ActorUserId);

        var payment = Assert.Single(result);
        Assert.Equal("********7890", payment.MaskedTransactionReference);
        Assert.DoesNotContain("pay_123456", payment.MaskedTransactionReference);
    }

    [Fact]
    public async Task ConfirmPaymentAsync_VerifiesBrowserPaymentAndReturnsPaidSession()
    {
        var context = TestContext.Create();

        var result = await context.Service.ConfirmPaymentAsync(BookingId, new CustomerPaymentConfirmRequest
        {
            PaymentSessionId = PaymentSessionId.ToString(),
            ProviderOrderId = "order_123",
            ProviderPaymentId = "pay_123",
            ProviderSignature = "browser_signature"
        }, ActorUserId);

        Assert.Equal("Paid", result.Status);
        Assert.Equal(1, context.PaymentGateway.ConfirmCallCount);
        Assert.Equal(PaymentSessionId, context.PaymentGateway.LastConfirmPaymentSessionId);
        Assert.Equal("order_123", context.PaymentGateway.LastProviderOrderId);
        Assert.Equal("pay_123", context.PaymentGateway.LastProviderPaymentId);
        Assert.Equal("browser_signature", context.PaymentGateway.LastProviderSignature);
        Assert.Equal(0, context.PaymentGateway.GetSessionCallCount);
        Assert.Equal(0, context.PaymentGateway.CreateCallCount);
        Assert.Single(context.Notifications.Payloads);
        Assert.Equal("CustomerPaymentConfirmed", context.Notifications.Payloads[0].EventCode);
    }

    private static CustomerPaymentSessionDto Session(Guid paymentSessionId, decimal amount) => new()
    {
        PaymentSessionId = paymentSessionId.ToString(),
        BookingId = BookingId,
        BookingNumber = "BK-1001",
        Provider = "RAZORPAY",
        GatewayOrderId = "order_test_1",
        AmountDue = amount,
        AmountInSubUnits = (long)(amount * 100),
        CurrencyCode = "INR",
        ProviderName = "Razorpay",
        Status = "Created",
        ExpiresOnUtc = DateTime.UtcNow.AddMinutes(15)
    };

    private sealed class TestContext
    {
        public required CustomerBookingService Service { get; init; }
        public required RecordingCustomerBookingRepository Repository { get; init; }
        public required RecordingPaymentGatewayApplicationService PaymentGateway { get; init; }
        public required RecordingNotifications Notifications { get; init; }

        public static TestContext Create(IProductionReadinessRepository? idempotency = null)
        {
            var repository = new RecordingCustomerBookingRepository();
            var paymentGateway = new RecordingPaymentGatewayApplicationService();
            var notifications = new RecordingNotifications();
            var service = new CustomerBookingService(
                repository,
                new FixedScopeService(),
                new ThrowingAvailabilitySearchService(),
                new ThrowingBookingQuoteService(),
                new ThrowingReservationService(),
                new ThrowingLifecycleService(),
                notifications,
                paymentGateway,
                NullLogger<CustomerBookingService>.Instance,
                idempotency);

            return new TestContext
            {
                Service = service,
                Repository = repository,
                PaymentGateway = paymentGateway,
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
            BookingStatus = "PendingPayment",
            PaymentStatus = "Pending",
            CurrencyCode = "INR",
            BalanceAmount = 2000m,
            GrandTotalAmount = 2000m,
            GuestName = "Asha Patel",
            GuestEmail = "asha@example.test",
            GuestMobileNumber = "+919876543210"
        };

        public IReadOnlyList<CustomerOwnedPaymentRecord> Payments { get; set; } = [];

        public Task<CustomerIdentityScopeRecord> GetCustomerScopeAsync(Guid userId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new CustomerIdentityScopeRecord
            {
                UserId = userId,
                CustomerAccountId = Guid.Parse("ffffffff-ffff-ffff-ffff-ffffffffffff"),
                CustomerIds = [Guid.Parse("11111111-1111-1111-1111-111111111111")],
                GuestIds = [Guid.Parse("22222222-2222-2222-2222-222222222222")],
                Email = "asha@example.test",
                MobileNumber = "+919876543210"
            });

        public Task<CustomerOwnedBookingRecord?> GetOwnedBookingAsync(Guid bookingId, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default) =>
            Task.FromResult(bookingId == BookingId ? Booking : null);

        public Task<IReadOnlyList<CustomerOwnedPaymentRecord>> GetOwnedBookingPaymentsAsync(Guid bookingId, CancellationToken cancellationToken = default) =>
            Task.FromResult(Payments);

        public Task<CustomerPagedResultRecord<PublicHotelRecord>> SearchPublicHotelsAsync(PublicHotelSearchCriteria criteria, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<PublicHotelRecord?> GetPublicHotelAsync(Guid hotelId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<PublicRoomTypeRecord?> GetPublicRoomTypeAsync(Guid hotelId, Guid roomTypeId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<int?> GetPublicBookingSourceIdAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<int?> GetDefaultCustomerTypeIdAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<int?> GetDefaultGuestTypeIdAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<bool> IsPayAtHotelAllowedAsync(Guid hotelId, Guid ratePlanId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerOwnedBookingRecord?> GetOwnedBookingByNumberAsync(string bookingNumber, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerPagedResultRecord<CustomerOwnedBookingRecord>> ListOwnedBookingsAsync(CustomerBookingListCriteria criteria, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<CustomerOwnedBookingRoomRecord>> GetOwnedBookingRoomsAsync(Guid bookingId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerOwnedPaymentRecord?> GetOwnedPaymentAsync(Guid paymentId, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerPaymentSessionRecord> CreatePaymentSessionAsync(CustomerPaymentSessionCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerProfileRecord?> GetProfileAsync(CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerProfileRecord> UpsertProfileAsync(CustomerProfileUpdateCommand command, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    private sealed class RecordingPaymentGatewayApplicationService : IPaymentGatewayApplicationService
    {
        public int CreateCallCount { get; private set; }
        public int GetSessionCallCount { get; private set; }
        public int ConfirmCallCount { get; private set; }
        public Guid LastConfirmPaymentSessionId { get; private set; }
        public string? LastProviderOrderId { get; private set; }
        public string? LastProviderPaymentId { get; private set; }
        public string? LastProviderSignature { get; private set; }
        public CustomerOwnedBookingRecord? LastBooking { get; private set; }
        public CreateCustomerPaymentSessionRequest? LastRequest { get; private set; }
        public Exception? CreateException { get; set; }

        public long ToSubUnits(decimal amount, string currencyCode) => (long)(amount * 100);

        public Task<PaymentSessionDto> CreatePaymentSessionForBookingAsync(CustomerOwnedBookingRecord booking, CreateCustomerPaymentSessionRequest request, Guid actorUserId, CancellationToken cancellationToken = default)
        {
            if (CreateException is not null) throw CreateException;
            CreateCallCount++;
            LastBooking = booking;
            LastRequest = request;
            return Task.FromResult(new PaymentSessionDto
            {
                PaymentSessionId = PaymentSessionId,
                BookingId = booking.BookingId,
                BookingNumber = booking.BookingNumber,
                ProviderCode = request.ProviderCode ?? "RAZORPAY",
                ProviderName = "Razorpay",
                GatewayOrderId = "order_test_1",
                Amount = booking.BalanceAmount,
                AmountInSubUnits = ToSubUnits(booking.BalanceAmount, booking.CurrencyCode),
                CurrencyCode = booking.CurrencyCode,
                PaymentSessionStatus = "Created",
                ExpiresOnUtc = DateTime.UtcNow.AddMinutes(15)
            });
        }

        public Task<PaymentSessionDto> ConfirmCustomerPaymentAsync(Guid paymentSessionId, string? providerOrderId, string? providerPaymentId, string? providerSignature, Guid actorUserId, Func<Guid, Guid, CancellationToken, Task<bool>> ownershipCheck, CancellationToken cancellationToken = default)
        {
            ConfirmCallCount++;
            LastConfirmPaymentSessionId = paymentSessionId;
            LastProviderOrderId = providerOrderId;
            LastProviderPaymentId = providerPaymentId;
            LastProviderSignature = providerSignature;
            return Task.FromResult(new PaymentSessionDto
            {
                PaymentSessionId = paymentSessionId,
                BookingId = BookingId,
                BookingNumber = "BK-1001",
                ProviderCode = "RAZORPAY",
                ProviderName = "Razorpay",
                GatewayOrderId = providerOrderId,
                GatewayPaymentId = providerPaymentId,
                Amount = 2000m,
                AmountInSubUnits = 200000,
                CurrencyCode = "INR",
                PaymentSessionStatus = "Paid",
                ExpiresOnUtc = DateTime.UtcNow.AddMinutes(15)
            });
        }

        public Task<PaymentSessionDto> GetPaymentSessionAsync(Guid paymentSessionId, Guid actorUserId, Func<Guid, Guid, CancellationToken, Task<bool>> ownershipCheck, CancellationToken cancellationToken = default)
        {
            GetSessionCallCount++;
            return Task.FromResult(new PaymentSessionDto
            {
                PaymentSessionId = paymentSessionId,
                BookingId = BookingId,
                BookingNumber = "BK-1001",
                ProviderCode = "RAZORPAY",
                ProviderName = "Razorpay",
                GatewayOrderId = "order_test_1",
                Amount = 2000m,
                AmountInSubUnits = 200000,
                CurrencyCode = "INR",
                PaymentSessionStatus = "Created",
                ExpiresOnUtc = DateTime.UtcNow.AddMinutes(15)
            });
        }

        public Task<BookingPaymentStatusDto> GetBookingPaymentStatusAsync(CustomerOwnedBookingRecord booking, CancellationToken cancellationToken = default) =>
            Task.FromResult(new BookingPaymentStatusDto { BookingId = booking.BookingId, BookingStatus = booking.BookingStatus, PaymentStatus = booking.PaymentStatus });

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

    private sealed class RecordingNotifications : INotificationEventPublisher
    {
        public List<NotificationEventPayload> Payloads { get; } = [];
        public Task PublishAsync(NotificationEventPayload payload, CancellationToken cancellationToken = default)
        {
            Payloads.Add(payload);
            return Task.CompletedTask;
        }
    }

    private sealed class RecordingProductionReadinessRepository : IProductionReadinessRepository
    {
        public IdempotencyRecord? TryCreateResult { get; set; }
        public Task<IdempotencyRecord?> TryCreateIdempotencyRecordAsync(IdempotencyRecord record, CancellationToken cancellationToken = default) => Task.FromResult(TryCreateResult);
        public Task<IdempotencyRecord?> GetIdempotencyRecordAsync(string scope, string idempotencyKey, CancellationToken cancellationToken = default) => Task.FromResult<IdempotencyRecord?>(null);
        public Task<IdempotencyRecord?> CompleteIdempotencyRecordAsync(string scope, string idempotencyKey, string? responseJson, CancellationToken cancellationToken = default) => Task.FromResult<IdempotencyRecord?>(null);
        public Task<IdempotencyRecord?> FailIdempotencyRecordAsync(string scope, string idempotencyKey, string? responseJson, CancellationToken cancellationToken = default) => Task.FromResult<IdempotencyRecord?>(null);

        public Task<Guid> InsertApiErrorLogAsync(ApiErrorLogRecord record, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<PagedResult<ApiErrorLogRecord>> ListApiErrorLogsAsync(ApiErrorLogQuery query, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ApiErrorLogRecord?> GetApiErrorLogAsync(Guid id, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<Guid> InsertSupportOperationAsync(SupportOperationLogRecord record, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<PagedResult<SupportOperationLogRecord>> ListSupportOperationsAsync(PagedQuery query, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<DatabaseCleanupResult> RunDatabaseCleanupAsync(DatabaseCleanupCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<PagedResult<FileAssetRecord>> ListFileAssetsAsync(FileAssetQuery query, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<FileAssetRecord?> GetFileAssetAsync(Guid id, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<ReadinessChecklistRunRecord>> ListReadinessChecklistRunsAsync(ReadinessChecklistRunQuery query, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<ReadinessChecklistItemRecord>> ListReadinessChecklistItemsAsync(Guid runId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ReadinessChecklistRunRecord?> CreateReadinessChecklistRunAsync(ReadinessChecklistCreateCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ReadinessChecklistItemRecord?> UpdateReadinessChecklistItemAsync(ReadinessChecklistItemUpdateCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ReadinessChecklistRunRecord?> ApproveReadinessChecklistRunAsync(ReadinessChecklistApprovalCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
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

    private sealed class ThrowingLifecycleService : IBookingLifecycleService
    {
        public Task<CancellationQuoteResponse> QuoteCancellationAsync(Guid bookingId, CancellationQuoteRequest request, Guid actorId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CancelBookingResponse> CancelAsync(Guid bookingId, CancelBookingRequest request, Guid actorId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<NoShowCandidatesResponse> GetNoShowCandidatesAsync(Guid hotelId, DateOnly selectedDate, Guid actorId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<NoShowQuoteResponse> QuoteNoShowAsync(Guid bookingId, NoShowQuoteRequest request, Guid actorId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<MarkNoShowResponse> MarkNoShowAsync(Guid bookingId, MarkNoShowRequest request, Guid actorId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
