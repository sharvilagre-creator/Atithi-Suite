using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Distribution;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class BookingComAriPayloadTests
{
    [Theory]
    [InlineData("Availability")]
    [InlineData("Rate")]
    [InlineData("Restriction")]
    public async Task PushAri_BuildsDeterministicXmlEnvelope(string syncType)
    {
        var adapter = new BookingComAdapter();
        var request = new OtaAvailabilitySyncRequest
        {
            Context = Context(),
            FromDate = new DateOnly(2026, 6, 1),
            ToDate = new DateOnly(2026, 6, 7),
            PayloadJson = """{"inventory":3}"""
        };

        var result = syncType switch
        {
            "Rate" => await adapter.PushRatesAsync(new OtaRateSyncRequest { Context = request.Context, FromDate = request.FromDate, ToDate = request.ToDate, PayloadJson = request.PayloadJson }),
            "Restriction" => await adapter.PushRestrictionsAsync(new OtaRestrictionSyncRequest { Context = request.Context, FromDate = request.FromDate, ToDate = request.ToDate, PayloadJson = request.PayloadJson }),
            _ => await adapter.PushAvailabilityAsync(request)
        };

        Assert.True(result.Success);
        Assert.Contains("H100", result.RequestPayload);
        Assert.Contains("2026-06-01", result.RequestPayload);
        Assert.Contains(syncType, result.RequestPayload);
    }

    private static OtaConnectionContext Context() => new()
    {
        OtaConnectionId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
        HotelId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
        OtaChannelId = 1,
        OtaCode = "BOOKING_COM",
        ExternalHotelCode = "H100",
        Environment = "Sandbox",
        CredentialReference = "vault://ota/booking"
    };
}
