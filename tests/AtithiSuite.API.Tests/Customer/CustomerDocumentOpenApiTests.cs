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
        var expectedPaths = new[]
        {
            "/api/v1/customer/bookings/{bookingId}/documents",
            "/api/v1/customer/bookings/{bookingId}/documents/{documentId}",
            "/api/v1/customer/bookings/{bookingId}/voucher",
            "/api/v1/customer/bookings/{bookingId}/invoices",
            "/api/v1/customer/bookings/{bookingId}/invoice",
            "/api/v1/customer/bookings/{bookingId}/receipts",
            "/api/v1/customer/bookings/{bookingId}/id-proof",
            "/api/v1/customer/invoices/{invoiceId}",
            "/api/v1/customer/invoices/{invoiceId}/download",
            "/api/v1/customer/payments/{paymentId}/receipt",
            "/api/v1/customer/payments/{paymentId}/receipt/download"
        };

        foreach (var path in expectedPaths)
        {
            Assert.Contains(path, swagger);
        }

        Assert.Contains("CustomerInvoiceDto", swagger);
        Assert.Contains("CustomerIdProofUploadResponse", swagger);
    }
}
