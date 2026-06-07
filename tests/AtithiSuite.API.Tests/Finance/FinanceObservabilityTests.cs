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
    public void PostingWorker_UsesBackgroundSchedulerEnableWithoutSecondaryFinanceGate()
    {
        var source = FinanceApiTestHelpers.Source("src", "AtithiSuite.Infrastructure", "BackgroundJobs", "AccountingPostingWorker.cs");
        var dependencyInjection = FinanceApiTestHelpers.Source("src", "AtithiSuite.Infrastructure", "DependencyInjection.cs");
        var appsettings = FinanceApiTestHelpers.Source("src", "AtithiSuite.API", "appsettings.json");
        var financePostingWorker = appsettings[
            appsettings.IndexOf("\"PostingWorker\"", StringComparison.OrdinalIgnoreCase)..
            appsettings.IndexOf("\"CashierShift\"", StringComparison.OrdinalIgnoreCase)];

        Assert.Contains("\"AccountingPostingWorker\": { \"Enabled\": true, \"IntervalMinutes\": 1 }", appsettings, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\"BatchSize\": 50", financePostingWorker, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("\"Enabled\"", financePostingWorker, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Finance:PostingWorker:Enabled", dependencyInjection, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("public bool Enabled", source, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("options.Value.Enabled", source, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void CashierShiftOverdueJob_UpdatesHeartbeatAndFlagsOpenShifts()
    {
        var source = FinanceApiTestHelpers.Source("src", "AtithiSuite.Infrastructure", "BackgroundJobs", "CashierShiftOverdueJob.cs");

        Assert.Contains("UpdateHeartbeatAsync", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("FlagOverdueCashierShiftsAsync", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("TimeProvider", source, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("DateTime.UtcNow", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("LogError", source, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void CashierShiftOverdueJob_UsesBackgroundSchedulerEnableWithoutSecondaryFinanceGate()
    {
        var source = FinanceApiTestHelpers.Source("src", "AtithiSuite.Infrastructure", "BackgroundJobs", "CashierShiftOverdueJob.cs");
        var dependencyInjection = FinanceApiTestHelpers.Source("src", "AtithiSuite.Infrastructure", "DependencyInjection.cs");
        var appsettings = FinanceApiTestHelpers.Source("src", "AtithiSuite.API", "appsettings.json");

        Assert.Contains("\"CashierShiftOverdueJob\": { \"Enabled\": true, \"IntervalMinutes\": 30 }", appsettings, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Finance:CashierShiftOverdueJob:Enabled", dependencyInjection, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("public bool Enabled", source, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("options.Value.Enabled", source, StringComparison.OrdinalIgnoreCase);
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
