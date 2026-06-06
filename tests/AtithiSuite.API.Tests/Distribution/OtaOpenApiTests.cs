using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.Distribution;

public sealed class OtaOpenApiTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public OtaOpenApiTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Theory]
    [InlineData("/api/v1/admin/ota/channels")]
    [InlineData("/api/v1/admin/ota/connections")]
    [InlineData("/api/v1/admin/ota/connections/{connectionId}")]
    [InlineData("/api/v1/admin/ota/connections/{connectionId}/test")]
    [InlineData("/api/v1/admin/ota/connections/{connectionId}/agoda-settings")]
    [InlineData("/api/v1/admin/ota/connections/{connectionId}/agoda-token/refresh")]
    [InlineData("/api/v1/admin/ota/connections/{connectionId}/agoda-products/fetch")]
    [InlineData("/api/v1/admin/ota/connections/{connectionId}/agoda-bookings/pull")]
    [InlineData("/api/v1/admin/ota/connections/{connectionId}/ari-settings")]
    [InlineData("/api/v1/admin/ota/connections/{connectionId}/modification-settings")]
    [InlineData("/api/v1/admin/ota/connections/{connectionId}/room-mappings")]
    [InlineData("/api/v1/admin/ota/connections/{connectionId}/rate-mappings")]
    [InlineData("/api/v1/admin/ota/connections/{connectionId}/sync/ari")]
    [InlineData("/api/v1/admin/ota/connections/{connectionId}/sync/full-refresh")]
    [InlineData("/api/v1/admin/ota/sync-queue")]
    [InlineData("/api/v1/admin/ota/sync-queue/{queueId}/retry")]
    [InlineData("/api/v1/admin/ota/sync-logs")]
    [InlineData("/api/v1/admin/ota/ari-sync/queue")]
    [InlineData("/api/v1/admin/ota/ari-sync/queue/{queueId}")]
    [InlineData("/api/v1/admin/ota/ari-sync/queue/{queueId}/retry")]
    [InlineData("/api/v1/admin/ota/ari-sync/queue/{queueId}/cancel")]
    [InlineData("/api/v1/admin/ota/ari-sync/logs")]
    [InlineData("/api/v1/admin/ota/ari-sync/validation-errors")]
    [InlineData("/api/v1/admin/ota/ari-sync/validation-errors/{validationErrorId}/resolve")]
    [InlineData("/api/v1/admin/ota/ari-sync/matrix")]
    [InlineData("/api/v1/admin/ota/ari-sync/reconciliation-runs")]
    [InlineData("/api/v1/admin/ota/dashboard")]
    [InlineData("/api/v1/admin/ota/reservation-imports")]
    [InlineData("/api/v1/admin/ota/reservation-imports/{importId}")]
    [InlineData("/api/v1/admin/ota/reservation-imports/{importId}/retry")]
    [InlineData("/api/v1/admin/ota/reservation-imports/{importId}/resolve")]
    [InlineData("/api/v1/admin/ota/modifications")]
    [InlineData("/api/v1/admin/ota/modifications/{reviewId}")]
    [InlineData("/api/v1/admin/ota/modifications/{reviewId}/validate")]
    [InlineData("/api/v1/admin/ota/modifications/{reviewId}/approve")]
    [InlineData("/api/v1/admin/ota/modifications/{reviewId}/apply")]
    [InlineData("/api/v1/admin/ota/modifications/{reviewId}/reject")]
    [InlineData("/api/v1/admin/ota/modifications/{reviewId}/retry")]
    [InlineData("/api/v1/admin/ota/needs-review")]
    [InlineData("/api/v1/admin/ota/needs-review/{needsReviewItemId}/resolve")]
    [InlineData("/api/v1/admin/ota/error-center")]
    [InlineData("/api/v1/admin/ota/agoda/health")]
    [InlineData("/api/v1/admin/ota/errors/{errorId}")]
    [InlineData("/api/v1/admin/ota/errors/{errorId}/resolve")]
    [InlineData("/api/v1/admin/ota/reports/ota-modifications")]
    [InlineData("/api/v1/admin/ota/reconciliation-runs")]
    [InlineData("/api/v1/public/ota/webhooks/{channelCode}")]
    public async Task SwaggerJson_ExposesOtaPath(string path)
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/swagger/v1/swagger.json");
        var swagger = await response.Content.ReadAsStringAsync();

        response.EnsureSuccessStatusCode();
        Assert.Contains(path, swagger, StringComparison.OrdinalIgnoreCase);
    }
}
