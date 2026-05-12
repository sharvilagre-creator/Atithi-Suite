using AtithiSuite.API.Tests.TestSupport;
using System.Text.Json;
using Xunit;

namespace AtithiSuite.API.Tests.NewReservation;

public class NewReservationOpenApiTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public NewReservationOpenApiTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task SwaggerJson_ExposesNewReservationEndpoints()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/swagger/v1/swagger.json");
        var swagger = await response.Content.ReadAsStringAsync();

        response.EnsureSuccessStatusCode();
        Assert.Contains("/api/v1/bookings", swagger);
        Assert.Contains("/api/v1/bookings/{bookingId}/confirm", swagger);
        Assert.Contains("NewReservationRequest", swagger);
        Assert.Contains("ConfirmReservationRequest", swagger);
        Assert.Contains("bookingType", swagger);
        Assert.Contains("bookingSourceId", swagger);
        Assert.Contains("paymentOption", swagger);
        Assert.Contains("bookingStatus", swagger);
        Assert.Contains("paymentStatus", swagger);
        Assert.Contains("bookingAction", swagger);
        Assert.Contains("confirmBooking", swagger);
        Assert.Contains("sendEmail", swagger);
        Assert.Contains("sendSms", swagger);
        Assert.Contains("sendWhatsApp", swagger);
        Assert.Contains("sourceReferenceNumber", swagger);
        Assert.Contains("corporateCustomerId", swagger);
        Assert.Contains("travelAgentId", swagger);
        Assert.Contains("customerTypeId", swagger);
        Assert.Contains("GuestDocument", swagger);
        Assert.Contains("roomLines", swagger);
        Assert.Contains("holdExpiresOnUtc", swagger);

        using var document = JsonDocument.Parse(swagger);
        var createOperation = document.RootElement
            .GetProperty("paths")
            .GetProperty("/api/v1/bookings")
            .GetProperty("post");
        var createResponses = createOperation.GetProperty("responses");

        Assert.EndsWith(
            "/NewReservationRequest",
            createOperation.GetProperty("requestBody").GetProperty("content").GetProperty("application/json").GetProperty("schema").GetProperty("$ref").GetString());
        Assert.True(createResponses.TryGetProperty("201", out _));
        Assert.True(createResponses.TryGetProperty("400", out _));
        Assert.True(createResponses.TryGetProperty("401", out _));
        Assert.True(createResponses.TryGetProperty("403", out _));
        Assert.True(createResponses.TryGetProperty("404", out _));
        Assert.True(createResponses.TryGetProperty("409", out _));
    }
}
