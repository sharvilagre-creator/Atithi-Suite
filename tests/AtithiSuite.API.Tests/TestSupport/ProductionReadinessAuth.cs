namespace AtithiSuite.API.Tests.TestSupport;

public static class ProductionReadinessAuth
{
    public static readonly Guid AdminUserId = Guid.Parse("10000000-0000-0000-0000-000000000001");
    public static readonly Guid OwnerUserId = Guid.Parse("10000000-0000-0000-0000-000000000002");
    public static readonly Guid ManagerUserId = Guid.Parse("10000000-0000-0000-0000-000000000003");
    public static readonly Guid FrontDeskUserId = Guid.Parse("10000000-0000-0000-0000-000000000004");
    public static readonly Guid HousekeepingUserId = Guid.Parse("10000000-0000-0000-0000-000000000005");
    public static readonly Guid AccountantUserId = Guid.Parse("10000000-0000-0000-0000-000000000006");
    public static readonly Guid StaffUserId = Guid.Parse("10000000-0000-0000-0000-000000000007");
    public static readonly Guid CustomerUserId = CustomerApiTestData.CustomerUserId;

    public static HttpClient Admin(AtithiSuiteApiFactory factory) => Create(factory, AdminUserId, "Admin");
    public static HttpClient Owner(AtithiSuiteApiFactory factory) => Create(factory, OwnerUserId, "Owner");
    public static HttpClient Manager(AtithiSuiteApiFactory factory) => Create(factory, ManagerUserId, "Manager");
    public static HttpClient FrontDesk(AtithiSuiteApiFactory factory) => Create(factory, FrontDeskUserId, "Staff");
    public static HttpClient Housekeeping(AtithiSuiteApiFactory factory) => Create(factory, HousekeepingUserId, "Staff");
    public static HttpClient Accountant(AtithiSuiteApiFactory factory) => Create(factory, AccountantUserId, "Accounts");
    public static HttpClient Staff(AtithiSuiteApiFactory factory) => Create(factory, StaffUserId, "Staff");

    public static HttpClient Customer(AtithiSuiteApiFactory factory)
    {
        var client = Create(factory, CustomerUserId, "Customer");
        client.DefaultRequestHeaders.Add(TestAuthHandler.CustomerAccountIdHeader, CustomerApiTestData.CustomerId.ToString());
        client.DefaultRequestHeaders.Add(TestAuthHandler.PermissionsHeader, "customer.api.access");
        return client;
    }

    public static HttpClient WithPermissions(this HttpClient client, params string[] permissions)
    {
        client.DefaultRequestHeaders.Remove(TestAuthHandler.PermissionsHeader);
        client.DefaultRequestHeaders.Add(TestAuthHandler.PermissionsHeader, string.Join(",", permissions));
        return client;
    }

    public static HttpClient WithHotelAccess(this HttpClient client, params Guid[] hotelIds)
    {
        client.DefaultRequestHeaders.Remove(TestAuthHandler.HotelAccessHeader);
        client.DefaultRequestHeaders.Add(TestAuthHandler.HotelAccessHeader, string.Join(",", hotelIds));
        return client;
    }

    private static HttpClient Create(AtithiSuiteApiFactory factory, Guid userId, params string[] roles)
    {
        var client = factory.CreateAuthorizedClient(roles);
        client.DefaultRequestHeaders.Remove(TestAuthHandler.UserIdHeader);
        client.DefaultRequestHeaders.Add(TestAuthHandler.UserIdHeader, userId.ToString());
        return client;
    }
}
