using System.Text.Json;
using AtithiSuite.Application.DTOs.Availability;
using AtithiSuite.Application.DTOs.Booking;
using AtithiSuite.Application.DTOs.Customer;
using AtithiSuite.Application.DTOs.Payments;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AtithiSuite.API.Tests.Customer;

public sealed class CustomerBookingServiceTests
{
    private static readonly Guid ActorUserId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid CustomerId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid GuestId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
    private static readonly Guid HotelId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid RoomTypeId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid RatePlanId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly Guid SuiteRoomTypeId = Guid.Parse("44444444-4444-4444-4444-444444444444");
    private static readonly Guid SuiteRatePlanId = Guid.Parse("55555555-5555-5555-5555-555555555555");

    [Fact]
    public async Task CreateBookingAsync_RevalidatesQuoteForcesPublicSourceAndMapsSafeConfirmation()
    {
        var context = TestContext.Create();

        var response = await context.Service.CreateBookingAsync(ValidRequest(), ActorUserId);

        Assert.Equal(1, context.QuoteService.CallCount);
        Assert.Equal(HotelId, context.QuoteService.LastRequest?.HotelId);
        Assert.Equal(RoomTypeId, context.QuoteService.LastRequest?.RoomTypeId);
        Assert.Equal(RatePlanId, context.QuoteService.LastRequest?.RatePlanId);
        Assert.Equal("option-1", context.QuoteService.LastRequest?.AvailabilityOptionId);

        var reservation = context.ReservationService.LastRequest;
        Assert.NotNull(reservation);
        Assert.Equal("Online", reservation!.BookingType);
        Assert.Equal(context.Repository.BookingSourceId, reservation.BookingSourceId);
        Assert.Equal("ConfirmBooking", reservation.BookingAction);
        Assert.True(reservation.ConfirmBooking);
        Assert.Null(reservation.Payment);
        Assert.Equal(CustomerId, reservation.Customer.CustomerId);
        Assert.Equal(ActorUserId, reservation.Customer.LinkedUserId);
        Assert.Equal(context.Repository.CustomerTypeId, reservation.Customer.CustomerTypeId);
        Assert.Equal(context.Repository.GuestTypeId, reservation.Guests[0].GuestTypeId);
        Assert.False(reservation.Customer.IsVip);
        Assert.False(reservation.Guests[0].IdentityVerified);
        Assert.Equal("quote-1", reservation.QuoteId);
        Assert.Equal("option-1", reservation.AvailabilityOptionId);

        Assert.Equal(context.ReservationService.Response.BookingId, response.BookingId);
        Assert.Equal("WEB-1001", response.BookingNumber);
        Assert.Equal("Shiv Sai Test Hotel", response.HotelName);
        Assert.Equal("Customer Deluxe Room", response.RoomTypeName);
        Assert.Equal(4200m, response.GrandTotalAmount);
        Assert.Equal(0m, response.PaidAmount);
        Assert.Equal(4200m, response.BalanceAmount);
        Assert.Single(response.Documents);
        Assert.Contains(response.Documents, document => document.DocumentType == "Voucher" && document.DownloadUrl!.Contains(response.BookingId.ToString()));
        Assert.All(response.Payments, payment => Assert.True(string.IsNullOrWhiteSpace(payment.MaskedTransactionReference)));
        Assert.Single(context.NotificationPublisher.Payloads);
    }

    [Fact]
    public async Task CreateBookingAsync_AllowsOneCustomerToBookMultipleRooms()
    {
        var context = TestContext.Create();
        var request = ValidRequest();
        request.Rooms = 2;
        request.Adults = 3;
        context.ReservationService.Response.RoomLines =
        [
            new NewReservationRoomLineResponse
            {
                RoomTypeId = RoomTypeId,
                RatePlanId = RatePlanId,
                Rooms = 2,
                NumberOfRooms = 2,
                Adults = 3,
                Children = 0,
                LineTotalAmount = 8400m
            }
        ];
        context.ReservationService.Response.GrandTotalAmount = 8400m;
        context.ReservationService.Response.BalanceAmount = 8400m;

        var response = await context.Service.CreateBookingAsync(request, ActorUserId);

        Assert.Equal(2, context.QuoteService.LastRequest?.Rooms);
        Assert.Equal(3, context.QuoteService.LastRequest?.Adults);

        var reservation = context.ReservationService.LastRequest;
        Assert.NotNull(reservation);
        Assert.Equal(2, reservation!.Rooms);
        Assert.Equal(2, reservation.TotalRooms);
        Assert.Equal(3, reservation.Adults);
        var line = Assert.Single(reservation.RoomLines);
        Assert.Equal(1, line.LineNumber);
        Assert.Equal(2, line.NumberOfRooms);
        Assert.Equal(3, line.Adults);
        Assert.Equal(RoomTypeId, line.RoomTypeId);
        Assert.Equal(RatePlanId, line.RatePlanId);
        Assert.True(reservation.Guests[0].IsPrimaryGuest);
        Assert.Equal(1, reservation.Guests[0].RoomLineNumber);

        Assert.Equal(2, response.Rooms);
        Assert.Equal(2, Assert.Single(response.RoomLines).Rooms);
        Assert.Equal(8400m, response.GrandTotalAmount);
    }

    [Fact]
    public async Task CreateBookingAsync_AllowsMixedRoomTypesInOneCustomerBooking()
    {
        var context = TestContext.Create();
        var request = ValidRequest();
        request.QuoteToken = null;
        request.AvailabilityOptionId = null;
        request.RoomLines =
        [
            new CustomerBookingRoomLineInputDto
            {
                LineNumber = 1,
                RoomTypeId = RoomTypeId,
                RatePlanId = RatePlanId,
                Rooms = 1,
                Adults = 2,
                Children = 0,
                AvailabilityOptionId = "option-deluxe",
                QuoteToken = "quote-deluxe"
            },
            new CustomerBookingRoomLineInputDto
            {
                LineNumber = 2,
                RoomTypeId = SuiteRoomTypeId,
                RatePlanId = SuiteRatePlanId,
                Rooms = 1,
                Adults = 2,
                Children = 1,
                ExtraBeds = 1,
                AvailabilityOptionId = "option-suite",
                QuoteToken = "quote-suite"
            }
        ];
        request.RoomTypeId = Guid.Empty;
        request.RatePlanId = Guid.Empty;
        request.Rooms = 2;
        request.Adults = 4;
        request.Children = 1;
        request.ExtraBeds = 1;
        context.ReservationService.Response.RoomLines =
        [
            new NewReservationRoomLineResponse
            {
                LineNumber = 1,
                RoomTypeId = RoomTypeId,
                RatePlanId = RatePlanId,
                Rooms = 1,
                NumberOfRooms = 1,
                Adults = 2,
                Children = 0,
                LineTotalAmount = 4200m
            },
            new NewReservationRoomLineResponse
            {
                LineNumber = 2,
                RoomTypeId = SuiteRoomTypeId,
                RatePlanId = SuiteRatePlanId,
                Rooms = 1,
                NumberOfRooms = 1,
                Adults = 2,
                Children = 1,
                ExtraBeds = 1,
                LineTotalAmount = 6200m
            }
        ];
        context.ReservationService.Response.GrandTotalAmount = 10400m;
        context.ReservationService.Response.BalanceAmount = 10400m;

        var response = await context.Service.CreateBookingAsync(request, ActorUserId);

        Assert.Equal(1, context.QuoteService.CallCount);
        Assert.Equal(2, context.QuoteService.LastRequest?.Rooms);
        Assert.Equal(4, context.QuoteService.LastRequest?.Adults);
        Assert.Equal(1, context.QuoteService.LastRequest?.Children);
        Assert.Equal(1, context.QuoteService.LastRequest?.ExtraBeds);
        Assert.Collection(
            context.QuoteService.LastRequest!.RoomLines,
            line =>
            {
                Assert.Equal(RoomTypeId, line.RoomTypeId);
                Assert.Equal(RatePlanId, line.RatePlanId);
                Assert.Equal(1, line.NumberOfRooms);
                Assert.Equal("option-deluxe", line.AvailabilityOptionId);
            },
            line =>
            {
                Assert.Equal(SuiteRoomTypeId, line.RoomTypeId);
                Assert.Equal(SuiteRatePlanId, line.RatePlanId);
                Assert.Equal(1, line.ExtraBeds);
                Assert.Equal("option-suite", line.AvailabilityOptionId);
            });

        var reservation = context.ReservationService.LastRequest;
        Assert.NotNull(reservation);
        Assert.Equal(2, reservation!.Rooms);
        Assert.Equal(2, reservation.TotalRooms);
        Assert.Equal(4, reservation.Adults);
        Assert.Equal(1, reservation.Children);
        Assert.Equal(1, reservation.ExtraBeds);
        Assert.Collection(
            reservation.RoomLines,
            line =>
            {
                Assert.Equal(1, line.LineNumber);
                Assert.Equal(RoomTypeId, line.RoomTypeId);
                Assert.Equal(RatePlanId, line.RatePlanId);
                Assert.Equal(2, line.Adults);
            },
            line =>
            {
                Assert.Equal(2, line.LineNumber);
                Assert.Equal(SuiteRoomTypeId, line.RoomTypeId);
                Assert.Equal(SuiteRatePlanId, line.RatePlanId);
                Assert.Equal(1, line.ExtraBedCount);
            });

        Assert.Equal(2, response.Rooms);
        Assert.Equal("Customer Deluxe Room + 1 more", response.RoomTypeName);
        Assert.Collection(
            response.RoomLines,
            line => Assert.Equal("Customer Deluxe Room", line.RoomTypeName),
            line => Assert.Equal("Customer Suite", line.RoomTypeName));
    }

    [Fact]
    public async Task GetBookingAsync_MapsSafeDetailPaymentsDocumentsActionsAndNoInternalFields()
    {
        var context = TestContext.Create();
        var bookingId = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee");
        context.Repository.OwnedBooking = new CustomerOwnedBookingRecord
        {
            BookingId = bookingId,
            BookingNumber = "WEB-1001",
            HotelId = HotelId,
            HotelName = "Shiv Sai Test Hotel",
            CustomerId = CustomerId,
            PrimaryGuestId = GuestId,
            RoomTypeId = RoomTypeId,
            RoomTypeName = "Customer Deluxe Room",
            CheckInDate = new DateOnly(2026, 7, 10),
            CheckoutDate = new DateOnly(2026, 7, 12),
            Nights = 2,
            Rooms = 1,
            Guests = 2,
            BookingStatus = "Confirmed",
            PaymentStatus = "PartiallyPaid",
            CurrencyCode = "INR",
            GrandTotalAmount = 4200m,
            PaidAmount = 2000m,
            BalanceAmount = 2200m,
            GuestName = "Asha Patel",
            GuestEmail = "asha@example.com",
            GuestMobileNumber = "+919876543210",
            SpecialRequests = "High floor",
            RowVersion = [1, 2, 3, 4]
        };
        context.Repository.Rooms =
        [
            new CustomerOwnedBookingRoomRecord
            {
                RoomTypeId = RoomTypeId,
                RoomTypeName = "Customer Deluxe Room",
                RatePlanId = RatePlanId,
                RatePlanName = "Flexible",
                Rooms = 1,
                Adults = 2,
                LineTotalAmount = 4200m
            }
        ];
        context.Repository.Payments =
        [
            new CustomerOwnedPaymentRecord
            {
                PaymentId = Guid.Parse("ffffffff-ffff-ffff-ffff-ffffffffffff"),
                BookingId = bookingId,
                BookingNumber = "WEB-1001",
                ReceiptNumber = "RCT-1001",
                PaymentType = "BookingPayment",
                PaymentMode = "Razorpay",
                PaymentAmount = 2000m,
                CurrencyCode = "INR",
                PaymentStatus = "Paid",
                TransactionReference = "pay_1234567890"
            }
        ];

        var detail = await context.Service.GetBookingAsync(bookingId, ActorUserId);
        var json = JsonSerializer.Serialize(detail, new JsonSerializerOptions(JsonSerializerDefaults.Web));

        Assert.Equal("WEB-1001", detail.BookingNumber);
        Assert.Equal("Confirmed", detail.BookingStatus);
        Assert.Equal("PartiallyPaid", detail.PaymentStatus);
        Assert.Equal(Convert.ToBase64String([1, 2, 3, 4]), detail.RowVersion);
        Assert.Single(detail.RoomLines);
        var payment = Assert.Single(detail.Payments);
        Assert.Equal("********7890", payment.MaskedTransactionReference);
        Assert.DoesNotContain("pay_123456", payment.MaskedTransactionReference);
        Assert.Contains(detail.Documents, document => document.DocumentType == "Voucher");
        Assert.Contains(detail.Documents, document => document.DocumentType == "Receipt" && document.DownloadUrl!.Contains(payment.PaymentId.ToString()));
        Assert.Contains(detail.Actions, action => action.Action == "Cancel" && action.Allowed);
        Assert.Contains(detail.Actions, action => action.Action == "Pay" && action.Allowed);

        foreach (var internalField in new[] { "staffNotes", "internalRemarks", "rawPayload", "gatewaySignature", "auditLog", "rateCost", "otaCommission", "reports", "otherGuestDocuments", "housekeepingNotes", "managerOverride" })
        {
            Assert.DoesNotContain(internalField, json, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public async Task ListBookingsAndNotificationsAsync_MapCustomerSafeSummariesStatusesAndActions()
    {
        var context = TestContext.Create();
        var pendingBookingId = Guid.Parse("12121212-1212-1212-1212-121212121212");
        var cancelledBookingId = Guid.Parse("23232323-2323-2323-2323-232323232323");
        context.Repository.OwnedBookings.AddRange(
        [
            new CustomerOwnedBookingRecord
            {
                BookingId = pendingBookingId,
                BookingNumber = "WEB-2001",
                HotelId = HotelId,
                HotelName = "Shiv Sai Test Hotel",
                CustomerId = CustomerId,
                PrimaryGuestId = GuestId,
                RoomTypeId = RoomTypeId,
                RoomTypeName = "Customer Deluxe Room",
                CheckInDate = new DateOnly(2026, 8, 10),
                CheckoutDate = new DateOnly(2026, 8, 12),
                Nights = 2,
                Rooms = 1,
                Guests = 2,
                BookingStatus = "PendingPayment",
                PaymentStatus = "Unpaid",
                CurrencyCode = "INR",
                GrandTotalAmount = 4200m,
                BalanceAmount = 4200m,
                GuestName = "Should Not Be Listed",
                GuestEmail = "hidden@example.com",
                SpecialRequests = "Internal-looking text should stay off summary"
            },
            new CustomerOwnedBookingRecord
            {
                BookingId = cancelledBookingId,
                BookingNumber = "WEB-2002",
                HotelId = HotelId,
                HotelName = "Shiv Sai Test Hotel",
                CustomerId = CustomerId,
                PrimaryGuestId = GuestId,
                RoomTypeId = RoomTypeId,
                RoomTypeName = "Customer Deluxe Room",
                CheckInDate = new DateOnly(2026, 9, 1),
                CheckoutDate = new DateOnly(2026, 9, 3),
                Nights = 2,
                Rooms = 1,
                Guests = 2,
                BookingStatus = "Cancelled",
                PaymentStatus = "RefundPending",
                CurrencyCode = "INR",
                GrandTotalAmount = 5000m,
                PaidAmount = 5000m,
                BalanceAmount = 0m,
                RefundDueAmount = 5000m,
                GuestName = "Also Hidden",
                GuestEmail = "also-hidden@example.com"
            }
        ]);
        context.Repository.Notifications =
        [
            new CustomerNotificationRecord
            {
                NotificationId = Guid.Parse("34343434-3434-3434-3434-343434343434"),
                EventCode = "BOOKING_CONFIRMED",
                Title = "Booking confirmed",
                Body = "Your booking is confirmed.",
                Channel = "InApp",
                IsRead = false,
                CreatedOnUtc = new DateTime(2026, 7, 1, 10, 30, 0, DateTimeKind.Utc),
                RelatedEntityType = "Booking",
                RelatedEntityId = pendingBookingId
            }
        ];

        var bookings = await context.Service.ListBookingsAsync(new CustomerBookingListQuery { Page = 2, PageSize = 5 }, ActorUserId);
        var notifications = await context.Service.ListNotificationsAsync(new MobileNotificationsQuery { UnreadOnly = true, Page = 1, PageSize = 10 }, ActorUserId);

        Assert.Equal(2, bookings.TotalCount);
        Assert.Equal(2, bookings.Page);
        Assert.Equal(5, bookings.PageSize);
        var pending = Assert.Single(bookings.Items, booking => booking.BookingStatus == "PendingPayment");
        Assert.Equal("Unpaid", pending.PaymentStatus);
        Assert.Contains(pending.Actions, action => action.Action == "Cancel" && action.Allowed);
        Assert.Contains(pending.Actions, action => action.Action == "Pay" && action.Allowed);
        var cancelled = Assert.Single(bookings.Items, booking => booking.BookingStatus == "Cancelled");
        Assert.Equal("RefundPending", cancelled.PaymentStatus);
        Assert.Contains(cancelled.Actions, action => action.Action == "Cancel" && !action.Allowed);
        Assert.Contains(cancelled.Actions, action => action.Action == "Pay" && !action.Allowed);

        var notification = Assert.Single(notifications.Items);
        Assert.Equal("BOOKING_CONFIRMED", notification.EventCode);
        Assert.False(notification.IsRead);
        Assert.Equal("Booking", notification.RelatedEntityType);
        Assert.Equal(pendingBookingId, notification.RelatedEntityId);
        Assert.True(context.Repository.LastNotificationCriteria?.UnreadOnly);

        var bookingsJson = JsonSerializer.Serialize(bookings, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        var notificationsJson = JsonSerializer.Serialize(notifications, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        foreach (var internalField in new[] { "guestEmail", "guestMobileNumber", "specialRequests", "staffNotes", "rawGatewayPayload", "auditLog", "rateCost", "otaCommission", "reports", "otherGuestDocuments" })
        {
            Assert.DoesNotContain(internalField, bookingsJson, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(internalField, notificationsJson, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public async Task CreateBookingAsync_RejectsUnavailableInventoryBeforeReservation()
    {
        var context = TestContext.Create();
        context.QuoteService.Exception = new BookingQuoteValidationException(
            "Booking quote request is invalid.",
            new Dictionary<string, string[]> { ["availability"] = ["Selected room is no longer available."] });

        var exception = await Assert.ThrowsAsync<CustomerApiValidationException>(() =>
            context.Service.CreateBookingAsync(ValidRequest(), ActorUserId));

        Assert.Contains("availability", exception.Errors.Keys);
        Assert.Equal(0, context.ReservationService.CallCount);
        Assert.Empty(context.NotificationPublisher.Payloads);
    }

    [Fact]
    public async Task CreateBookingAsync_TranslatesStaleQuoteConflict()
    {
        var context = TestContext.Create();
        context.ReservationService.Exception = new NewReservationConflictException(
            "Booking request conflicts with the latest quote or hotel policy.",
            new Dictionary<string, string[]> { ["quoteToken"] = ["Quote is stale."] });

        var exception = await Assert.ThrowsAsync<CustomerApiConflictException>(() =>
            context.Service.CreateBookingAsync(ValidRequest(), ActorUserId));

        Assert.Contains("quoteToken", exception.Errors.Keys);
        Assert.Equal(1, context.QuoteService.CallCount);
        Assert.Equal(1, context.ReservationService.CallCount);
    }

    [Fact]
    public async Task CreateBookingAsync_RejectsStaleQuoteTokenBeforeReservation()
    {
        var context = TestContext.Create();
        var request = ValidRequest();
        request.QuoteToken = "old-quote-token";

        var exception = await Assert.ThrowsAsync<CustomerApiConflictException>(() =>
            context.Service.CreateBookingAsync(request, ActorUserId));

        Assert.Contains("quoteToken", exception.Errors.Keys);
        Assert.Contains("no longer valid", exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(1, context.QuoteService.CallCount);
        Assert.Equal(0, context.ReservationService.CallCount);
    }

    [Fact]
    public async Task CreateBookingAsync_DeniesPayAtHotelWhenRatePlanDisallowsIt()
    {
        var context = TestContext.Create();
        context.Repository.PayAtHotelAllowed = false;

        var exception = await Assert.ThrowsAsync<CustomerApiConflictException>(() =>
            context.Service.CreateBookingAsync(ValidRequest(), ActorUserId));

        Assert.Contains("Pay-at-hotel is not available", exception.Message);
        Assert.Equal(0, context.QuoteService.CallCount);
        Assert.Equal(0, context.ReservationService.CallCount);
    }

    [Fact]
    public async Task CreateBookingAsync_RequiresQuoteToken()
    {
        var context = TestContext.Create();
        var request = ValidRequest();
        request.QuoteToken = null;

        var exception = await Assert.ThrowsAsync<CustomerApiValidationException>(() =>
            context.Service.CreateBookingAsync(request, ActorUserId));

        Assert.Contains("quoteToken", exception.Errors.Keys);
        Assert.Equal(0, context.QuoteService.CallCount);
        Assert.Equal(0, context.ReservationService.CallCount);
    }

    [Fact]
    public async Task CreateBookingAsync_RequiresTermsForOnlinePayment()
    {
        var context = TestContext.Create();
        var request = ValidRequest();
        request.PaymentOption = "PayNow";
        request.TermsAccepted = false;

        var exception = await Assert.ThrowsAsync<CustomerApiValidationException>(() =>
            context.Service.CreateBookingAsync(request, ActorUserId));

        Assert.Contains("termsAccepted", exception.Errors.Keys);
        Assert.Equal(0, context.QuoteService.CallCount);
        Assert.Equal(0, context.ReservationService.CallCount);
    }

    [Fact]
    public async Task CreateBookingAsync_RejectsAdminOnlyFields()
    {
        var context = TestContext.Create();
        var request = ValidRequest();
        request.AdditionalData = new Dictionary<string, JsonElement>
        {
            ["bookingSourceId"] = Element("99"),
            ["grandTotalAmount"] = Element("1"),
            ["isVip"] = Element("true")
        };

        var exception = await Assert.ThrowsAsync<CustomerApiValidationException>(() =>
            context.Service.CreateBookingAsync(request, ActorUserId));

        Assert.Contains("request", exception.Errors.Keys);
        Assert.Contains("bookingSourceId", exception.Errors["request"][0], StringComparison.OrdinalIgnoreCase);
        Assert.Contains("grandTotalAmount", exception.Errors["request"][0], StringComparison.OrdinalIgnoreCase);
        Assert.Contains("isVip", exception.Errors["request"][0], StringComparison.OrdinalIgnoreCase);
        Assert.Equal(0, context.QuoteService.CallCount);
        Assert.Equal(0, context.ReservationService.CallCount);
    }

    private static CustomerBookingCreateRequest ValidRequest() => new()
    {
        HotelId = HotelId,
        RoomTypeId = RoomTypeId,
        RatePlanId = RatePlanId,
        CheckInDate = new DateOnly(2026, 7, 10),
        CheckoutDate = new DateOnly(2026, 7, 12),
        Adults = 2,
        Children = 0,
        Rooms = 1,
        ExtraBeds = 0,
        PromoCode = "SUMMER10",
        AvailabilityOptionId = "option-1",
        QuoteToken = "quote-1",
        PaymentOption = "PayAtHotel",
        IdempotencyKey = "booking-create-key",
        TermsAccepted = true,
        Guest = new CustomerGuestInputDto
        {
            FirstName = "Asha",
            LastName = "Patel",
            Email = "asha@example.com",
            MobileNumber = "+919876543210"
        },
        SendEmail = true
    };

    private static JsonElement Element(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }

    private sealed class TestContext
    {
        public required CustomerBookingService Service { get; init; }
        public required RecordingCustomerBookingRepository Repository { get; init; }
        public required RecordingBookingQuoteService QuoteService { get; init; }
        public required RecordingNewReservationService ReservationService { get; init; }
        public required RecordingNotificationPublisher NotificationPublisher { get; init; }

        public static TestContext Create()
        {
            var repository = new RecordingCustomerBookingRepository();
            var quoteService = new RecordingBookingQuoteService();
            var reservationService = new RecordingNewReservationService();
            var notificationPublisher = new RecordingNotificationPublisher();
            var service = new CustomerBookingService(
                repository,
                new FixedCustomerIdentityScopeService(),
                new ThrowingAvailabilitySearchService(),
                quoteService,
                reservationService,
                new ThrowingBookingLifecycleService(),
                notificationPublisher,
                new ThrowingPaymentGatewayApplicationService(),
                NullLogger<CustomerBookingService>.Instance);

            return new TestContext
            {
                Service = service,
                Repository = repository,
                QuoteService = quoteService,
                ReservationService = reservationService,
                NotificationPublisher = notificationPublisher
            };
        }
    }

    private sealed class FixedCustomerIdentityScopeService : ICustomerIdentityScopeService
    {
        public Task<CustomerIdentityScopeRecord> ResolveAsync(Guid userId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new CustomerIdentityScopeRecord
            {
                UserId = userId,
                CustomerAccountId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd"),
                CustomerIds = [CustomerId],
                GuestIds = [GuestId],
                Email = "asha@example.com",
                MobileNumber = "+919876543210"
            });
    }

    private sealed class RecordingCustomerBookingRepository : ICustomerBookingRepository
    {
        public int BookingSourceId { get; } = 501;
        public int CustomerTypeId { get; } = 601;
        public int GuestTypeId { get; } = 701;
        public bool PayAtHotelAllowed { get; set; } = true;
        public CustomerOwnedBookingRecord? OwnedBooking { get; set; }
        public List<CustomerOwnedBookingRecord> OwnedBookings { get; } = [];
        public IReadOnlyList<CustomerOwnedBookingRoomRecord> Rooms { get; set; } = [];
        public IReadOnlyList<CustomerOwnedPaymentRecord> Payments { get; set; } = [];
        public IReadOnlyList<CustomerNotificationRecord> Notifications { get; set; } = [];
        public CustomerBookingListCriteria? LastBookingListCriteria { get; private set; }
        public CustomerNotificationCriteria? LastNotificationCriteria { get; private set; }

        public Task<PublicHotelRecord?> GetPublicHotelAsync(Guid hotelId, CancellationToken cancellationToken = default) =>
            Task.FromResult<PublicHotelRecord?>(new PublicHotelRecord
            {
                HotelId = hotelId,
                HotelName = "Shiv Sai Test Hotel",
                CurrencyCode = "INR",
                LowestPricePerNight = 2100m,
                PayAtHotelAvailable = PayAtHotelAllowed,
                OnlinePaymentAvailable = true
            });

        public Task<PublicRoomTypeRecord?> GetPublicRoomTypeAsync(Guid hotelId, Guid roomTypeId, CancellationToken cancellationToken = default) =>
            Task.FromResult<PublicRoomTypeRecord?>(new PublicRoomTypeRecord
            {
                HotelId = hotelId,
                RoomTypeId = roomTypeId,
                RoomTypeName = roomTypeId == SuiteRoomTypeId ? "Customer Suite" : "Customer Deluxe Room",
                BaseOccupancy = 2,
                MaxOccupancy = 3,
                MaxAdults = 2,
                MaxChildren = 1,
                BaseRate = 2100m,
                AvailableRooms = 2
            });

        public Task<int?> GetPublicBookingSourceIdAsync(CancellationToken cancellationToken = default) => Task.FromResult<int?>(BookingSourceId);
        public Task<int?> GetDefaultCustomerTypeIdAsync(CancellationToken cancellationToken = default) => Task.FromResult<int?>(CustomerTypeId);
        public Task<int?> GetDefaultGuestTypeIdAsync(CancellationToken cancellationToken = default) => Task.FromResult<int?>(GuestTypeId);
        public Task<bool> IsPayAtHotelAllowedAsync(Guid hotelId, Guid ratePlanId, CancellationToken cancellationToken = default) => Task.FromResult(PayAtHotelAllowed);

        public Task<CustomerIdentityScopeRecord> GetCustomerScopeAsync(Guid userId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerPagedResultRecord<PublicHotelRecord>> SearchPublicHotelsAsync(PublicHotelSearchCriteria criteria, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerOwnedBookingRecord?> GetOwnedBookingAsync(Guid bookingId, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default) =>
            Task.FromResult(OwnedBooking?.BookingId == bookingId ? OwnedBooking : OwnedBookings.FirstOrDefault(booking => booking.BookingId == bookingId));
        public Task<CustomerOwnedBookingRecord?> GetOwnedBookingByNumberAsync(string bookingNumber, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default) =>
            Task.FromResult(OwnedBooking is not null && OwnedBooking.BookingNumber.Equals(bookingNumber, StringComparison.OrdinalIgnoreCase)
                ? OwnedBooking
                : OwnedBookings.FirstOrDefault(booking => booking.BookingNumber.Equals(bookingNumber, StringComparison.OrdinalIgnoreCase)));

        public Task<CustomerPagedResultRecord<CustomerOwnedBookingRecord>> ListOwnedBookingsAsync(CustomerBookingListCriteria criteria, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default)
        {
            LastBookingListCriteria = criteria;
            var items = OwnedBookings.Count > 0
                ? OwnedBookings
                : OwnedBooking is null ? [] : new List<CustomerOwnedBookingRecord> { OwnedBooking };

            if (!string.IsNullOrWhiteSpace(criteria.Status))
            {
                items = items.Where(booking => booking.BookingStatus.Equals(criteria.Status, StringComparison.OrdinalIgnoreCase)).ToList();
            }

            return Task.FromResult(new CustomerPagedResultRecord<CustomerOwnedBookingRecord>
            {
                Items = items,
                TotalCount = items.Count,
                Page = criteria.Page,
                PageSize = criteria.PageSize
            });
        }

        public Task<IReadOnlyList<CustomerOwnedBookingRoomRecord>> GetOwnedBookingRoomsAsync(Guid bookingId, CancellationToken cancellationToken = default) => Task.FromResult(Rooms);
        public Task<IReadOnlyList<CustomerOwnedPaymentRecord>> GetOwnedBookingPaymentsAsync(Guid bookingId, CancellationToken cancellationToken = default) => Task.FromResult(Payments);
        public Task<CustomerOwnedPaymentRecord?> GetOwnedPaymentAsync(Guid paymentId, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerPaymentSessionRecord> CreatePaymentSessionAsync(CustomerPaymentSessionCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerProfileRecord?> GetProfileAsync(CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerProfileRecord> UpsertProfileAsync(CustomerProfileUpdateCommand command, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<CustomerPagedResultRecord<CustomerNotificationRecord>> ListNotificationsAsync(CustomerNotificationCriteria criteria, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default)
        {
            LastNotificationCriteria = criteria;
            var items = criteria.UnreadOnly
                ? Notifications.Where(notification => !notification.IsRead).ToList()
                : Notifications.ToList();

            return Task.FromResult(new CustomerPagedResultRecord<CustomerNotificationRecord>
            {
                Items = items,
                TotalCount = items.Count,
                Page = criteria.Page,
                PageSize = criteria.PageSize
            });
        }
    }

    private sealed class RecordingBookingQuoteService : IBookingQuoteService
    {
        public BookingQuoteRequest? LastRequest { get; private set; }
        public int CallCount { get; private set; }
        public Exception? Exception { get; set; }

        public Task<BookingQuoteResponse> QuoteAsync(BookingQuoteRequest request, CancellationToken cancellationToken = default)
        {
            LastRequest = request;
            CallCount++;
            if (Exception is not null)
            {
                throw Exception;
            }

            var roomLines = request.RoomLines.Select((line, index) => new BookingQuoteRoomLineResponse
            {
                LineIndex = index,
                LineNumber = line.LineNumber == 0 ? index + 1 : line.LineNumber,
                RoomTypeId = line.RoomTypeId,
                RatePlanId = line.RatePlanId,
                Rooms = line.Rooms,
                NumberOfRooms = line.NumberOfRooms == 0 ? line.Rooms : line.NumberOfRooms,
                Adults = line.Adults,
                Children = line.Children,
                ExtraBeds = line.ExtraBeds,
                CurrencyCode = "INR",
                RoomCharges = line.RoomTypeId == SuiteRoomTypeId ? 5400m : 3600m,
                DiscountAmount = 0m,
                TaxAmount = line.RoomTypeId == SuiteRoomTypeId ? 800m : 600m,
                LineTotalAmount = line.RoomTypeId == SuiteRoomTypeId ? 6200m : 4200m
            }).ToList();
            var roomCharges = roomLines.Count == 0 ? 3600m : roomLines.Sum(x => x.RoomCharges);
            var taxAmount = roomLines.Count == 0 ? 600m : roomLines.Sum(x => x.TaxAmount);
            var total = roomLines.Count == 0 ? 4200m : roomLines.Sum(x => x.LineTotalAmount);

            return Task.FromResult(new BookingQuoteResponse
            {
                QuoteId = request.RoomLines.Count > 1 ? "multi:1:quote-deluxe;2:quote-suite" : "quote-1",
                HotelId = request.HotelId,
                RoomTypeId = request.RoomTypeId,
                RatePlanId = request.RatePlanId,
                CheckInDate = request.CheckInDate,
                CheckoutDate = request.CheckoutDate,
                Nights = 2,
                Rooms = request.Rooms,
                Adults = request.Adults,
                Children = request.Children,
                ExtraBeds = request.ExtraBeds,
                CurrencyCode = "INR",
                RoomCharges = roomCharges,
                DiscountAmount = 0m,
                TaxAmount = taxAmount,
                GrandTotalAmount = total,
                AdvanceRequiredAmount = 0m,
                BalanceAmount = total,
                CancellationPolicy = new QuotePolicySummary { Id = 901, Name = "Flexible", Summary = "Flexible cancellation", RefundAllowed = true },
                NoShowPolicy = new QuotePolicySummary { Id = 902, Name = "No show", Summary = "No-show charge applies", RefundAllowed = false },
                RoomLines = roomLines
            });
        }
    }

    private sealed class RecordingNewReservationService : INewReservationService
    {
        public NewReservationRequest? LastRequest { get; private set; }
        public int CallCount { get; private set; }
        public Exception? Exception { get; set; }
        public NewReservationResponse Response { get; } = new()
        {
            BookingId = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee"),
            BookingNumber = "WEB-1001",
            HotelId = HotelId,
            CustomerId = CustomerId,
            PrimaryGuestId = GuestId,
            BookingStatus = "Confirmed",
            PaymentStatus = "Unpaid",
            CheckInDate = new DateOnly(2026, 7, 10),
            CheckoutDate = new DateOnly(2026, 7, 12),
            Nights = 2,
            TotalNights = 2,
            CurrencyCode = "INR",
            GrandTotalAmount = 4200m,
            BalanceAmount = 4200m,
            RoomLines =
            [
                new NewReservationRoomLineResponse
                {
                    RoomTypeId = RoomTypeId,
                    RatePlanId = RatePlanId,
                    Rooms = 1,
                    NumberOfRooms = 1,
                    Adults = 2,
                    Children = 0,
                    LineTotalAmount = 4200m
                }
            ],
            Guests =
            [
                new NewReservationGuestResponse
                {
                    GuestId = GuestId,
                    FirstName = "Asha",
                    LastName = "Patel",
                    IsPrimary = true,
                    IsPrimaryGuest = true
                }
            ],
            Payments =
            [
                new NewReservationPaymentResponse
                {
                    BookingPaymentId = Guid.Parse("ffffffff-ffff-ffff-ffff-ffffffffffff"),
                    PaymentType = "BookingPayment",
                    PaymentMode = "PayAtHotel",
                    PaymentStatus = "Unpaid",
                    Amount = 0m,
                    PaymentAmount = 0m,
                    TransactionReference = "internal-gateway-reference"
                }
            ],
            Message = "Reservation created successfully."
        };

        public Task<NewReservationResponse> CreateAsync(NewReservationRequest request, Guid actorUserId, CancellationToken cancellationToken = default)
        {
            LastRequest = request;
            CallCount++;
            if (Exception is not null)
            {
                throw Exception;
            }

            return Task.FromResult(Response);
        }

        public Task<ConfirmReservationResponse> ConfirmAsync(Guid bookingId, ConfirmReservationRequest request, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    private sealed class RecordingNotificationPublisher : INotificationEventPublisher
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

    private sealed class ThrowingBookingLifecycleService : IBookingLifecycleService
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
