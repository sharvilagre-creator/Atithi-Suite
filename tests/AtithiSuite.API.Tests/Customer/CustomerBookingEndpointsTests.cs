using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AtithiSuite.Application.DTOs.Customer;
using AtithiSuite.Application.DTOs.Payments;
using AtithiSuite.Application.Services;
using AtithiSuite.API.Tests.TestSupport;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace AtithiSuite.API.Tests.Customer;

public sealed class CustomerBookingEndpointsTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public CustomerBookingEndpointsTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task CreateBooking_ReturnsCreatedEnvelopeAndPassesCustomerIdempotencyHeader()
    {
        var service = new RecordingCustomerBookingService();
        using var factory = WithBookingService(service);
        var client = factory.CreateClient().WithCustomerIdentity();

        var response = await PostCreateAsync(client, ValidRequest(), "header-create-key");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(CustomerApiTestData.CustomerUserId, service.LastActorUserId);
        Assert.Equal("header-create-key", service.LastCreateRequest?.IdempotencyKey);
        Assert.Contains(service.Response.BookingId.ToString(), response.Headers.Location?.ToString());

        var json = await ReadJsonAsync(response);
        Assert.True(json.GetProperty("success").GetBoolean());
        Assert.Equal(service.Response.BookingId, json.GetProperty("data").GetProperty("bookingId").GetGuid());
        Assert.Equal("WEB-1001", json.GetProperty("data").GetProperty("bookingNumber").GetString());
    }

    [Fact]
    public async Task CreateBooking_DeniesRequestsWithoutCustomerRole()
    {
        var service = new RecordingCustomerBookingService();
        using var factory = WithBookingService(service);
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthHandler.RolesHeader, string.Empty);

        var response = await PostCreateAsync(client, ValidRequest(), "roleless-key");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(0, service.CreateCallCount);
    }

    [Fact]
    public async Task CreateBooking_DeniesAdminToken()
    {
        var service = new RecordingCustomerBookingService();
        using var factory = WithBookingService(service);
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthHandler.RolesHeader, "Admin");

        var response = await PostCreateAsync(client, ValidRequest(), "admin-key");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(0, service.CreateCallCount);
    }

    [Fact]
    public async Task CreateBooking_ReturnsValidationEnvelope()
    {
        var service = new RecordingCustomerBookingService
        {
            Exception = new CustomerApiValidationException("Booking request is invalid.", new Dictionary<string, string[]>
            {
                ["termsAccepted"] = ["Terms must be accepted before online payment."]
            })
        };
        using var factory = WithBookingService(service);
        var client = factory.CreateClient().WithCustomerIdentity();

        var response = await PostCreateAsync(client, ValidRequest(), "validation-key");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var json = await ReadJsonAsync(response);
        Assert.False(json.GetProperty("success").GetBoolean());
        Assert.Equal("Booking request is invalid.", json.GetProperty("message").GetString());
        Assert.Contains("Terms must be accepted", json.GetProperty("errors").GetProperty("termsAccepted")[0].GetString());
    }

    [Fact]
    public async Task CreateBooking_ReplaysSameIdempotentResponse()
    {
        var service = new RecordingCustomerBookingService();
        using var factory = WithBookingService(service);
        var client = factory.CreateClient().WithCustomerIdentity();

        var first = await PostCreateAsync(client, ValidRequest(), "same-create-key");
        var second = await PostCreateAsync(client, ValidRequest(), "same-create-key");

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Created, second.StatusCode);
        var firstJson = await ReadJsonAsync(first);
        var secondJson = await ReadJsonAsync(second);
        Assert.Equal(
            firstJson.GetProperty("data").GetProperty("bookingId").GetGuid(),
            secondJson.GetProperty("data").GetProperty("bookingId").GetGuid());
        Assert.Equal(2, service.CreateCallCount);
    }

    [Fact]
    public async Task CreateBooking_ReturnsConflictForIdempotencyMismatch()
    {
        var service = new RecordingCustomerBookingService
        {
            Exception = new CustomerApiConflictException("Idempotency key was reused with a different request.")
        };
        using var factory = WithBookingService(service);
        var client = factory.CreateClient().WithCustomerIdentity();

        var response = await PostCreateAsync(client, ValidRequest(), "conflict-key");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var json = await ReadJsonAsync(response);
        Assert.False(json.GetProperty("success").GetBoolean());
        Assert.Contains("Idempotency key", json.GetProperty("message").GetString());
    }

    [Fact]
    public async Task CreateBooking_ReturnsSoldOutConflictEnvelope()
    {
        var service = new RecordingCustomerBookingService
        {
            Exception = new CustomerApiConflictException("Selected room is no longer available.", new Dictionary<string, string[]>
            {
                ["availability"] = ["Selected room is sold out for the requested dates."]
            })
        };
        using var factory = WithBookingService(service);
        var client = factory.CreateClient().WithCustomerIdentity();

        var response = await PostCreateAsync(client, ValidRequest(), "sold-out-key");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var json = await ReadJsonAsync(response);
        Assert.Equal("Selected room is no longer available.", json.GetProperty("message").GetString());
        Assert.Contains("sold out", json.GetProperty("errors").GetProperty("availability")[0].GetString(), StringComparison.OrdinalIgnoreCase);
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

    private static Task<HttpResponseMessage> PostCreateAsync(HttpClient client, CustomerBookingCreateRequest request, string idempotencyKey)
    {
        var message = new HttpRequestMessage(HttpMethod.Post, "/api/v1/customer/bookings")
        {
            Content = JsonContent.Create(request)
        };
        message.Headers.Add("Idempotency-Key", idempotencyKey);
        return client.SendAsync(message);
    }

    private static CustomerBookingCreateRequest ValidRequest() => new()
    {
        HotelId = CustomerApiTestData.PublicHotelId,
        RoomTypeId = CustomerApiTestData.PublicRoomTypeId,
        RatePlanId = CustomerApiTestData.PublicRatePlanId,
        CheckInDate = CustomerApiTestData.PublicCheckIn,
        CheckoutDate = CustomerApiTestData.PublicCheckout,
        Adults = 2,
        Rooms = 1,
        QuoteToken = "quote-token-1",
        PaymentOption = "PayAtHotel",
        IdempotencyKey = "body-key-that-header-overrides",
        TermsAccepted = true,
        Guest = new CustomerGuestInputDto
        {
            FirstName = "Asha",
            LastName = "Patel",
            Email = "asha@example.test",
            MobileNumber = "+919876543210"
        }
    };

    private static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response)
    {
        var json = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }

    private sealed class RecordingCustomerBookingService : ICustomerBookingService
    {
        public CustomerBookingCreateRequest? LastCreateRequest { get; private set; }
        public Guid? LastActorUserId { get; private set; }
        public int CreateCallCount { get; private set; }
        public Exception? Exception { get; set; }
        public CustomerBookingResponse Response { get; } = new()
        {
            BookingId = CustomerApiTestData.BookingId,
            BookingNumber = "WEB-1001",
            HotelId = CustomerApiTestData.PublicHotelId,
            HotelName = "Shiv Sai Test Hotel",
            RoomTypeId = CustomerApiTestData.PublicRoomTypeId,
            RoomTypeName = "Customer Deluxe Room",
            CheckInDate = CustomerApiTestData.PublicCheckIn,
            CheckoutDate = CustomerApiTestData.PublicCheckout,
            Nights = 2,
            Rooms = 1,
            Guests = 2,
            BookingStatus = "Confirmed",
            PaymentStatus = "Unpaid",
            CurrencyCode = "INR",
            GrandTotalAmount = 4200m,
            BalanceAmount = 4200m,
            Message = "Reservation created successfully."
        };

        public Task<CustomerBookingResponse> CreateBookingAsync(CustomerBookingCreateRequest request, Guid actorUserId, CancellationToken cancellationToken = default)
        {
            LastCreateRequest = request;
            LastActorUserId = actorUserId;
            CreateCallCount++;
            if (Exception is not null)
            {
                throw Exception;
            }

            return Task.FromResult(Response);
        }

        public Task<CustomerPagedResult<PublicHotelSummaryDto>> SearchPublicHotelsAsync(PublicHotelSearchQuery query, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<PublicHotelDetailDto> GetPublicHotelAsync(Guid hotelId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<PublicRoomTypeDto> GetPublicRoomTypeAsync(Guid hotelId, Guid roomTypeId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerAvailabilitySearchResponse> SearchAvailabilityAsync(CustomerAvailabilitySearchRequest request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerAvailabilityOptionDto> QuoteAsync(CustomerBookingQuoteRequest request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerPagedResult<CustomerBookingSummaryDto>> ListBookingsAsync(CustomerBookingListQuery query, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerBookingDetailDto> GetBookingAsync(Guid bookingId, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerBookingDetailDto> GetBookingByReferenceAsync(string bookingNumber, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerCancellationQuoteDto> QuoteCancellationAsync(Guid bookingId, CustomerCancellationQuoteRequest request, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerBookingDetailDto> CancelAsync(Guid bookingId, CustomerCancelBookingRequest request, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerPaymentSessionDto> InitiatePaymentAsync(Guid bookingId, CustomerPaymentInitiateRequest request, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerPaymentSessionDto> ConfirmPaymentAsync(Guid bookingId, CustomerPaymentConfirmRequest request, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerPaymentSessionDto> GetPaymentSessionAsync(Guid paymentSessionId, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<BookingPaymentStatusDto> GetPaymentStatusAsync(Guid bookingId, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<CustomerPaymentHistoryDto>> GetPaymentHistoryAsync(Guid bookingId, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
