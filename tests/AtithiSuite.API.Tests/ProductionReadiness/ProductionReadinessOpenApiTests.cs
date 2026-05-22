using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.ProductionReadiness;

public sealed class ProductionReadinessOpenApiTests
{
    [Fact]
    public async Task Swagger_includes_security_metadata_and_standard_error_envelope()
    {
        await using var factory = new AtithiSuiteApiFactory();
        using var client = factory.CreateClient();

        var swagger = await client.GetStringAsync("/swagger/v1/swagger.json");

        Assert.Contains("\"security\"", swagger, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ApiErrorResponse", swagger, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("customer/bookings", swagger, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("payments", swagger, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("system/audit-logs", swagger, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("system/error-logs", swagger, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("system/background-jobs", swagger, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Swagger_groups_operations_by_production_audience()
    {
        await using var factory = new AtithiSuiteApiFactory();
        using var client = factory.CreateClient();

        var swagger = await client.GetStringAsync("/swagger/v1/swagger.json");

        string[] audiences =
        [
            "Admin APIs",
            "Customer APIs",
            "Public APIs",
            "Mobile APIs",
            "Payment Webhooks",
            "Notification Webhooks",
            "Reports APIs"
        ];

        foreach (var audience in audiences)
        {
            Assert.Contains(audience, swagger, StringComparison.OrdinalIgnoreCase);
        }

        Assert.Contains("x-api-audience", swagger, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("x-standard-error-envelope", swagger, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("x-rate-limit-policy", swagger, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("x-authorization", swagger, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("x-mobile-compatible", swagger, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void OpenApi_filter_is_registered_for_go_live_documentation()
    {
        var program = File.ReadAllText(ProductionReadinessTestPaths.Source("src", "AtithiSuite.API", "Program.cs"));
        var filter = File.ReadAllText(ProductionReadinessTestPaths.Source("src", "AtithiSuite.API", "Filters", "ProductionReadinessOpenApiOperationFilter.cs"));

        Assert.Contains("OperationFilter<ProductionReadinessOpenApiOperationFilter>", program, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Payment Webhooks", filter, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Notification Webhooks", filter, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("x-mobile-note", filter, StringComparison.OrdinalIgnoreCase);
    }
}
