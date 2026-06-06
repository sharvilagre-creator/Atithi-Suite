using Xunit;

namespace AtithiSuite.API.Tests.Distribution;

public sealed class GoMmtSqlScriptTests
{
    private static readonly string Script = File.ReadAllText(Path.Combine(
        RepoRoot(),
        "src",
        "AtithiSuite.Infrastructure",
        "Persistence",
        "Sql",
        "Distribution",
        "go-mmt-adapter-integration.sql"));

    [Fact]
    public void ScriptFile_Exists()
    {
        Assert.False(string.IsNullOrWhiteSpace(Script));
    }

    [Theory]
    [InlineData("GO_MMT")]
    [InlineData("dbo.OtaBookingBrands")]
    [InlineData("MAKEMYTRIP")]
    [InlineData("GOIBIBO")]
    [InlineData("OtaBookingBrandId")]
    [InlineData("ExternalPackageCode")]
    [InlineData("GoMmtPaymentStatus")]
    [InlineData("IsMyBizBooking")]
    [InlineData("dbo.OtaSettlementRecords")]
    [InlineData("dbo.OtaInvoiceUploadRecords")]
    public void Script_AddsGoMmtSchema(string token)
    {
        Assert.Contains(token, Script, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("ota.go-mmt.connection.manage")]
    [InlineData("ota.go-mmt.token.validate")]
    [InlineData("ota.go-mmt.settlement.manage")]
    [InlineData("ota.go-mmt.invoice.manage")]
    [InlineData("ota.go-mmt.raw-payload.view")]
    [InlineData("GoMmtBookingPullJob")]
    [InlineData("GoMmtPaymentStatusSyncJob")]
    [InlineData("GoMmtInvoiceUploadRetryJob")]
    public void Script_SeedsGoMmtInfrastructure(string token)
    {
        Assert.Contains(token, Script, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Script_SeedsGoMmtJobsDisabledForControlledRollback()
    {
        Assert.Contains("IsEnabled", Script, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("VALUES (source.JobName, source.DisplayName, source.Description, source.ScheduleExpression, 0, 1, 1, 'SkipIfRunning', 3, SYSUTCDATETIME())", Script, StringComparison.OrdinalIgnoreCase);
    }

    private static string RepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "atithi-suite.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? AppContext.BaseDirectory;
    }
}
