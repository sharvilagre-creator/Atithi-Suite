using AtithiSuite.API.Auth;
using AtithiSuite.API.Controllers;
using AtithiSuite.Application.DTOs.Distribution;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace AtithiSuite.API.Tests.Distribution;

public sealed class OtaSettlementBankPostingEndpointsTests
{
    [Fact]
    public async Task BankPostingEndpoints_ReturnExpectedResults()
    {
        var service = new FakeOtaSettlementFinanceService();
        var controller = new OtaSettlementController(service);
        var ledgerId = Guid.NewGuid();

        Assert.IsType<OkObjectResult>(await controller.BankMatch(service.BatchId, new OtaSettlementBankMatchRequest { CashBankLedgerEntryId = ledgerId, BankDate = new DateOnly(2026, 6, 8), BankAmount = 900m, BankReferenceNumber = "UTR-1" }, CancellationToken.None));
        Assert.IsType<OkObjectResult>(await controller.ManualBankMatch(service.BatchId, new OtaSettlementManualBankMatchRequest { CashBankLedgerEntryId = ledgerId, BankDate = new DateOnly(2026, 6, 8), BankAmount = 875m, BankReferenceNumber = "UTR-2", DifferenceAmount = 25m, Reason = "fee" }, CancellationToken.None));
        Assert.IsType<OkObjectResult>(await controller.MarkReady(service.BatchId, new OtaSettlementActionRequest { Reason = "ready" }, CancellationToken.None));
        Assert.IsType<AcceptedResult>(await controller.PostAccounting(service.BatchId, new OtaSettlementPostAccountingRequest { PostingDate = new DateOnly(2026, 6, 9), ProcessNow = true }, CancellationToken.None));
        Assert.IsType<OkObjectResult>(await controller.Close(service.BatchId, new OtaSettlementActionRequest { Reason = "done" }, CancellationToken.None));
    }

    [Fact]
    public async Task PostAccounting_ReturnsConflictWhenServiceRejects()
    {
        var service = new FakeOtaSettlementFinanceService { FailNext = true };
        var controller = new OtaSettlementController(service);

        var result = await controller.PostAccounting(service.BatchId, new OtaSettlementPostAccountingRequest { PostingDate = new DateOnly(2026, 6, 9), ProcessNow = true }, CancellationToken.None);

        Assert.IsType<ConflictObjectResult>(result);
    }

    [Theory]
    [InlineData(nameof(OtaSettlementController.BankMatch), ProductionPermissions.OtaSettlementBankMatch)]
    [InlineData(nameof(OtaSettlementController.ManualBankMatch), ProductionPermissions.OtaSettlementBankMatch)]
    [InlineData(nameof(OtaSettlementController.MarkReady), ProductionPermissions.OtaSettlementPostAccounting)]
    [InlineData(nameof(OtaSettlementController.PostAccounting), ProductionPermissions.OtaSettlementPostAccounting)]
    [InlineData(nameof(OtaSettlementController.Close), ProductionPermissions.OtaSettlementClose)]
    public void BankPostingEndpoints_DeclareExpectedPermissions(string actionName, string permission)
    {
        var method = typeof(OtaSettlementController).GetMethods().Single(method => method.Name == actionName);
        var attribute = method.GetCustomAttributes(typeof(RequirePermissionAttribute), inherit: false)
            .Cast<RequirePermissionAttribute>()
            .Single();

        Assert.Equal(PermissionPolicyProvider.PolicyPrefix + permission, attribute.Policy);
    }
}
