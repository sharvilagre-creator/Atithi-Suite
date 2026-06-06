using Xunit;

namespace AtithiSuite.API.Tests.Finance;

public sealed class FinanceSqlScriptTests
{
    private static readonly string Script = File.ReadAllText(Path.Combine(
        RepoRoot(),
        "src",
        "AtithiSuite.Infrastructure",
        "Persistence",
        "Sql",
        "Finance",
        "accounting-finance-ledger-module.sql"));

    [Theory]
    [InlineData("dbo.AccountGroups")]
    [InlineData("dbo.ChartOfAccounts")]
    [InlineData("dbo.LedgerMappings")]
    [InlineData("dbo.FiscalYears")]
    [InlineData("dbo.AccountingPeriods")]
    [InlineData("dbo.PostingRules")]
    [InlineData("dbo.AccountingPostingQueue")]
    [InlineData("dbo.AccountingPostingLogs")]
    [InlineData("dbo.JournalEntries")]
    [InlineData("dbo.JournalEntryLines")]
    [InlineData("dbo.GeneralLedgerEntries")]
    [InlineData("dbo.ReceivableEntries")]
    [InlineData("dbo.TaxLedgerEntries")]
    [InlineData("dbo.CashBankLedgerEntries")]
    [InlineData("dbo.CashierShiftSessions")]
    [InlineData("dbo.BankReconciliationLines")]
    public void Script_CreatesCoreFinanceTables(string tableName)
    {
        Assert.Contains($"CREATE TABLE {tableName}", Script, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("UX_AccountingPostingQueue_SourceEvent")]
    [InlineData("UX_ChartOfAccounts_Hotel_AccountCode")]
    [InlineData("UX_LedgerMappings_Hotel_Type_Key_Active")]
    [InlineData("IX_JournalEntries_Source")]
    [InlineData("UX_BankReconciliationLines_ActiveMatch")]
    [InlineData("IX_GeneralLedgerEntries_Report")]
    [InlineData("IX_ReceivableEntries_Ageing")]
    public void Script_CreatesDuplicateProtectionAndReportIndexes(string indexName)
    {
        Assert.Contains(indexName, Script, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("AccountingPosted")]
    [InlineData("AccountingPostedOnUtc")]
    [InlineData("AccountingJournalEntryId")]
    [InlineData("AccountingPostingQueueId")]
    public void Script_AddsSourcePostingStatusColumns(string columnName)
    {
        Assert.Contains(columnName, Script, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("PlannedStartLocalTime")]
    [InlineData("PlannedEndLocalTime")]
    [InlineData("PlannedEndOnUtc")]
    [InlineData("GraceMinutesAfterEnd")]
    [InlineData("IsOverdue")]
    [InlineData("OverdueOnUtc")]
    public void Script_AddsCashierShiftTimingAndOverdueColumns(string columnName)
    {
        Assert.Contains(columnName, Script, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("finance.coa.view")]
    [InlineData("finance.ledger-mapping.view")]
    [InlineData("finance.ledger-mapping.manage")]
    [InlineData("finance.posting.retry")]
    [InlineData("finance.journal.reverse")]
    [InlineData("finance.cashier.approve")]
    [InlineData("finance.bank-recon.manage")]
    [InlineData("finance.report.trial-balance")]
    [InlineData("finance.export")]
    public void Script_SeedsFinancePermissions(string permissionCode)
    {
        Assert.Contains(permissionCode, Script, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Script_SeedsFinanceRolePermissions()
    {
        Assert.Contains("@FinanceRolePermissions", Script, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("INSERT INTO dbo.RolePermissions", Script, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("SUPER_ADMIN", Script, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("HOTEL_ADMIN", Script, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("GENERAL_MANAGER", Script, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ACCOUNTANT", Script, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("FRONT_DESK", Script, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("ADMIN_FINANCE_ACCOUNTING")]
    [InlineData("ADMIN_FINANCE_ACCOUNT_GROUPS")]
    [InlineData("ADMIN_FINANCE_CHART_OF_ACCOUNTS")]
    [InlineData("ADMIN_FINANCE_LEDGER_MAPPINGS")]
    [InlineData("ADMIN_FINANCE_FISCAL_PERIODS")]
    [InlineData("ADMIN_FINANCE_GST_OUTPUT_REGISTER")]
    [InlineData("OWNER_FINANCE_ACCOUNTING")]
    [InlineData("OWNER_FINANCE_BANK_RECONCILIATION")]
    public void Script_SeedsFinanceNavigationMenus(string menuCode)
    {
        Assert.Contains(menuCode, Script, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Script_MapsFinanceMenusFromRolePermissions()
    {
        Assert.Contains("@FinanceMenuPermissionSeed", Script, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("INSERT INTO dbo.RoleMenuPermissions", Script, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("finance.report.trial-balance", Script, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Script_IsRepeatableAndRegistersAccountingPostingWorker()
    {
        Assert.Contains("IF OBJECT_ID", Script, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("IF NOT EXISTS", Script, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("MERGE dbo.Permissions", Script, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("MERGE dbo.BackgroundJobDefinitions", Script, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("AccountingPostingWorker", Script, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ScheduleExpression", Script, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Every 1 minute", Script, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Script_RegistersCashierShiftOverdueJob()
    {
        Assert.Contains("CashierShiftOverdueJob", Script, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Every 30 minutes", Script, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("'Overdue'", Script, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Script_DoesNotHardCodeGstEinvoiceTurnoverThresholds()
    {
        Assert.DoesNotContain("50000000", Script, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("5 crore", Script, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("10 crore", Script, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("100 crore", Script, StringComparison.OrdinalIgnoreCase);
    }

    private static string RepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "atithi-suite.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("Repository root could not be resolved.");
    }
}
