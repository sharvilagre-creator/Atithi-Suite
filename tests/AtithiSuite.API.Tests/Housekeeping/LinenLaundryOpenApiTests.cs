using AtithiSuite.API.Tests.IdentityAccess;
using Xunit;

namespace AtithiSuite.API.Tests.Housekeeping;

public sealed class LinenLaundryOpenApiTests
{
    [Fact]
    public void Contract_lists_core_linen_paths()
    {
        var contract = File.ReadAllText(ContractPath());

        string[] paths =
        [
            "/hotels/{hotelId}/housekeeping/linen/dashboard",
            "/hotels/{hotelId}/housekeeping/linen/categories",
            "/hotels/{hotelId}/housekeeping/linen/items",
            "/hotels/{hotelId}/housekeeping/linen/locations",
            "/hotels/{hotelId}/housekeeping/linen/stock-balances",
            "/hotels/{hotelId}/housekeeping/linen/stock-ledger",
            "/hotels/{hotelId}/housekeeping/linen/stock-adjustments",
            "/hotels/{hotelId}/housekeeping/linen/dirty-collections",
            "/hotels/{hotelId}/housekeeping/linen/laundry-outwards",
            "/hotels/{hotelId}/housekeeping/linen/laundry-inwards",
            "/hotels/{hotelId}/housekeeping/linen/issues",
            "/hotels/{hotelId}/housekeeping/linen/damage-loss",
            "/hotels/{hotelId}/housekeeping/linen/reports/stock-summary",
            "/hotels/{hotelId}/housekeeping/linen/tasks/{taskId}/summary"
        ];

        foreach (var path in paths)
        {
            Assert.Contains(path, contract, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void Contract_lists_linen_permissions_and_schemas()
    {
        var contract = File.ReadAllText(ContractPath());

        string[] tokens =
        [
            "linen.dashboard.view",
            "linen.item.manage",
            "linen.stock.adjust",
            "linen.dirty-collection.post",
            "linen.laundry-outward.post",
            "linen.laundry-inward.post",
            "linen.issue.post",
            "linen.damage-loss.approve",
            "linen.damage-loss.create-guest-charge",
            "LinenDashboard",
            "LinenDocumentLineRequest",
            "LinenDocument",
            "LinenGuestChargeRequest",
            "LinenReport",
            "LinenTaskSummary",
            "LinenApiError"
        ];

        foreach (var token in tokens)
        {
            Assert.Contains(token, contract, StringComparison.OrdinalIgnoreCase);
        }
    }

    private static string ContractPath() =>
        IdentityAccessTestPaths.Source("specs", "045-linen-laundry-management", "contracts", "linen-laundry-management.openapi.yaml");
}
