using System.Text.Json;
using AtithiSuite.Application.DTOs.Customer;
using AtithiSuite.Application.DTOs.Payments;
using Xunit;

namespace AtithiSuite.API.Tests.PaymentGateway;

public sealed class PaymentGatewaySecretExposureTests
{
    [Fact]
    public void CustomerPaymentSessionResponse_ContainsPublicCheckoutKeyOnly()
    {
        var response = new CustomerPaymentSessionDto
        {
            PaymentSessionId = "session-1",
            BookingId = RecordingPaymentGatewayRepository.BookingId,
            Provider = "RAZORPAY",
            GatewayOrderId = "order_test_1",
            AmountDue = 2000m,
            AmountInSubUnits = 200000,
            CurrencyCode = "INR",
            ProviderName = "Razorpay",
            Status = "Created",
            ExpiresOnUtc = DateTime.UtcNow.AddMinutes(15),
            CheckoutOptions = new CustomerPaymentCheckoutOptionsDto
            {
                Key = "rzp_test_public",
                OrderId = "order_test_1",
                Name = "Atithi Suite",
                Description = "Booking BK-1001"
            }
        };

        var json = JsonSerializer.Serialize(response, new JsonSerializerOptions(JsonSerializerDefaults.Web));

        Assert.Contains("rzp_test_public", json);
        Assert.DoesNotContain("secret", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("keySecret", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("webhookSecret", json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void PaymentSessionDto_DoesNotExposeGatewaySecretReferences()
    {
        var propertyNames = typeof(PaymentSessionDto).GetProperties().Select(property => property.Name).ToArray();

        Assert.DoesNotContain("ApiKeyReference", propertyNames);
        Assert.DoesNotContain("SecretReference", propertyNames);
        Assert.DoesNotContain("WebhookSecretReference", propertyNames);
    }
}
