using AtithiSuite.Application.DTOs.Payments;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AtithiSuite.API.Tests.PaymentGateway;

public sealed class PaymentGatewayRetryTests
{
    [Fact]
    public async Task CreatePaymentSessionForBookingAsync_ReturnsExistingActiveSession()
    {
        var active = RecordingPaymentGatewayRepository.DefaultSession();
        active.PaymentSessionStatus = "Initiated";
        active.ExpiresOnUtc = DateTime.UtcNow.AddMinutes(10);
        var repo = new RecordingPaymentGatewayRepository { LatestSession = active, Session = active };
        var gateway = new RecordingPaymentGatewayService();
        var service = CreateService(repo, gateway);

        var result = await service.CreatePaymentSessionForBookingAsync(Booking(), new CreateCustomerPaymentSessionRequest
        {
            PaymentPurpose = "BookingPayment",
            ProviderCode = "RAZORPAY",
            IdempotencyKey = "idem-1"
        }, Guid.NewGuid());

        Assert.Equal(active.PaymentSessionId, result.PaymentSessionId);
        Assert.Equal("Initiated", result.PaymentSessionStatus);
        Assert.Empty(gateway.OrderRequests);
        Assert.Null(repo.CreatedSessionCommand);
    }

    [Fact]
    public async Task CreatePaymentSessionForBookingAsync_FailedSessionRetry_CreatesNewGatewayOrderUsingBackendBalance()
    {
        var failed = RecordingPaymentGatewayRepository.DefaultSession();
        failed.PaymentSessionStatus = "Failed";
        failed.ExpiresOnUtc = DateTime.UtcNow.AddMinutes(10);
        var repo = new RecordingPaymentGatewayRepository { LatestSession = failed };
        var gateway = new RecordingPaymentGatewayService();
        var service = CreateService(repo, gateway);
        var booking = Booking(balanceAmount: 3456.78m);

        var result = await service.CreatePaymentSessionForBookingAsync(booking, new CreateCustomerPaymentSessionRequest
        {
            PaymentPurpose = "BookingPayment",
            ProviderCode = "RAZORPAY",
            ReturnUrl = "https://app.example/payment/success",
            CancelUrl = "https://app.example/payment/failed",
            IdempotencyKey = "retry-1"
        }, Guid.Parse("55555555-5555-5555-5555-555555555555"));

        Assert.Equal(3456.78m, repo.CreatedSessionCommand?.Amount);
        Assert.Equal(345678, repo.CreatedSessionCommand?.AmountInSubUnits);
        var order = Assert.Single(gateway.OrderRequests);
        Assert.Equal(3456.78m, order.Amount);
        Assert.Equal(345678, order.AmountInSubUnits);
        Assert.Equal("retry-1", repo.CreatedSessionCommand?.IdempotencyKey);
        Assert.Equal("order_test_1", result.GatewayOrderId);
        Assert.Equal("rzp_test_public", result.CheckoutOptions?.Key);
    }

    private static CustomerOwnedBookingRecord Booking(decimal balanceAmount = 2000m) => new()
    {
        BookingId = RecordingPaymentGatewayRepository.BookingId,
        BookingNumber = "BK-1001",
        HotelId = RecordingPaymentGatewayRepository.HotelId,
        HotelName = "Atithi Grand Pune",
        BookingStatus = "PendingPayment",
        PaymentStatus = "Pending",
        CurrencyCode = "INR",
        GrandTotalAmount = balanceAmount,
        BalanceAmount = balanceAmount,
        GuestName = "Raj Patel",
        GuestEmail = "raj@example.com",
        GuestMobileNumber = "+919876543210"
    };

    private static PaymentGatewayApplicationService CreateService(
        RecordingPaymentGatewayRepository repo,
        RecordingPaymentGatewayService gateway) =>
        new(repo, new RecordingPaymentGatewayFactory(gateway), new RecordingNotifications(), NullLogger<PaymentGatewayApplicationService>.Instance);
}
