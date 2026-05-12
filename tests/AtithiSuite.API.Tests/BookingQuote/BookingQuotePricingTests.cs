using AtithiSuite.Application.Services;
using AtithiSuite.Core.Entities;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AtithiSuite.API.Tests.BookingQuote;

public class BookingQuotePricingTests
{
    [Fact]
    public async Task QuoteAsync_CalculatesRoomExtrasTaxAdvanceAndPolicies()
    {
        var service = new BookingQuoteService(
            new FakeBookingQuoteRepository(UnitBookingQuoteData.Create()),
            NullLogger<BookingQuoteService>.Instance);

        var response = await service.QuoteAsync(UnitBookingQuoteData.Request());

        Assert.Equal(3, response.Nights);
        Assert.Equal(9000m, response.RoomCharges);
        Assert.Equal(1500m, response.ExtraAdultAmount);
        Assert.Equal(600m, response.ExtraChildAmount);
        Assert.Equal(3000m, response.ExtraBedAmount);
        Assert.Equal(1692m, response.TaxAmount);
        Assert.Equal(15792m, response.GrandTotalAmount);
        Assert.Equal(3158.40m, response.AdvanceRequiredAmount);
        Assert.Equal(12633.60m, response.BalanceAmount);
        Assert.Equal("Flexible", response.CancellationPolicy?.Name);
        Assert.Equal("Standard No Show", response.NoShowPolicy?.Name);
        Assert.Equal(3, response.NightlyBreakdown.Count);
    }

    [Fact]
    public async Task QuoteAsync_AppliesPromoBeforeTax()
    {
        var data = UnitBookingQuoteData.Create();
        data.PromoCode = new PromoCode
        {
            Id = Guid.NewGuid(),
            HotelId = UnitBookingQuoteData.HotelId,
            Code = "FLAT500",
            PromoName = "Flat 500",
            DiscountType = "Flat",
            DiscountValue = 500,
            ValidFrom = DateTime.UtcNow.AddDays(-1),
            ValidTo = DateTime.UtcNow.AddDays(1),
            Status = "Active"
        };
        data.RoomType!.BaseOccupancy = 3;
        data.RateCalendars = data.RateCalendars.Select(row =>
        {
            row.ExtraAdultRate = 0;
            row.ExtraChildRate = 0;
            row.ExtraBedRate = 0;
            return row;
        }).ToList();

        var service = new BookingQuoteService(new FakeBookingQuoteRepository(data), NullLogger<BookingQuoteService>.Instance);

        var request = UnitBookingQuoteData.Request("FLAT500");
        request.ExtraBeds = 0;

        var response = await service.QuoteAsync(request);

        Assert.Equal(9000m, response.RoomCharges);
        Assert.Equal(500m, response.DiscountAmount);
        Assert.Equal(1020m, response.TaxAmount);
        Assert.Equal(9520m, response.GrandTotalAmount);
        Assert.True(response.Promo?.Applied);
    }

    [Fact]
    public async Task QuoteAsync_WhenRateNightIsStopSell_ReturnsValidationError()
    {
        var data = UnitBookingQuoteData.Create();
        data.RateCalendars.First().StopSell = true;
        var service = new BookingQuoteService(new FakeBookingQuoteRepository(data), NullLogger<BookingQuoteService>.Instance);

        var ex = await Assert.ThrowsAsync<BookingQuoteValidationException>(() => service.QuoteAsync(UnitBookingQuoteData.Request()));

        Assert.Contains("dates", ex.Errors.Keys);
    }
}
