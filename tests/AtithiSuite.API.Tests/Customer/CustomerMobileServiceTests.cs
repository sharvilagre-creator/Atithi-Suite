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

public sealed class CustomerMobileServiceTests
{
    private static readonly Guid ActorUserId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid DeviceRegistrationId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid NotificationId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");

    [Fact]
    public async Task GetMobileAppConfigAsync_ReturnsFeatureFlagsLanguagesAndVersionPolicy()
    {
        var context = TestContext.Create();

        var result = await context.Service.GetMobileAppConfigAsync();

        Assert.Equal("1.0.0", result.MinimumAppVersion);
        Assert.Equal("INR", result.DefaultCurrency);
        Assert.Contains("en-IN", result.SupportedLanguages);
        Assert.Contains("mr-IN", result.SupportedLanguages);
        Assert.True(result.Features.OnlinePayment);
        Assert.True(result.Features.PushNotifications);
        Assert.False(result.MaintenanceMode);
    }

    [Fact]
    public async Task RegisterMobileDeviceAsync_ValidatesAndUpsertsDuplicateTokens()
    {
        var context = TestContext.Create();

        var first = await context.Service.RegisterMobileDeviceAsync(new MobileDeviceRegistrationRequest
        {
            DeviceToken = " fcm-token ",
            Platform = " Android ",
            DeviceId = " device-1 ",
            AppVersion = " 1.0.0 "
        }, ActorUserId);
        var second = await context.Service.RegisterMobileDeviceAsync(new MobileDeviceRegistrationRequest
        {
            DeviceToken = "fcm-token",
            Platform = "Android",
            DeviceId = "device-1"
        }, ActorUserId);

        Assert.Equal(DeviceRegistrationId, first.DeviceRegistrationId);
        Assert.Equal(DeviceRegistrationId, second.DeviceRegistrationId);
        Assert.Equal(2, context.Repository.UpsertDeviceCallCount);
        Assert.Equal("fcm-token", context.Repository.LastDeviceCommand?.DeviceToken);
        Assert.Equal("Android", context.Repository.LastDeviceCommand?.Platform);

        await Assert.ThrowsAsync<CustomerApiValidationException>(() =>
            context.Service.RegisterMobileDeviceAsync(new MobileDeviceRegistrationRequest { Platform = "Android" }, ActorUserId));
    }

    [Fact]
    public async Task UnregisterMobileDeviceAsync_RequiresDeviceIdentityAndDelegatesToRepository()
    {
        var context = TestContext.Create();

        await context.Service.UnregisterMobileDeviceAsync(new MobileDeviceUnregisterRequest
        {
            DeviceToken = " fcm-token "
        }, ActorUserId);

        Assert.Equal("fcm-token", context.Repository.LastUnregisterCommand?.DeviceToken);

        await Assert.ThrowsAsync<CustomerApiValidationException>(() =>
            context.Service.UnregisterMobileDeviceAsync(new MobileDeviceUnregisterRequest(), ActorUserId));
    }

    [Fact]
    public async Task NotificationsAsync_ReturnsPagedNotificationsAndMarksOwnedRead()
    {
        var context = TestContext.Create();
        context.Repository.Notifications =
        [
            new CustomerNotificationRecord
            {
                NotificationId = NotificationId,
                EventCode = "BookingConfirmed",
                Title = "Booking confirmed",
                Body = "Your booking is confirmed.",
                Channel = "InApp",
                IsRead = false,
                CreatedOnUtc = DateTime.UtcNow,
                RelatedEntityType = "Booking"
            }
        ];

        var page = await context.Service.ListNotificationsAsync(new MobileNotificationsQuery
        {
            UnreadOnly = true,
            Page = 2,
            PageSize = 5
        }, ActorUserId);
        var read = await context.Service.MarkNotificationReadAsync(NotificationId, ActorUserId);

        Assert.Equal(2, page.Page);
        Assert.Equal(5, page.PageSize);
        Assert.Single(page.Items);
        Assert.True(context.Repository.LastNotificationCriteria?.UnreadOnly);
        Assert.Equal(NotificationId, read.NotificationId);
        Assert.True(read.IsRead);

        context.Repository.MarkReadResult = null;
        await Assert.ThrowsAsync<CustomerApiNotFoundException>(() =>
            context.Service.MarkNotificationReadAsync(Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd"), ActorUserId));
    }

    private sealed class TestContext
    {
        public required CustomerBookingService Service { get; init; }
        public required RecordingCustomerBookingRepository Repository { get; init; }

        public static TestContext Create()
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
                NullLogger<CustomerBookingService>.Instance);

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
        public int UpsertDeviceCallCount { get; private set; }
        public MobileDeviceRegistrationCommand? LastDeviceCommand { get; private set; }
        public MobileDeviceUnregisterCommand? LastUnregisterCommand { get; private set; }
        public CustomerNotificationCriteria? LastNotificationCriteria { get; private set; }
        public IReadOnlyList<CustomerNotificationRecord> Notifications { get; set; } = [];
        public CustomerNotificationRecord? MarkReadResult { get; set; } = new()
        {
            NotificationId = NotificationId,
            IsRead = true,
            ReadOnUtc = DateTime.UtcNow
        };

        public Task<MobileDeviceRegistrationRecord> UpsertMobileDeviceAsync(MobileDeviceRegistrationCommand command, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default)
        {
            UpsertDeviceCallCount++;
            LastDeviceCommand = command;
            return Task.FromResult(new MobileDeviceRegistrationRecord
            {
                DeviceRegistrationId = DeviceRegistrationId,
                DeviceToken = command.DeviceToken,
                Platform = command.Platform,
                IsActive = true,
                LastSeenOnUtc = DateTime.UtcNow
            });
        }

        public Task<bool> UnregisterMobileDeviceAsync(MobileDeviceUnregisterCommand command, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default)
        {
            LastUnregisterCommand = command;
            return Task.FromResult(true);
        }

        public Task<CustomerPagedResultRecord<CustomerNotificationRecord>> ListNotificationsAsync(CustomerNotificationCriteria criteria, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default)
        {
            LastNotificationCriteria = criteria;
            return Task.FromResult(new CustomerPagedResultRecord<CustomerNotificationRecord>
            {
                Items = Notifications,
                TotalCount = Notifications.Count,
                Page = criteria.Page,
                PageSize = criteria.PageSize
            });
        }

        public Task<CustomerNotificationRecord?> MarkNotificationReadAsync(Guid notificationId, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default) =>
            Task.FromResult(notificationId == NotificationId ? MarkReadResult : null);

        public Task<CustomerIdentityScopeRecord> GetCustomerScopeAsync(Guid userId, CancellationToken cancellationToken = default) => new FixedScopeService().ResolveAsync(userId, cancellationToken);
        public Task<CustomerPagedResultRecord<PublicHotelRecord>> SearchPublicHotelsAsync(PublicHotelSearchCriteria criteria, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<PublicHotelRecord?> GetPublicHotelAsync(Guid hotelId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<PublicRoomTypeRecord?> GetPublicRoomTypeAsync(Guid hotelId, Guid roomTypeId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<int?> GetPublicBookingSourceIdAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<int?> GetDefaultCustomerTypeIdAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<int?> GetDefaultGuestTypeIdAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<bool> IsPayAtHotelAllowedAsync(Guid hotelId, Guid ratePlanId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerOwnedBookingRecord?> GetOwnedBookingAsync(Guid bookingId, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default) => throw new NotSupportedException();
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
}
