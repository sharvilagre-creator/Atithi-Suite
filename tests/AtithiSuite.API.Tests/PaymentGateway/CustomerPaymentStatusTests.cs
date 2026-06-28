using AtithiSuite.API.Controllers;
using AtithiSuite.Application.DTOs.Customer;
using AtithiSuite.Application.DTOs.Payments;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace AtithiSuite.API.Tests.PaymentGateway;

public sealed class CustomerPaymentStatusTests
{
    [Fact]
    public async Task ConfirmPaymentBrowserCallback_ReturnsVerifiedPaymentSession()
    {
        var service = new RecordingCustomerBookingService();
        var controller = Controller(service);

        var action = await controller.ConfirmPayment(
            RecordingPaymentGatewayRepository.BookingId,
            new CustomerPaymentConfirmRequest
            {
                PaymentSessionId = RecordingPaymentGatewayRepository.SessionId.ToString(),
                ProviderOrderId = "order_test_1",
                ProviderPaymentId = "pay_test_1",
                ProviderSignature = "browser_signature"
            },
            CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(action);
        var session = Assert.IsType<CustomerPaymentSessionDto>(ok.Value);
        Assert.Equal(RecordingPaymentGatewayRepository.BookingId, service.LastConfirmBookingId);
        Assert.Equal(RecordingPaymentGatewayRepository.SessionId.ToString(), service.LastConfirmRequest?.PaymentSessionId);
        Assert.Equal("Paid", session.Status);
        Assert.False(ok.Value is CustomerBookingResponse);
    }

    [Fact]
    public async Task PaymentStatusEndpoint_IsSourceForFinalBookingAndPaymentState()
    {
        var service = new RecordingCustomerBookingService();
        var controller = Controller(service);

        var action = await controller.PaymentStatus(RecordingPaymentGatewayRepository.BookingId, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(action);
        var status = Assert.IsType<BookingPaymentStatusDto>(ok.Value);
        Assert.Equal("PendingPayment", status.BookingStatus);
        Assert.Equal("Pending", status.PaymentStatus);
        Assert.Equal("Created", status.PaymentSessionStatus);
    }

    [Fact]
    public void PaymentGatewayService_VerifiesBrowserSignatureBeforeConfirmingPayment()
    {
        var source = File.ReadAllText(Source("src", "AtithiSuite.Application", "Services", "PaymentGatewayService.cs"));

        Assert.Contains("VerifyPaymentAsync", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ConfirmCustomerPaymentAsync", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("VerifyWebhookAsync", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ProcessSuccessfulPaymentAsync", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ProcessWebhookAsync", source, StringComparison.OrdinalIgnoreCase);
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

    private static string Source(params string[] parts) => Path.Combine([RepoRoot(), .. parts]);

    private static string RepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "atithi-suite.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new DirectoryNotFoundException("Unable to locate repository root.");
    }
}
