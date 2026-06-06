using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Infrastructure.Distribution;

public sealed class BookingComAriPayloadBuilder : IOtaAriPayloadBuilder
{
    public string ProviderCode => "BOOKING_COM";

    public OtaProviderPayload Build(OtaAriUpdateRequest request)
    {
        var rootName = request.SyncType.Equals("Rate", StringComparison.OrdinalIgnoreCase)
            ? "OTA_HotelRateAmountNotifRQ"
            : "OTA_HotelAvailNotifRQ";

        var document = new XDocument(
            new XDeclaration("1.0", "utf-8", "yes"),
            new XElement(rootName,
                new XAttribute("Version", "1.0"),
                new XAttribute("EchoToken", $"{request.OtaConnectionId:N}-{Guid.NewGuid():N}"),
                new XElement("POS",
                    new XElement("Source",
                        new XElement("RequestorID",
                            new XAttribute("Type", "AtithiSuite"),
                            new XAttribute("ID", request.ExternalHotelCode)))),
                new XElement("AvailStatusMessages",
                    new XAttribute("HotelCode", request.ExternalHotelCode),
                    request.Rooms.SelectMany(room => room.Dates.Select(date => BuildMessage(request, room, date))))));

        var payload = document.ToString(SaveOptions.DisableFormatting);
        return new OtaProviderPayload
        {
            RequestPayload = payload,
            PayloadHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(payload))).ToLowerInvariant()
        };
    }

    public OtaProviderSyncParseResult ParseResponse(string? responsePayload, int? httpStatusCode = null)
    {
        if (httpStatusCode is >= 400)
        {
            return new OtaProviderSyncParseResult
            {
                Success = false,
                SyncStatus = "Failed",
                ErrorCode = $"HTTP_{httpStatusCode}",
                ErrorMessage = "Booking.com ARI endpoint returned an HTTP error."
            };
        }

        if (string.IsNullOrWhiteSpace(responsePayload))
        {
            return new OtaProviderSyncParseResult { Success = true, SyncStatus = "Success" };
        }

        try
        {
            var document = XDocument.Parse(responsePayload);
            var error = document.Descendants().FirstOrDefault(item => item.Name.LocalName.Equals("Error", StringComparison.OrdinalIgnoreCase));
            if (error is not null)
            {
                return new OtaProviderSyncParseResult
                {
                    Success = false,
                    SyncStatus = "Failed",
                    ErrorCode = (string?)error.Attribute("Code") ?? "BOOKING_COM_ERROR",
                    ErrorMessage = string.IsNullOrWhiteSpace(error.Value) ? "Booking.com returned an ARI error." : error.Value
                };
            }

            return new OtaProviderSyncParseResult { Success = true, SyncStatus = "Success" };
        }
        catch (System.Xml.XmlException)
        {
            return responsePayload.Contains("error", StringComparison.OrdinalIgnoreCase)
                ? new OtaProviderSyncParseResult { Success = false, SyncStatus = "Failed", ErrorCode = "BOOKING_COM_ERROR", ErrorMessage = responsePayload }
                : new OtaProviderSyncParseResult { Success = true, SyncStatus = "Success" };
        }
    }

    private static XElement BuildMessage(OtaAriUpdateRequest request, OtaAriRoomUpdate room, OtaAriDateUpdate date) =>
        new("AvailStatusMessage",
            date.RoomsToSell.HasValue ? new XAttribute("BookingLimit", Math.Max(0, date.RoomsToSell.Value)) : null,
            new XElement("StatusApplicationControl",
                new XAttribute("Start", date.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
                new XAttribute("End", date.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
                new XAttribute("InvTypeCode", room.ExternalRoomTypeCode),
                request.SyncType.Equals("Rate", StringComparison.OrdinalIgnoreCase) && date.Rates.FirstOrDefault() is { } rate
                    ? new XAttribute("RatePlanCode", rate.ExternalRatePlanCode)
                    : null),
            BuildRestriction(request, date),
            date.Rates.Select(rate => BuildRate(request, rate)));

    private static XElement? BuildRestriction(OtaAriUpdateRequest request, OtaAriDateUpdate date)
    {
        if (!request.SyncType.Equals("Restriction", StringComparison.OrdinalIgnoreCase))
        {
            return date.RoomClosed.HasValue ? new XElement("RestrictionStatus", new XAttribute("Status", date.RoomClosed.Value ? "Close" : "Open")) : null;
        }

        var rate = date.Rates.FirstOrDefault();
        return new XElement("RestrictionStatus",
            new XAttribute("Status", (rate?.StopSell ?? date.RoomClosed) == true ? "Close" : "Open"),
            rate?.ClosedToArrival is null ? null : new XAttribute("ClosedToArrival", rate.ClosedToArrival.Value),
            rate?.ClosedToDeparture is null ? null : new XAttribute("ClosedToDeparture", rate.ClosedToDeparture.Value),
            rate?.MinimumStay is null ? null : new XAttribute("MinLOS", rate.MinimumStay.Value),
            rate?.MaximumStay is null ? null : new XAttribute("MaxLOS", rate.MaximumStay.Value));
    }

    private static XElement? BuildRate(OtaAriUpdateRequest request, OtaAriRateUpdate rate)
    {
        if (!request.SyncType.Equals("Rate", StringComparison.OrdinalIgnoreCase) || rate.Price is null)
        {
            return null;
        }

        return new XElement("RateAmountMessage",
            new XAttribute("RatePlanCode", rate.ExternalRatePlanCode),
            new XElement("Rates",
                new XElement("Rate",
                    new XElement("BaseByGuestAmts",
                        new XElement("BaseByGuestAmt",
                            new XAttribute("AmountAfterTax", rate.Price.Value.ToString("0.00", CultureInfo.InvariantCulture)))))));
    }
}
