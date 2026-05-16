using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.NewReservation;

public sealed class GuestFolioOpenApiTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public GuestFolioOpenApiTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task SwaggerJson_ExposesGuestFolioEndpointsAndDtos()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/swagger/v1/swagger.json");
        var swagger = await response.Content.ReadAsStringAsync();

        response.EnsureSuccessStatusCode();
        Assert.Contains("/api/v1/bookings/{bookingId}/folio", swagger);
        Assert.Contains("/api/v1/folios/{folioId}/charges", swagger);
        Assert.Contains("/api/v1/folio-charges/{chargeId}/void", swagger);
        Assert.Contains("/api/v1/hotels/{hotelId}/charge-types", swagger);
        Assert.Contains("GuestFolioDetailResponse", swagger);
        Assert.Contains("PostFolioChargeRequest", swagger);
        Assert.Contains("VoidFolioChargeRequest", swagger);
        Assert.Contains("ChargeTypeDto", swagger);
    }
}
