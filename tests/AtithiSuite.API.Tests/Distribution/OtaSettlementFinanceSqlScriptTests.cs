using Xunit;

namespace AtithiSuite.API.Tests.Distribution;

public sealed class OtaSettlementFinanceSqlScriptTests
{
    [Fact]
    public void Script_creates_settlement_tables_indexes_and_status_constraints()
    {
        var sql = Sql();

        Assert.Contains("CREATE TABLE dbo.OtaSettlementBatches", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("CREATE TABLE dbo.OtaSettlementBatchLines", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("CREATE TABLE dbo.OtaSettlementDeductions", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("CREATE TABLE dbo.OtaSettlementBankMatches", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("CREATE TABLE dbo.OtaSettlementDisputes", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("CREATE TABLE dbo.OtaSettlementAccountingPostings", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("CREATE TABLE dbo.OtaSettlementImportFiles", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("CREATE TABLE dbo.OtaSettlementStatusHistories", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("UX_OtaSettlementBatches_NaturalKey", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("IX_OtaSettlementBatchLines_Match", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("CK_OtaSettlementBatches_Status", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("CK_OtaSettlementBatchLines_Status", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("'Duplicate'", sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Script_seeds_permissions_jobs_and_role_permissions()
    {
        var sql = Sql();

        Assert.Contains("ota-settlement.dashboard.view", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ota-settlement.import", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ota-settlement.auto-match", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ota-settlement.bank-match", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ota-settlement.post-accounting", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("OtaSettlementAutoMatchJob", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("OtaSettlementBankMatchSuggestionJob", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("OtaSettlementPostingMonitorJob", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Accountant", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("FinanceManager", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ReservationManager", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("SuperAdmin", sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Script_defines_batch_import_uniqueness_totals_and_foreign_keys()
    {
        var sql = Sql();

        Assert.Contains("UX_OtaSettlementBatches_NaturalKey", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("UX_OtaSettlementBatches_ExternalSettlement", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("UX_OtaSettlementImportFiles_FileHash", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("LineCount INT", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("MatchedLineCount INT", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("UnmatchedLineCount INT", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("DisputedLineCount INT", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("FK_OtaSettlementImportFiles_Batches", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("FK_OtaSettlementBatchLines_Batches", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("FK_OtaSettlementBatchLines_Bookings", sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Script_defines_bank_match_and_accounting_posting_constraints()
    {
        var sql = Sql();

        Assert.Contains("FK_OtaSettlementBankMatches_CashBank", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("CK_OtaSettlementBankMatches_Amount", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("UX_OtaSettlementBankMatches_Reference", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("FK_OtaSettlementAccountingPostings_Queue", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("FK_OtaSettlementAccountingPostings_Journals", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("UX_OtaSettlementAccountingPostings_BatchPosted", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("PostingStatus IN ('Queued','Posted')", sql, StringComparison.OrdinalIgnoreCase);
    }

    private static string Sql() => File.ReadAllText(Source("src", "AtithiSuite.Infrastructure", "Persistence", "Sql", "Distribution", "ota-settlement-finance.sql"));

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
