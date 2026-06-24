using System.Reflection;
using AtithiSuite.API.Auth;
using AtithiSuite.API.Controllers;
using Microsoft.AspNetCore.Authorization;
using Xunit;

namespace AtithiSuite.API.Tests.ProductionReadiness;

public sealed class ProductionReadinessSecurityTests
{
    [Theory]
    [InlineData(typeof(CustomerBookingsController), "Get", "customer.self-service")]
    [InlineData(typeof(CustomerDocumentsController), "Invoice", "customer.self-service")]
    [InlineData(typeof(CustomerProfileController), "Get", "customer.self-service")]
    [InlineData(typeof(BookingsController), "Create", "customer.self-service")]
    [InlineData(typeof(BookingsController), "GetById", "customer.self-service")]
    [InlineData(typeof(BookingsController), "GetMy", "customer.self-service")]
    [InlineData(typeof(BookingsController), "Cancel", "customer.self-service")]
    public void Customer_apis_require_customer_self_service_policy(Type controllerType, string actionName, string expectedPolicy)
    {
        var action = RequiredAction(controllerType, actionName);

        Assert.Contains(AllAuthorizeAttributes(controllerType, action), attribute => attribute.Policy == expectedPolicy);
        AssertPermissionOnPolicyIsSeeded(expectedPolicy, ProductionPermissions.CustomerApiAccess);
    }

    [Theory]
    [InlineData(typeof(BookingsV1Controller), "SearchByHotel", ProductionPermissions.BookingView)]
    [InlineData(typeof(BookingsV1Controller), "Create", ProductionPermissions.BookingCreate)]
    [InlineData(typeof(BookingsV1Controller), "UpdateBasic", ProductionPermissions.BookingEdit)]
    [InlineData(typeof(BookingsV1Controller), "QuoteModification", ProductionPermissions.BookingEdit)]
    [InlineData(typeof(BookingsV1Controller), "ApplyModification", ProductionPermissions.BookingModifyStay)]
    [InlineData(typeof(BookingsV1Controller), "Cancel", ProductionPermissions.BookingCancel)]
    [InlineData(typeof(BookingsV1Controller), "MarkNoShow", ProductionPermissions.BookingNoShow)]
    [InlineData(typeof(BookingsV1Controller), "CollectPayment", ProductionPermissions.PaymentCollect)]
    [InlineData(typeof(BookingsV1Controller), "ProcessRefund", ProductionPermissions.PaymentRefund)]
    [InlineData(typeof(CheckInController), "CheckIn", ProductionPermissions.CheckInPerform)]
    [InlineData(typeof(CheckoutController), "ConfirmCheckout", ProductionPermissions.CheckoutPerform)]
    [InlineData(typeof(FoliosController), "PostCharge", ProductionPermissions.FolioPostCharge)]
    [InlineData(typeof(FoliosController), "VoidCharge", ProductionPermissions.FolioVoidCharge)]
    [InlineData(typeof(ReportsDashboardController), "GetRevenueDashboard", ProductionPermissions.ReportView)]
    [InlineData(typeof(NotificationsController), "SaveProvider", ProductionPermissions.NotificationManage)]
    [InlineData(typeof(SecurityController), "Users", ProductionPermissions.AdminManage)]
    [InlineData(typeof(SystemAdministrationController), "ListAuditLogs", ProductionPermissions.AdminManage)]
    [InlineData(typeof(SystemAdministrationController), "ListErrorLogs", ProductionPermissions.AdminManage)]
    [InlineData(typeof(SystemAdministrationController), "RunBackgroundJobNow", ProductionPermissions.AdminManage)]
    [InlineData(typeof(SystemAdministrationController), "RecordSupportOperation", ProductionPermissions.AdminManage)]
    [InlineData(typeof(BookingsController), "ExpirePending", ProductionPermissions.AdminManage)]
    [InlineData(typeof(BookingsController), "GetByHotel", ProductionPermissions.BookingView)]
    public void Sensitive_staff_actions_require_production_permissions(Type controllerType, string actionName, string permission)
    {
        var action = RequiredAction(controllerType, actionName);

        Assert.Contains(AllAuthorizeAttributes(controllerType, action), attribute => attribute.Policy == PermissionPolicyProvider.PolicyPrefix + permission);
    }

    [Theory]
    [InlineData(typeof(BookingsV1Controller), "SearchByHotel")]
    [InlineData(typeof(BookingPlannerController), "GetPlanner")]
    [InlineData(typeof(ReportsDashboardController), "GetRevenueDashboard")]
    [InlineData(typeof(FoliosController), "GetFolios")]
    [InlineData(typeof(HousekeepingController), "GetTasks")]
    [InlineData(typeof(MaintenanceController), "GetRequests")]
    [InlineData(typeof(RoomSetupController), "GetRooms")]
    [InlineData(typeof(RoomStatusController), "GetBoard")]
    [InlineData(typeof(BookingsController), "GetByHotel")]
    public void Hotel_scoped_staff_actions_require_hotel_access(Type controllerType, string actionName)
    {
        var action = RequiredAction(controllerType, actionName);

        Assert.Contains(AllAuthorizeAttributes(controllerType, action), attribute => attribute.Policy == HotelAccessRequirement.PolicyName);
    }

    [Fact]
    public void Financial_settings_are_restricted_to_admin_manage_permission()
    {
        Assert.Contains(AllAuthorizeAttributes(typeof(FoliosController), RequiredAction(typeof(FoliosController), "CreateChargeType")),
            attribute => attribute.Policy == PermissionPolicyProvider.PolicyPrefix + ProductionPermissions.AdminManage);
        Assert.Contains(typeof(RateInventoryController).GetCustomAttributes<AuthorizeAttribute>(inherit: true),
            attribute => attribute.Policy == PermissionPolicyProvider.PolicyPrefix + ProductionPermissions.AdminManage);
    }

    private static MethodInfo RequiredAction(Type controllerType, string actionName) =>
        controllerType.GetMethods(BindingFlags.Instance | BindingFlags.Public)
            .Single(method => method.Name == actionName);

    private static IEnumerable<AuthorizeAttribute> AllAuthorizeAttributes(Type controllerType, MethodInfo action) =>
        controllerType.GetCustomAttributes<AuthorizeAttribute>(inherit: true)
            .Concat(action.GetCustomAttributes<AuthorizeAttribute>(inherit: true));

    private static void AssertPermissionOnPolicyIsSeeded(string policyName, string permission)
    {
        Assert.Equal("customer.self-service", policyName);
        Assert.Equal("customer.api.access", permission);
    }
}
