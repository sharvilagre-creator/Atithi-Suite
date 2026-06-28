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

public sealed class CustomerReviewServiceTests
{
    private static readonly Guid ActorUserId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid BookingId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid HotelId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
    private static readonly Guid ReviewId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");

    [Fact]
    public async Task SubmitReviewAsync_AllowsEligibleOwnedStayAndSetsPendingModeration()
    {
        var context = TestContext.Create();

        var result = await context.Service.SubmitReviewAsync(BookingId, new CustomerReviewSubmitRequest
        {
            Rating = 5,
            Title = "Great stay",
            Comment = "Warm service and clean room."
        }, ActorUserId);

        Assert.Equal(ReviewId, result.ReviewId);
        Assert.Equal("PendingModeration", result.Status);
        Assert.Equal("Great stay", context.Repository.LastReviewCommand?.Title);
        Assert.Equal("Warm service and clean room.", context.Repository.LastReviewCommand?.Comment);
        Assert.Equal(1, context.Repository.SubmitReviewCallCount);
    }

    [Fact]
    public async Task SubmitReviewAsync_PreventsDuplicateAndIneligibleReviews()
    {
        var context = TestContext.Create();
        context.Repository.ExistingReview = Review();

        await Assert.ThrowsAsync<CustomerApiConflictException>(() =>
            context.Service.SubmitReviewAsync(BookingId, new CustomerReviewSubmitRequest { Rating = 4 }, ActorUserId));
        Assert.Equal(0, context.Repository.SubmitReviewCallCount);

        context = TestContext.Create();
        context.Repository.Booking!.CheckoutDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1);

        await Assert.ThrowsAsync<CustomerApiConflictException>(() =>
            context.Service.SubmitReviewAsync(BookingId, new CustomerReviewSubmitRequest { Rating = 4 }, ActorUserId));
        Assert.Equal(0, context.Repository.SubmitReviewCallCount);
    }

    [Fact]
    public async Task ReviewAsync_DeniesNonOwnedBookingsAndValidatesPayload()
    {
        var context = TestContext.Create();
        context.Repository.Booking = null;

        await Assert.ThrowsAsync<CustomerApiNotFoundException>(() =>
            context.Service.SubmitReviewAsync(BookingId, new CustomerReviewSubmitRequest { Rating = 4 }, ActorUserId));

        context = TestContext.Create();
        await Assert.ThrowsAsync<CustomerApiValidationException>(() =>
            context.Service.SubmitReviewAsync(BookingId, new CustomerReviewSubmitRequest { Rating = 6 }, ActorUserId));
    }

    [Fact]
    public async Task GetReviewAsync_ReturnsOwnedReviewAndPublicReviewsUseApprovedProjection()
    {
        var context = TestContext.Create();
        context.Repository.ExistingReview = Review();
        context.Repository.PublicReviews =
        [
            new PublicReviewRecord
            {
                ReviewId = ReviewId,
                HotelId = HotelId,
                ReviewerName = "Asha",
                Rating = 5,
                Title = "Approved",
                Comment = "Visible public review",
                SubmittedOnUtc = DateTime.UtcNow
            }
        ];

        var owned = await context.Service.GetReviewAsync(BookingId, ActorUserId);
        var publicSummary = await context.Service.GetPublicHotelReviewsAsync(HotelId);

        Assert.Equal(ReviewId, owned.ReviewId);
        Assert.Equal("PendingModeration", owned.Status);
        Assert.Equal(1, publicSummary.TotalReviews);
        Assert.Equal(5m, publicSummary.AverageRating);
        Assert.Equal("Approved", Assert.Single(publicSummary.RecentReviews).Title);
    }

    [Fact]
    public async Task SubmitReviewAsync_ReplaysIdempotentResponseAndRejectsHashConflict()
    {
        var replay = new CustomerReviewDto
        {
            ReviewId = ReviewId,
            BookingId = BookingId,
            HotelId = HotelId,
            Rating = 5,
            Status = "PendingModeration",
            SubmittedOnUtc = DateTime.UtcNow
        };
        var context = TestContext.Create(new RecordingProductionReadinessRepository
        {
            TryCreateResult = new IdempotencyRecord
            {
                Scope = $"customer:{ActorUserId:N}:booking-{BookingId:N}-review",
                IdempotencyKey = "review-key",
                Status = "Succeeded",
                ResponseJson = JsonSerializer.Serialize(replay, new JsonSerializerOptions(JsonSerializerDefaults.Web)),
                WasCreated = false
            }
        });

        var result = await context.Service.SubmitReviewAsync(BookingId, new CustomerReviewSubmitRequest
        {
            Rating = 5,
            IdempotencyKey = "review-key"
        }, ActorUserId);

        Assert.Equal(ReviewId, result.ReviewId);
        Assert.Equal(0, context.Repository.SubmitReviewCallCount);

        context = TestContext.Create(new RecordingProductionReadinessRepository
        {
            TryCreateResult = new IdempotencyRecord
            {
                Scope = $"customer:{ActorUserId:N}:booking-{BookingId:N}-review",
                IdempotencyKey = "review-key",
                Status = "Succeeded",
                RequestHash = "different",
                ResponseJson = JsonSerializer.Serialize(replay, new JsonSerializerOptions(JsonSerializerDefaults.Web)),
                WasCreated = false
            }
        });

        await Assert.ThrowsAsync<CustomerApiConflictException>(() =>
            context.Service.SubmitReviewAsync(BookingId, new CustomerReviewSubmitRequest
            {
                Rating = 5,
                IdempotencyKey = "review-key"
            }, ActorUserId));
        Assert.Equal(0, context.Repository.SubmitReviewCallCount);
    }

    private static CustomerReviewRecord Review() => new()
    {
        ReviewId = ReviewId,
        BookingId = BookingId,
        HotelId = HotelId,
        Rating = 5,
        Title = "Great stay",
        Comment = "Warm service.",
        Status = "PendingModeration",
        SubmittedOnUtc = DateTime.UtcNow
    };

    private sealed class TestContext
    {
        public required CustomerBookingService Service { get; init; }
        public required RecordingCustomerBookingRepository Repository { get; init; }

        public static TestContext Create(IProductionReadinessRepository? idempotency = null)
        {
            var repository = new RecordingCustomerBookingRepository();
            var service = new CustomerBookingService(
                repository,
                new FixedScopeService(),
                new ThrowingAvailabilitySearchService(),
                new ThrowingBookingQuoteService(),
                new ThrowingReservationService(),
                new ThrowingLifecycleService(),
                new RecordingNotifications(),
                new ThrowingPaymentGatewayApplicationService(),
                NullLogger<CustomerBookingService>.Instance,
                idempotency);

            return new TestContext { Service = service, Repository = repository };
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
        public int SubmitReviewCallCount { get; private set; }
        public CustomerReviewCommand? LastReviewCommand { get; private set; }
        public CustomerReviewRecord? ExistingReview { get; set; }
        public IReadOnlyList<PublicReviewRecord> PublicReviews { get; set; } = [];
        public CustomerOwnedBookingRecord? Booking { get; set; } = new()
        {
            BookingId = BookingId,
            BookingNumber = "BK-1001",
            HotelId = HotelId,
            HotelName = "Shiv Sai",
            CheckInDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-3),
            CheckoutDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-1),
            BookingStatus = "CheckedOut",
            PaymentStatus = "Paid",
            CurrencyCode = "INR",
            GrandTotalAmount = 2000m,
            PaidAmount = 2000m,
            GuestName = "Asha Patel"
        };

        public Task<CustomerOwnedBookingRecord?> GetOwnedBookingAsync(Guid bookingId, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default) =>
            Task.FromResult(bookingId == BookingId ? Booking : null);

        public Task<CustomerReviewRecord?> GetReviewForBookingAsync(Guid bookingId, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default) =>
            Task.FromResult(bookingId == BookingId ? ExistingReview : null);

        public Task<CustomerReviewRecord> SubmitReviewAsync(CustomerReviewCommand command, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default)
        {
            SubmitReviewCallCount++;
            LastReviewCommand = command;
            ExistingReview = new CustomerReviewRecord
            {
                ReviewId = ReviewId,
                BookingId = command.BookingId,
                HotelId = HotelId,
                Rating = command.Rating,
                Title = command.Title,
                Comment = command.Comment,
                Status = "PendingModeration",
                SubmittedOnUtc = DateTime.UtcNow
            };
            return Task.FromResult(ExistingReview);
        }

        public Task<IReadOnlyList<PublicReviewRecord>> GetApprovedPublicReviewsAsync(Guid hotelId, int pageSize = 10, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<PublicReviewRecord>>(PublicReviews.Where(x => x.HotelId == hotelId).Take(pageSize).ToList());

        public Task<CustomerIdentityScopeRecord> GetCustomerScopeAsync(Guid userId, CancellationToken cancellationToken = default) => new FixedScopeService().ResolveAsync(userId, cancellationToken);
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
        public Task<IReadOnlyList<CustomerOwnedPaymentRecord>> GetOwnedBookingPaymentsAsync(Guid bookingId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerOwnedPaymentRecord?> GetOwnedPaymentAsync(Guid paymentId, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerPaymentSessionRecord> CreatePaymentSessionAsync(CustomerPaymentSessionCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerProfileRecord?> GetProfileAsync(CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerProfileRecord> UpsertProfileAsync(CustomerProfileUpdateCommand command, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    private sealed class RecordingNotifications : INotificationEventPublisher
    {
        public Task PublishAsync(NotificationEventPayload payload, CancellationToken cancellationToken = default) => Task.CompletedTask;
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
}
