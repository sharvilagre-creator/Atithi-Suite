using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AtithiSuite.API.Auth;
using AtithiSuite.Application.Services;
using AtithiSuite.API.Tests.TestSupport;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AtithiSuite.API.Tests.Availability;

public class AvailabilitySearchStayRulesTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public AvailabilitySearchStayRulesTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Search_RejectsStayBelowHotelMinimum()
    {
        await _factory.ResetDatabaseAsync(context =>
        {
            AvailabilitySearchTestData.SeedAvailableStay(context);
            context.HotelOperationalSettings.Local.Single().MinimumBookingNights = 4;
        });
        var client = OperationalAvailabilityClient();

        var response = await client.PostAsJsonAsync("/api/v1/availability/search", new
        {
            hotelId = AvailabilitySearchTestData.HotelId,
            checkInDate = "2026-06-01",
            checkoutDate = "2026-06-04",
            adults = 1,
            rooms = 1
        });
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Minimum stay", payload.GetProperty("errors").GetProperty("stay")[0].GetString());
    }

    [Fact]
    public async Task Search_ReturnsCancellationPolicySummary()
    {
        await _factory.ResetDatabaseAsync(AvailabilitySearchTestData.SeedAvailableStay);
        var client = OperationalAvailabilityClient();

        var response = await client.PostAsJsonAsync("/api/v1/availability/search", new
        {
            hotelId = AvailabilitySearchTestData.HotelId,
            checkInDate = "2026-06-01",
            checkoutDate = "2026-06-04",
            adults = 1,
            rooms = 1
        });
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        var policy = payload.GetProperty("items").EnumerateArray().Single().GetProperty("cancellationPolicy");

        response.EnsureSuccessStatusCode();
        Assert.Equal("Flexible", policy.GetProperty("name").GetString());
    }

    [Fact]
    public async Task SearchAsync_ExcludesOptionsThatViolateRatePlanStayLimits()
    {
        var data = UnitAvailabilityData.Create();
        data.RatePlans.Single().MinimumStayNights = 4;
        var service = new AvailabilitySearchService(new FakeAvailabilityRepository(data), NullLogger<AvailabilitySearchService>.Instance);

        var response = await service.SearchAsync(UnitAvailabilityData.Request());

        Assert.Empty(response.Items);
    }

    [Fact]
    public async Task SearchAsync_ExcludesOptionsThatViolateRateCalendarStayLimits()
    {
        var data = UnitAvailabilityData.Create();
        data.RateCalendars.First().MinimumStayNights = 4;
        var service = new AvailabilitySearchService(new FakeAvailabilityRepository(data), NullLogger<AvailabilitySearchService>.Instance);

        var response = await service.SearchAsync(UnitAvailabilityData.Request());

        Assert.Empty(response.Items);
    }

    private HttpClient OperationalAvailabilityClient() =>
        _factory.CreateAuthorizedClient("Staff")
            .WithPermissions(ProductionPermissions.BookingView)
            .WithHotelAccess(AvailabilitySearchTestData.HotelId);
}
