using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.Customer;

public class CustomerDocumentOpenApiTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public CustomerDocumentOpenApiTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task SwaggerJson_ExposesCustomerDocumentEndpoints()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/swagger/v1/swagger.json");
        var swagger = await response.Content.ReadAsStringAsync();

        response.EnsureSuccessStatusCode();
        Assert.Contains("/api/v1/customer/bookings/{bookingId}/voucher", swagger);
        Assert.Contains("/api/v1/customer/bookings/{bookingId}/invoices", swagger);
        Assert.Contains("/api/v1/customer/bookings/{bookingId}/id-proof", swagger);
        Assert.Contains("/api/v1/customer/invoices/{invoiceId}", swagger);
        Assert.Contains("/api/v1/customer/invoices/{invoiceId}/download", swagger);
        Assert.Contains("/api/v1/customer/payments/{paymentId}/receipt", swagger);
        Assert.Contains("/api/v1/customer/payments/{paymentId}/receipt/download", swagger);
        Assert.Contains("CustomerInvoiceDto", swagger);
        Assert.Contains("CustomerIdProofUploadResponse", swagger);
    }
}
