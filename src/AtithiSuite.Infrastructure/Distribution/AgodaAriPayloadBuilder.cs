using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Infrastructure.Distribution;

public sealed class AgodaAriPayloadBuilder : IOtaAriPayloadBuilder
{
    private readonly AgodaErrorMapper _errorMapper;

    public AgodaAriPayloadBuilder(AgodaErrorMapper errorMapper) => _errorMapper = errorMapper;

    public string ProviderCode => "AGODA";

    public OtaProviderPayload Build(OtaAriUpdateRequest request)
    {
        var root = request.ProviderMode.Equals("OTA_DIRECT", StringComparison.OrdinalIgnoreCase)
            ? "AgodaOtaDirectAriRQ"
            : "AgodaYcsAriRQ";

        var document = new XDocument(
            new XDeclaration("1.0", "utf-8", "yes"),
            new XElement(root,
                new XAttribute("Version", request.ProviderMode.Equals("OTA_DIRECT", StringComparison.OrdinalIgnoreCase) ? "OTA2014B" : "YCS5"),
                new XAttribute("EchoToken", $"{request.OtaConnectionId:N}-{Guid.NewGuid():N}"),
                new XAttribute("HotelCode", request.ExternalHotelCode),
                new XAttribute("SyncType", request.SyncType),
                new XAttribute("CurrencyCode", request.CurrencyCode),
                request.Rooms.Select(room => BuildRoom(request, room))));

        var payload = document.ToString(SaveOptions.DisableFormatting);
        return new OtaProviderPayload
        {
            RequestPayload = payload,
            PayloadHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(payload))).ToLowerInvariant()
        };
    }

    public IReadOnlyList<OtaProviderPayload> BuildBatches(OtaAriUpdateRequest request)
    {
        var limit = Math.Clamp(request.AriBatchSizeLimitBytes, 10_000, 1_000_000);
        var batches = new List<OtaProviderPayload>();
        foreach (var room in request.Rooms)
        {
            var currentDates = new List<OtaAriDateUpdate>();
            foreach (var date in room.Dates.OrderBy(item => item.Date))
            {
                currentDates.Add(date);
                var candidate = Clone(request, room, currentDates);
                var payload = Build(candidate);
                if (payload.RequestPayload.Length <= limit || currentDates.Count == 1)
                {
                    continue;
                }

                currentDates.RemoveAt(currentDates.Count - 1);
                batches.Add(Build(Clone(request, room, currentDates)));
                currentDates = [date];
            }

            if (currentDates.Count > 0)
            {
                batches.Add(Build(Clone(request, room, currentDates)));
            }
        }

        return batches.Count == 0 ? [Build(request)] : batches;
    }

    public OtaProviderSyncParseResult ParseResponse(string? responsePayload, int? httpStatusCode = null) =>
        _errorMapper.ParseSyncResponse(responsePayload, httpStatusCode);

    private static XElement BuildRoom(OtaAriUpdateRequest request, OtaAriRoomUpdate room) =>
        new("Room",
            new XAttribute("RoomTypeCode", room.ExternalRoomTypeCode),
            string.IsNullOrWhiteSpace(room.ExternalProductCode) ? null : new XAttribute("ProductCode", room.ExternalProductCode),
            string.IsNullOrWhiteSpace(room.ExternalProductName) ? null : new XAttribute("ProductName", room.ExternalProductName),
            room.Dates.Select(date => BuildDate(request, date)));

    private static XElement BuildDate(OtaAriUpdateRequest request, OtaAriDateUpdate date) =>
        new("Date",
            new XAttribute("Value", date.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
            date.RoomsToSell.HasValue ? new XAttribute("RoomsToSell", Math.Max(0, date.RoomsToSell.Value)) : null,
            date.RoomClosed.HasValue ? new XAttribute("Closed", date.RoomClosed.Value) : null,
            date.Rates.Select(rate => BuildRate(request, rate)));

    private static XElement BuildRate(OtaAriUpdateRequest request, OtaAriRateUpdate rate) =>
        new("Rate",
            new XAttribute("RatePlanCode", rate.ExternalRatePlanCode),
            string.IsNullOrWhiteSpace(rate.ExternalProductCode) ? null : new XAttribute("ProductCode", rate.ExternalProductCode),
            string.IsNullOrWhiteSpace(rate.ExternalProductName) ? null : new XAttribute("ProductName", rate.ExternalProductName),
            request.SyncType.Equals("Rate", StringComparison.OrdinalIgnoreCase) && rate.Price.HasValue
                ? new XAttribute("AmountAfterTax", rate.Price.Value.ToString("0.00", CultureInfo.InvariantCulture))
                : null,
            request.SyncType.Equals("Restriction", StringComparison.OrdinalIgnoreCase)
                ? new XAttribute("StopSell", rate.StopSell ?? false)
                : null,
            request.SyncType.Equals("Restriction", StringComparison.OrdinalIgnoreCase)
                ? new XAttribute("MinLOS", rate.MinimumStay ?? 1)
                : null,
            request.SyncType.Equals("Restriction", StringComparison.OrdinalIgnoreCase)
                ? new XAttribute("MaxLOS", rate.MaximumStay ?? 30)
                : null,
            rate.ClosedToArrival.HasValue ? new XAttribute("CTA", rate.ClosedToArrival.Value) : null,
            rate.ClosedToDeparture.HasValue ? new XAttribute("CTD", rate.ClosedToDeparture.Value) : null);

    private static OtaAriUpdateRequest Clone(OtaAriUpdateRequest request, OtaAriRoomUpdate room, IReadOnlyList<OtaAriDateUpdate> dates) => new()
    {
        HotelId = request.HotelId,
        OtaConnectionId = request.OtaConnectionId,
        OtaChannelId = request.OtaChannelId,
        ExternalHotelCode = request.ExternalHotelCode,
        CurrencyCode = request.CurrencyCode,
        SyncType = request.SyncType,
        ProviderMode = request.ProviderMode,
        AriBatchSizeLimitBytes = request.AriBatchSizeLimitBytes,
        FromDate = dates.Min(item => item.Date),
        ToDate = dates.Max(item => item.Date),
        Rooms =
        [
            new OtaAriRoomUpdate
            {
                RoomTypeId = room.RoomTypeId,
                ExternalRoomTypeCode = room.ExternalRoomTypeCode,
                ExternalProductCode = room.ExternalProductCode,
                ExternalProductName = room.ExternalProductName,
                Dates = dates.ToList()
            }
        ]
    };
}
