using AtithiSuite.Application.DTOs.Availability;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AtithiSuite.API.Tests.Availability;

public class AvailabilitySearchPricingTests
{
    [Fact]
    public async Task SearchAsync_CalculatesBaseTaxDiscountAndTotal()
    {
        var data = UnitAvailabilityData.Create();
        data.PromoCode = new PromoCode
        {
            Id = Guid.NewGuid(),
            HotelId = UnitAvailabilityData.HotelId,
            Code = "SUMMER10",
            PromoName = "Summer 10",
            DiscountType = "Percentage",
            DiscountValue = 10,
            MaximumDiscountAmount = 900,
            ValidFrom = DateTime.UtcNow.AddDays(-1),
            ValidTo = DateTime.UtcNow.AddDays(1),
            Status = "Active"
        };
        var service = new AvailabilitySearchService(new FakeAvailabilityRepository(data), NullLogger<AvailabilitySearchService>.Instance);

        var response = await service.SearchAsync(UnitAvailabilityData.Request(promoCode: "SUMMER10"));
        var item = Assert.Single(response.Items);

        Assert.Equal(9000m, item.BaseRate);
        Assert.Equal(1080m, item.Tax);
        Assert.Equal(900m, item.Discount);
        Assert.Equal(9180m, item.TotalAmount);
    }
}
