using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.NewReservation;

public sealed class BookingOperationsOpenApiTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public BookingOperationsOpenApiTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task SwaggerJson_ExposesBookingDetailActionsAndPermissions()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/swagger/v1/swagger.json");
        var swagger = await response.Content.ReadAsStringAsync();

        response.EnsureSuccessStatusCode();
        Assert.Contains("/api/v1/bookings/{bookingId}", swagger);
        Assert.Contains("/api/v1/bookings/{bookingId}/modification-quote", swagger);
        Assert.Contains("/api/v1/bookings/{bookingId}/modification-apply", swagger);
        Assert.Contains("BookingOperationsDetailResponse", swagger);
        Assert.Contains("BookingModificationApplyResponse", swagger);
        Assert.Contains("BookingOperationsPermissions", swagger);
        Assert.Contains("BookingOperationsAction", swagger);
        Assert.Contains("actions", swagger);
        Assert.Contains("canCheckIn", swagger);
        Assert.Contains("canCheckout", swagger);
        Assert.Contains("canViewFolio", swagger);
        Assert.Contains("permissionCode", swagger);
        Assert.Contains("targetRoute", swagger);
    }
}
