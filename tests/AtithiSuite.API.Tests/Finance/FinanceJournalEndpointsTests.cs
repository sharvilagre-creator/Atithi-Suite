using AtithiSuite.API.Auth;
using AtithiSuite.API.Controllers;
using Xunit;

namespace AtithiSuite.API.Tests.Finance;

public sealed class FinanceJournalEndpointsTests
{
    [Theory]
    [InlineData("journals")]
    [InlineData("journals/{journalEntryId:guid}")]
    [InlineData("journals/{journalEntryId:guid}/reverse")]
    public void JournalController_ExposesJournalRoutes(string template)
    {
        Assert.Contains(template, FinanceApiTestHelpers.Templates(typeof(FinanceJournalsController)));
    }

    [Theory]
    [InlineData(ProductionPermissions.FinanceJournalView)]
    [InlineData(ProductionPermissions.FinanceJournalCreate)]
    [InlineData(ProductionPermissions.FinanceJournalReverse)]
    public void JournalController_RequiresJournalPermissions(string permission)
    {
        Assert.Contains(permission, FinanceApiTestHelpers.Permissions(typeof(FinanceJournalsController)));
    }
}
