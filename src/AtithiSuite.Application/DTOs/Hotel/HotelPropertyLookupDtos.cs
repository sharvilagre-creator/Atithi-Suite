namespace AtithiSuite.Application.DTOs.Hotel;

public sealed class HotelPropertyLookupDto
{
    public string Id { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Status { get; set; } = "Active";
}

public sealed class HotelPropertyLookupSetDto
{
    public IReadOnlyList<HotelPropertyLookupDto> PropertyTypes { get; set; } = Array.Empty<HotelPropertyLookupDto>();
    public IReadOnlyList<HotelPropertyLookupDto> Currencies { get; set; } = Array.Empty<HotelPropertyLookupDto>();
    public IReadOnlyList<HotelPropertyLookupDto> TimeZones { get; set; } = Array.Empty<HotelPropertyLookupDto>();
    public IReadOnlyList<HotelPropertyLookupDto> PaymentMethods { get; set; } = Array.Empty<HotelPropertyLookupDto>();
    public IReadOnlyList<HotelPropertyLookupDto> TaxProfiles { get; set; } = Array.Empty<HotelPropertyLookupDto>();
    public IReadOnlyList<HotelPropertyLookupDto> Amenities { get; set; } = Array.Empty<HotelPropertyLookupDto>();
}
