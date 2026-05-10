using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.Communication;

public class NotificationTemplateEndpointsTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public NotificationTemplateEndpointsTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task GetNotificationTemplates_ReturnsFilteredTemplates()
    {
        await _factory.ResetDatabaseAsync(CommunicationTestData.SeedNotificationTemplates);
        var client = _factory.CreateAuthorizedClient();

        var response = await client.GetAsync("/api/v1/notification-templates?search=booking&templateType=BookingConfirmation&channel=Email");

        response.EnsureSuccessStatusCode();
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        var template = payload.GetProperty("items").EnumerateArray().Single();
        Assert.Equal("BOOKING_CONFIRMATION", template.GetProperty("templateCode").GetString());
        Assert.Equal("en-IN", template.GetProperty("languageCode").GetString());
        Assert.True(template.GetProperty("isDefault").GetBoolean());
    }

    [Fact]
    public async Task CreateNotificationTemplate_WithDuplicateScope_ReturnsConflict()
    {
        await _factory.ResetDatabaseAsync(CommunicationTestData.SeedNotificationTemplates);
        var client = _factory.CreateAuthorizedClient();

        var response = await client.PostAsJsonAsync("/api/v1/notification-templates", new
        {
            hotelId = AmenityTestData.HotelId,
            templateCode = " booking_confirmation ",
            templateName = "Duplicate Booking Confirmation",
            templateType = "BookingConfirmation",
            channel = "Email",
            subject = "Duplicate",
            body = "Duplicate body",
            availableVariables = new[] { "{{GuestName}}" },
            languageCode = "en-IN",
            isDefault = false,
            status = "Active"
        });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task CreateUpdateDeleteNotificationTemplate_CompletesMasterFlow()
    {
        await _factory.ResetDatabaseAsync(CommunicationTestData.SeedNotificationTemplates);
        var client = _factory.CreateAuthorizedClient();

        var create = await client.PostAsJsonAsync("/api/v1/notification-templates", new
        {
            hotelId = (Guid?)null,
            templateCode = "PAYMENT_RECEIPT_SMS",
            templateName = "Payment Receipt SMS",
            templateType = "PaymentReceipt",
            channel = "SMS",
            subject = "",
            body = "Payment of {{Amount}} received for booking {{BookingNumber}}.",
            availableVariables = new[] { "{{Amount}}", "{{BookingNumber}}" },
            languageCode = "en-IN",
            isDefault = true,
            status = "Active"
        });
        var created = await create.Content.ReadFromJsonAsync<JsonElement>();
        var id = created.GetProperty("id").GetGuid();

        var update = await client.PutAsJsonAsync($"/api/v1/notification-templates/{id}", new
        {
            hotelId = (Guid?)null,
            templateCode = "PAYMENT_RECEIPT_SMS",
            templateName = "Payment Receipt SMS Updated",
            templateType = "PaymentReceipt",
            channel = "SMS",
            subject = "",
            body = "Payment {{PaymentStatus}} for {{BookingNumber}}.",
            availableVariables = new[] { "{{PaymentStatus}}", "{{BookingNumber}}" },
            languageCode = "en-IN",
            isDefault = false,
            status = "Inactive"
        });
        var delete = await client.DeleteAsync($"/api/v1/notification-templates/{id}");

        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
    }
}
