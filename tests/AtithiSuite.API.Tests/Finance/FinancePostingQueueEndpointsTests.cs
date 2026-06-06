using AtithiSuite.API.Auth;
using AtithiSuite.API.Controllers;
using Xunit;

namespace AtithiSuite.API.Tests.Finance;

public sealed class FinancePostingQueueEndpointsTests
{
    [Theory]
    [InlineData("posting-queue")]
    [InlineData("posting-queue/{postingQueueId:guid}")]
    [InlineData("posting-logs")]
    public void PostingController_ExposesQueueAndLogRoutes(string template)
    {
        Assert.Contains(template, FinanceApiTestHelpers.Templates(typeof(FinancePostingController)));
    }

    [Fact]
    public void PostingController_ProtectsQueueWithViewPermission()
    {
        Assert.Contains(ProductionPermissions.FinancePostingView, FinanceApiTestHelpers.Permissions(typeof(FinancePostingController)));
    }
}
