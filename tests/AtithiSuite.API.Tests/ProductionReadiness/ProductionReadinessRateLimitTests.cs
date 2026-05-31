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
    [InlineData(typeof(PublicBookingController), "SearchAvailability", ProductionRatePolicies.PublicAvailability)]
    [InlineData(typeof(PublicBookingController), "Quote", ProductionRatePolicies.PublicAvailability)]
    [InlineData(typeof(CustomerAuthController), "RequestOtp", ProductionRatePolicies.CustomerOtp)]
    [InlineData(typeof(CustomerBookingsController), "List", ProductionRatePolicies.BookingLookup)]
    [InlineData(typeof(CustomerBookingsController), "Create", ProductionRatePolicies.BookingCreate)]
    [InlineData(typeof(CustomerBookingsController), "InitiatePayment", ProductionRatePolicies.PaymentSession)]
    [InlineData(typeof(CustomerDocumentsController), "UploadIdProof", ProductionRatePolicies.DocumentUpload)]
    [InlineData(typeof(MobileController), "Notifications", ProductionRatePolicies.MobileApi)]
    public void Public_customer_and_upload_routes_use_production_rate_limit_policies(Type controllerType, string actionName, string expectedPolicy)
    {
        var action = controllerType.GetMethods(BindingFlags.Instance | BindingFlags.Public)
            .Single(method => method.Name == actionName);

        var attribute = action.GetCustomAttributes<EnableRateLimitingAttribute>(inherit: true).Single();

        Assert.Equal(expectedPolicy, attribute.PolicyName);
    }
}
