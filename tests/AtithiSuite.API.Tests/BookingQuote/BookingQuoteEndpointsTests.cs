using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AtithiSuite.API.Auth;
using AtithiSuite.API.Tests.TestSupport;
using AtithiSuite.Core.Entities;
using AtithiSuite.Infrastructure.Data;
using Xunit;

namespace AtithiSuite.API.Tests.BookingQuote;

public class BookingQuoteEndpointsTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public BookingQuoteEndpointsTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Quote_CalculatesAuthoritativeBackendPrice()
    {
        await _factory.ResetDatabaseAsync(SeedQuoteStay);
        var client = _factory.CreateAuthorizedClient("Staff")
            .WithPermissions(ProductionPermissions.BookingCreate)
            .WithHotelAccess(AvailabilitySearchTestData.HotelId);

        var response = await client.PostAsJsonAsync("/api/v1/bookings/quote", new
        {
            hotelId = AvailabilitySearchTestData.HotelId,
            roomTypeId = AvailabilitySearchTestData.RoomTypeId,
            ratePlanId = AvailabilitySearchTestData.RatePlanId,
            checkInDate = "2026-06-01",
            checkoutDate = "2026-06-04",
            adults = 2,
            children = 1,
            rooms = 1,
            extraBeds = 1
        });
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();

        response.EnsureSuccessStatusCode();
        Assert.Equal(9000m, payload.GetProperty("roomCharges").GetDecimal());
        Assert.Equal(1500m, payload.GetProperty("extraAdultAmount").GetDecimal());
        Assert.Equal(600m, payload.GetProperty("extraChildAmount").GetDecimal());
        Assert.Equal(3000m, payload.GetProperty("extraBedAmount").GetDecimal());
        Assert.Equal(1692m, payload.GetProperty("taxAmount").GetDecimal());
        Assert.Equal(15792m, payload.GetProperty("grandTotalAmount").GetDecimal());
    }

    [Fact]
    public async Task Quote_ForCustomerRole_ReturnsForbidden()
    {
        await _factory.ResetDatabaseAsync(SeedQuoteStay);
        var client = _factory.CreateAuthorizedClient("Customer")
            .WithHotelAccess(AvailabilitySearchTestData.HotelId);

        var response = await client.PostAsJsonAsync("/api/v1/bookings/quote", new
        {
            hotelId = AvailabilitySearchTestData.HotelId,
            roomTypeId = AvailabilitySearchTestData.RoomTypeId,
            ratePlanId = AvailabilitySearchTestData.RatePlanId,
            checkInDate = "2026-06-01",
            checkoutDate = "2026-06-04",
            adults = 2,
            rooms = 1
        });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private static void SeedQuoteStay(AppDbContext context)
    {
        AvailabilitySearchTestData.SeedAvailableStay(context);
        var roomType = context.RoomTypes.Local.First(x => x.RoomTypeId == AvailabilitySearchTestData.RoomTypeId);
        roomType.BaseOccupancy = 1;
        roomType.MaxAdults = 2;
        roomType.MaxChildren = 1;
        roomType.MaxOccupancy = 3;

        foreach (var rate in context.RoomRateCalendars.Local.Where(x => x.RatePlanId == AvailabilitySearchTestData.RatePlanId))
        {
            rate.ExtraAdultRate = 500;
            rate.ExtraChildRate = 200;
            rate.ExtraBedRate = 1000;
        }

        context.HotelBillingSettings.Add(new HotelBillingSettings
        {
            Id = Guid.Parse("99999999-9999-9999-9999-999999999999"),
            HotelId = AvailabilitySearchTestData.HotelId,
            AdvancePaymentRequired = false,
            Status = "Active",
            CreatedOnUtc = DateTime.UtcNow
        });
    }
}
