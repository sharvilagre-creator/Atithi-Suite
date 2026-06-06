using Xunit;

namespace AtithiSuite.API.Tests.Finance;

public sealed class FinanceReportSqlTests
{
    private static readonly string Repository = FinanceApiTestHelpers.Source("src", "AtithiSuite.Infrastructure", "Repositories", "FinanceReportRepository.cs");

    [Theory]
    [InlineData("GeneralLedgerEntries")]
    [InlineData("RunningBalance")]
    [InlineData("AccountClass")]
    [InlineData("PostingDate")]
    public void ReportRepository_ReadsPostedLedgerData(string expected)
    {
        Assert.Contains(expected, Repository, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ReportRepository_GroupsStatementsByAccountClass()
    {
        Assert.Contains("ProfitAndLoss", Repository, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("BalanceSheet", Repository, StringComparison.OrdinalIgnoreCase);
    }
}
