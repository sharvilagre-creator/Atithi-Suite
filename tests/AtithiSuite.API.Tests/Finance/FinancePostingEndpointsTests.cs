using AtithiSuite.API.Auth;
using AtithiSuite.API.Controllers;
using Xunit;

namespace AtithiSuite.API.Tests.Finance;

public sealed class FinancePostingEndpointsTests
{
    [Theory]
    [InlineData("postings/invoice/{invoiceId:guid}")]
    [InlineData("postings/payment/{paymentId:guid}")]
    [InlineData("postings/refund/{refundId:guid}")]
    [InlineData("postings/retry/{postingQueueId:guid}")]
    public void PostingController_ExposesSourcePostingRoutes(string template)
    {
        Assert.Contains(template, FinanceApiTestHelpers.Templates(typeof(FinancePostingController)));
    }

    [Fact]
    public void PostingController_RequiresRetryPermissionForPostingActions()
    {
        Assert.Contains(ProductionPermissions.FinancePostingRetry, FinanceApiTestHelpers.Permissions(typeof(FinancePostingController)));
    }
}
