namespace AtithiSuite.API.Tests.TestSupport;

public static class NotificationTestData
{
    public static readonly Guid TemplateId = Guid.Parse("51515151-5151-5151-5151-515151515151");
    public static readonly Guid QueueId = Guid.Parse("52525252-5252-5252-5252-525252525252");
    public static readonly Guid LogId = Guid.Parse("53535353-5353-5353-5353-535353535353");
    public static readonly Guid BookingId = Guid.Parse("54545454-5454-5454-5454-545454545454");

    public const string BookingConfirmed = "BOOKING_CONFIRMED";
    public const string PaymentReceived = "PAYMENT_RECEIVED";
    public const string InvoiceGenerated = "INVOICE_GENERATED";
    public const string GuestEmail = "guest@example.com";

    public static IReadOnlyDictionary<string, string?> BookingVariables => new Dictionary<string, string?>
    {
        ["GuestName"] = "Raj Patel",
        ["BookingNumber"] = "BK-2026-000101",
        ["HotelName"] = "Atithi Grand Pune",
        ["CheckInDate"] = "20-May-2026",
        ["CheckoutDate"] = "22-May-2026",
        ["GrandTotalAmount"] = "INR 10640.00"
    };

    public static string ExpectedBookingIdempotencyKey(Guid hotelId) =>
        $"{hotelId}:{BookingConfirmed}:Email:Booking:{BookingId}:{GuestEmail}";
}
