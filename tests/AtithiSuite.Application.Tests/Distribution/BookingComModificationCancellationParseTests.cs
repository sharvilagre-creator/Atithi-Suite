using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Distribution;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class BookingComModificationCancellationParseTests
{
    [Theory]
    [InlineData("reservation.cancelled", "Cancel")]
    [InlineData("reservation.modified", "Modify")]
    public async Task ParseWebhook_DetectsModificationAndCancellationActions(string providerAction, string expectedAction)
    {
        var adapter = new BookingComAdapter();

        var result = await adapter.ParseWebhookAsync(new OtaWebhookRequest
        {
            Context = new OtaConnectionContext { OtaCode = "BOOKING_COM", ExternalHotelCode = "H100", Environment = "Sandbox" },
            RawPayload = $"{{\"event_id\":\"evt-{expectedAction}\",\"action\":\"{providerAction}\",\"reservation\":{{\"id\":\"res-{expectedAction}\",\"room_type_code\":\"DLX\",\"rate_plan_code\":\"BAR\"}}}}"
        });

        Assert.True(result.Success);
        Assert.Equal(expectedAction, result.EventType);
        Assert.Contains($@"""reservationAction"":""{expectedAction}""", result.NormalizedPayloadJson);
    }
}
