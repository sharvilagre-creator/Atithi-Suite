using System.Reflection;
using AtithiSuite.API.Auth;
using AtithiSuite.API.Controllers;
using Microsoft.AspNetCore.RateLimiting;
using Xunit;

namespace AtithiSuite.API.Tests.ProductionReadiness;

public sealed class ProductionReadinessRateLimitTests
{
    [Theory]
    [InlineData(typeof(PublicBookingController), "SearchHotels", ProductionRatePolicies.PublicApi)]
    [InlineData(typeof(PublicBookingController), "SearchAvailability", ProductionRatePolicies.PublicApi)]
    [InlineData(typeof(PublicBookingController), "Quote", ProductionRatePolicies.PublicApi)]
    [InlineData(typeof(CustomerBookingsController), "List", ProductionRatePolicies.CustomerApi)]
    [InlineData(typeof(CustomerBookingsController), "Create", ProductionRatePolicies.CustomerApi)]
    [InlineData(typeof(CustomerDocumentsController), "UploadIdProof", ProductionRatePolicies.Upload)]
    public void Public_customer_and_upload_routes_use_production_rate_limit_policies(Type controllerType, string actionName, string expectedPolicy)
    {
        var action = controllerType.GetMethods(BindingFlags.Instance | BindingFlags.Public)
            .Single(method => method.Name == actionName);

        var attribute = action.GetCustomAttributes<EnableRateLimitingAttribute>(inherit: true).Single();

        Assert.Equal(expectedPolicy, attribute.PolicyName);
    }
}

