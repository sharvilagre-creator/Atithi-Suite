using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Distribution;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class BookingComReservationParseTests
{
    [Fact]
    public async Task ParseWebhook_NormalizesJsonReservation()
    {
        var adapter = new BookingComAdapter();

        var result = await adapter.ParseWebhookAsync(new OtaWebhookRequest
        {
            Context = Context(),
            RawPayload = """{"event_id":"evt-1","action":"reservation.created","reservation":{"id":"res-1","room_type_code":"DLX","rate_plan_code":"BAR","check_in":"2026-06-01","check_out":"2026-06-03","guest_name":"Ada Lovelace","total_amount":1200,"currency":"INR"}}"""
        });

        Assert.True(result.Success);
        Assert.Equal("Create", result.EventType);
        Assert.Equal("res-1", result.ExternalReservationId);
        Assert.Contains("externalRoomTypeCode", result.NormalizedPayloadJson);
    }

    private static OtaConnectionContext Context() => new() { OtaCode = "BOOKING_COM", ExternalHotelCode = "H100", Environment = "Sandbox" };
}
