using System.Net;
using System.Net.Http.Json;
using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.NewReservation;

public class NewReservationAuthorizationTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public NewReservationAuthorizationTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Create_ForCustomerRole_ReturnsForbidden()
    {
        await _factory.ResetDatabaseAsync();
        var client = _factory.CreateAuthorizedClient("Customer")
            .WithHotelAccess(NewReservationTestData.HotelId);

        var response = await client.PostAsJsonAsync("/api/v1/bookings", new
        {
            hotelId = NewReservationTestData.HotelId,
            roomTypeId = NewReservationTestData.RoomTypeId,
            ratePlanId = NewReservationTestData.RatePlanId,
            checkInDate = "2026-06-01",
            checkoutDate = "2026-06-04",
            adults = 2,
            rooms = 1,
            customer = new { firstName = "Asha", phone = "+91-9876543210" },
            guests = new[] { new { firstName = "Asha", isPrimary = true, roomLineIndex = 0 } }
        });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
