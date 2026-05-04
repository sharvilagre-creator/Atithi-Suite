using AtithiSuite.Core.Entities;

namespace AtithiSuite.API.Tests.Hotels;

public static class HotelPropertyTestData
{
    public static readonly Guid OwnerId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid HotelId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    public static Hotel CreateHotel(string code = "HTL001", string name = "Sunshine Grand") => new()
    {
        HotelId = HotelId,
        OwnerId = OwnerId,
        HotelCode = code,
        Name = name,
        DefaultCurrencyCode = "INR",
        DefaultLanguageCode = "en-IN",
        Status = "Active",
        IsActive = true,
        CreatedAt = DateTime.UtcNow
    };
}
