using AtithiSuite.API.Tests.IdentityAccess;
using Xunit;

namespace AtithiSuite.API.Tests.Housekeeping;

public sealed class LinenLaundryEndpointsTests
{
    [Fact]
    public void Controller_exposes_hotel_scoped_linen_routes()
    {
        var source = File.ReadAllText(Source("src", "AtithiSuite.API", "Controllers", "LinenLaundryController.cs"));

        string[] routes =
        [
            "api/v1/hotels/{hotelId:guid}/housekeeping/linen",
            "dashboard",
            "categories",
            "items",
            "locations",
            "par-levels",
            "stock-balances",
            "stock-ledger",
            "stock-adjustments/{adjustmentId:guid}/post",
            "dirty-collections/{documentId:guid}/post",
            "laundry-outwards/{documentId:guid}/post",
            "laundry-inwards/{documentId:guid}/post",
            "issues/{documentId:guid}/post",
            "damage-loss/{documentId:guid}/approve",
            "damage-loss/{documentId:guid}/create-guest-charge",
            "reports/{reportType}",
            "tasks/{taskId:guid}/summary"
        ];

        foreach (var route in routes)
        {
            Assert.Contains(route, source, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void Controller_requires_expected_linen_permissions()
    {
        var source = File.ReadAllText(Source("src", "AtithiSuite.API", "Controllers", "LinenLaundryController.cs"));

        string[] permissions =
        [
            "LinenPermissions.DashboardView",
            "LinenPermissions.ItemView",
            "LinenPermissions.ItemManage",
            "LinenPermissions.LocationView",
            "LinenPermissions.LocationManage",
            "LinenPermissions.StockView",
            "LinenPermissions.StockAdjust",
            "LinenPermissions.DirtyCollectionPost",
            "LinenPermissions.LaundryOutwardPost",
            "LinenPermissions.LaundryInwardPost",
            "LinenPermissions.IssuePost",
            "LinenPermissions.DamageLossApprove",
            "LinenPermissions.DamageLossCreateGuestCharge",
            "LinenPermissions.ReportView"
        ];

        Assert.Contains("[RequireHotelAccess]", source, StringComparison.Ordinal);
        foreach (var permission in permissions)
        {
            Assert.Contains(permission, source, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Controller_passes_route_hotel_to_document_actions()
    {
        var source = File.ReadAllText(Source("src", "AtithiSuite.API", "Controllers", "LinenLaundryController.cs"));

        string[] calls =
        [
            "_service.PostStockAdjustmentAsync(hotelId, adjustmentId",
            "_service.ApproveDamageLossAsync(hotelId, documentId",
            "_service.CreateGuestChargeAsync(hotelId, documentId",
            "_service.GetDocumentAsync(hotelId, documentType, documentId",
            "_service.PostDocumentAsync(hotelId, documentType, documentId",
            "_service.CancelDocumentAsync(hotelId, documentType, documentId"
        ];

        foreach (var call in calls)
        {
            Assert.Contains(call, source, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Program_and_permission_fallback_register_linen_access()
    {
        var program = File.ReadAllText(Source("src", "AtithiSuite.API", "Program.cs"));
        var auth = File.ReadAllText(Source("src", "AtithiSuite.API", "Auth", "PermissionAuthorization.cs"));
        var infrastructure = File.ReadAllText(Source("src", "AtithiSuite.Infrastructure", "DependencyInjection.cs"));

        Assert.Contains("AddScoped<ILinenLaundryService, LinenLaundryService>", program, StringComparison.Ordinal);
        Assert.Contains("AddExactPermissionPolicy(permission)", program, StringComparison.Ordinal);
        Assert.Contains("LinenPermissions.DamageLossCreateGuestCharge", program, StringComparison.Ordinal);
        Assert.Contains("StartsWith(\"linen.\"", auth, StringComparison.Ordinal);
        Assert.Contains("LinenRoleAllows", auth, StringComparison.Ordinal);
        Assert.Contains("AddScoped<ILinenLaundryRepository, LinenLaundryRepository>", infrastructure, StringComparison.Ordinal);
    }

    private static string Source(params string[] parts) => IdentityAccessTestPaths.Source(parts);
}
