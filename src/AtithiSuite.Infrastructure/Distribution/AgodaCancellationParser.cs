using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Infrastructure.Distribution;

public sealed class AgodaCancellationParser
{
    private readonly AgodaBookingParser _bookingParser;

    public AgodaCancellationParser(AgodaBookingParser bookingParser) => _bookingParser = bookingParser;

    public OtaWebhookParseResult Parse(OtaWebhookRequest request)
    {
        var parsed = _bookingParser.Parse(request);
        if (!parsed.Success)
        {
            return parsed;
        }

        parsed.EventType = "Cancel";
        if (!string.IsNullOrWhiteSpace(parsed.NormalizedPayloadJson))
        {
            parsed.NormalizedPayloadJson = parsed.NormalizedPayloadJson
                .Replace("\"reservationAction\":\"Create\"", "\"reservationAction\":\"Cancel\"", StringComparison.OrdinalIgnoreCase)
                .Replace("\"reservationAction\":\"Modify\"", "\"reservationAction\":\"Cancel\"", StringComparison.OrdinalIgnoreCase);
        }

        return parsed;
    }
}
