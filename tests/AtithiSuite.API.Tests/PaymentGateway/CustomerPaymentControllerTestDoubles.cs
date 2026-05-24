using System.Security.Claims;
using AtithiSuite.Application.DTOs.Customer;
using AtithiSuite.Application.DTOs.Payments;
using AtithiSuite.Application.Services;

namespace AtithiSuite.API.Tests.PaymentGateway;

internal sealed class RecordingCustomerBookingService : ICustomerBookingService
{
    public CustomerBookingCreateRequest? LastCreateRequest { get; private set; }
    public CustomerPaymentConfirmRequest? LastConfirmRequest { get; private set; }
    public Guid LastConfirmBookingId { get; private set; }
    public CustomerBookingResponse CreateResponse { get; set; } = new()
    {
        BookingId = RecordingPaymentGatewayRepository.BookingId,
        BookingNumber = "BK-1001",
        HotelId = RecordingPaymentGatewayRepository.HotelId,
        HotelName = "Atithi Grand Pune",
        RoomTypeName = "Deluxe Room",
        BookingStatus = "PendingPayment",
        PaymentStatus = "Pending",
        CurrencyCode = "INR",
        GrandTotalAmount = 2000m,
        BalanceAmount = 2000m,
        Message = "Booking hold created.",
        PaymentSession = new CustomerPaymentSessionDto
        {
            PaymentSessionId = RecordingPaymentGatewayRepository.SessionId.ToString(),
            BookingId = RecordingPaymentGatewayRepository.BookingId,
            BookingNumber = "BK-1001",
            Provider = "RAZORPAY",
            GatewayOrderId = "order_test_1",
            AmountDue = 2000m,
            AmountInSubUnits = 200000,
            CurrencyCode = "INR",
            ProviderName = "Razorpay",
            Status = "Created",
            ExpiresOnUtc = DateTime.UtcNow.AddMinutes(15)
        }
    };

    public CustomerPaymentSessionDto ConfirmResponse { get; set; } = new()
    {
        PaymentSessionId = RecordingPaymentGatewayRepository.SessionId.ToString(),
        BookingId = RecordingPaymentGatewayRepository.BookingId,
        Provider = "RAZORPAY",
        GatewayOrderId = "order_test_1",
        AmountDue = 2000m,
        AmountInSubUnits = 200000,
        CurrencyCode = "INR",
        ProviderName = "Razorpay",
        Status = "Created",
        ExpiresOnUtc = DateTime.UtcNow.AddMinutes(15)
    };

    public BookingPaymentStatusDto PaymentStatusResponse { get; set; } = new()
    {
        BookingId = RecordingPaymentGatewayRepository.BookingId,
        BookingStatus = "PendingPayment",
        PaymentStatus = "Pending",
        PaymentSessionId = RecordingPaymentGatewayRepository.SessionId,
        PaymentSessionStatus = "Created",
        HoldExpiresOnUtc = DateTime.UtcNow.AddMinutes(15)
    };

    public Task<CustomerBookingResponse> CreateBookingAsync(CustomerBookingCreateRequest request, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        LastCreateRequest = request;
        return Task.FromResult(CreateResponse);
    }

    public Task<CustomerPaymentSessionDto> ConfirmPaymentAsync(Guid bookingId, CustomerPaymentConfirmRequest request, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        LastConfirmBookingId = bookingId;
        LastConfirmRequest = request;
        return Task.FromResult(ConfirmResponse);
    }

    public Task<BookingPaymentStatusDto> GetPaymentStatusAsync(Guid bookingId, Guid actorUserId, CancellationToken cancellationToken = default) =>
        Task.FromResult(PaymentStatusResponse);

    public Task<CustomerPaymentSessionDto> GetPaymentSessionAsync(Guid paymentSessionId, Guid actorUserId, CancellationToken cancellationToken = default) =>
        Task.FromResult(ConfirmResponse);

    public Task<CustomerPaymentSessionDto> InitiatePaymentAsync(Guid bookingId, CustomerPaymentInitiateRequest request, Guid actorUserId, CancellationToken cancellationToken = default) =>
        Task.FromResult(ConfirmResponse);

    public Task<CustomerPagedResult<PublicHotelSummaryDto>> SearchPublicHotelsAsync(PublicHotelSearchQuery query, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<PublicHotelDetailDto> GetPublicHotelAsync(Guid hotelId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<PublicRoomTypeDto> GetPublicRoomTypeAsync(Guid hotelId, Guid roomTypeId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<CustomerAvailabilitySearchResponse> SearchAvailabilityAsync(CustomerAvailabilitySearchRequest request, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<CustomerAvailabilityOptionDto> QuoteAsync(CustomerBookingQuoteRequest request, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<CustomerPagedResult<CustomerBookingSummaryDto>> ListBookingsAsync(CustomerBookingListQuery query, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<CustomerBookingDetailDto> GetBookingAsync(Guid bookingId, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<CustomerBookingDetailDto> GetBookingByReferenceAsync(string bookingNumber, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<CustomerCancellationQuoteDto> QuoteCancellationAsync(Guid bookingId, CustomerCancellationQuoteRequest request, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<CustomerBookingDetailDto> CancelAsync(Guid bookingId, CustomerCancelBookingRequest request, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<IReadOnlyList<CustomerPaymentHistoryDto>> GetPaymentHistoryAsync(Guid bookingId, Guid actorUserId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
}

internal static class TestPrincipal
{
    public static ClaimsPrincipal Create() => new(new ClaimsIdentity(
        [new Claim(ClaimTypes.NameIdentifier, Guid.Parse("99999999-9999-9999-9999-999999999999").ToString())],
        authenticationType: "Test"));
}
