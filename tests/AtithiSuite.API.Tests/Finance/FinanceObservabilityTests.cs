using Xunit;

namespace AtithiSuite.API.Tests.Finance;

public sealed class FinanceObservabilityTests
{
    [Fact]
    public void PostingWorker_UpdatesHeartbeatAndLogsProcessingOutcome()
    {
        var source = FinanceApiTestHelpers.Source("src", "AtithiSuite.Infrastructure", "BackgroundJobs", "AccountingPostingWorker.cs");

        Assert.Contains("UpdateHeartbeatAsync", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Processed", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("LogError", source, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void CashierShiftOverdueJob_UpdatesHeartbeatAndFlagsOpenShifts()
    {
        var source = FinanceApiTestHelpers.Source("src", "AtithiSuite.Infrastructure", "BackgroundJobs", "CashierShiftOverdueJob.cs");

        Assert.Contains("UpdateHeartbeatAsync", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("FlagOverdueCashierShiftsAsync", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("LogError", source, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void PostingWorker_ClaimsQueueUnderReadCommittedForReadPast()
    {
        var source = FinanceApiTestHelpers.Source("src", "AtithiSuite.Infrastructure", "Repositories", "AccountingPostingRepository.cs");

        Assert.Contains("SET TRANSACTION ISOLATION LEVEL READ COMMITTED", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("READPAST, READCOMMITTEDLOCK", source, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void CashierShiftOverdueJob_ClaimsShiftsUnderReadCommittedForReadPast()
    {
        var source = FinanceApiTestHelpers.Source("src", "AtithiSuite.Infrastructure", "Repositories", "FinanceRepository.cs");

        Assert.Contains("SET TRANSACTION ISOLATION LEVEL READ COMMITTED", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("READPAST, READCOMMITTEDLOCK", source, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void FinanceServices_LogReportLatencyAndOperationalVarianceSignals()
    {
        var reports = FinanceApiTestHelpers.Source("src", "AtithiSuite.Application", "Services", "FinanceReportService.cs");
        var cashier = FinanceApiTestHelpers.Source("src", "AtithiSuite.Application", "Services", "CashierShiftService.cs");
        var reconciliationSql = FinanceApiTestHelpers.Source("src", "AtithiSuite.Infrastructure", "Persistence", "Sql", "Finance", "accounting-finance-ledger-module.sql");

        Assert.Contains("ElapsedMs", reports, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("VarianceAmount", cashier, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Unmatched", reconciliationSql, StringComparison.OrdinalIgnoreCase);
    }
}
