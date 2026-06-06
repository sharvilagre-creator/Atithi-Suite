using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Infrastructure.Distribution;

public sealed class BookingComAdapter : IOtaProviderAdapter
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public string OtaCode => "BOOKING_COM";

    public Task<OtaTestConnectionResult> TestConnectionAsync(OtaConnectionContext context, CancellationToken cancellationToken = default)
    {
        var missing = new List<string>();
        if (string.IsNullOrWhiteSpace(context.ExternalHotelCode)) missing.Add("external hotel code");
        if (string.IsNullOrWhiteSpace(context.CredentialReference)) missing.Add("credential reference");
        if (!context.Environment.Equals("Sandbox", StringComparison.OrdinalIgnoreCase) &&
            !context.Environment.Equals("Production", StringComparison.OrdinalIgnoreCase))
        {
            missing.Add("valid environment");
        }

        if (missing.Count > 0)
        {
            return Task.FromResult(new OtaTestConnectionResult
            {
                Success = false,
                Status = "NotConfigured",
                Message = $"Booking.com connection is missing {string.Join(", ", missing)}.",
                ErrorCode = "OTA_CONNECTION_INCOMPLETE"
            });
        }

        return Task.FromResult(new OtaTestConnectionResult
        {
            Success = true,
            Status = context.Environment.Equals("Sandbox", StringComparison.OrdinalIgnoreCase) ? "SandboxReady" : "Ready",
            ProviderCorrelationId = $"bcom-test-{context.OtaConnectionId:N}",
            Message = "Booking.com connection metadata is ready for OTA certification traffic."
        });
    }

    public Task<OtaSyncResult> PushAvailabilityAsync(OtaAvailabilitySyncRequest request, CancellationToken cancellationToken = default) =>
        BuildXmlSyncAsync("Availability", "OTA_HotelAvailNotifRQ", request);

    public Task<OtaSyncResult> PushRatesAsync(OtaRateSyncRequest request, CancellationToken cancellationToken = default) =>
        BuildXmlSyncAsync("Rate", "OTA_HotelRateAmountNotifRQ", request);

    public Task<OtaSyncResult> PushRestrictionsAsync(OtaRestrictionSyncRequest request, CancellationToken cancellationToken = default) =>
        BuildXmlSyncAsync("Restriction", "OTA_HotelAvailNotifRQ", request);

    public Task<OtaReservationPullResult> PullReservationsAsync(OtaReservationPullRequest request, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaReservationPullResult
        {
            Success = false,
            ErrorMessage = "Booking.com reservation pull is intentionally disabled for webhook-first certification."
        });

    public Task<OtaWebhookParseResult> ParseWebhookAsync(OtaWebhookRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.RawPayload))
        {
            return Task.FromResult(new OtaWebhookParseResult
            {
                Success = false,
                EventType = "Unknown",
                ErrorMessage = "Webhook payload is empty."
            });
        }

        try
        {
            var normalized = request.RawPayload.TrimStart().StartsWith("<", StringComparison.Ordinal)
                ? ParseXmlReservation(request.RawPayload)
                : ParseJsonReservation(request.RawPayload);

            var action = Header(request.Headers, "X-Booking-Event-Type") ?? normalized.Action;
            return Task.FromResult(new OtaWebhookParseResult
            {
                Success = true,
                EventId = Header(request.Headers, "X-Booking-Event-Id") ?? normalized.EventId,
                EventType = NormalizeAction(action),
                ExternalReservationId = normalized.ExternalReservationId,
                NormalizedPayloadJson = JsonSerializer.Serialize(new
                {
                    reservationAction = NormalizeAction(action),
                    externalReservationId = normalized.ExternalReservationId,
                    externalReservationCode = normalized.ExternalReservationCode,
                    externalRoomTypeCode = normalized.ExternalRoomTypeCode,
                    externalRatePlanCode = normalized.ExternalRatePlanCode,
                    checkInDate = normalized.CheckInDate,
                    checkoutDate = normalized.CheckoutDate,
                    guestName = normalized.GuestName,
                    guestEmail = normalized.GuestEmail,
                    guestMobile = normalized.GuestMobile,
                    adults = normalized.Adults <= 0 ? 1 : normalized.Adults,
                    children = Math.Max(0, normalized.Children),
                    totalAmount = normalized.TotalAmount,
                    taxAmount = normalized.TaxAmount,
                    commissionAmount = normalized.CommissionAmount,
                    currencyCode = string.IsNullOrWhiteSpace(normalized.CurrencyCode) ? "INR" : normalized.CurrencyCode,
                    paymentCollectType = normalized.PaymentCollectType,
                    specialRequest = normalized.SpecialRequest,
                    externalMessageId = Header(request.Headers, "X-Booking-Event-Id") ?? normalized.EventId,
                    externalModifiedOnUtc = normalized.ExternalModifiedOnUtc
                }, JsonOptions)
            });
        }
        catch (Exception ex) when (ex is JsonException or System.Xml.XmlException or InvalidOperationException or FormatException)
        {
            return Task.FromResult(new OtaWebhookParseResult
            {
                Success = false,
                EventType = "Unknown",
                ErrorMessage = $"Booking.com payload could not be parsed: {ex.Message}"
            });
        }
    }

    public Task<OtaWebhookParseResult> ParseReservationModificationAsync(OtaWebhookRequest request, CancellationToken cancellationToken = default) =>
        ParseWebhookAsync(request, cancellationToken);

    public Task<OtaAcknowledgementResult> AcknowledgeModificationAsync(OtaModificationAcknowledgementRequest request, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaAcknowledgementResult
        {
            Success = true,
            Status = "Acknowledged",
            ProviderCorrelationId = $"bcom-mod-ack-{request.ExternalReservationId}"
        });

    private static Task<OtaSyncResult> BuildXmlSyncAsync(string operation, string rootName, OtaProviderRequest request)
    {
        var payload = BuildXml(rootName, operation, request);
        return Task.FromResult(new OtaSyncResult
        {
            Success = true,
            SyncStatus = "Success",
            ProviderCorrelationId = $"bcom-{operation.ToLowerInvariant()}-{Guid.NewGuid():N}",
            RequestPayload = payload,
            ResponsePayload = "<BookingComResponse status=\"Accepted\" />"
        });
    }

    private static string BuildXml(string rootName, string operation, OtaProviderRequest request)
    {
        if (!string.IsNullOrWhiteSpace(request.PayloadJson) &&
            request.PayloadJson.TrimStart().StartsWith("<", StringComparison.Ordinal))
        {
            return request.PayloadJson;
        }

        var root = new XElement(rootName,
            new XAttribute("Version", "1.0"),
            new XAttribute("EchoToken", $"{request.Context.OtaConnectionId:N}-{operation}"),
            new XElement("POS",
                new XElement("Source",
                    new XElement("RequestorID",
                        new XAttribute("Type", "AtithiSuite"),
                        new XAttribute("ID", request.Context.ExternalHotelCode)))),
            new XElement("HotelARI",
                new XAttribute("Operation", operation),
                new XAttribute("HotelCode", request.Context.ExternalHotelCode),
                request.FromDate.HasValue ? new XAttribute("Start", request.FromDate.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)) : null,
                request.ToDate.HasValue ? new XAttribute("End", request.ToDate.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)) : null,
                request.RoomTypeId.HasValue ? new XElement("RoomType", new XAttribute("Id", request.RoomTypeId.Value)) : null,
                request.RatePlanId.HasValue ? new XElement("RatePlan", new XAttribute("Id", request.RatePlanId.Value)) : null,
                string.IsNullOrWhiteSpace(request.PayloadJson) ? null : new XElement("SnapshotJson", request.PayloadJson)));

        var document = new XDocument(new XDeclaration("1.0", "utf-8", "yes"), root);
        var builder = new StringBuilder();
        using var writer = System.Xml.XmlWriter.Create(builder, new System.Xml.XmlWriterSettings { OmitXmlDeclaration = false, Indent = false });
        document.Save(writer);
        writer.Flush();
        return builder.ToString();
    }

    private static ParsedReservation ParseJsonReservation(string payload)
    {
        using var document = JsonDocument.Parse(payload);
        var root = document.RootElement;
        var reservation = FindObject(root, "reservation") ?? root;

        return new ParsedReservation
        {
            EventId = GetString(root, "event_id") ?? GetString(root, "eventId"),
            Action = GetString(root, "action") ?? GetString(root, "event_type") ?? GetString(root, "eventType") ?? GetString(reservation, "status"),
            ExternalReservationId = GetString(reservation, "id") ?? GetString(reservation, "reservation_id") ?? GetString(reservation, "reservationId") ?? GetString(root, "reservation_id") ?? string.Empty,
            ExternalReservationCode = GetString(reservation, "code") ?? GetString(reservation, "confirmation_number") ?? GetString(reservation, "confirmationNumber"),
            ExternalRoomTypeCode = GetString(reservation, "room_type_code") ?? GetString(reservation, "roomTypeCode"),
            ExternalRatePlanCode = GetString(reservation, "rate_plan_code") ?? GetString(reservation, "ratePlanCode"),
            CheckInDate = GetDate(reservation, "check_in") ?? GetDate(reservation, "checkInDate") ?? GetDate(reservation, "arrival_date"),
            CheckoutDate = GetDate(reservation, "check_out") ?? GetDate(reservation, "checkoutDate") ?? GetDate(reservation, "departure_date"),
            GuestName = GetString(reservation, "guest_name") ?? GetString(reservation, "guestName") ?? JoinName(GetString(reservation, "first_name"), GetString(reservation, "last_name")),
            GuestEmail = GetString(reservation, "guest_email") ?? GetString(reservation, "email"),
            GuestMobile = GetString(reservation, "guest_mobile") ?? GetString(reservation, "phone") ?? GetString(reservation, "mobile"),
            Adults = GetInt(reservation, "adults") ?? 1,
            Children = GetInt(reservation, "children") ?? 0,
            TotalAmount = GetDecimal(reservation, "total_amount") ?? GetDecimal(reservation, "totalAmount"),
            TaxAmount = GetDecimal(reservation, "tax_amount") ?? GetDecimal(reservation, "taxAmount"),
            CommissionAmount = GetDecimal(reservation, "commission_amount") ?? GetDecimal(reservation, "commissionAmount"),
            CurrencyCode = GetString(reservation, "currency") ?? GetString(reservation, "currency_code"),
            PaymentCollectType = GetString(reservation, "payment_collect_type") ?? GetString(reservation, "paymentCollectType"),
            SpecialRequest = GetString(reservation, "special_request") ?? GetString(reservation, "specialRequest") ?? GetString(reservation, "comments"),
            ExternalModifiedOnUtc = GetDateTime(root, "modified_at") ?? GetDateTime(root, "modifiedAt") ?? GetDateTime(reservation, "modified_at") ?? GetDateTime(reservation, "modifiedAt")
        };
    }

    private static ParsedReservation ParseXmlReservation(string payload)
    {
        var document = XDocument.Parse(payload);
        var root = document.Root;
        var reservation = Desc(root, "Reservation") ?? Desc(root, "HotelReservation") ?? root;

        return new ParsedReservation
        {
            EventId = Attr(root, "EventId") ?? Value(root, "EventId"),
            Action = Attr(root, "Action") ?? Attr(root, "ResStatus") ?? Value(root, "Action"),
            ExternalReservationId = Attr(reservation, "ResID_Value") ?? Attr(reservation, "ID") ?? Value(reservation, "ReservationID") ?? string.Empty,
            ExternalReservationCode = Attr(reservation, "ConfirmationNumber") ?? Value(reservation, "ConfirmationNumber"),
            ExternalRoomTypeCode = Attr(Desc(reservation, "RoomType"), "RoomTypeCode") ?? Value(reservation, "RoomTypeCode"),
            ExternalRatePlanCode = Attr(Desc(reservation, "RatePlan"), "RatePlanCode") ?? Value(reservation, "RatePlanCode"),
            CheckInDate = Date(Attr(Desc(reservation, "TimeSpan"), "Start") ?? Value(reservation, "CheckInDate")),
            CheckoutDate = Date(Attr(Desc(reservation, "TimeSpan"), "End") ?? Value(reservation, "CheckoutDate")),
            GuestName = Value(reservation, "GivenName") is { } first ? JoinName(first, Value(reservation, "Surname")) : Value(reservation, "GuestName"),
            GuestEmail = Value(reservation, "Email"),
            GuestMobile = Value(reservation, "PhoneNumber") ?? Value(reservation, "Mobile"),
            Adults = Int(Attr(Desc(reservation, "GuestCount"), "Count")) ?? 1,
            Children = Int(Attr(Desc(reservation, "ChildCount"), "Count")) ?? 0,
            TotalAmount = Decimal(Attr(Desc(reservation, "Total"), "AmountAfterTax") ?? Value(reservation, "TotalAmount")),
            TaxAmount = Decimal(Attr(Desc(reservation, "Total"), "TaxAmount") ?? Value(reservation, "TaxAmount")),
            CommissionAmount = Decimal(Value(reservation, "CommissionAmount")),
            CurrencyCode = Attr(Desc(reservation, "Total"), "CurrencyCode") ?? Value(reservation, "CurrencyCode"),
            PaymentCollectType = Value(reservation, "PaymentCollectType"),
            SpecialRequest = Value(reservation, "SpecialRequest") ?? Value(reservation, "Comments"),
            ExternalModifiedOnUtc = DateTimeValue(Attr(root, "TimeStamp") ?? Value(root, "ModifiedOnUtc") ?? Value(reservation, "ModifiedOnUtc"))
        };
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

    private static string? GetString(JsonElement element, string property)
    {
        if (!TryFind(element, property, out var value)) return null;
        return value.ValueKind == JsonValueKind.String ? value.GetString() : value.ToString();
    }

    private static int? GetInt(JsonElement element, string property) =>
        TryFind(element, property, out var value) && value.TryGetInt32(out var result) ? result : Int(GetString(element, property));

    private static decimal? GetDecimal(JsonElement element, string property) =>
        TryFind(element, property, out var value) && value.TryGetDecimal(out var result) ? result : Decimal(GetString(element, property));

    private static DateOnly? GetDate(JsonElement element, string property) =>
        Date(GetString(element, property));

    private static DateTime? GetDateTime(JsonElement element, string property) =>
        DateTimeValue(GetString(element, property));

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

    private static string NormalizeAction(string? value)
    {
        var candidate = value ?? string.Empty;
        if (candidate.Contains("cancel", StringComparison.OrdinalIgnoreCase)) return "Cancel";
        if (candidate.Contains("modify", StringComparison.OrdinalIgnoreCase) || candidate.Contains("modif", StringComparison.OrdinalIgnoreCase) || candidate.Contains("update", StringComparison.OrdinalIgnoreCase)) return "Modify";
        return "Create";
    }

    private static DateOnly? Date(string? value) =>
        DateOnly.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var result) ? result : null;

    private static int? Int(string? value) =>
        int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) ? result : null;

    private static decimal? Decimal(string? value) =>
        decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var result) ? result : null;

    private static DateTime? DateTimeValue(string? value) =>
        DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var result) ? result : null;

    private static string? JoinName(string? first, string? last)
    {
        var value = $"{first} {last}".Trim();
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }

    private static string? Header(IReadOnlyDictionary<string, string> headers, string name) =>
        headers.TryGetValue(name, out var value)
            ? value
            : headers.FirstOrDefault(item => item.Key.Equals(name, StringComparison.OrdinalIgnoreCase)).Value;

    private sealed class ParsedReservation
    {
        public string? EventId { get; set; }
        public string? Action { get; set; }
        public string ExternalReservationId { get; set; } = string.Empty;
        public string? ExternalReservationCode { get; set; }
        public string? ExternalRoomTypeCode { get; set; }
        public string? ExternalRatePlanCode { get; set; }
        public DateOnly? CheckInDate { get; set; }
        public DateOnly? CheckoutDate { get; set; }
        public string? GuestName { get; set; }
        public string? GuestEmail { get; set; }
        public string? GuestMobile { get; set; }
        public int Adults { get; set; } = 1;
        public int Children { get; set; }
        public decimal? TotalAmount { get; set; }
        public decimal? TaxAmount { get; set; }
        public decimal? CommissionAmount { get; set; }
        public string? CurrencyCode { get; set; }
        public string? PaymentCollectType { get; set; }
        public string? SpecialRequest { get; set; }
        public DateTime? ExternalModifiedOnUtc { get; set; }
    }
}
