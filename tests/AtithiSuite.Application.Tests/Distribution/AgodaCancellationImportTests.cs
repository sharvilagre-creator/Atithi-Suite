using System.Text.Json;
using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Distribution;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class AgodaCancellationImportTests
{
    [Fact]
    public void Parse_CancellationHeader_ForcesCancelAction()
    {
        var parser = new AgodaCancellationParser(new AgodaBookingParser());

        var result = parser.Parse(new OtaWebhookRequest
        {
            Context = new OtaConnectionContext { OtaCode = "AGODA", ExternalHotelCode = "AGH100" },
            Headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["X-Agoda-Event-Type"] = "Cancel" },
            RawPayload = """
            {
              "eventId": "evt-cancel-1",
              "hotelCode": "AGH100",
              "reservation": {
                "id": "AGD-CANCEL-1",
                "roomTypeCode": "DLX",
                "ratePlanCode": "BAR",
                "checkInDate": "2026-06-10",
                "checkoutDate": "2026-06-12"
              }
            }
            """
        });

        var normalized = JsonSerializer.Deserialize<OtaNormalizedReservationDto>(result.NormalizedPayloadJson!, new JsonSerializerOptions(JsonSerializerDefaults.Web));

        Assert.True(result.Success);
        Assert.Equal("Cancel", result.EventType);
        Assert.Equal("Cancel", normalized!.ReservationAction);
    }
}
