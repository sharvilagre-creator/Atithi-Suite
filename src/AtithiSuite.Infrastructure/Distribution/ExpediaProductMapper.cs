using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Infrastructure.Distribution;

public sealed class ExpediaProductMapper
{
    public IReadOnlyList<ExpediaProductCandidateDto> Normalize(
        ExpediaConnectionSettingsRecord settings,
        IEnumerable<ExpediaProviderProduct> products,
        IReadOnlyList<OtaRoomTypeMappingRecord>? roomMappings = null,
        IReadOnlyList<OtaRatePlanMappingRecord>? rateMappings = null)
    {
        var rooms = roomMappings ?? Array.Empty<OtaRoomTypeMappingRecord>();
        var rates = rateMappings ?? Array.Empty<OtaRatePlanMappingRecord>();

        return products
            .Where(item => !string.IsNullOrWhiteSpace(item.ProductCode))
            .Select(item => new ExpediaProductCandidateDto
            {
                ExternalHotelCode = string.IsNullOrWhiteSpace(item.HotelCode) ? settings.ExternalHotelCode : item.HotelCode,
                ExternalRoomTypeCode = item.RoomTypeCode,
                ExternalRatePlanCode = item.RatePlanCode,
                ExternalProductCode = item.ProductCode.Trim(),
                ExternalProductName = item.ProductName,
                RateTransmissionType = string.IsNullOrWhiteSpace(item.RateTransmissionType) ? settings.RateTransmissionType : item.RateTransmissionType,
                Sellable = item.Sellable,
                Status = item.Status,
                SuggestedRoomTypeId = rooms.FirstOrDefault(room =>
                    IsSame(room.ExternalRoomTypeCode, item.RoomTypeCode) ||
                    IsSame(room.ExternalProductCode, item.ProductCode))?.RoomTypeId,
                SuggestedRatePlanId = rates.FirstOrDefault(rate =>
                    IsSame(rate.ExternalRatePlanCode, item.RatePlanCode) ||
                    IsSame(rate.ExternalProductCode, item.ProductCode))?.RatePlanId
            })
            .OrderBy(item => item.ExternalRoomTypeCode)
            .ThenBy(item => item.ExternalRatePlanCode)
            .ThenBy(item => item.ExternalProductCode)
            .ToList();
    }

    private static bool IsSame(string? left, string? right) =>
        !string.IsNullOrWhiteSpace(left) &&
        !string.IsNullOrWhiteSpace(right) &&
        left.Trim().Equals(right.Trim(), StringComparison.OrdinalIgnoreCase);
}

public sealed class ExpediaProviderProduct
{
    public string HotelCode { get; set; } = string.Empty;
    public string RoomTypeCode { get; set; } = string.Empty;
    public string RatePlanCode { get; set; } = string.Empty;
    public string ProductCode { get; set; } = string.Empty;
    public string? ProductName { get; set; }
    public string RateTransmissionType { get; set; } = "SellRate";
    public bool Sellable { get; set; } = true;
    public string Status { get; set; } = "Active";
}
