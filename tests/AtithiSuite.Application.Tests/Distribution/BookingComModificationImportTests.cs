using System.Text.Json;
using AtithiSuite.Infrastructure.Distribution;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class BookingComModificationImportTests
{
    [Fact]
    public async Task ParseReservationModificationAsync_NormalizesBookingComJsonFields()
    {
        var adapter = new BookingComAdapter();

        var result = await adapter.ParseReservationModificationAsync(new OtaWebhookRequest
        {
            Context = Context(),
            Headers = new Dictionary<string, string> { ["X-Booking-Event-Id"] = "msg-1", ["X-Booking-Event-Type"] = "reservation.modified" },
            RawPayload = """
            {
              "event_id": "msg-raw",
              "modified_at": "2026-06-01T08:30:00Z",
              "reservation": {
                "id": "res-1",
                "confirmation_number": "B-100",
                "room_type_code": "DLX",
                "rate_plan_code": "BAR",
                "check_in": "2026-06-10",
                "check_out": "2026-06-12",
                "guest_name": "Ada Lovelace",
                "guest_email": "ada@example.test",
                "guest_mobile": "9999999999",
                "adults": 2,
                "children": 1,
                "total_amount": 18000,
                "tax_amount": 900,
                "commission_amount": 2500,
                "currency": "INR",
                "payment_collect_type": "HotelCollect",
                "special_request": "Late arrival"
              }
            }
            """
        });

        Assert.True(result.Success);
        Assert.Equal("Modify", result.EventType);
        Assert.Equal("res-1", result.ExternalReservationId);

        using var document = JsonDocument.Parse(result.NormalizedPayloadJson!);
        var root = document.RootElement;
        Assert.Equal("msg-1", root.GetProperty("externalMessageId").GetString());
        Assert.Equal("DLX", root.GetProperty("externalRoomTypeCode").GetString());
        Assert.Equal("BAR", root.GetProperty("externalRatePlanCode").GetString());
        Assert.Equal(2, root.GetProperty("adults").GetInt32());
        Assert.Equal(1, root.GetProperty("children").GetInt32());
        Assert.Equal(18000m, root.GetProperty("totalAmount").GetDecimal());
        Assert.Equal(900m, root.GetProperty("taxAmount").GetDecimal());
        Assert.Equal("HotelCollect", root.GetProperty("paymentCollectType").GetString());
        Assert.Equal("Late arrival", root.GetProperty("specialRequest").GetString());
    }

    [Fact]
    public async Task AcknowledgeModificationAsync_ReturnsProviderCorrelationId()
    {
        var result = await new BookingComAdapter().AcknowledgeModificationAsync(new OtaModificationAcknowledgementRequest
        {
            Context = Context(),
            ExternalReservationId = "res-1",
            ExternalMessageId = "msg-1",
            RawPayload = """{"reservation":{"id":"res-1"}}"""
        });

        Assert.True(result.Success);
        Assert.Equal("Acknowledged", result.Status);
        Assert.Contains("res-1", result.ProviderCorrelationId);
    }

    private static OtaConnectionContext Context() => new()
    {
        OtaConnectionId = Guid.NewGuid(),
        HotelId = Guid.NewGuid(),
        OtaChannelId = 1,
        OtaCode = "BOOKING_COM",
        ExternalHotelCode = "H100",
        Environment = "Sandbox",
        CredentialReference = "vault://booking"
    };
}
