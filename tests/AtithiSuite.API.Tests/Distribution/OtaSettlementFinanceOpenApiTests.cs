using Xunit;

namespace AtithiSuite.API.Tests.Distribution;

public sealed class OtaSettlementFinanceOpenApiTests
{
    [Fact]
    public void Contract_includes_settlement_workflow_paths_and_permissions()
    {
        var contract = Contract();

        Assert.Contains("/admin/ota/settlements/dashboard:", contract, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("/admin/ota/settlements/batches:", contract, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("/admin/ota/settlements/batches/{batchId}/auto-match:", contract, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("/admin/ota/settlements/import-file:", contract, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("/admin/ota/settlements/lines:", contract, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("/admin/ota/settlements/lines/{lineId}:", contract, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("/admin/ota/settlements/lines/{lineId}/match:", contract, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("/admin/ota/settlements/lines/{lineId}/unmatch:", contract, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("/admin/ota/settlements/lines/{lineId}/accept-difference:", contract, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("/admin/ota/settlements/disputes:", contract, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("/admin/ota/settlements/disputes/{disputeId}:", contract, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("/admin/ota/settlements/batches/{batchId}/bank-match:", contract, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("/admin/ota/settlements/batches/{batchId}/manual-bank-match:", contract, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("/admin/ota/settlements/batches/{batchId}/mark-ready:", contract, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("/admin/ota/settlements/batches/{batchId}/post-accounting:", contract, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("/admin/ota/settlements/batches/{batchId}/close:", contract, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("/admin/ota/settlements/reports/summary:", contract, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("/admin/ota/settlements/reports/unmatched:", contract, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("/admin/ota/settlements/import-files:", contract, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("/admin/ota/settlements/lines/{lineId}/create-dispute:", contract, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("/admin/ota/settlements/disputes/{disputeId}/resolve:", contract, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ota-settlement.manual-match", contract, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ota-settlement.accept-difference", contract, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ota-settlement.create-dispute", contract, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ota-settlement.resolve-dispute", contract, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ota-settlement.post-accounting", contract, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ota-settlement.bank-match", contract, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ota-settlement.dashboard.view", contract, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ota-settlement.report.view", contract, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Controller_implements_contract_route_prefix()
    {
        var controller = File.ReadAllText(Source("src", "AtithiSuite.API", "Controllers", "OtaSettlementController.cs"));

        Assert.Contains("[Route(\"api/v1/admin/ota/settlements\")]", controller, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("[HttpPost(\"import-file\")]", controller, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("[HttpGet(\"lines/{lineId:guid}\")]", controller, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("[HttpPost(\"lines/{lineId:guid}/match\")]", controller, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("[HttpPost(\"lines/{lineId:guid}/accept-difference\")]", controller, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("[HttpPut(\"disputes/{disputeId:guid}\")]", controller, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("[HttpPost(\"batches/{batchId:guid}/bank-match\")]", controller, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("[HttpPost(\"batches/{batchId:guid}/mark-ready\")]", controller, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("[HttpPost(\"batches/{batchId:guid}/post-accounting\")]", controller, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("[HttpGet(\"reports/unmatched\")]", controller, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ProductionPermissions.OtaSettlementBankMatch", controller, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ProductionPermissions.OtaSettlementManualMatch", controller, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ProductionPermissions.OtaSettlementAcceptDifference", controller, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ProductionPermissions.OtaSettlementReportView", controller, StringComparison.OrdinalIgnoreCase);
    }

    private static string Contract() => File.ReadAllText(Source("specs", "044-ota-settlement-finance-automation", "contracts", "ota-settlement-finance.openapi.yaml"));

    private static string Source(params string[] parts) => Path.Combine([RepoRoot(), .. parts]);

    private static string RepoRoot()
    {
        var directory = AppContext.BaseDirectory;
        while (!string.IsNullOrWhiteSpace(directory) && !File.Exists(Path.Combine(directory, "atithi-suite.slnx")))
        {
            directory = Directory.GetParent(directory)?.FullName ?? string.Empty;
        }

        return directory;
    }
}
