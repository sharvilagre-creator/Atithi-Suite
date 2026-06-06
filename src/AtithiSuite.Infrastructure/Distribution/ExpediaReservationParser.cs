using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Xml.Linq;
using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Infrastructure.Distribution;

public sealed class ExpediaReservationParser
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly ExpediaPaymentMapper _paymentMapper;

    public ExpediaReservationParser(ExpediaPaymentMapper paymentMapper) => _paymentMapper = paymentMapper;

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

            var eventType = Header(request.Headers, "X-Expedia-Event-Type") ?? parsed.Action;
            var action = NormalizeAction(eventType);
            var payment = _paymentMapper.Normalize(
                parsed.ExpediaBusinessModel,
                parsed.GrossAmount ?? parsed.TotalAmount,
                parsed.NetAmount,
                parsed.CommissionAmount,
                parsed.TaxOnCommissionAmount,
                parsed.VirtualCardStatus,
                parsed.CardNumber,
                parsed.VirtualCardTokenReference);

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
                TotalAmount = parsed.TotalAmount ?? payment.GrossAmount,
                CommissionAmount = payment.CommissionAmount,
                ReferenceSellAmount = parsed.TotalAmount ?? payment.GrossAmount,
                NetInclusiveAmount = payment.NetAmount,
                GrossAmount = payment.GrossAmount,
                NetAmount = payment.NetAmount,
                TaxOnCommissionAmount = payment.TaxOnCommissionAmount,
                ExpediaBusinessModel = payment.ExpediaBusinessModel,
                VirtualCardStatus = payment.VirtualCardStatus,
                VirtualCardTokenReference = payment.VirtualCardTokenReference,
                MaskedCardNumber = payment.MaskedCardNumber,
                VirtualCardActivationDate = parsed.VirtualCardActivationDate,
                VirtualCardExpiryDate = parsed.VirtualCardExpiryDate,
                ProviderConfirmationStatus = NormalizeConfirmation(parsed.ProviderConfirmationStatus),
                ProviderConfirmationNumber = parsed.ProviderConfirmationNumber,
                ProviderConfirmedOnUtc = parsed.ProviderConfirmedOnUtc,
                ProviderConfirmationError = parsed.ProviderConfirmationError,
                CurrencyCode = string.IsNullOrWhiteSpace(parsed.CurrencyCode) ? "INR" : parsed.CurrencyCode,
                PaymentCollectType = payment.PaymentCollectType
            };

            return new OtaWebhookParseResult
            {
                Success = true,
                EventId = Header(request.Headers, "X-Expedia-Event-Id") ?? parsed.EventId ?? parsed.ExternalReservationId,
                EventType = action,
                ExternalReservationId = parsed.ExternalReservationId,
                NormalizedPayloadJson = JsonSerializer.Serialize(normalized, JsonOptions)
            };
        }
        catch (Exception ex) when (ex is JsonException or System.Xml.XmlException or InvalidOperationException or FormatException)
        {
            return Failed($"Expedia payload could not be parsed: {ex.Message}");
        }
    }

    private static ParsedExpediaReservation ParseJson(string payload)
    {
        using var document = JsonDocument.Parse(payload);
        var root = document.RootElement;
        var reservation = FindObject(root, "reservation") ?? FindObject(root, "booking") ?? root;
        var payment = FindObject(reservation, "payment") ?? FindObject(reservation, "paymentInstrument");
        var card = FindObject(reservation, "virtualCard") ?? FindObject(reservation, "card");

        return new ParsedExpediaReservation
        {
            EventId = GetString(root, "eventId") ?? GetString(root, "event_id") ?? GetString(root, "notificationId"),
            Action = GetString(root, "eventType") ?? GetString(root, "event_type") ?? GetString(root, "action") ?? GetString(reservation, "status"),
            ExternalReservationId = GetString(reservation, "id") ?? GetString(reservation, "reservationId") ?? GetString(reservation, "reservation_id") ?? GetString(root, "reservationId") ?? string.Empty,
            ExternalReservationCode = GetString(reservation, "confirmationNumber") ?? GetString(reservation, "itineraryId") ?? GetString(reservation, "bookingCode"),
            ExternalRoomTypeCode = GetString(reservation, "roomTypeCode") ?? GetString(reservation, "room_type_code") ?? GetString(reservation, "roomTypeId"),
            ExternalRatePlanCode = GetString(reservation, "ratePlanCode") ?? GetString(reservation, "rate_plan_code") ?? GetString(reservation, "ratePlanId"),
            ExternalProductCode = GetString(reservation, "productCode") ?? GetString(reservation, "product_code"),
            CheckInDate = GetDate(reservation, "checkInDate") ?? GetDate(reservation, "check_in") ?? GetDate(reservation, "arrivalDate"),
            CheckoutDate = GetDate(reservation, "checkoutDate") ?? GetDate(reservation, "check_out") ?? GetDate(reservation, "departureDate"),
            GuestName = GetString(reservation, "guestName") ?? GetString(reservation, "guest_name") ?? JoinName(GetString(reservation, "firstName"), GetString(reservation, "lastName")),
            GuestEmail = GetString(reservation, "guestEmail") ?? GetString(reservation, "email"),
            GuestMobile = GetString(reservation, "guestMobile") ?? GetString(reservation, "phone") ?? GetString(reservation, "mobile"),
            Adults = GetInt(reservation, "adults") ?? 1,
            Children = GetInt(reservation, "children") ?? 0,
            TotalAmount = GetDecimal(reservation, "totalAmount") ?? GetDecimal(reservation, "total_amount"),
            GrossAmount = GetDecimal(reservation, "grossAmount") ?? GetDecimal(payment, "grossAmount"),
            NetAmount = GetDecimal(reservation, "netAmount") ?? GetDecimal(payment, "netAmount"),
            CommissionAmount = GetDecimal(reservation, "commissionAmount") ?? GetDecimal(payment, "commissionAmount"),
            TaxOnCommissionAmount = GetDecimal(reservation, "taxOnCommissionAmount") ?? GetDecimal(payment, "taxOnCommissionAmount"),
            CurrencyCode = GetString(reservation, "currencyCode") ?? GetString(reservation, "currency") ?? GetString(payment, "currency"),
            ExpediaBusinessModel = GetString(reservation, "businessModel") ?? GetString(payment, "businessModel") ?? GetString(payment, "collectType"),
            VirtualCardStatus = GetString(card, "status") ?? GetString(payment, "virtualCardStatus"),
            VirtualCardTokenReference = GetString(card, "tokenReference") ?? GetString(card, "token"),
            CardNumber = GetString(card, "number") ?? GetString(card, "cardNumber"),
            VirtualCardActivationDate = GetDateTime(card, "activationDate"),
            VirtualCardExpiryDate = GetDateTime(card, "expiryDate") ?? GetDateTime(card, "expirationDate"),
            ProviderConfirmationStatus = GetString(reservation, "providerConfirmationStatus") ?? GetString(reservation, "confirmationStatus"),
            ProviderConfirmationNumber = GetString(reservation, "providerConfirmationNumber"),
            ProviderConfirmedOnUtc = GetDateTime(reservation, "providerConfirmedOnUtc"),
            ProviderConfirmationError = GetString(reservation, "providerConfirmationError")
        };
    }

    private static ParsedExpediaReservation ParseXml(string payload)
    {
        var document = XDocument.Parse(payload);
        var root = document.Root;
        var reservation = Desc(root, "Reservation") ?? Desc(root, "HotelReservation") ?? root;
        var payment = Desc(reservation, "Payment") ?? Desc(reservation, "PaymentCard");
        var card = Desc(reservation, "VirtualCard") ?? Desc(reservation, "PaymentCard");

        return new ParsedExpediaReservation
        {
            EventId = Attr(root, "EventId") ?? Value(root, "EventId"),
            Action = Attr(root, "Action") ?? Attr(root, "ResStatus") ?? Value(root, "Action") ?? Value(reservation, "Status"),
            ExternalReservationId = Attr(reservation, "ResID_Value") ?? Attr(reservation, "ID") ?? Value(reservation, "ReservationID") ?? string.Empty,
            ExternalReservationCode = Attr(reservation, "ConfirmationNumber") ?? Value(reservation, "ConfirmationNumber"),
            ExternalRoomTypeCode = Attr(Desc(reservation, "RoomType"), "RoomTypeCode") ?? Attr(Desc(reservation, "RoomType"), "RoomTypeId") ?? Value(reservation, "RoomTypeCode"),
            ExternalRatePlanCode = Attr(Desc(reservation, "RatePlan"), "RatePlanCode") ?? Attr(Desc(reservation, "RatePlan"), "RatePlanId") ?? Value(reservation, "RatePlanCode"),
            ExternalProductCode = Attr(Desc(reservation, "RatePlan"), "ProductCode") ?? Value(reservation, "ProductCode"),
            CheckInDate = Date(Attr(Desc(reservation, "TimeSpan"), "Start") ?? Value(reservation, "CheckInDate")),
            CheckoutDate = Date(Attr(Desc(reservation, "TimeSpan"), "End") ?? Value(reservation, "CheckoutDate")),
            GuestName = Value(reservation, "GuestName") ?? JoinName(Value(reservation, "GivenName"), Value(reservation, "Surname")),
            GuestEmail = Value(reservation, "Email"),
            GuestMobile = Value(reservation, "PhoneNumber") ?? Value(reservation, "Mobile"),
            Adults = Int(Attr(Desc(reservation, "GuestCount"), "Count")) ?? 1,
            Children = Int(Attr(Desc(reservation, "ChildCount"), "Count")) ?? 0,
            TotalAmount = Decimal(Attr(Desc(reservation, "Total"), "AmountAfterTax") ?? Value(reservation, "TotalAmount")),
            GrossAmount = Decimal(Value(reservation, "GrossAmount") ?? Attr(payment, "GrossAmount")),
            NetAmount = Decimal(Value(reservation, "NetAmount") ?? Attr(payment, "NetAmount")),
            CommissionAmount = Decimal(Value(reservation, "CommissionAmount") ?? Attr(payment, "CommissionAmount")),
            TaxOnCommissionAmount = Decimal(Value(reservation, "TaxOnCommissionAmount") ?? Attr(payment, "TaxOnCommissionAmount")),
            CurrencyCode = Attr(Desc(reservation, "Total"), "CurrencyCode") ?? Value(reservation, "CurrencyCode"),
            ExpediaBusinessModel = Value(reservation, "BusinessModel") ?? Attr(payment, "BusinessModel"),
            VirtualCardStatus = Attr(card, "Status") ?? Value(card, "Status"),
            VirtualCardTokenReference = Attr(card, "TokenReference") ?? Value(card, "TokenReference"),
            CardNumber = Attr(card, "CardNumber") ?? Value(card, "CardNumber"),
            VirtualCardActivationDate = DateTimeValue(Attr(card, "ActivationDate") ?? Value(card, "ActivationDate")),
            VirtualCardExpiryDate = DateTimeValue(Attr(card, "ExpiryDate") ?? Value(card, "ExpiryDate")),
            ProviderConfirmationStatus = Value(reservation, "ProviderConfirmationStatus"),
            ProviderConfirmationNumber = Value(reservation, "ProviderConfirmationNumber"),
            ProviderConfirmedOnUtc = DateTimeValue(Value(reservation, "ProviderConfirmedOnUtc")),
            ProviderConfirmationError = Value(reservation, "ProviderConfirmationError")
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
        if (candidate.Contains("modify", StringComparison.OrdinalIgnoreCase) ||
            candidate.Contains("update", StringComparison.OrdinalIgnoreCase) ||
            candidate.Contains("change", StringComparison.OrdinalIgnoreCase)) return "Modify";
        return "Create";
    }

    private static string NormalizeConfirmation(string? value)
    {
        var candidate = string.IsNullOrWhiteSpace(value) ? "NotRequired" : value.Trim();
        if (candidate.Contains("pending", StringComparison.OrdinalIgnoreCase)) return "Pending";
        if (candidate.Contains("confirm", StringComparison.OrdinalIgnoreCase)) return "Confirmed";
        if (candidate.Contains("fail", StringComparison.OrdinalIgnoreCase)) return "Failed";
        if (candidate.Contains("retry", StringComparison.OrdinalIgnoreCase)) return "Retrying";
        return candidate;
    }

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

    private static string? GetString(JsonElement? element, string property)
    {
        if (!element.HasValue || !TryFind(element.Value, property, out var value)) return null;
        return value.ValueKind == JsonValueKind.String ? value.GetString() : value.ToString();
    }

    private static int? GetInt(JsonElement? element, string property) =>
        element.HasValue && TryFind(element.Value, property, out var value) && value.TryGetInt32(out var result) ? result : Int(GetString(element, property));

    private static decimal? GetDecimal(JsonElement? element, string property) =>
        element.HasValue && TryFind(element.Value, property, out var value) && value.TryGetDecimal(out var result) ? result : Decimal(GetString(element, property));

    private static DateOnly? GetDate(JsonElement? element, string property) => Date(GetString(element, property));
    private static DateTime? GetDateTime(JsonElement? element, string property) => DateTimeValue(GetString(element, property));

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

    private static DateTime? DateTimeValue(string? value) =>
        DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var result) ? result.ToUniversalTime() : null;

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

    private sealed class ParsedExpediaReservation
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
        public decimal? GrossAmount { get; set; }
        public decimal? NetAmount { get; set; }
        public decimal? CommissionAmount { get; set; }
        public decimal? TaxOnCommissionAmount { get; set; }
        public string? CurrencyCode { get; set; }
        public string? ExpediaBusinessModel { get; set; }
        public string? VirtualCardStatus { get; set; }
        public string? VirtualCardTokenReference { get; set; }
        public string? CardNumber { get; set; }
        public DateTime? VirtualCardActivationDate { get; set; }
        public DateTime? VirtualCardExpiryDate { get; set; }
        public string? ProviderConfirmationStatus { get; set; }
        public string? ProviderConfirmationNumber { get; set; }
        public DateTime? ProviderConfirmedOnUtc { get; set; }
        public string? ProviderConfirmationError { get; set; }
    }
}
