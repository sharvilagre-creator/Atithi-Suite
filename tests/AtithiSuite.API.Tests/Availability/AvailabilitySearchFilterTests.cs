using AtithiSuite.Application.DTOs.Availability;
using AtithiSuite.Application.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AtithiSuite.API.Tests.Availability;

public class AvailabilitySearchFilterTests
{
    [Fact]
    public async Task SearchAsync_RejectsRoomTypeFilterOutsideHotelProducts()
    {
        var service = new AvailabilitySearchService(
            new FakeAvailabilityRepository(UnitAvailabilityData.Create()),
            NullLogger<AvailabilitySearchService>.Instance);

        var exception = await Assert.ThrowsAsync<AvailabilityValidationException>(() =>
            service.SearchAsync(UnitAvailabilityData.Request(roomTypeId: Guid.Parse("99999999-9999-9999-9999-999999999999"))));

        Assert.Contains("roomTypeId", exception.Errors.Keys);
    }
}
