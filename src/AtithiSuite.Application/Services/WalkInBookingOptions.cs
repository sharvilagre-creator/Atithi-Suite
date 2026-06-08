namespace AtithiSuite.Application.Services;

public sealed class WalkInBookingOptions
{
    public int QuoteTokenMinutes { get; set; } = 10;
    public int RoomHoldMinutes { get; set; } = 10;
    public string QuoteTokenSecret { get; set; } = "dev-only-atithi-suite-walk-in-quote-token-secret";
}
