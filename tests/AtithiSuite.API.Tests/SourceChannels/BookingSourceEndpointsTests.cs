using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.SourceChannels;

public class BookingSourceEndpointsTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public BookingSourceEndpointsTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task GetBookingSources_ReturnsFilteredBookingSources()
    {
        await _factory.ResetDatabaseAsync(SourceChannelTestData.SeedSourceChannels);
        var client = _factory.CreateAuthorizedClient();

        var response = await client.GetAsync("/api/v1/booking-sources?search=web&sourceType=Website");

        response.EnsureSuccessStatusCode();
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        var source = payload.GetProperty("items").EnumerateArray().Single();
        Assert.Equal("WEBSITE", source.GetProperty("bookingSourceCode").GetString());
        Assert.Equal("Website", source.GetProperty("sourceType").GetString());
    }

    [Fact]
    public async Task CreateBookingSource_WithDuplicateCode_ReturnsConflict()
    {
        await _factory.ResetDatabaseAsync(SourceChannelTestData.SeedSourceChannels);
        var client = _factory.CreateAuthorizedClient();

        var response = await client.PostAsJsonAsync("/api/v1/booking-sources", new
        {
            bookingSourceCode = " website ",
            bookingSourceName = "Website Duplicate",
            sourceType = "Website",
            commissionApplicable = false,
            defaultCommissionType = "None",
            status = "Active"
        });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task CreateUpdateDeleteBookingSource_CompletesMasterFlow()
    {
        await _factory.ResetDatabaseAsync(SourceChannelTestData.SeedSourceChannels);
        var client = _factory.CreateAuthorizedClient();

        var create = await client.PostAsJsonAsync("/api/v1/booking-sources", new
        {
            bookingSourceCode = "MOBILE_APP",
            bookingSourceName = "Mobile App",
            sourceType = "Mobile",
            commissionApplicable = false,
            defaultCommissionType = "None",
            defaultCommissionValue = 0,
            externalSourceCode = "MOBILE",
            displayOrder = 2,
            status = "Active"
        });
        var created = await create.Content.ReadFromJsonAsync<JsonElement>();
        var id = created.GetProperty("id").GetInt32();

        var update = await client.PutAsJsonAsync($"/api/v1/booking-sources/{id}", new
        {
            bookingSourceCode = "MOBILE_APP",
            bookingSourceName = "Mobile Application",
            sourceType = "Mobile",
            commissionApplicable = true,
            defaultCommissionType = "Percentage",
            defaultCommissionValue = 5,
            externalSourceCode = "MOB",
            displayOrder = 3,
            status = "Inactive"
        });
        var delete = await client.DeleteAsync($"/api/v1/booking-sources/{id}");

        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
    }
}
