using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.Hotels;

public class HotelPropertyBuildingEndpointsTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public HotelPropertyBuildingEndpointsTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task CreateHotel_WithBuildings_ReturnsBuildingsOnEditPayload()
    {
        await _factory.ResetDatabaseAsync();
        var client = _factory.CreateAuthorizedClient("Admin");

        var create = await client.PostAsJsonAsync("/api/v1/property/hotels", ValidHotelPayload("BLDG001", [
            new
            {
                buildingCode = "MAIN",
                buildingName = "Main Building",
                description = "Primary guest block",
                displayOrder = 1,
                status = "Active"
            }
        ]));

        Assert.True(create.StatusCode == HttpStatusCode.Created, await create.Content.ReadAsStringAsync());
        var created = await create.Content.ReadFromJsonAsync<JsonElement>();
        var hotelId = created.GetProperty("hotelId").GetGuid();

        var get = await client.GetAsync($"/api/v1/property/hotels/{hotelId}");
        get.EnsureSuccessStatusCode();
        var payload = await get.Content.ReadFromJsonAsync<JsonElement>();
        var building = payload.GetProperty("buildings")[0];

        Assert.Equal("MAIN", building.GetProperty("buildingCode").GetString());
        Assert.Equal("Main Building", building.GetProperty("buildingName").GetString());
        Assert.Equal(1, building.GetProperty("displayOrder").GetInt32());
    }

    [Fact]
    public async Task CreateHotel_WithDuplicateBuildingCodes_ReturnsBadRequest()
    {
        await _factory.ResetDatabaseAsync();
        var client = _factory.CreateAuthorizedClient("Admin");

        var response = await client.PostAsJsonAsync("/api/v1/property/hotels", ValidHotelPayload("BLDG002", [
            new { buildingCode = "MAIN", buildingName = "Main Building", displayOrder = 1, status = "Active" },
            new { buildingCode = "MAIN", buildingName = "Main Duplicate", displayOrder = 2, status = "Active" }
        ]));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UpdateHotel_WithBuildingChanges_UpdatesAndSoftDeletesOmittedRows()
    {
        await _factory.ResetDatabaseAsync();
        var client = _factory.CreateAuthorizedClient("Admin");

        var create = await client.PostAsJsonAsync("/api/v1/property/hotels", ValidHotelPayload("BLDG003", [
            new { buildingCode = "MAIN", buildingName = "Main Building", displayOrder = 1, status = "Active" },
            new { buildingCode = "GW", buildingName = "Garden Wing", displayOrder = 2, status = "Active" }
        ]));
        create.EnsureSuccessStatusCode();
        var created = await create.Content.ReadFromJsonAsync<JsonElement>();
        var hotelId = created.GetProperty("hotelId").GetGuid();

        var before = await client.GetFromJsonAsync<JsonElement>($"/api/v1/property/hotels/{hotelId}");
        var mainId = before.GetProperty("buildings").EnumerateArray()
            .Single(x => x.GetProperty("buildingCode").GetString() == "MAIN")
            .GetProperty("id")
            .GetInt64();

        var update = await client.PutAsJsonAsync($"/api/v1/property/hotels/{hotelId}", ValidHotelPayload("BLDG003", [
            new { id = mainId, buildingCode = "MAIN", buildingName = "Main Building Updated", displayOrder = 3, status = "Inactive" },
            new { buildingCode = "TA", buildingName = "Tower A", displayOrder = 4, status = "Active" }
        ]));

        update.EnsureSuccessStatusCode();
        var after = await client.GetFromJsonAsync<JsonElement>($"/api/v1/property/hotels/{hotelId}");
        var buildings = after.GetProperty("buildings").EnumerateArray().ToList();

        Assert.Contains(buildings, x =>
            x.GetProperty("buildingCode").GetString() == "MAIN" &&
            x.GetProperty("buildingName").GetString() == "Main Building Updated" &&
            x.GetProperty("status").GetString() == "Inactive");
        Assert.Contains(buildings, x => x.GetProperty("buildingCode").GetString() == "TA");
        Assert.DoesNotContain(buildings, x => x.GetProperty("buildingCode").GetString() == "GW");
    }

    [Theory]
    [MemberData(nameof(InvalidBuildingRows))]
    public async Task CreateHotel_WithInvalidBuildingRows_ReturnsBadRequest(object building)
    {
        await _factory.ResetDatabaseAsync();
        var client = _factory.CreateAuthorizedClient("Admin");

        var response = await client.PostAsJsonAsync("/api/v1/property/hotels", ValidHotelPayload("BLDG004", [building]));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    public static IEnumerable<object[]> InvalidBuildingRows()
    {
        yield return [new { buildingCode = "", buildingName = "Main Building", displayOrder = 1, status = "Active" }];
        yield return [new { buildingCode = "MAIN", buildingName = "", displayOrder = 1, status = "Active" }];
        yield return [new { buildingCode = "MAIN SPACE", buildingName = "Main Building", displayOrder = 1, status = "Active" }];
        yield return [new { buildingCode = "MAIN", buildingName = "Main Building", displayOrder = -1, status = "Active" }];
        yield return [new { buildingCode = "MAIN", buildingName = "Main Building", displayOrder = 1, status = "Draft" }];
    }

    private static object ValidHotelPayload(string hotelCode, object[] buildings) => new
    {
        saveMode = "Draft",
        hotel = new
        {
            hotelCode,
            hotelName = "Building Test Hotel",
            propertyTypeId = 1,
            defaultCurrencyCode = "INR",
            timeZoneCode = "Asia/Kolkata",
            defaultLanguageCode = "en-IN",
            isDefaultHotel = false,
            displayOrder = 0,
            status = "Draft"
        },
        address = new
        {
            addressType = "Physical",
            addressLine1 = "1 Test Street",
            city = "Goa",
            state = "Goa",
            country = "India",
            postalCode = "403001",
            isPrimary = true,
            status = "Active"
        },
        contacts = new
        {
            primaryPhone = "+91-9999999999",
            primaryEmail = "building@example.test"
        },
        operationalSettings = new
        {
            defaultCheckInTime = "14:00",
            defaultCheckoutTime = "11:00",
            minimumBookingNights = 1,
            sameDayBookingAllowed = true,
            autoRoomAssignment = true,
            overbookingAllowed = false,
            housekeepingRequiredBeforeCheckIn = true,
            defaultRoomStatusOnCheckout = "Dirty",
            status = "Active"
        },
        bookingPolicy = new
        {
            idProofRequired = true,
            idProofRequiredAt = "CheckIn",
            minimumGuestAge = 18,
            childrenAllowed = true,
            childAgeLimit = 12,
            petsAllowed = false,
            smokingAllowed = false,
            unmarriedCouplesAllowed = true,
            localIdAllowed = true,
            status = "Active"
        },
        billingSettings = new
        {
            taxApplicable = false,
            advancePaymentRequired = false,
            allowPayAtHotel = true,
            allowOnlinePayment = true,
            allowPartialPayment = false,
            status = "Active"
        },
        taxRegistrations = Array.Empty<object>(),
        numberSequences = new[]
        {
            new { sequenceType = "Booking", prefix = "BK", startingNumber = 1, currentNumber = 0, numberLength = 6, resetFrequency = "Yearly", status = "Active" },
            new { sequenceType = "Invoice", prefix = "INV", startingNumber = 1, currentNumber = 0, numberLength = 6, resetFrequency = "Yearly", status = "Active" }
        },
        buildings,
        amenityIds = Array.Empty<int>()
    };
}
