using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AtithiSuite.API.Tests.TestSupport;
using AtithiSuite.Application.DTOs.Customer;
using AtithiSuite.Application.DTOs.Payments;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace AtithiSuite.API.Tests.Customer;

public sealed class CustomerPaymentEndpointsTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public CustomerPaymentEndpointsTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task CreatePaymentSession_ReturnsEnvelopeAndPassesHeaderIdempotency()
    {
        var service = new RecordingCustomerBookingService();
        using var factory = WithBookingService(service);
        var client = factory.CreateClient().WithCustomerIdentity();

        var response = await PostPaymentAsync(client, "payment-session", new CustomerPaymentInitiateRequest
        {
            PaymentPurpose = "BookingPayment",
            GatewayProviderCode = "RAZORPAY",
            IdempotencyKey = "body-key"
        }, "header-payment-key");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(CustomerApiTestData.CustomerUserId, service.LastInitiateActorUserId);
        Assert.Equal(CustomerApiTestData.BookingId, service.LastInitiateBookingId);
        Assert.Equal("header-payment-key", service.LastInitiateRequest?.IdempotencyKey);

        var json = await ReadJsonAsync(response);
        Assert.True(json.GetProperty("success").GetBoolean());
        Assert.Equal(service.Session.PaymentSessionId, json.GetProperty("data").GetProperty("paymentSessionId").GetString());
        Assert.Equal(200000, json.GetProperty("data").GetProperty("amountInSubUnits").GetInt64());
    }

    [Fact]
    public async Task PayBalance_ForcesPayBalancePurposeAndReturnsEnvelope()
    {
        var service = new RecordingCustomerBookingService();
        using var factory = WithBookingService(service);
        var client = factory.CreateClient().WithCustomerIdentity();

        var response = await PostPaymentAsync(client, "pay-balance", new CustomerPaymentInitiateRequest
        {
            PaymentPurpose = "BookingPayment",
            IdempotencyKey = "body-key"
        }, "balance-key");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("PayBalance", service.LastInitiateRequest?.PaymentPurpose);
        Assert.Equal("balance-key", service.LastInitiateRequest?.IdempotencyKey);
    }

    [Fact]
    public async Task PaymentStatusAndHistory_ReturnCustomerEnvelopes()
    {
        var service = new RecordingCustomerBookingService();
        using var factory = WithBookingService(service);
        var client = factory.CreateClient().WithCustomerIdentity();

        var status = await client.GetAsync($"/api/v1/customer/bookings/{CustomerApiTestData.BookingId}/payment-status");
        var history = await client.GetAsync($"/api/v1/customer/bookings/{CustomerApiTestData.BookingId}/payments");

        Assert.Equal(HttpStatusCode.OK, status.StatusCode);
        Assert.Equal(HttpStatusCode.OK, history.StatusCode);

        var statusJson = await ReadJsonAsync(status);
        Assert.Equal("PendingPayment", statusJson.GetProperty("data").GetProperty("bookingStatus").GetString());

        var historyJson = await ReadJsonAsync(history);
        Assert.Equal("********7890", historyJson.GetProperty("data")[0].GetProperty("maskedTransactionReference").GetString());
    }

    [Fact]
    public async Task PaymentEndpoints_DenyRequestsWithoutCustomerRole()
    {
        var service = new RecordingCustomerBookingService();
        using var factory = WithBookingService(service);
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthHandler.RolesHeader, string.Empty);

        var response = await PostPaymentAsync(client, "payment-session", new CustomerPaymentInitiateRequest(), "denied-key");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(0, service.InitiateCallCount);
    }

    [Fact]
    public async Task PaymentEndpoints_ReturnNotFoundForNonOwner()
    {
        var service = new RecordingCustomerBookingService
        {
            StatusException = new CustomerApiNotFoundException("Booking was not found.")
        };
        using var factory = WithBookingService(service);
        var client = factory.CreateClient().WithNonOwnerCustomerIdentity();

        var response = await client.GetAsync($"/api/v1/customer/bookings/{CustomerApiTestData.BookingId}/payment-status");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var json = await ReadJsonAsync(response);
        Assert.False(json.GetProperty("success").GetBoolean());
        Assert.Equal("Booking was not found.", json.GetProperty("message").GetString());
    }

    [Fact]
    public async Task PaymentSession_ReturnsValidationAndIdempotencyConflicts()
    {
        var service = new RecordingCustomerBookingService
        {
            InitiateException = new CustomerApiValidationException("Payment request is invalid.", new Dictionary<string, string[]>
            {
                ["returnUrl"] = ["Return URL is invalid."]
            })
        };
        using var validationFactory = WithBookingService(service);
        var validationClient = validationFactory.CreateClient().WithCustomerIdentity();

        var validation = await PostPaymentAsync(validationClient, "payment-session", new CustomerPaymentInitiateRequest(), "validation-key");

        Assert.Equal(HttpStatusCode.BadRequest, validation.StatusCode);
        var validationJson = await ReadJsonAsync(validation);
        Assert.Contains("Return URL", validationJson.GetProperty("errors").GetProperty("returnUrl")[0].GetString());

        service = new RecordingCustomerBookingService
        {
            InitiateException = new CustomerApiConflictException("Idempotency key was reused with a different request.")
        };
        using var conflictFactory = WithBookingService(service);
        var conflictClient = conflictFactory.CreateClient().WithCustomerIdentity();

        var conflict = await PostPaymentAsync(conflictClient, "payment-session", new CustomerPaymentInitiateRequest(), "conflict-key");

        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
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

    private static Task<HttpResponseMessage> PostPaymentAsync(
        HttpClient client,
        string action,
        CustomerPaymentInitiateRequest request,
        string idempotencyKey)
    {
        var message = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/customer/bookings/{CustomerApiTestData.BookingId}/{action}")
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
        public int InitiateCallCount { get; private set; }
        public Guid? LastInitiateBookingId { get; private set; }
        public Guid? LastInitiateActorUserId { get; private set; }
        public CustomerPaymentInitiateRequest? LastInitiateRequest { get; private set; }
        public Exception? InitiateException { get; set; }
        public Exception? StatusException { get; set; }
        public CustomerPaymentSessionDto Session { get; } = new()
        {
            PaymentSessionId = "session-1",
            BookingId = CustomerApiTestData.BookingId,
            BookingNumber = "WEB-1001",
            Provider = "RAZORPAY",
            ProviderName = "Razorpay",
            GatewayOrderId = "order_test_1",
            AmountDue = 2000m,
            AmountInSubUnits = 200000,
            CurrencyCode = "INR",
            Status = "Created",
            ExpiresOnUtc = DateTime.UtcNow.AddMinutes(15)
        };

        public Task<CustomerPaymentSessionDto> InitiatePaymentAsync(Guid bookingId, CustomerPaymentInitiateRequest request, Guid actorUserId, CancellationToken cancellationToken = default)
        {
            InitiateCallCount++;
            LastInitiateBookingId = bookingId;
            LastInitiateActorUserId = actorUserId;
            LastInitiateRequest = request;
            if (InitiateException is not null) throw InitiateException;
            return Task.FromResult(Session);
        }

        public Task<BookingPaymentStatusDto> GetPaymentStatusAsync(Guid bookingId, Guid actorUserId, CancellationToken cancellationToken = default)
        {
            if (StatusException is not null) throw StatusException;
            return Task.FromResult(new BookingPaymentStatusDto
            {
                BookingId = bookingId,
                BookingStatus = "PendingPayment",
                PaymentStatus = "Pending",
                PaymentSessionId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                PaymentSessionStatus = "Created",
                HoldExpiresOnUtc = DateTime.UtcNow.AddMinutes(15)
            });
        }

        public Task<IReadOnlyList<CustomerPaymentHistoryDto>> GetPaymentHistoryAsync(Guid bookingId, Guid actorUserId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<CustomerPaymentHistoryDto>>([
                new CustomerPaymentHistoryDto
                {
                    PaymentId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
                    PaymentType = "Receipt",
                    PaymentMode = "Razorpay",
                    Amount = 2000m,
                    CurrencyCode = "INR",
                    PaymentStatus = "Paid",
                    MaskedTransactionReference = "********7890"
                }
            ]);

        public Task<CustomerPaymentSessionDto> GetPaymentSessionAsync(Guid paymentSessionId, Guid actorUserId, CancellationToken cancellationToken = default) => Task.FromResult(Session);
        public Task<CustomerPaymentSessionDto> ConfirmPaymentAsync(Guid bookingId, CustomerPaymentConfirmRequest request, Guid actorUserId, CancellationToken cancellationToken = default) => Task.FromResult(Session);
        public Task<CustomerPagedResult<PublicHotelSummaryDto>> SearchPublicHotelsAsync(PublicHotelSearchQuery query, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<PublicHotelDetailDto> GetPublicHotelAsync(Guid hotelId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<PublicRoomTypeDto> GetPublicRoomTypeAsync(Guid hotelId, Guid roomTypeId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerAvailabilitySearchResponse> SearchAvailabilityAsync(CustomerAvailabilitySearchRequest request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerAvailabilityOptionDto> QuoteAsync(CustomerBookingQuoteRequest request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerBookingResponse> CreateBookingAsync(CustomerBookingCreateRequest request, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerPagedResult<CustomerBookingSummaryDto>> ListBookingsAsync(CustomerBookingListQuery query, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerBookingDetailDto> GetBookingAsync(Guid bookingId, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerBookingDetailDto> GetBookingByReferenceAsync(string bookingNumber, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerCancellationQuoteDto> QuoteCancellationAsync(Guid bookingId, CustomerCancellationQuoteRequest request, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerBookingDetailDto> CancelAsync(Guid bookingId, CustomerCancelBookingRequest request, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
