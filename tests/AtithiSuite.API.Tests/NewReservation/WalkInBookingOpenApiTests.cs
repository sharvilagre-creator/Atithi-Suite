using AtithiSuite.API.Tests.TestSupport;
using System.Text.Json;
using Xunit;

namespace AtithiSuite.API.Tests.NewReservation;

public class WalkInBookingOpenApiTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public WalkInBookingOpenApiTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task SwaggerJson_ExposesWalkInBookingEndpoints()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/swagger/v1/swagger.json");
        var swagger = await response.Content.ReadAsStringAsync();

        response.EnsureSuccessStatusCode();
        Assert.Contains("/api/v1/bookings/walk-in/quote", swagger);
        Assert.Contains("/api/v1/bookings/walk-in/check-availability", swagger);
        Assert.Contains("/api/v1/bookings/walk-in", swagger);
        Assert.Contains("/api/v1/guests/search", swagger);
        Assert.Contains("WalkInQuoteRequest", swagger);
        Assert.Contains("WalkInAvailabilityRequest", swagger);
        Assert.Contains("WalkInBookingRequest", swagger);
        Assert.Contains("WalkInBookingResponse", swagger);
        Assert.Contains("WalkInGuestSearchResult", swagger);
        Assert.Contains("bookingType", swagger);
        Assert.Contains("bookingSourceId", swagger);
        Assert.Contains("roomId", swagger);
        Assert.Contains("paymentOption", swagger);

        using var document = JsonDocument.Parse(swagger);
        var paths = document.RootElement.GetProperty("paths");

        Assert.True(paths.GetProperty("/api/v1/bookings/walk-in/quote").TryGetProperty("post", out _));
        Assert.True(paths.GetProperty("/api/v1/bookings/walk-in/check-availability").TryGetProperty("post", out _));
        Assert.True(paths.GetProperty("/api/v1/bookings/walk-in").TryGetProperty("post", out var submitOperation));
        Assert.True(paths.GetProperty("/api/v1/guests/search").TryGetProperty("get", out _));

        var submitResponses = submitOperation.GetProperty("responses");
        Assert.True(submitResponses.TryGetProperty("201", out _));
        Assert.True(submitResponses.TryGetProperty("400", out _));
        Assert.True(submitResponses.TryGetProperty("401", out _));
        Assert.True(submitResponses.TryGetProperty("403", out _));
        Assert.True(submitResponses.TryGetProperty("404", out _));
        Assert.True(submitResponses.TryGetProperty("409", out _));
    }
}
