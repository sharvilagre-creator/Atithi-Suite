using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AtithiSuite.API.Auth;
using AtithiSuite.API.Tests.TestSupport;
using AtithiSuite.Core.Entities;
using Xunit;

namespace AtithiSuite.API.Tests.Hotels;

public sealed class ModuleHotelAccessScopeTests : IClassFixture<AtithiSuiteApiFactory>
{
    private static readonly Guid HotelAdminId = Guid.Parse("99999999-1111-4444-bbbb-111111111111");
    private static readonly Guid OtherHotelId = Guid.Parse("99999999-2222-4444-bbbb-222222222222");
    private static readonly Guid OtherRoomTypeId = Guid.Parse("99999999-3333-4444-bbbb-333333333333");
    private static readonly Guid AssignedRatePlanId = Guid.Parse("99999999-4444-4444-bbbb-444444444444");
    private static readonly Guid OtherRatePlanId = Guid.Parse("99999999-5555-4444-bbbb-555555555555");
    private static readonly Guid AssignedCorporateCustomerId = Guid.Parse("99999999-6666-4444-bbbb-666666666666");
    private static readonly Guid OtherCorporateCustomerId = Guid.Parse("99999999-7777-4444-bbbb-777777777777");
    private static readonly Guid AssignedTravelAgentId = Guid.Parse("99999999-8888-4444-bbbb-888888888888");
    private static readonly Guid OtherTravelAgentId = Guid.Parse("99999999-9999-4444-bbbb-999999999999");
    private static readonly Guid AssignedPromoCodeId = Guid.Parse("99999999-aaaa-4444-bbbb-aaaaaaaaaaaa");
    private static readonly Guid OtherPromoCodeId = Guid.Parse("99999999-bbbb-4444-bbbb-bbbbbbbbbbbb");

    private readonly AtithiSuiteApiFactory _factory;

    public ModuleHotelAccessScopeTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task GuestCustomer_ForAssignedHotelAdmin_ReturnsAssignedHotelDataOnly()
    {
        await _factory.ResetDatabaseAsync(SeedScopedModuleData);
        var client = CreateHotelAdminClient();

        var ratePlanIds = await ReadLookupIdsAsync(client, "/api/v1/guest-customer/lookups/rate-plans");
        var corporateIds = await ReadPagedIdsAsync(client, "/api/v1/guest-customer/corporate-customers?page=1&size=100");

        Assert.Contains(AssignedRatePlanId, ratePlanIds);
        Assert.DoesNotContain(OtherRatePlanId, ratePlanIds);
        Assert.Contains(AssignedCorporateCustomerId, corporateIds);
        Assert.DoesNotContain(OtherCorporateCustomerId, corporateIds);
    }

    [Fact]
    public async Task GuestCustomerCorporateWrites_ForAssignedHotelAdmin_BlockUnassignedHotelTargets()
    {
        await _factory.ResetDatabaseAsync(SeedScopedModuleData);
        var client = CreateHotelAdminClient();

        var create = await client.PostAsJsonAsync("/api/v1/guest-customer/corporate-customers", CorporateCustomerRequest(OtherHotelId, "CORP-BAD"));
        var update = await client.PutAsJsonAsync($"/api/v1/guest-customer/corporate-customers/{OtherCorporateCustomerId}", CorporateCustomerRequest(OtherHotelId, "CORP-OTHER"));
        var delete = await client.DeleteAsync($"/api/v1/guest-customer/corporate-customers/{OtherCorporateCustomerId}");

        Assert.Equal(HttpStatusCode.BadRequest, create.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, update.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, delete.StatusCode);
    }

    [Fact]
    public async Task SourceChannelTravelAgents_ForAssignedHotelAdmin_AreHotelScoped()
    {
        await _factory.ResetDatabaseAsync(SeedScopedModuleData);
        var client = CreateHotelAdminClient();

        var assignedIds = await ReadPagedIdsAsync(client, $"/api/v1/hotels/{AmenityTestData.HotelId}/travel-agents?page=1&size=100");
        var otherIds = await ReadPagedIdsAsync(client, $"/api/v1/hotels/{OtherHotelId}/travel-agents?page=1&size=100");
        var create = await client.PostAsJsonAsync($"/api/v1/hotels/{OtherHotelId}/travel-agents", TravelAgentRequest("TA-BAD"));
        var update = await client.PutAsJsonAsync($"/api/v1/hotels/{OtherHotelId}/travel-agents/{OtherTravelAgentId}", TravelAgentRequest("TA-OTHER"));
        var delete = await client.DeleteAsync($"/api/v1/hotels/{OtherHotelId}/travel-agents/{OtherTravelAgentId}");

        Assert.Contains(AssignedTravelAgentId, assignedIds);
        Assert.DoesNotContain(OtherTravelAgentId, assignedIds);
        Assert.DoesNotContain(OtherTravelAgentId, otherIds);
        Assert.Equal(HttpStatusCode.BadRequest, create.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, update.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, delete.StatusCode);
    }

    [Fact]
    public async Task BillingPromotionsPromoCodes_ForAssignedHotelAdmin_AreHotelScoped()
    {
        await _factory.ResetDatabaseAsync(SeedScopedModuleData);
        var client = CreateHotelAdminClient();

        var promoItems = await ReadPagedItemsAsync(client, "/api/v1/billing-promotions/promo-codes?page=1&size=100");
        var promoRows = promoItems.EnumerateArray().ToArray();
        var promoIds = promoRows.Select(item => item.GetProperty("id").GetGuid()).ToArray();
        var assignedPromo = promoRows.Single(item => item.GetProperty("id").GetGuid() == AssignedPromoCodeId);
        var create = await client.PostAsJsonAsync("/api/v1/billing-promotions/promo-codes", PromoCodeRequest(OtherHotelId, OtherRoomTypeId, OtherRatePlanId, "PROMO_BAD"));
        var update = await client.PutAsJsonAsync($"/api/v1/billing-promotions/promo-codes/{OtherPromoCodeId}", PromoCodeRequest(OtherHotelId, OtherRoomTypeId, OtherRatePlanId, "PROMO_OTHER"));
        var delete = await client.DeleteAsync($"/api/v1/billing-promotions/promo-codes/{OtherPromoCodeId}");

        Assert.Contains(AssignedPromoCodeId, promoIds);
        Assert.DoesNotContain(OtherPromoCodeId, promoIds);
        Assert.Equal(string.Empty, assignedPromo.GetProperty("promoName").GetString());
        Assert.Equal("Percentage", assignedPromo.GetProperty("discountType").GetString());
        Assert.Equal("Active", assignedPromo.GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.BadRequest, create.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, update.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, delete.StatusCode);
    }

    private HttpClient CreateHotelAdminClient()
    {
        var client = _factory.CreateAuthorizedClient("Hotel Admin").WithPermissions(
            ProductionPermissions.GuestCustomerView,
            ProductionPermissions.GuestCustomerManage,
            ProductionPermissions.SourceChannelsView,
            ProductionPermissions.SourceChannelsManage,
            ProductionPermissions.BillingPromotionsView,
            ProductionPermissions.BillingPromotionsManage);
        client.DefaultRequestHeaders.Remove(TestAuthHandler.UserIdHeader);
        client.DefaultRequestHeaders.Add(TestAuthHandler.UserIdHeader, HotelAdminId.ToString());
        return client;
    }

    private static async Task<Guid[]> ReadLookupIdsAsync(HttpClient client, string url)
    {
        var response = await client.GetAsync(url);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return body.EnumerateArray()
            .Select(item => Guid.Parse(item.GetProperty("id").GetString()!))
            .ToArray();
    }

    private static async Task<Guid[]> ReadPagedIdsAsync(HttpClient client, string url)
    {
        var items = await ReadPagedItemsAsync(client, url);
        return items
            .EnumerateArray()
            .Select(item => item.GetProperty("id").GetGuid())
            .ToArray();
    }

    private static async Task<JsonElement> ReadPagedItemsAsync(HttpClient client, string url)
    {
        var response = await client.GetAsync(url);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return body.GetProperty("items");
    }

    private static object CorporateCustomerRequest(Guid hotelId, string code) => new
    {
        hotelId,
        corporateCode = code,
        companyName = "Blocked Corporate",
        contactPersonName = "Test Contact",
        contactEmail = "contact@example.test",
        contactPhone = "+91-90000-10000",
        status = "Active"
    };

    private static object TravelAgentRequest(string code) => new
    {
        agentCode = code,
        agentName = "Blocked Travel Agent",
        agentType = "TravelAgent",
        contactEmail = "agent@example.test",
        commissionType = "None",
        status = "Active"
    };

    private static object PromoCodeRequest(Guid hotelId, Guid roomTypeId, Guid ratePlanId, string code)
    {
        var today = DateTime.UtcNow.Date;
        return new
        {
            hotelId,
            promoCode = code,
            promoName = "Blocked Promo",
            discountType = "Percentage",
            discountValue = 10m,
            validFrom = today,
            validTo = today.AddDays(7),
            applicableRoomTypeIds = new[] { roomTypeId },
            applicableRatePlanIds = new[] { ratePlanId },
            status = "Active"
        };
    }

    private static void SeedScopedModuleData(TestDataStore context)
    {
        var now = DateTime.UtcNow;
        context.Users.Add(new User
        {
            UserId = HotelAdminId,
            FirstName = "Hotel",
            LastName = "Admin",
            Email = "module-access-admin@example.test",
            PasswordHash = "not-used",
            IsActive = true,
            CreatedAt = now
        });

        context.Hotels.Add(new Hotel
        {
            HotelId = OtherHotelId,
            OwnerId = AmenityTestData.OwnerId,
            HotelCode = "MOD-OTHER",
            Name = "Module Other Hotel",
            Status = "Active",
            IsActive = true,
            CreatedAt = now,
            CreatedBy = AmenityTestData.OwnerId,
            IsDeleted = false
        });

        context.RoomTypes.Add(new RoomType
        {
            RoomTypeId = OtherRoomTypeId,
            HotelId = OtherHotelId,
            Name = "Module Other Room",
            RoomTypeCode = "MOR",
            RoomTypeName = "Module Other Room",
            MaxAdults = 2,
            MaxChildren = 1,
            BasePrice = 2500,
            IsActive = true,
            Status = "Active",
            CreatedOnUtc = now
        });

        context.HotelStaffAssignments.Add(new HotelStaffAssignment
        {
            Id = Guid.NewGuid(),
            HotelId = AmenityTestData.HotelId,
            UserId = HotelAdminId,
            CanAccessHotel = true,
            IsPrimaryHotel = true,
            Status = "Active",
            CreatedBy = AmenityTestData.OwnerId,
            CreatedOnUtc = now
        });

        context.RatePlans.AddRange(
            new RatePlan
            {
                Id = AssignedRatePlanId,
                HotelId = AmenityTestData.HotelId,
                RatePlanCode = "MOD_ASSIGNED",
                RatePlanName = "Module Assigned Rate",
                Status = "Active",
                CreatedOnUtc = now
            },
            new RatePlan
            {
                Id = OtherRatePlanId,
                HotelId = OtherHotelId,
                RatePlanCode = "MOD_OTHER",
                RatePlanName = "Module Other Rate",
                Status = "Active",
                CreatedOnUtc = now
            });

        context.CorporateCustomers.AddRange(
            new CorporateCustomer
            {
                Id = AssignedCorporateCustomerId,
                HotelId = AmenityTestData.HotelId,
                CorporateCode = "CORP-ASSIGNED",
                CompanyName = "Assigned Corporate",
                ContactPersonName = "Assigned Contact",
                Email = "assigned-corp@example.test",
                Phone = "+91-90000-20000",
                Status = "Active",
                CreatedOnUtc = now
            },
            new CorporateCustomer
            {
                Id = OtherCorporateCustomerId,
                HotelId = OtherHotelId,
                CorporateCode = "CORP-OTHER",
                CompanyName = "Other Corporate",
                ContactPersonName = "Other Contact",
                Email = "other-corp@example.test",
                Phone = "+91-90000-30000",
                Status = "Active",
                CreatedOnUtc = now
            });

        context.TravelAgents.AddRange(
            new TravelAgent
            {
                Id = AssignedTravelAgentId,
                HotelId = AmenityTestData.HotelId,
                AgentCode = "TA-ASSIGNED",
                AgentName = "Assigned Agent",
                AgentType = "TravelAgent",
                CommissionType = "None",
                Status = "Active",
                CreatedOnUtc = now
            },
            new TravelAgent
            {
                Id = OtherTravelAgentId,
                HotelId = OtherHotelId,
                AgentCode = "TA-OTHER",
                AgentName = "Other Agent",
                AgentType = "TravelAgent",
                CommissionType = "None",
                Status = "Active",
                CreatedOnUtc = now
            });

        context.PromoCodes.AddRange(
            new PromoCode
            {
                Id = AssignedPromoCodeId,
                HotelId = AmenityTestData.HotelId,
                Code = "PROMO_ASSIGNED",
                PromoName = null!,
                DiscountType = null!,
                DiscountValue = 10,
                ValidFrom = now.Date,
                ValidTo = now.Date.AddDays(30),
                Status = null!,
                CreatedOnUtc = now
            },
            new PromoCode
            {
                Id = OtherPromoCodeId,
                HotelId = OtherHotelId,
                Code = "PROMO_OTHER",
                PromoName = "Other Promo",
                DiscountType = "Percentage",
                DiscountValue = 10,
                ValidFrom = now.Date,
                ValidTo = now.Date.AddDays(30),
                Status = "Active",
                CreatedOnUtc = now
            });
    }
}
