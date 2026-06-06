using AtithiSuite.API.Tests.TestSupport;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AtithiSuite.API.Tests.Customer;

public sealed class CustomerApiTestDataTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public CustomerApiTestDataTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task SeedPublicHotelRoomRateData_ProvidesCustomerIdentitiesAndPublicStay()
    {
        await _factory.ResetDatabaseAsync(CustomerApiTestData.SeedPublicHotelRoomRateData);

        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<TestDataStore>();

        Assert.NotNull(await context.Users.FindAsync(CustomerApiTestData.CustomerUserId));
        Assert.NotNull(await context.Users.FindAsync(CustomerApiTestData.NonOwnerCustomerUserId));
        Assert.Contains(context.HotelAddresses, x => x.Id == CustomerApiTestData.PublicHotelAddressId && x.City == "Pune");
        Assert.Contains(context.RatePlans, x => x.Id == CustomerApiTestData.PublicRatePlanId && x.PayAtHotelAllowed);
        Assert.Equal(CustomerApiTestData.PublicStayDates().Count(), context.RoomInventories.Count(x => x.RoomTypeId == CustomerApiTestData.PublicRoomTypeId));
        Assert.Equal(CustomerApiTestData.PublicStayDates().Count(), context.RoomRateCalendars.Count(x => x.RatePlanId == CustomerApiTestData.PublicRatePlanId));
    }

    [Fact]
    public void CustomerClientHelpers_AttachOwnerAndNonOwnerCustomerHeaders()
    {
        using var ownerClient = _factory.CreateCustomerClient();
        using var nonOwnerClient = _factory.CreateNonOwnerCustomerClient();

        AssertHeader(ownerClient, TestAuthHandler.UserIdHeader, CustomerApiTestData.CustomerUserId.ToString());
        AssertHeader(ownerClient, TestAuthHandler.CustomerAccountIdHeader, CustomerApiTestData.CustomerAccountId.ToString());
        AssertHeader(ownerClient, TestAuthHandler.PermissionsHeader, CustomerApiTestData.CustomerPermission);

        AssertHeader(nonOwnerClient, TestAuthHandler.UserIdHeader, CustomerApiTestData.NonOwnerCustomerUserId.ToString());
        AssertHeader(nonOwnerClient, TestAuthHandler.CustomerAccountIdHeader, CustomerApiTestData.NonOwnerCustomerAccountId.ToString());
        AssertHeader(nonOwnerClient, TestAuthHandler.PermissionsHeader, CustomerApiTestData.CustomerPermission);
    }

    private static void AssertHeader(HttpClient client, string name, string value)
    {
        Assert.True(client.DefaultRequestHeaders.TryGetValues(name, out var values), $"{name} header is missing.");
        Assert.Contains(value, values);
    }
}
