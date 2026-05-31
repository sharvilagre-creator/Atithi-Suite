using AtithiSuite.API.Controllers;
using AtithiSuite.Application.DTOs.Customer;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace AtithiSuite.API.Tests.PaymentGateway;

public sealed class CustomerOnlineBookingPaymentTests
{
    [Fact]
    public async Task CreateOnline_ForcesPayNowAndReturnsBackendPaymentSession()
    {
        var service = new RecordingCustomerBookingService();
        var controller = Controller(service);
        var request = new CustomerBookingCreateRequest
        {
            HotelId = RecordingPaymentGatewayRepository.HotelId,
            RoomTypeId = Guid.Parse("77777777-7777-7777-7777-777777777777"),
            RatePlanId = Guid.Parse("88888888-8888-8888-8888-888888888888"),
            CheckInDate = new DateOnly(2026, 6, 10),
            CheckoutDate = new DateOnly(2026, 6, 12),
            Adults = 2,
            Rooms = 1,
            QuoteToken = "quote-token-1",
            PaymentOption = "PayAtHotel",
            GatewayProviderCode = "RAZORPAY",
            TermsAccepted = true,
            Guest = new CustomerGuestInputDto
            {
                FirstName = "Raj",
                LastName = "Patel",
                MobileNumber = "+919876543210",
                Email = "raj@example.com"
            }
        };

        var action = await controller.CreateOnline(request, CancellationToken.None);

        var created = Assert.IsType<CreatedAtActionResult>(action);
        var response = Assert.IsType<CustomerBookingResponse>(created.Value);
        Assert.Equal("PayNow", service.LastCreateRequest?.PaymentOption);
        Assert.Equal("PendingPayment", response.BookingStatus);
        Assert.Equal("Pending", response.PaymentStatus);
        Assert.NotNull(response.PaymentSession);
        Assert.Equal("RAZORPAY", response.PaymentSession?.Provider);
        Assert.Equal("order_test_1", response.PaymentSession?.GatewayOrderId);
        Assert.Equal(200000, response.PaymentSession?.AmountInSubUnits);
    }

    private static CustomerBookingsController Controller(RecordingCustomerBookingService service) => new(service)
    {
        ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = TestPrincipal.Create()
            }
        }
    };
}
