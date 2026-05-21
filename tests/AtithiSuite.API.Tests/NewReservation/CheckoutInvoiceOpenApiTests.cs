using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.NewReservation;

public sealed class CheckoutInvoiceOpenApiTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public CheckoutInvoiceOpenApiTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task SwaggerJson_ExposesCheckoutInvoiceEndpointsAndDtos()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/swagger/v1/swagger.json");
        var swagger = await response.Content.ReadAsStringAsync();

        response.EnsureSuccessStatusCode();
        Assert.Contains("/api/v1/hotels/{hotelId}/departures", swagger);
        Assert.Contains("/api/v1/bookings/{bookingId}/checkout-readiness", swagger);
        Assert.Contains("/api/v1/bookings/{bookingId}/invoice-preview", swagger);
        Assert.Contains("/api/v1/bookings/{bookingId}/checkout", swagger);
        Assert.Contains("/api/v1/invoices/{invoiceId}", swagger);
        Assert.Contains("/api/v1/hotels/{hotelId}/invoices", swagger);
        Assert.Contains("DepartureListResponse", swagger);
        Assert.Contains("CheckoutReadinessDto", swagger);
        Assert.Contains("InvoicePreviewResponse", swagger);
        Assert.Contains("ConfirmCheckoutRequest", swagger);
        Assert.Contains("InvoiceDetailDto", swagger);
        Assert.Contains("InvoiceListResponse", swagger);
    }
}
