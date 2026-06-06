using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AtithiSuite.API.Tests.TestSupport;
using AtithiSuite.Application.DTOs.Availability;
using AtithiSuite.Application.DTOs.Booking;
using AtithiSuite.Application.DTOs.Customer;
using AtithiSuite.Application.DTOs.Payments;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace AtithiSuite.API.Tests.Customer;

public sealed class CustomerCancellationEndpointsTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public CustomerCancellationEndpointsTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task CancelQuoteAndConfirm_ReturnEnvelopesAndPassHeaderIdempotency()
    {
        var service = new RecordingCustomerBookingService();
        using var factory = WithBookingService(service);
        var client = factory.CreateClient().WithCustomerIdentity();

        var quote = await client.PostAsJsonAsync(
            $"/api/v1/customer/bookings/{CustomerApiTestData.BookingId}/cancel-quote",
            new CustomerCancellationQuoteRequest { CancellationReason = "Plan changed" });
        var cancel = await PostCancelAsync(client, new CustomerCancelBookingRequest
        {
            RowVersion = service.Quote.RowVersion,
            CancellationReason = "Plan changed",
            IdempotencyKey = "body-cancel-key"
        }, "header-cancel-key");

        Assert.Equal(HttpStatusCode.OK, quote.StatusCode);
        Assert.Equal(HttpStatusCode.OK, cancel.StatusCode);
        Assert.Equal(CustomerApiTestData.CustomerUserId, service.LastQuoteActorUserId);
        Assert.Equal(CustomerApiTestData.CustomerUserId, service.LastCancelActorUserId);
        Assert.Equal(CustomerApiTestData.BookingId, service.LastQuoteBookingId);
        Assert.Equal(CustomerApiTestData.BookingId, service.LastCancelBookingId);
        Assert.Equal("header-cancel-key", service.LastCancelRequest?.IdempotencyKey);
        Assert.True(service.MutationAttempted);

        var quoteJson = await ReadJsonAsync(quote);
        Assert.True(quoteJson.GetProperty("success").GetBoolean());
        Assert.True(quoteJson.GetProperty("data").GetProperty("cancellationAllowed").GetBoolean());
        Assert.Equal(1750m, quoteJson.GetProperty("data").GetProperty("refundDueAmount").GetDecimal());

        var cancelJson = await ReadJsonAsync(cancel);
        Assert.Equal("Cancelled", cancelJson.GetProperty("data").GetProperty("bookingStatus").GetString());
    }

    [Fact]
    public async Task CancellationEndpoints_DenyRequestsWithoutCustomerRoleBeforeMutation()
    {
        var service = new RecordingCustomerBookingService();
        using var factory = WithBookingService(service);
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthHandler.RolesHeader, string.Empty);

        var response = await PostCancelAsync(client, new CustomerCancelBookingRequest
        {
            RowVersion = service.Quote.RowVersion,
            CancellationReason = "Plan changed"
        }, "denied-cancel-key");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(0, service.CancelCallCount);
        Assert.False(service.MutationAttempted);
    }

    [Fact]
    public async Task CancellationEndpoints_MapNonOwnerNotFoundWithoutMutation()
    {
        var service = new RecordingCustomerBookingService
        {
            CancelException = new CustomerApiNotFoundException("Booking was not found.")
        };
        using var factory = WithBookingService(service);
        var client = factory.CreateClient().WithNonOwnerCustomerIdentity();

        var response = await PostCancelAsync(client, new CustomerCancelBookingRequest
        {
            RowVersion = service.Quote.RowVersion,
            CancellationReason = "Plan changed"
        }, "non-owner-key");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.False(service.MutationAttempted);
        var json = await ReadJsonAsync(response);
        Assert.False(json.GetProperty("success").GetBoolean());
        Assert.Equal("Booking was not found.", json.GetProperty("message").GetString());
    }

    [Fact]
    public async Task CancellationEndpoints_MapPolicyDenialValidationAndIdempotencyConflicts()
    {
        var service = new RecordingCustomerBookingService
        {
            Quote = new CustomerCancellationQuoteDto
            {
                BookingId = CustomerApiTestData.BookingId,
                BookingNumber = "WEB-1001",
                BookingStatus = "CheckedIn",
                PaymentStatus = "Paid",
                CancellationAllowed = false,
                DenialReason = "Booking status does not allow cancellation.",
                RowVersion = "row-version-1"
            }
        };
        using var deniedFactory = WithBookingService(service);
        var deniedClient = deniedFactory.CreateClient().WithCustomerIdentity();

        var denied = await deniedClient.PostAsJsonAsync(
            $"/api/v1/customer/bookings/{CustomerApiTestData.BookingId}/cancellation-quote",
            new CustomerCancellationQuoteRequest { CancellationReason = "Plan changed" });

        Assert.Equal(HttpStatusCode.OK, denied.StatusCode);
        var deniedJson = await ReadJsonAsync(denied);
        Assert.False(deniedJson.GetProperty("data").GetProperty("cancellationAllowed").GetBoolean());
        Assert.Contains("does not allow", deniedJson.GetProperty("data").GetProperty("denialReason").GetString());

        service = new RecordingCustomerBookingService
        {
            CancelException = new CustomerApiValidationException("Cancellation request is invalid.", new Dictionary<string, string[]>
            {
                ["rowVersion"] = ["RowVersion is required."]
            })
        };
        using var validationFactory = WithBookingService(service);
        var validationClient = validationFactory.CreateClient().WithCustomerIdentity();

        var validation = await PostCancelAsync(validationClient, new CustomerCancelBookingRequest(), "validation-key");

        Assert.Equal(HttpStatusCode.BadRequest, validation.StatusCode);
        Assert.False(service.MutationAttempted);
        var validationJson = await ReadJsonAsync(validation);
        Assert.Contains("RowVersion", validationJson.GetProperty("errors").GetProperty("rowVersion")[0].GetString());

        service = new RecordingCustomerBookingService
        {
            CancelException = new CustomerApiConflictException("Idempotency key was reused with a different request.")
        };
        using var conflictFactory = WithBookingService(service);
        var conflictClient = conflictFactory.CreateClient().WithCustomerIdentity();

        var conflict = await PostCancelAsync(conflictClient, new CustomerCancelBookingRequest
        {
            RowVersion = service.Quote.RowVersion,
            CancellationReason = "Plan changed"
        }, "conflict-key");

        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
        Assert.False(service.MutationAttempted);
        var conflictJson = await ReadJsonAsync(conflict);
        Assert.Contains("Idempotency key", conflictJson.GetProperty("message").GetString());
    }

    private WebApplicationFactory<Program> WithBookingService(RecordingCustomerBookingService service) =>
        _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<ICustomerBookingService>();
                services.AddSingleton<ICustomerBookingService>(service);
            });
        });

    private static Task<HttpResponseMessage> PostCancelAsync(HttpClient client, CustomerCancelBookingRequest request, string idempotencyKey)
    {
        var message = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/customer/bookings/{CustomerApiTestData.BookingId}/cancel")
        {
            Content = JsonContent.Create(request)
        };
        message.Headers.Add("Idempotency-Key", idempotencyKey);
        return client.SendAsync(message);
    }

    private static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response)
    {
        var json = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }

    private sealed class RecordingCustomerBookingService : ICustomerBookingService
    {
        public int QuoteCallCount { get; private set; }
        public int CancelCallCount { get; private set; }
        public bool MutationAttempted { get; private set; }
        public Guid? LastQuoteBookingId { get; private set; }
        public Guid? LastQuoteActorUserId { get; private set; }
        public Guid? LastCancelBookingId { get; private set; }
        public Guid? LastCancelActorUserId { get; private set; }
        public CustomerCancellationQuoteRequest? LastQuoteRequest { get; private set; }
        public CustomerCancelBookingRequest? LastCancelRequest { get; private set; }
        public Exception? QuoteException { get; set; }
        public Exception? CancelException { get; set; }

        public CustomerCancellationQuoteDto Quote { get; set; } = new()
        {
            BookingId = CustomerApiTestData.BookingId,
            BookingNumber = "WEB-1001",
            BookingStatus = "Confirmed",
            PaymentStatus = "Paid",
            GrandTotalAmount = 2000m,
            PaidAmount = 2000m,
            CancellationCharge = 250m,
            RefundDueAmount = 1750m,
            BalanceToCollect = 0m,
            CancellationAllowed = true,
            RowVersion = "row-version-1"
        };

        public CustomerBookingDetailDto Cancelled { get; } = new()
        {
            BookingId = CustomerApiTestData.BookingId,
            BookingNumber = "WEB-1001",
            HotelId = CustomerApiTestData.PublicHotelId,
            HotelName = "Atithi Grand Pune",
            RoomTypeName = "Deluxe Room",
            CheckInDate = new DateOnly(2026, 6, 10),
            CheckoutDate = new DateOnly(2026, 6, 12),
            Nights = 2,
            Rooms = 1,
            Guests = 2,
            BookingStatus = "Cancelled",
            PaymentStatus = "RefundDue",
            CurrencyCode = "INR",
            GrandTotalAmount = 2000m,
            PaidAmount = 2000m,
            BalanceAmount = 0m,
            RefundDueAmount = 1750m,
            RowVersion = "row-version-2"
        };

        public Task<CustomerCancellationQuoteDto> QuoteCancellationAsync(Guid bookingId, CustomerCancellationQuoteRequest request, Guid actorUserId, CancellationToken cancellationToken = default)
        {
            QuoteCallCount++;
            LastQuoteBookingId = bookingId;
            LastQuoteActorUserId = actorUserId;
            LastQuoteRequest = request;
            if (QuoteException is not null) throw QuoteException;
            return Task.FromResult(Quote);
        }

        public Task<CustomerBookingDetailDto> CancelAsync(Guid bookingId, CustomerCancelBookingRequest request, Guid actorUserId, CancellationToken cancellationToken = default)
        {
            CancelCallCount++;
            LastCancelBookingId = bookingId;
            LastCancelActorUserId = actorUserId;
            LastCancelRequest = request;
            if (CancelException is not null) throw CancelException;
            MutationAttempted = true;
            return Task.FromResult(Cancelled);
        }

        public Task<CustomerPagedResult<PublicHotelSummaryDto>> SearchPublicHotelsAsync(PublicHotelSearchQuery query, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<PublicHotelDetailDto> GetPublicHotelAsync(Guid hotelId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<PublicRoomTypeDto> GetPublicRoomTypeAsync(Guid hotelId, Guid roomTypeId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerAvailabilitySearchResponse> SearchAvailabilityAsync(CustomerAvailabilitySearchRequest request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerAvailabilityOptionDto> QuoteAsync(CustomerBookingQuoteRequest request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerBookingResponse> CreateBookingAsync(CustomerBookingCreateRequest request, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerPagedResult<CustomerBookingSummaryDto>> ListBookingsAsync(CustomerBookingListQuery query, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerBookingDetailDto> GetBookingAsync(Guid bookingId, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerBookingDetailDto> GetBookingByReferenceAsync(string bookingNumber, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerPaymentSessionDto> InitiatePaymentAsync(Guid bookingId, CustomerPaymentInitiateRequest request, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerPaymentSessionDto> ConfirmPaymentAsync(Guid bookingId, CustomerPaymentConfirmRequest request, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerPaymentSessionDto> GetPaymentSessionAsync(Guid paymentSessionId, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<BookingPaymentStatusDto> GetPaymentStatusAsync(Guid bookingId, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<CustomerPaymentHistoryDto>> GetPaymentHistoryAsync(Guid bookingId, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
