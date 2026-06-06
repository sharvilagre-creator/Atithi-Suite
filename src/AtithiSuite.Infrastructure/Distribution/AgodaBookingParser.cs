using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Xml.Linq;
using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Infrastructure.Distribution;

public sealed class AgodaBookingParser
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public OtaWebhookParseResult Parse(OtaWebhookRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.RawPayload))
        {
            return Failed("Webhook payload is empty.");
        }

        try
        {
            var parsed = request.RawPayload.TrimStart().StartsWith("<", StringComparison.Ordinal)
                ? ParseXml(request.RawPayload)
                : ParseJson(request.RawPayload);

            var eventType = Header(request.Headers, "X-Agoda-Event-Type") ?? parsed.Action;
            var action = NormalizeAction(eventType);
            var normalized = new OtaNormalizedReservationDto
            {
                ReservationAction = action,
                ExternalReservationId = parsed.ExternalReservationId,
                ExternalReservationCode = parsed.ExternalReservationCode,
                ExternalRoomTypeCode = parsed.ExternalRoomTypeCode,
                ExternalRatePlanCode = parsed.ExternalRatePlanCode,
                CheckInDate = parsed.CheckInDate,
                CheckoutDate = parsed.CheckoutDate,
                GuestName = parsed.GuestName,
                GuestEmail = parsed.GuestEmail,
                GuestMobile = parsed.GuestMobile,
                Adults = parsed.Adults <= 0 ? 1 : parsed.Adults,
                Children = Math.Max(0, parsed.Children),
                TotalAmount = parsed.TotalAmount ?? parsed.ReferenceSellAmount,
                CommissionAmount = parsed.CommissionAmount ?? Commission(parsed.ReferenceSellAmount, parsed.NetInclusiveAmount),
                ReferenceSellAmount = parsed.ReferenceSellAmount ?? parsed.TotalAmount,
                NetInclusiveAmount = parsed.NetInclusiveAmount,
                AgodaPriceJson = JsonSerializer.Serialize(new
                {
                    referenceSellAmount = parsed.ReferenceSellAmount ?? parsed.TotalAmount,
                    netInclusiveAmount = parsed.NetInclusiveAmount,
                    commissionAmount = parsed.CommissionAmount ?? Commission(parsed.ReferenceSellAmount, parsed.NetInclusiveAmount),
                    productCode = parsed.ExternalProductCode,
                    collectType = parsed.PaymentCollectType
                }, JsonOptions),
                CurrencyCode = string.IsNullOrWhiteSpace(parsed.CurrencyCode) ? "INR" : parsed.CurrencyCode,
                PaymentCollectType = string.IsNullOrWhiteSpace(parsed.PaymentCollectType) ? "Unknown" : parsed.PaymentCollectType
            };

            return new OtaWebhookParseResult
            {
                Success = true,
                EventId = Header(request.Headers, "X-Agoda-Event-Id") ?? parsed.EventId ?? parsed.ExternalReservationId,
                EventType = action,
                ExternalReservationId = parsed.ExternalReservationId,
                NormalizedPayloadJson = JsonSerializer.Serialize(normalized, JsonOptions)
            };
        }
        catch (Exception ex) when (ex is JsonException or System.Xml.XmlException or InvalidOperationException or FormatException)
        {
            return Failed($"Agoda payload could not be parsed: {ex.Message}");
        }
    }

    private static ParsedAgodaReservation ParseJson(string payload)
    {
        using var document = JsonDocument.Parse(payload);
        var root = document.RootElement;
        var reservation = FindObject(root, "reservation") ?? root;

        return new ParsedAgodaReservation
        {
            EventId = GetString(root, "eventId") ?? GetString(root, "event_id") ?? GetString(root, "messageId"),
            Action = GetString(root, "eventType") ?? GetString(root, "event_type") ?? GetString(root, "action") ?? GetString(reservation, "status"),
            ExternalReservationId = GetString(reservation, "id") ?? GetString(reservation, "reservationId") ?? GetString(reservation, "reservation_id") ?? GetString(root, "reservationId") ?? string.Empty,
            ExternalReservationCode = GetString(reservation, "confirmationNumber") ?? GetString(reservation, "confirmation_number") ?? GetString(reservation, "bookingCode"),
            ExternalRoomTypeCode = GetString(reservation, "roomTypeCode") ?? GetString(reservation, "room_type_code"),
            ExternalRatePlanCode = GetString(reservation, "ratePlanCode") ?? GetString(reservation, "rate_plan_code"),
            ExternalProductCode = GetString(reservation, "productCode") ?? GetString(reservation, "product_code"),
            CheckInDate = GetDate(reservation, "checkInDate") ?? GetDate(reservation, "check_in") ?? GetDate(reservation, "arrivalDate"),
            CheckoutDate = GetDate(reservation, "checkoutDate") ?? GetDate(reservation, "check_out") ?? GetDate(reservation, "departureDate"),
            GuestName = GetString(reservation, "guestName") ?? GetString(reservation, "guest_name") ?? JoinName(GetString(reservation, "firstName"), GetString(reservation, "lastName")),
            GuestEmail = GetString(reservation, "guestEmail") ?? GetString(reservation, "email"),
            GuestMobile = GetString(reservation, "guestMobile") ?? GetString(reservation, "phone") ?? GetString(reservation, "mobile"),
            Adults = GetInt(reservation, "adults") ?? 1,
            Children = GetInt(reservation, "children") ?? 0,
            TotalAmount = GetDecimal(reservation, "totalAmount") ?? GetDecimal(reservation, "total_amount"),
            ReferenceSellAmount = GetDecimal(reservation, "referenceSellAmount") ?? GetDecimal(reservation, "reference_sell_amount"),
            NetInclusiveAmount = GetDecimal(reservation, "netInclusiveAmount") ?? GetDecimal(reservation, "net_inclusive_amount"),
            CommissionAmount = GetDecimal(reservation, "commissionAmount") ?? GetDecimal(reservation, "commission_amount"),
            CurrencyCode = GetString(reservation, "currencyCode") ?? GetString(reservation, "currency"),
            PaymentCollectType = GetString(reservation, "paymentCollectType") ?? GetString(reservation, "payment_collect_type") ?? GetString(reservation, "collectType")
        };
    }

    private static ParsedAgodaReservation ParseXml(string payload)
    {
        var document = XDocument.Parse(payload);
        var root = document.Root;
        var reservation = Desc(root, "Reservation") ?? Desc(root, "HotelReservation") ?? root;

        return new ParsedAgodaReservation
        {
            EventId = Attr(root, "EventId") ?? Value(root, "EventId"),
            Action = Attr(root, "Action") ?? Attr(root, "ResStatus") ?? Value(root, "Action"),
            ExternalReservationId = Attr(reservation, "ResID_Value") ?? Attr(reservation, "ID") ?? Value(reservation, "ReservationID") ?? string.Empty,
            ExternalReservationCode = Attr(reservation, "ConfirmationNumber") ?? Value(reservation, "ConfirmationNumber"),
            ExternalRoomTypeCode = Attr(Desc(reservation, "RoomType"), "RoomTypeCode") ?? Value(reservation, "RoomTypeCode"),
            ExternalRatePlanCode = Attr(Desc(reservation, "RatePlan"), "RatePlanCode") ?? Value(reservation, "RatePlanCode"),
            ExternalProductCode = Attr(Desc(reservation, "RatePlan"), "ProductCode") ?? Value(reservation, "ProductCode"),
            CheckInDate = Date(Attr(Desc(reservation, "TimeSpan"), "Start") ?? Value(reservation, "CheckInDate")),
            CheckoutDate = Date(Attr(Desc(reservation, "TimeSpan"), "End") ?? Value(reservation, "CheckoutDate")),
            GuestName = Value(reservation, "GuestName") ?? JoinName(Value(reservation, "GivenName"), Value(reservation, "Surname")),
            GuestEmail = Value(reservation, "Email"),
            GuestMobile = Value(reservation, "PhoneNumber") ?? Value(reservation, "Mobile"),
            Adults = Int(Attr(Desc(reservation, "GuestCount"), "Count")) ?? 1,
            Children = Int(Attr(Desc(reservation, "ChildCount"), "Count")) ?? 0,
            TotalAmount = Decimal(Attr(Desc(reservation, "Total"), "AmountAfterTax") ?? Value(reservation, "TotalAmount")),
            ReferenceSellAmount = Decimal(Value(reservation, "ReferenceSellAmount")),
            NetInclusiveAmount = Decimal(Value(reservation, "NetInclusiveAmount")),
            CommissionAmount = Decimal(Value(reservation, "CommissionAmount")),
            CurrencyCode = Attr(Desc(reservation, "Total"), "CurrencyCode") ?? Value(reservation, "CurrencyCode"),
            PaymentCollectType = Value(reservation, "PaymentCollectType")
        };
    }

    private static OtaWebhookParseResult Failed(string message) => new()
    {
        Success = false,
        EventType = "Unknown",
        ErrorMessage = message
    };

    private static string NormalizeAction(string? value)
    {
        var candidate = value ?? string.Empty;
        if (candidate.Contains("cancel", StringComparison.OrdinalIgnoreCase)) return "Cancel";
        if (candidate.Contains("modify", StringComparison.OrdinalIgnoreCase) || candidate.Contains("update", StringComparison.OrdinalIgnoreCase)) return "Modify";
        return "Create";
    }

    private static decimal? Commission(decimal? referenceSellAmount, decimal? netInclusiveAmount) =>
        referenceSellAmount.HasValue && netInclusiveAmount.HasValue
            ? Math.Max(0, referenceSellAmount.Value - netInclusiveAmount.Value)
            : null;

    private static JsonElement? FindObject(JsonElement element, string property)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (var item in element.EnumerateObject())
            {
                if (item.Name.Equals(property, StringComparison.OrdinalIgnoreCase) && item.Value.ValueKind == JsonValueKind.Object)
                {
                    return item.Value;
                }

                var nested = FindObject(item.Value, property);
                if (nested.HasValue) return nested.Value;
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in element.EnumerateArray())
            {
                var nested = FindObject(item, property);
                if (nested.HasValue) return nested.Value;
            }
        }

        return null;
    }

    private static string? GetString(JsonElement element, string property)
    {
        if (!TryFind(element, property, out var value)) return null;
        return value.ValueKind == JsonValueKind.String ? value.GetString() : value.ToString();
    }

    private static int? GetInt(JsonElement element, string property) =>
        TryFind(element, property, out var value) && value.TryGetInt32(out var result) ? result : Int(GetString(element, property));

    private static decimal? GetDecimal(JsonElement element, string property) =>
        TryFind(element, property, out var value) && value.TryGetDecimal(out var result) ? result : Decimal(GetString(element, property));

    private static DateOnly? GetDate(JsonElement element, string property) => Date(GetString(element, property));

    private static bool TryFind(JsonElement element, string property, out JsonElement value)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (var item in element.EnumerateObject())
            {
                if (item.Name.Equals(property, StringComparison.OrdinalIgnoreCase))
                {
                    value = item.Value;
                    return true;
                }
            }
        }

        value = default;
        return false;
    }

    private static XElement? Desc(XElement? element, string localName) =>
        element?.Descendants().FirstOrDefault(item => item.Name.LocalName.Equals(localName, StringComparison.OrdinalIgnoreCase));

    private static string? Value(XElement? element, string localName) =>
        element?.Descendants().FirstOrDefault(item => item.Name.LocalName.Equals(localName, StringComparison.OrdinalIgnoreCase))?.Value;

    private static string? Attr(XElement? element, string name) =>
        element?.Attributes().FirstOrDefault(item => item.Name.LocalName.Equals(name, StringComparison.OrdinalIgnoreCase))?.Value;

    private static DateOnly? Date(string? value) =>
        DateOnly.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var result) ? result : null;

    private static int? Int(string? value) =>
        int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) ? result : null;

    private static decimal? Decimal(string? value) =>
        decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var result) ? result : null;

    private static string? JoinName(string? first, string? last)
    {
        var value = $"{first} {last}".Trim();
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }

    private static string? Header(IReadOnlyDictionary<string, string> headers, string name) =>
        headers.TryGetValue(name, out var value)
            ? value
            : headers.FirstOrDefault(item => item.Key.Equals(name, StringComparison.OrdinalIgnoreCase)).Value;

    private sealed class ParsedAgodaReservation
    {
        public string? EventId { get; set; }
        public string? Action { get; set; }
        public string ExternalReservationId { get; set; } = string.Empty;
        public string? ExternalReservationCode { get; set; }
        public string? ExternalRoomTypeCode { get; set; }
        public string? ExternalRatePlanCode { get; set; }
        public string? ExternalProductCode { get; set; }
        public DateOnly? CheckInDate { get; set; }
        public DateOnly? CheckoutDate { get; set; }
        public string? GuestName { get; set; }
        public string? GuestEmail { get; set; }
        public string? GuestMobile { get; set; }
        public int Adults { get; set; } = 1;
        public int Children { get; set; }
        public decimal? TotalAmount { get; set; }
        public decimal? ReferenceSellAmount { get; set; }
        public decimal? NetInclusiveAmount { get; set; }
        public decimal? CommissionAmount { get; set; }
        public string? CurrencyCode { get; set; }
        public string? PaymentCollectType { get; set; }
    }
}
